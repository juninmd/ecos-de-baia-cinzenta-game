# Ecos de Baía Cinzenta — o jogo

Adaptação jogável de [*Ecos de Baía Cinzenta*](https://github.com/juninmd/ecos-de-baia-cinzenta), thriller noir cyberpunk. Você é **Gabriel "Gabo" Moretti**, detetive da Divisão de Casos Esquecidos, investigando sob chuva perpétua numa cidade dominada pela **Aeterna Corp**.

Gênero: **investigação noir em terceira pessoa, com ação** — cenas do crime, dossiê e dedução, intercaladas com lutas corpo a corpo, tiroteios raros e boss fights. Max Payne 1 inspira o clima e o *Foco* (câmera lenta), não o loop principal. Primeiro alvo jogável: **Parte I · A Chuva (caps. 1–4)** — o corpo com lentes no lugar dos olhos e o pendrive com a Aria.

**Jogar:** baixe a última versão em [Releases](../../releases) (Windows) ou jogue no navegador pelo GitHub Pages do repositório. Os builds são gerados automaticamente pelo GitHub Actions — ver [docs/BUILD.md](docs/BUILD.md).

Regras do projeto: repositório público, só recursos gratuitos com licença que permita redistribuir (CC0), todo o código feito por IA.

## Requisitos

- Unity **6000.6.11f1** (Unity 6.6, release de 26/11/2026) — versão fixada: inclui as correções de segurança do Brotli, da eMudhra e do HarfBuzz ([aviso da Unity](https://discussions.unity.com/t/unity-protection-addressing-the-emudra-and-brotli-security-vulnerabilities/1740774)). Instale exatamente essa versão pelo Unity Hub.
- Binários (texturas, modelos, áudio) vão direto no Git, sem LFS — ver `docs/ASSETS.md`

## Primeiros passos

1. Clone e abra a pasta no Unity Hub (**Add project from disk**).
2. Se o Unity perguntar sobre o novo Input System, aceite (reinicia o editor).
3. Menu **Ecos ▸ Criar cena protótipo (Cap. 1 · A Chuva)** — configura o URP e gera a cena `Assets/_Project/Scenes/Cap01_AChuva.unity`.
4. Aperte **Play**.
5. Faça commit dos `.meta` e `ProjectSettings/` que o Unity gerou na primeira abertura.

Controles (teclado / controle):

| Ação | Teclado e mouse | Controle |
| --- | --- | --- |
| Andar / correr | WASD / Shift (segure) | Analógico esq. / B (segure) |
| Agachar / **deslizar** (agachar correndo) | Ctrl | L3 |
| Pular obstáculo / escalar beirada | Espaço perto dele (ou pulando contra a beirada) | A |
| Câmera | Mouse | Analógico dir. |
| Pular | Espaço | A |
| Esquivar / **mergulhar mirando** (shootdodge) | Shift (toque) | B |
| Cobertura (encostar, deslizar, tiro às cegas) | X | A (perto de cobertura) |
| Granada | G | LB + RB |
| Mirar | Botão direito | LT |
| Atirar / golpe leve (combo de 3) | Clique esquerdo | X |
| Golpe forte | F | RB |
| Contra-ataque (inimigo com aviso amarelo) | V | Y |
| Defender (segurar) | Q | LB |
| Trocar de arma (pistola / escopeta / SMG) | 1 / 2 / 3 ou roda do mouse | — |
| Recarregar | R | Direcional ↓ |
| Travar alvo | Botão do meio | R3 |
| Bullet time (liga/desliga) | Tab | RT |
| Examinar / conversar | E | Direcional ↑ (A avança a fala) |
| Dossiê | I | Select |
| Analgésico (cura aos poucos) | C | Direcional ← |
| Curativo (estanca o sangramento) | B | Direcional → |
| Pausa | Esc | Start |
| Voltar ao checkpoint (após cair) | R | A |
| Pular cutscene | Enter | Start |

**Último recurso:** quando um tiro levaria a vida a zero e há analgésico no bolso, o tempo cai e o Gabo
fica no chão com 3,2 s para derrubar quem atirou. Acertando ele gasta o analgésico e levanta com 35% da
vida; errando, morre.

**Estilo de controle:** em **Esc ▸ controles** dá para alternar entre o estilo *câmera* (padrão, Max Payne:
o corpo encara a câmera e só o modelo gira para o passo — para trás ele recua andando de costas) e o
estilo *livre* (vira para onde anda).

> A cena `Cap01_AChuva.unity` é gerada pelo código. Ao abrir o projeto, se ela estiver desatualizada, o editor gera de novo sozinho; o menu **Ecos ▸ Criar cena protótipo** faz o mesmo na mão.

### POC do Capítulo 1 · Olhos de Vidro

Chegada na Vila da Ferrugem (cutscene) → examine o corpo, o transmissor e fale com o Silva (cada exame é uma
conversa; **E** avança) → emboscada (cutscene): dois capangas de mão e um **armado** no beco → siga o sinal
até o galpão → **tiroteio de cobertura** com três capangas armados (caixotes e barreiras param bala) → o Vigia
das Lentes (cutscene + chefe; a pista das lentes revela a fraqueza dele) → pendrive na cabine telefônica →
cutscene final.

O capítulo é a vitrine das mecânicas: investigação, luta, tiro com três armas, cobertura (com granada
forçando a sair dela), bullet time com áudio grave, shootdodge, primeiro recurso (analgésico/curativo),
último recurso e chefe com fase de tiro. Os números e o porquê de cada uma estão em
[docs/GAMEPLAY.md](docs/GAMEPLAY.md).

**Prints automáticos:** menu **Ecos ▸ Build ▸ Windows + prints automáticos** compila e roda um tour que joga o
capítulo sozinho e salva os prints em `Prints/`. No jogo já compilado: `EcosDeBaiaCinzenta.exe -ecosTour Prints`.
Com `-ecosVideo` o tour também salva um quadro a cada 0,34 s em `Prints/video/` (o ambiente de build não tem
desktop para capturar a janela); o clipe de referência está em `docs/prints/playtest_tour.mp4`.
No CI, o job *Prints automáticos* publica os prints como artefato `prints-cap01`.

## Estrutura

```
Assets/_Project/
  Scripts/
    Core/           GameManager (estado), TimeController (pausa + Foco), GameInput (teclado + gamepad)
    Player/         PlayerController (CharacterController, relativo à câmera, lock-on)
    Camera/         CameraTargetRig (Cinemachine 3: câmera de exploração e de combate)
    Combat/         Health, MeleeCombat, LockOnTargeting, FocusAbility, EnemyBrain, BossBrain
    Investigation/  ClueData (ScriptableObject), ClueObject, CaseFile (dossiê), Interactor
    Items/          FirstAid (regras de cura e sangramento), FirstAidKit, Pickup
    Dialogue/       DialogueRunner (conversa e exame de pista), DialogueCursor (regras)
    Save/           SaveData (JSON), SaveSystem, CheckpointManager, Checkpoint
    UI/             PrototypeHud (HUD provisório)
    Editor/         PrototypeSceneBuilder (menu Ecos), BuildScript (build automático)
    Tests/EditMode/ testes das regras (vida, Foco, save, tempo)
  Scenes/  Prefabs/  Materials/  Art/  Audio/  Data/Clues/  Settings/
Packages/manifest.json   URP, Input System, Cinemachine, Timeline, uGUI
```

Código no namespace `Ecos.*`, em três assemblies (`EcosDeBaiaCinzenta`, `.Editor` e `.Tests.EditMode`).

**Modelos animados:** se existirem `Assets/_Project/Prefabs/Gabo_Visual.prefab` e `Capanga_Visual.prefab`, a cena usa esses modelos no lugar das cápsulas. O Animator recebe, se existirem no controller: `Speed`, `Block`, `Attack`, `Heavy`, `Counter`, `Dodge`, `Hit`, `Telegraph`, `Die`.

## Próximos passos

Ver [docs/ROADMAP.md](docs/ROADMAP.md). Arquitetura, setup e etapas: [docs/ARQUITETURA.md](docs/ARQUITETURA.md).

## Skills para agentes de código

O repositório carrega 10 skills de Unity escritos para este jogo (`.agents/skills/`) e 35 do catálogo oficial da Unity vendorizados (`vendor/unity-skills/`), ativados por comando. Índice, licença e como ativar: [docs/SKILLS.md](docs/SKILLS.md).
