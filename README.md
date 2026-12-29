# Ecos de Baía Cinzenta — o jogo

Adaptação jogável de [*Ecos de Baía Cinzenta*](https://github.com/juninmd/ecos-de-baia-cinzenta), thriller noir cyberpunk. Você é **Gabriel "Gabo" Moretti**, detetive da Divisão de Casos Esquecidos, investigando sob chuva perpétua numa cidade dominada pela **Aeterna Corp**.

Gênero: **investigação noir em terceira pessoa, com ação** — cenas do crime, dossiê e dedução, intercaladas com lutas corpo a corpo, tiroteios raros e boss fights. Max Payne 1 inspira o clima e o *Foco* (câmera lenta), não o loop principal. Primeiro alvo jogável: **Parte I · A Chuva (caps. 1–4)** — o corpo com lentes no lugar dos olhos e o pendrive com a Aria.

![Tour automático do Capítulo 1: cena do crime, cobertura, emboscada, galpão, chefe e fim do capítulo](docs/prints/cap01_tour.jpg)

*Quadros reais do tour automático (`-ecosTour`) pelo Capítulo 1, de uma versão anterior: o Gabo ainda usava chapéu.* Vídeo: [playtest_tour.mp4](docs/prints/playtest_tour.mp4).

**Estado atual:** protótipo jogável do Capítulo 1 dentro do editor da Unity. **Ainda não há versão pronta para baixar nem para jogar no navegador**: o GitHub Actions só gera os builds depois que os segredos da licença da Unity forem cadastrados. O passo a passo está em [docs/BUILD.md](docs/BUILD.md). Até lá, siga os [primeiros passos](#primeiros-passos).

Regras do projeto: repositório público, só recursos gratuitos com licença que permita redistribuir (CC0), todo o código feito por IA.

## Requisitos

- Unity **6000.6.11f1** (Unity 6.6, release de 26/11/2026) — versão fixada: inclui as correções de segurança do Brotli, da eMudhra e do HarfBuzz ([aviso da Unity](https://discussions.unity.com/t/unity-protection-addressing-the-emudra-and-brotli-security-vulnerabilities/1740774)). Instale exatamente essa versão pelo Unity Hub.
- Binários (texturas, modelos, áudio) vão direto no Git, sem LFS — ver [docs/ASSETS.md](docs/ASSETS.md).
- Opcional para validar C# sem abrir o editor: **.NET 8 SDK** e **Python 3** (usados por `tools/typecheck/check.sh`).

## Primeiros passos

1. Clone e (opcionalmente) rode `./tools/typecheck/check.sh` para conferir o runtime e as regras puras antes de abrir o editor.
2. Abra a pasta no Unity Hub (**Add project from disk**).
3. Se o Unity perguntar sobre o novo Input System, aceite (reinicia o editor).
4. Menu **Ecos ▸ Criar cena protótipo (Cap. 1 · A Chuva)** — configura o URP e gera a cena `Assets/_Project/Scenes/Cap01_AChuva.unity`.
5. Aperte **Play**.
6. Faça commit dos `.meta` e `ProjectSettings/` que o Unity gerou na primeira abertura.

### Validação sem Unity

```bash
./tools/typecheck/check.sh
```

O script roda os testes NUnit das regras puras, confere a higiene do projeto (`.meta`/GUIDs, `MonoBehaviour` no arquivo certo, `UNITY_VERSION` nos workflows, colisão de teclas e teste esquecido fora da lista) e compila o runtime C# contra as assemblies de referência da Unity 6000.6 com `warnaserror`. Scripts de `Editor/` e testes que instanciam `GameObject` ficam para o Test Runner da Unity (`Window ▸ General ▸ Test Runner ▸ EditMode`).

Controles (teclado / controle):

| Ação | Teclado e mouse | Controle |
| --- | --- | --- |
| Andar / correr | WASD ou setas / Shift (segure) | Analógico esq. / B (segure) |
| Câmera | Mouse | Analógico dir. |
| Agachar / **deslizar** (agachar correndo) | Ctrl | L3 |
| Pular / pular obstáculo / escalar beirada | Espaço | A |
| Esquivar / **mergulhar mirando** (shootdodge) | Shift (toque) | B |
| Cobertura (encostar, deslizar, tiro às cegas) | X | A (perto de cobertura) |
| Mirar | Botão direito | LT |
| Atirar / golpe leve (combo de 3) | Clique esquerdo | X |
| Golpe forte | F | RB |
| Contra-ataque (inimigo com aviso amarelo) | V | Y |
| Defender (segurar) | Q | LB |
| Granada | G | LB + RB |
| Recarregar | R | Direcional ↓ |
| Travar alvo | Botão do meio | R3 |
| Bullet time (liga/desliga) | Tab (ou Caps Lock) | RT |
| Trocar de arma (1–3; extras 4–9) | 1–9, roda do mouse ou H (última) | — |
| Modo de tiro / próxima skin / inspecionar | M / P (fora da mira) / Y (segurar) | LT + Direcional ↑ (modo) |
| Examinar / conversar / analisar (segurar) | E | Direcional ↑ |
| Dossiê | I | Select |
| Diário / quadro de dedução | J / K | — |
| Lanterna / modo detetive | T / Z | Z: L3 + R3 |
| Analgésico (cura aos poucos) | C | Direcional ← |
| Curativo (estanca o sangramento) | B | Direcional → |
| Pausa / opções | Esc | Start |
| Ajuda de teclas | F1 | — |
| Fechar painéis / cancelar | Q ou Backspace | B |
| Voltar ao checkpoint (após cair / fim) | R | A |
| Pular cutscene | Enter | Start |

**Último recurso:** quando um tiro levaria a vida a zero e há analgésico no bolso, o tempo cai e o Gabo
fica no chão com 3,2 s para derrubar quem atirou. Acertando ele gasta o analgésico e levanta com 35% da
vida; errando, morre.

**Estilo de controle:** em **Esc ▸ opções** (↑/↓ escolhe, ←/→ muda) dá para alternar entre o estilo *câmera*
(padrão, Max Payne: o corpo encara a câmera e só o modelo gira para o passo — para trás ele recua andando de
costas) e o estilo *livre* (vira para onde anda), além de sensibilidade, inversão vertical e volume da música.

> A cena `Cap01_AChuva.unity` é gerada pelo código. Ao abrir o projeto, se ela estiver desatualizada, o editor gera de novo sozinho; o menu **Ecos ▸ Criar cena protótipo** faz o mesmo na mão.

**Checkpoints:** a história é linear e salva no começo de cada etapa (investigação, beco, galpão, Vigia, cabine). Fechou
o jogo? Ele reabre na última etapa, com a vida cheia. Para voltar à chegada, use **Esc ▸ Recomeçar o capítulo**.

### Ambiente noir e níveis novos

![Prévia do cenário: rua, beco e galpão do Capítulo 1 e o quarteirão modelo](docs/prints/previa_cenario.jpg)

*Prévia desenhada no navegador a partir das plantas, sem a Unity: o cenário e as luzes são os do jogo, mas o
acabamento final e os personagens não.* O menu **Ecos ▸ Níveis ▸ Criar quarteirão noir (modelo)** abre um nível jogável
vazio para começar o próximo capítulo. Como funciona: [docs/AMBIENTE.md](docs/AMBIENTE.md).

### POC do Capítulo 1 · Olhos de Vidro

Chegada na Vila da Ferrugem (cutscene) → examine o corpo, o transmissor e fale com o Silva (cada exame é uma
conversa; **E** avança) → emboscada (cutscene): dois capangas de mão e um **armado** no beco → siga o sinal
até o galpão → **tiroteio de cobertura** com três capangas armados (caixotes e barreiras param bala) → o Vigia
das Lentes (cutscene + chefe; a pista das lentes revela a fraqueza dele) → pendrive na cabine telefônica →
cutscene final.

O capítulo é a vitrine das mecânicas: investigação, luta, tiro com três armas, cobertura (com granada
forçando a sair dela), bullet time com áudio grave, shootdodge, primeiro recurso (analgésico/curativo),
último recurso e chefe com fase de tiro. Também há mecânicas opcionais de furtividade, análise demorada,
dedução, interrogatório, arrombamento, teclado numérico, alavancas, armas brancas, skins e efeitos por
material. Os números e o porquê de cada uma estão em [docs/GAMEPLAY.md](docs/GAMEPLAY.md) e
[docs/MECANICAS.md](docs/MECANICAS.md).

**Prints automáticos:** menu **Ecos ▸ Build ▸ Windows + prints automáticos** compila e roda um tour que joga o
capítulo sozinho e salva os prints em `Prints/`. No jogo já compilado: `EcosDeBaiaCinzenta.exe -ecosTour Prints`.
Com `-ecosVideo` o tour também salva um quadro a cada 0,34 s em `Prints/video/` (o ambiente de build não tem
desktop para capturar a janela); o clipe de referência está em `docs/prints/playtest_tour.mp4`.
No CI, o job *Prints automáticos* publica os prints como artefato `prints-cap01` (quando há licença da Unity).

![Antes e depois da iluminação e do pós-processamento na cena do crime](docs/prints/antes_depois.jpg)

*Antes e depois da iluminação e do pós-processamento na cena do crime.*

## Estrutura

```
Assets/_Project/
  Scripts/
    AI/             percepção (visão/audição), patrulha, moral, esquadrões, GOAP/utility/behavior tree
    Audio/          banco de SFX e fontes posicionais
    Camera/         CameraTargetRig (Cinemachine 3: exploração, combate e cobertura)
    Chapter/        Cap01Director e roteiro do capítulo
    Characters/     físico/ragdoll, IK e aparência canônica do Gabo
    Cinematics/     CutscenePlayer e câmeras de cutscene
    Combat/         Health, MeleeCombat, Arsenal, WeaponData, LastStand, inimigos e chefe
    Core/           GameManager (estado), TimeController (pausa + Foco), GameInput, GameSettings
    Dialogue/       DialogueRunner, DialogueCursor e falas
    Editor/         geradores de cena/prefabs/materiais, BuildScript e diagnósticos
    Effects/  Fx/   impactos por material, sangue, cápsulas, chuva, bullet time visual, sons sintetizados
    Gameplay/       fôlego, lanterna, visão detetive, inventário, portas, puzzles, objetos e HUD auxiliar
    Investigation/  ClueData, ClueObject, CaseFile (dossiê), Interactor, Journal, dedução e interrogatório
    Items/          FirstAid (regras), FirstAidKit, pickups e munição
    Player/         PlayerController, PlayerCover, PlayerStamina e contas puras de movimento
    Save/           SaveData (JSON), SaveSystem, CheckpointManager e Checkpoint
    Tests/EditMode/ testes das regras puras (movimento, armas, IA, investigação, save, tempo…)
    Tools/          ScreenshotTour, TourMetrics e utilitários de captura
    UI/             PrototypeHud (HUD noir), HudTheme, GameplayHud, TutorialHints e telas
    Weapons/        regras de armas, skins, armas brancas e modelos procedurais
  Art/  Audio/  Data/  Materials/  Prefabs/  Scenes/  Settings/
Assets/_Smoke/      testes de fumaça do protótipo
tools/typecheck/    compilação C# headless (runtime/) e testes de regras puras (logic/)
docs/               gameplay, mecânicas, armas, efeitos, arquitetura, build, assets, tuning, skills e prints
.github/workflows/  validate.yml, security-scan.yml, sast.yml, comments-scan.yml, ci.yml (testes + builds) e build.yml (testes + builds + prints + release + Pages)
.agents/skills/     10 skills de Unity escritos para este jogo
.claude/skills/     skill de personagens/física
vendor/             catálogo oficial de skills da Unity (35, ativados sob demanda)
```

Código no namespace `Ecos.*`, em quatro assemblies: `EcosDeBaiaCinzenta` (runtime), `EcosDeBaiaCinzenta.Editor`,
`EcosDeBaiaCinzenta.Tests.EditMode` e `Ecos.SmokeTests` (`Assets/_Smoke`). O verificador headless cobre o runtime,
as regras puras e a higiene; `Editor/` e testes de cena ficam para a Unity.

**Modelos animados:** se existirem `Assets/_Project/Prefabs/Gabo_Visual.prefab`, `Capanga_Visual.prefab` e
`Chefe_Visual.prefab`, a cena usa esses modelos no lugar das cápsulas. O `AnimatorBridge` só envia parâmetros
que existirem no controller — os principais são `Speed` (float), `Block` (bool) e os triggers `Attack`, `Heavy`,
`Counter`, `Dodge`, `Hit`, `Telegraph`, `Die`, `Shoot`, `Reload`, `Pump`, `Jump`, `Land` e `Slide`.

## Documentação

- [docs/GAMEPLAY.md](docs/GAMEPLAY.md) — régua de jogabilidade e números do Capítulo 1
- [docs/MECANICAS.md](docs/MECANICAS.md) — mecânicas abertas de IA, combate, mundo e investigação
- [docs/ARMAS.md](docs/ARMAS.md) · [docs/EFEITOS.md](docs/EFEITOS.md) · [docs/TUNING.md](docs/TUNING.md)
- [docs/ARQUITETURA.md](docs/ARQUITETURA.md) — arquitetura, setup e etapas do projeto
- [docs/BUILD.md](docs/BUILD.md) — build automático, GameCI, releases e GitHub Pages
- [docs/ASSETS.md](docs/ASSETS.md) — uso e licenças dos assets CC0
- [docs/ROADMAP.md](docs/ROADMAP.md) — próximos passos
- [docs/COMPARATIVO.md](docs/COMPARATIVO.md) — referências e comparações de design

## Skills para agentes de código

O repositório carrega 10 skills de Unity escritos para este jogo (`.agents/skills/`), 1 skill de personagens/física
(`.claude/skills/personagens-fisica/`) e 35 do catálogo oficial da Unity vendorizados (`vendor/unity-skills/`),
ativados por comando. Índice, licença e como ativar: [docs/SKILLS.md](docs/SKILLS.md).
