using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NoPowerCooldown
{
    /// <summary>
    /// Small quality-of-life mod for "The Cozy Board Game Shop: Tidy Up".
    ///
    /// 1) No power cooldown: SkillSystem refuses to activate a skill while
    ///    CooldownRemaining(skill) > 0 and the hotbar HUD draws the radial timer from
    ///    CooldownFraction(skill). Forcing both to 0 makes every power instantly ready again.
    ///    The effect duration (ActiveRemaining / IsEffectActive) is intentionally left untouched.
    ///
    /// 2) XP per box: the game recomputes total XP on every shelf change as
    ///    boxes * SkillVariables.xpPerBox + completedSections * SkillVariables.xpPerSection.
    ///    The mod overrides xpPerBox (default 10).
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class NoPowerCooldownPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "zee.cozyboardgameshop.nopowercooldown";
        public const string PluginName = "No Power Cooldown + XP per box + Magnet range";
        public const string PluginVersion = "1.2.1";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<int> XpPerBox;
        internal static ConfigEntry<float> MagnetRangeMultiplier;

        private static Type skillVariablesType;
        private static FieldInfo xpPerBoxField;
        private static int originalXpPerBox = int.MinValue;
        private static bool loggedXp;
        private static bool loggedError;
        private static float lastLoggedRadius = -1f;
        private static Type gameVariablesType;
        private static PropertyInfo gvInstance;
        private static PropertyInfo gvSkills;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "Set to false to restore the normal cooldown of the powers.");
            XpPerBox = Config.Bind("XP", "XpPerBox", 10,
                "XP gained for each box put on a shelf. Set to 0 to keep the game's original value.");

            MagnetRangeMultiplier = Config.Bind("Magnet", "RangeMultiplier", 5f,
                "Multiplier applied to the pull range of the Magnet Hands power. 1 = original range.");

            var harmony = new Harmony(PluginGuid);

            Type skillSystem = AccessTools.TypeByName("SkillSystem");
            if (skillSystem == null)
            {
                Log.LogError("SkillSystem type not found - the game version may have changed. Mod disabled.");
                return;
            }

            int patched = 0;
            patched += PatchPostfix(harmony, skillSystem, "CooldownRemaining", nameof(ZeroFloatPostfix));
            patched += PatchPostfix(harmony, skillSystem, "CooldownFraction", nameof(ZeroFloatPostfix));
            Log.LogInfo(PluginName + " " + PluginVersion + " loaded. Cooldown patches: " + patched + "/2.");

            // Magnet Hands: SkillSystem.Tick calls PullCopies(ItemData, float radius) with the level's value.
            int magnet = PatchPrefix(harmony, skillSystem, "PullCopies", nameof(MagnetRangePrefix));
            Log.LogInfo("Magnet range patch: " + magnet + "/1.");

            // XP per box
            skillVariablesType = AccessTools.TypeByName("SkillVariables");
            xpPerBoxField = skillVariablesType == null ? null : AccessTools.Field(skillVariablesType, "xpPerBox");
            if (xpPerBoxField == null || xpPerBoxField.FieldType != typeof(int))
            {
                Log.LogError("SkillVariables.xpPerBox (int) not found - XP patch disabled.");
                return;
            }

            // Apply right before the game recomputes XP from the shelves, and also after XpPerBox is read.
            int xp = 0;
            xp += PatchPrefix(harmony, skillSystem, "OnShelvesChanged", nameof(ApplyXpPrefix));
            xp += PatchPrefix(harmony, skillSystem, "SetXp", nameof(ApplyXpPrefix));
            MethodInfo getter = AccessTools.PropertyGetter(skillVariablesType, "XpPerBox");
            if (getter != null)
            {
                harmony.Patch(getter, postfix: new HarmonyMethod(typeof(NoPowerCooldownPlugin).GetMethod(
                    nameof(XpGetterPostfix), BindingFlags.Static | BindingFlags.NonPublic)));
                xp++;
            }
            Log.LogInfo("XP patches: " + xp + "/3.");
        }

        private static MethodInfo Find(Type type, string name)
        {
            MethodInfo m = AccessTools.Method(type, name);
            if (m == null) Log.LogError("Method not found: " + type.Name + "." + name);
            return m;
        }

        private static int PatchPostfix(Harmony h, Type type, string method, string patch)
        {
            MethodInfo target = Find(type, method);
            if (target == null) return 0;
            h.Patch(target, postfix: new HarmonyMethod(typeof(NoPowerCooldownPlugin).GetMethod(
                patch, BindingFlags.Static | BindingFlags.NonPublic)));
            return 1;
        }

        private static int PatchPrefix(Harmony h, Type type, string method, string patch)
        {
            MethodInfo target = Find(type, method);
            if (target == null) return 0;
            h.Patch(target, prefix: new HarmonyMethod(typeof(NoPowerCooldownPlugin).GetMethod(
                patch, BindingFlags.Static | BindingFlags.NonPublic)));
            return 1;
        }

        // PullCopies(ItemData game, float radius): parameter index 1 is the radius.
        private static void MagnetRangePrefix(ref float __1)
        {
            float m = MagnetRangeMultiplier.Value;
            if (m <= 0f) return;
            float before = __1;
            __1 *= m;
            if (before != lastLoggedRadius)
            {
                lastLoggedRadius = before;
                Log.LogInfo("Magnet pull radius " + before + " -> " + __1 + " (x" + m + ")");
            }
        }

        // Both cooldown methods return a float where 0 means "ready".
        private static void ZeroFloatPostfix(ref float __result)
        {
            if (Enabled.Value)
                __result = 0f;
        }

        private static object GetSkillVariables()
        {
            if (gameVariablesType == null)
            {
                gameVariablesType = AccessTools.TypeByName("GameVariables");
                gvInstance = gameVariablesType == null ? null : AccessTools.Property(gameVariablesType, "Instance");
                gvSkills = gameVariablesType == null ? null : AccessTools.Property(gameVariablesType, "Skills");
            }
            if (gvInstance == null || gvSkills == null) return null;
            object gv = gvInstance.GetValue(null, null);
            if (gv == null) return null;
            return gvSkills.GetValue(gv, null);
        }

        // SkillVariables is a plain serialized class held by GameVariables.Instance.Skills.
        // Write the configured value into its field right before the game recomputes XP.
        private static void ApplyXpPrefix()
        {
            try
            {
                object sv = GetSkillVariables();
                if (sv == null) return;

                int current = (int)xpPerBoxField.GetValue(sv);
                if (originalXpPerBox == int.MinValue)
                {
                    originalXpPerBox = current;
                    Log.LogInfo("Game's original XP per box: " + originalXpPerBox);
                }
                int wanted = TargetXp();
                if (current != wanted)
                {
                    xpPerBoxField.SetValue(sv, wanted);
                    if (!loggedXp)
                    {
                        loggedXp = true;
                        Log.LogInfo("XP per box set to " + wanted);
                    }
                }
            }
            catch (Exception e)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    Log.LogError("ApplyXpPrefix failed: " + e);
                }
            }
        }

        private static void XpGetterPostfix(ref int __result)
        {
            if (originalXpPerBox == int.MinValue)
                originalXpPerBox = __result;
            __result = TargetXp();
        }

        private static int TargetXp()
        {
            int configured = XpPerBox.Value;
            if (configured <= 0 && originalXpPerBox != int.MinValue)
                return originalXpPerBox;
            return configured <= 0 ? 1 : configured;
        }
    }
}
