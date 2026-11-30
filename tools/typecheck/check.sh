#!/usr/bin/env bash
# Confere o C# do jogo sem a Unity: (1) o runtime compila contra as assemblies de referência
# da Unity e do Input System; (2) os testes das regras puras passam. Precisa do .NET SDK 8.
# O código de Editor/ fica de fora (não há UnityEditor de referência): revise à mão.
set -euo pipefail
cd "$(dirname "$0")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# --locked-mode: as versões e os hashes dos pacotes têm de bater com packages.lock.json.
dotnet restore runtime/runtime.csproj --locked-mode -v q
dotnet restore logic/logic.csproj --locked-mode -v q
echo "== runtime: compilação =="
dotnet build runtime/runtime.csproj --no-restore --nologo -v q -clp:ErrorsOnly
echo "runtime: 0 erros"
echo "== regras puras: testes =="
dotnet test logic/logic.csproj --no-restore --nologo -v q
