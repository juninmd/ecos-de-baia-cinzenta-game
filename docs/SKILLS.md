# Skills de Unity para agentes de código

Este repositório carrega skills portáteis (`SKILL.md`) para agentes de código — Claude Code, Codex, Cursor, opencode. Diferente de documentação para humanos, cada skill é um contrato de decisão: gatilho na `description`, comandos reais, armadilhas observadas e um critério de verificação.

## O que existe

| Camada | Onde | Quando é usado |
|---|---|---|
| **10 skills próprios** | `.agents/skills/` | carregados sob demanda pelo agente quando a descrição casa com a tarefa |
| **35 skills oficiais da Unity** | `vendor/unity-skills/skills/` | vendorizados, sem carregar contexto; ativados por comando quando a tarefa pede |

Índice e regra de autoria: [`.agents/skills/README.md`](../.agents/skills/README.md).

### Skills próprios (curados para este jogo)

| Skill | Decide |
|---|---|
| `unity-project-hygiene` | versão fixada, módulos no manifest, `.meta`, LFS, ignores |
| `unity-version-upgrade` | migrar de versão do editor sem quebrar pacote, CI ou player |
| `unity-headless-ci` | batchmode, licença, testes, build e leitura do log |
| `unity-scene-authoring` | cena à mão, prefab ou construtor por script; churn no Git |
| `unity-asmdef-boundaries` | assemblies por feature, editor e testes |
| `unity-cinemachine-cameras` | prioridade, blends e handoff de cutscene |
| `unity-input-system` | ações, fachada única de input, rebind, gamepad |
| `unity-save-systems` | save versionado, checkpoint, escrita atômica, WebGL |
| `unity-build-targets` | Windows e WebGL (compressão para GitHub Pages) |
| `unity-performance-budget` | frame, GC, draw calls e teto de memória |

### Catálogo oficial vendorizado (35)

Origem: [Unity-Technologies/skills](https://github.com/Unity-Technologies/skills), commit `3e285ba`, licença Unity Companion License (ver [`vendor/unity-skills/LICENSE.md`](../vendor/unity-skills/LICENSE.md)).

| Tema | Skills |
|---|---|
| Projeto e ferramentas | `new-unity-project`, `unity-cli`, `unity-package-management`, `unity-pipeline`, `project-auditor-fixes`, `generate-editor-search-query`, `manage-cloud-build`, `localize-unity-project` |
| Render e shaders | `urp-postprocessing`, `migrate-birp-to-urp`, `validate-urp-render-graph-renderer-feature`, `shader-graph-create-custom-node`, `optimize-web` |
| 2D e sprites | `configure-2d-pixel-perfect`, `create-tile-palette-or-rule-tiles`, `manage-sprite-atlas`, `sprite-editor`, `sprite-segment-3x3grid`, `create-2d-physics`, `craft-game-floors` |
| Áudio | `optimize-audio`, `optimize-text-mesh-pro`, `route-audio-to-mixer-groups`, `setup-vivox-voice-chat` |
| Física, IA e XR | `fix-3d-physics-collisions`, `initialize-ai-navigation`, `create-xr` |
| UI, modelos e conteúdo | `create-ui`, `import-and-optimize-cad-models` |
| Online, live e monetização | `build-multiplayer-game`, `build-live-game`, `build-gtk`, `instrument-game-telemetry`, `implement-in-app-purchases`, `levelplay-unity-integration` |

## Usar

```powershell
pwsh tools/unity-skills.ps1 list                      # catalogo com [x] nas ativas
pwsh tools/unity-skills.ps1 add unity-package-management
pwsh tools/unity-skills.ps1 remove unity-package-management
```

- `add` copia a skill do vendor para `.agents/skills/` e grava o marcador `.upstream`.
- `remove` só apaga skills com esse marcador — skill escrito no repositório nunca é removido por engano.
- O agente passa a ver a skill na próxima sessão; as descrições são o que o roteador lê.

## Adicionar um skill próprio

1. Crie `.agents/skills/<nome>/SKILL.md` com `name` igual à pasta e uma `description` feita de gatilhos reais + `Not <skill-irmão>`.
2. O corpo precisa de: propósito, pré-checagem com comando, fluxo, armadilhas observadas (não teoria) e critério de verificação.
3. Valide antes do PR:

```bash
node "$HOME/.config/opencode/skills/skill-authoring/scripts/check-skill.mjs" .agents/skills/<nome>
```

4. Se a regra vale para todo PR (e não só para quem carrega a skill), ela também pertence a um teste, hook ou workflow — prosa não é garantia.

## Manutenção

- Atualizar o catálogo oficial: ver [`vendor/unity-skills/UPSTREAM.md`](../vendor/unity-skills/UPSTREAM.md). O diff vai inteiro no PR, com o novo commit registrado.
- Skill que deixou de valer (API mudou, versão saiu de suporte) é corrigido ou removido no mesmo PR que muda a causa — não fica apodrecendo.
