# Tidy Up QoL Mod

Um pequeno plugin [BepInEx](https://github.com/BepInEx/BepInEx) para **The Cozy Board Game Shop: Tidy Up** (Steam).

🇬🇧 [Read in English](README.md)

## O que ele faz

| Recurso | Padrão | Opção no config |
|---|---|---|
| **Poderes sem tempo de recarga** – todo poder fica pronto de novo na hora (a duração do efeito não muda) | ligado | `General / Enabled` |
| **XP por caixa** – cada caixa guardada dá 10 de XP em vez de 1 | `10` | `XP / XpPerBox` |
| **Alcance do poder Magnet Hands** – multiplica o alcance de puxar caixas automaticamente | `x5` | `Magnet / RangeMultiplier` |

Observações:
- O jogo recalcula o XP a partir das caixas que já estão nas prateleiras (`caixas × XP por caixa + seções completas × XP por seção`). Com um valor novo, um save existente pode subir vários níveis de uma vez na primeira vez que você mexer em uma caixa.
- O poder ainda exige linha de visão limpa até a caixa: caixas atrás de paredes ou prateleiras não são puxadas, por maior que seja o alcance.

## Requisitos

- Windows e a versão Steam do jogo (Unity, backend Mono).
- [BepInEx 5.4.23.3 **x64**](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3) (`BepInEx_win_x64_5.4.23.3.zip`). O BepInEx não está incluído neste repositório.

## Instalação

1. Abra a pasta do jogo: Steam → botão direito no jogo → *Gerenciar* → *Navegar pelos arquivos locais*.
2. Extraia o **BepInEx_win_x64_5.4.23.3.zip** nessa pasta, de modo que o `winhttp.dll` fique ao lado do `The Cozy Board Game Shop - Tidy Up.exe`.
3. Baixe o `TidyUpQoL-<versão>.zip` na página de [Releases](../../releases) e extraia na mesma pasta. Isso coloca o `NoPowerCooldown.dll` em `BepInEx/plugins/`.
4. Abra o jogo normalmente pelo Steam. Não precisa de opção de inicialização.

## Como conferir que funcionou

Abra `BepInEx/LogOutput.log`. Você deve ver linhas como:

```
Loading [No Power Cooldown + XP per box + Magnet range 1.2.1]
Cooldown patches: 2/2.
Magnet range patch: 1/1.
XP patches: 3/3.
XP per box set to 10
Magnet pull radius ... -> ... (x5)      <- aparece quando o poder puxa caixas
```

Se alguma linha disser `not found`, provavelmente o jogo foi atualizado e mudou o código que o mod usa. Nesse caso o plugin só registra um erro e não derruba o jogo.

## Configuração

Abra o jogo uma vez, feche, e edite `BepInEx/config/zee.cozyboardgameshop.nopowercooldown.cfg`:

```ini
[General]
Enabled = true          # false = recargas normais

[Magnet]
RangeMultiplier = 5     # 1 = alcance original

[XP]
XpPerBox = 10           # 0 = valor original do jogo
```

As opções são lidas ao abrir o jogo, então reinicie-o depois de editar.

## Desinstalação

Apague `BepInEx/plugins/NoPowerCooldown.dll` para remover só este mod. Para remover tudo, apague também `BepInEx/`, `winhttp.dll` e `doorstop_config.ini` da pasta do jogo (ou use *Verificar integridade dos arquivos* no Steam).

## Compilar do código-fonte

O plugin é um arquivo só, `src/NoPowerCooldown.cs`, e usa apenas reflexão e Harmony, sem referenciar o código do jogo. O exemplo com `mcs` está na [versão em inglês](README.md#build-from-source).

## Aviso

Mod não oficial feito por fã, sem ligação com a desenvolvedora ou a publicadora do jogo. Não contém arquivos nem assets do jogo. Use por sua conta e risco e faça backup do save antes. Mods podem quebrar depois de atualizações do jogo.

## Licença

[MIT](LICENSE)
