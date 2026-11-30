# `.agents/skills` — Unity skills deste repositório

Skills portáteis no formato `SKILL.md` (frontmatter `name` + `description`, corpo com decisão, comandos e armadilhas). São carregadas sob demanda por agentes de código (Claude Code, Codex, Cursor, opencode) quando a descrição casa com a tarefa.

## Skills próprios (curados para este jogo)

| Skill | Decide |
|---|---|
| [`unity-project-hygiene`](unity-project-hygiene/SKILL.md) | o que entra no Git: versão fixada, módulos no manifest, `.meta`, LFS, ignores |
| [`unity-version-upgrade`](unity-version-upgrade/SKILL.md) | como trocar de versão do editor sem quebrar pacotes, CI ou player |
| [`unity-headless-ci`](unity-headless-ci/SKILL.md) | como rodar o Unity sem humano e ler o veredito do log (licença, batchmode, testes, build) |
| [`unity-scene-authoring`](unity-scene-authoring/SKILL.md) | cena escrita à mão, prefab ou construtor por script — e como não brigar com o Git |
| [`unity-asmdef-boundaries`](unity-asmdef-boundaries/SKILL.md) | assemblies por feature, asmdef de editor e de testes, arestas de referência |
| [`unity-cinemachine-cameras`](unity-cinemachine-cameras/SKILL.md) | rigs de câmera, prioridade, blends e handoff de cutscene |
| [`unity-input-system`](unity-input-system/SKILL.md) | ações, fachada única de input, rebind e suporte a gamepad |
| [`unity-save-systems`](unity-save-systems/SKILL.md) | save versionado, checkpoint, escrita atômica e WebGL |
| [`unity-build-targets`](unity-build-targets/SKILL.md) | build por plataforma: Windows e WebGL (compressão para GitHub Pages) |
| [`unity-performance-budget`](unity-performance-budget/SKILL.md) | orçamento de frame, alocação de GC, draw calls e teto de memória |

## Catálogo oficial da Unity (vendorizado, opt-in)

As 35 skills oficiais de [`Unity-Technologies/skills`](https://github.com/Unity-Technologies/skills) estão em [`vendor/unity-skills`](../../vendor/unity-skills) (licença Unity Companion License, ver `LICENSE.md`). Elas **não** são carregadas automaticamente: 35 descrições custariam contexto em toda sessão e várias dependem do Unity CLI.

```powershell
pwsh tools/unity-skills.ps1 list                 # catálogo disponível
pwsh tools/unity-skills.ps1 add urp-postprocessing   # copia para .agents/skills/
pwsh tools/unity-skills.ps1 remove urp-postprocessing
pwsh tools/unity-skills.ps1 update               # instruções para atualizar o vendor
```

## Regras para adicionar um skill

1. Uma decisão por skill. Se a descrição cobre duas rotas, divida.
2. A `description` é o que o roteador lê: gatilhos concretos + o sibling que ganha no quase-acerto (`Not <skill>`).
3. O corpo carrega o que o modelo não deduz: comandos reais com as flags que importam, tabela de decisão e armadilhas observadas.
4. Valide: `node <skill-authoring>/scripts/check-skill.mjs .agents/skills/<nome>`.
5. Nada de segredo, caminho absoluto de máquina ou dado de licença dentro de um skill.
