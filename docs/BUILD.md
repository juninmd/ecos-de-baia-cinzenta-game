# Build automático e releases

Cada push na `main` compila o jogo na nuvem (GitHub Actions + [GameCI](https://game.ci/)), roda os testes e publica:

- uma **release** (pré-lançamento) `v0.1.N` com o `.zip` do Windows e do WebGL;
- a versão **web** no GitHub Pages (`https://juninmd.github.io/ecos-de-baia-cinzenta-game/`).

Pull requests também compilam e rodam os testes, mas não publicam nada.

O job *Regras puras e higiene (sem Unity)*, do `ci.yml`, roda em todo PR e push, com ou sem licença:
testa as regras em C# com o .NET, confere `.meta`/GUIDs/teclas e testa o script do tour.

## Configuração única (feita pelo dono do repositório, sem código)

1. Crie uma conta Unity e instale o [Unity Hub](https://unity.com/download) com o editor **6000.6.11f1** (versão fixada no projeto e nos workflows, com as correções de segurança do Brotli, eMudhra e HarfBuzz; ao trocar, atualize `ProjectSettings/ProjectVersion.txt` e `UNITY_VERSION` nos workflows juntos).
2. No Hub: **Preferences → Licenses → Add → Get a free personal license**.
   Isso cria o arquivo de licença:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
   (a pasta pode estar oculta).
3. No GitHub, abra o repositório → **Settings → Secrets and variables → Actions → New repository secret** e crie:
   - `UNITY_LICENSE` — o conteúdo inteiro do arquivo `.ulf` (abra no Bloco de Notas e copie tudo);
   - `UNITY_EMAIL` — o e-mail da conta Unity;
   - `UNITY_PASSWORD` — a senha da conta Unity.
4. Para a versão web: **Settings → Pages → Build and deployment → Source: GitHub Actions**.

Sem os segredos, os jobs da Unity mostram um aviso e são pulados (não quebra nada); o job sem Unity continua rodando.

Fonte: [documentação de ativação do GameCI](https://github.com/game-ci/documentation/blob/main/docs/03-github/02-activation.mdx).

## Por que o `.ulf` sozinho não basta

O `.ulf` é vinculado à máquina que o gerou (`MachineBindings`). No CI ele falha com
`Machine bindings don't match`, então o GameCI também precisa de `UNITY_EMAIL` + `UNITY_PASSWORD`
para ativar a licença online no runner.

Testado em runner limpo (29/11/2026), sem sessão:

| Tentativa | Resultado |
|---|---|
| `unity license activate --serial …` | `NOT_SIGNED_IN` |
| `unity license activate --personal --accept-eula` | `NOT_SIGNED_IN` |
| `unity license activate --file UnityEntitlementLicense.xml` | `LICENSE_ACTIVATION_FAILED` — 400 "not valid in the current context" |
| GameCI com `UNITY_LICENSE` (`.ulf`) | `Machine bindings don't match` |

Consequência: conta criada com **login Google/SSO não tem senha** e não consegue ativar no CI.
Use uma conta dedicada:

1. Crie uma conta em <https://id.unity.com> com e-mail + senha (não use "entrar com Google").
2. Ative a licença Personal nela e exporte o `.ulf` (passos acima).
3. Atualize `UNITY_EMAIL`, `UNITY_PASSWORD` e `UNITY_LICENSE` com essa conta.

## Limites do plano gratuito

- Repositório público: minutos de Actions gratuitos.
- Git LFS: 1 GB de armazenamento e 1 GB/mês de banda. O workflow guarda os arquivos LFS em cache para não baixar tudo a cada build.

## Build local (opcional)

Menu **Ecos ▸ Build ▸ Windows** ou **WebGL** no editor. A saída vai para `Builds/` (ignorada pelo Git).
