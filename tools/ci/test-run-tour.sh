#!/usr/bin/env bash
# Testes de tools/ci/run-tour.sh com o player falso (sem Unity): cada falha do tour tem que
# reprovar o passo com o código certo, e o tour completo tem que passar.
# Usa xvfb-run de verdade quando existe (prova que o código de saída atravessa o Xvfb).
set -u
here=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cp "$here/fake-player.sh" "$work/EcosDeBaiaCinzenta.x86_64"
command -v xvfb-run > /dev/null || export TOUR_XVFB=0

fails=0
check() { # check <modo> <código-esperado> <limite>
  local rc=0
  FAKE_TOUR=$1 "$here/run-tour.sh" "$work/EcosDeBaiaCinzenta.x86_64" "$work/prints-$1" "$3" > "$work/$1.out" 2>&1 || rc=$?
  if [ "$rc" -eq "$2" ]; then
    printf 'ok    %-10s saída %3s  %s\n' "$1" "$rc" "$(grep -m1 -E '::error::|completo' "$work/$1.out")"
  else
    printf 'FALHA %-10s saída %3s (esperado %s)\n' "$1" "$rc" "$2"; sed 's/^/      /' "$work/$1.out"
    fails=$((fails + 1))
  fi
}

check ok 0 30
check declarada 2 30
check crash 139 30
check trava 124 3
check semprints 1 30
check cortado 1 30

if [ "$fails" -ne 0 ]; then echo "$fails caso(s) falharam"; exit 1; fi
echo "run-tour.sh: 6 casos OK"
