#!/usr/bin/env bash
# Confere o C# e a higiene do jogo sem a Unity:
# (1) todos os testes de regras puras passam (só pacotes do nuget.org);
# (2) higiene do projeto (.meta, GUIDs únicos, MonoBehaviours, UNITY_VERSION, teclas, testes ligados);
# (3) o runtime compila com 0 erros e 0 avisos contra as assemblies de referência da Unity 6000.6
#     (por último: é a única etapa que depende do feed de terceiros nuget.bepinex.dev).
# Precisa do .NET SDK 8+ e Python 3. O código de Editor/ fica de fora (não há UnityEditor de referência): revise à mão.
set -euo pipefail
cd "$(dirname "$0")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# --locked-mode: as versões e os hashes dos pacotes têm de bater com packages.lock.json.
echo "== regras puras: testes =="
dotnet restore logic/logic.csproj --locked-mode -v q
dotnet test logic/logic.csproj --no-restore --nologo -v q
echo "== higiene do projeto =="
python3 hygiene.py
echo "== runtime: compilação =="
dotnet restore runtime/runtime.csproj --locked-mode -v q
dotnet build runtime/runtime.csproj --no-restore --nologo -v q -warnaserror
echo "runtime: 0 erros, 0 avisos"
