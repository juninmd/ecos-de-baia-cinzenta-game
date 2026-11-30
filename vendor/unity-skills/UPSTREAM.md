# Catálogo oficial de skills da Unity (vendorizado)

Cópia fiel de [`Unity-Technologies/skills`](https://github.com/Unity-Technologies/skills), mantida aqui para o repositório poder instalar skills sem depender de rede e para fixar uma versão revisada.

| | |
|---|---|
| Origem | https://github.com/Unity-Technologies/skills |
| Commit | `3e285ba` |
| Vendorizado em | 2026-11-29 |
| Skills | 35 |
| Arquivos | 366 (`.md`, `.cs`, `.sh`, `.hlsl`) |
| Licença | Unity Companion License for Unity-dependent projects — ver [`LICENSE.md`](LICENSE.md) |

## Por que vendorizar em vez de instalar direto

- **Reprodutibilidade:** o CI e qualquer clone veem a mesma versão; o upstream é publicado automaticamente e muda sem aviso.
- **Revisão:** o conteúdo passa por PR como qualquer dependência.
- **Custo de contexto:** 35 descrições carregadas em toda sessão de agente não se pagam. Ficam versionadas aqui e entram em `.agents/skills/` só quando a tarefa pede (`tools/unity-skills.ps1 add <nome>`).

## O que NÃO fazer

- Não editar arquivos em `vendor/unity-skills/skills/`: a próxima atualização sobrescreve. Customize num skill próprio em `.agents/skills/` que referencie o vendorizado.
- Não versionar o vendor dentro de `Assets/`: o Unity compilaria os `.cs` de exemplo. O diretório fica na raiz justamente para ficar fora do `Assets/`.

## Atualizar

```powershell
git clone --depth 1 https://github.com/Unity-Technologies/skills $env:TEMP/unity-skills-src
# revise o diff de $env:TEMP/unity-skills-src/skills contra vendor/unity-skills/skills
Remove-Item vendor/unity-skills/skills -Recurse -Force
Copy-Item "$env:TEMP/unity-skills-src/skills" vendor/unity-skills/skills -Recurse
Copy-Item "$env:TEMP/unity-skills-src/LICENSE.md" vendor/unity-skills/LICENSE.md
git -C $env:TEMP/unity-skills-src rev-parse --short HEAD   # atualize este arquivo com o novo commit
```

Instalação alternativa direta do upstream (sem o vendor): `npx skills add Unity-Technologies/skills`. O plugin oficial para Claude Code/Codex é [Unity-Technologies/unity-agent-plugin](https://github.com/Unity-Technologies/unity-agent-plugin).
