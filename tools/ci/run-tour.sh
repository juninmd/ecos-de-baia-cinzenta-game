#!/usr/bin/env bash
# Roda o tour automático do Cap. 1 (-ecosTour) no player Linux e REPROVA quando ele não termina bem.
# Uso: tools/ci/run-tour.sh <executável> <pasta-de-prints> [limite-em-segundos]
#
# Códigos de saída do jogo (ScreenshotTour.Quit): 0 = tour completo; 2 = falha declarada
# (cena sem Player/CutscenePlayer ou failsafe de 240 s). Qualquer outro é crash.
# O tour leva ~90 s (docs/COMPARATIVO.md), então 600 s de limite só estoura se o jogo travar.
#
# Sucesso exige as três coisas: saída 0, ao menos um PNG novo e a linha "[Tour] Quit(0)" no log.
# TOUR_XVFB=0 roda sem xvfb-run (para os testes em máquina sem Xvfb).
set -uo pipefail

exe=${1:-}
out=${2:-}
limit=${3:-600}

if [ -z "$exe" ] || [ -z "$out" ]; then
  echo "uso: $0 <executável> <pasta-de-prints> [limite-em-segundos]" >&2
  exit 64
fi
if [ ! -f "$exe" ]; then
  echo "::error::Executável do tour não encontrado: '$exe' (o build Linux gerou o player?)"
  exit 1
fi
chmod +x "$exe"

mkdir -p "$out"
out=$(cd "$out" && pwd)
# Prints antigos contariam como sucesso de um tour que falhou (mesma regra de BuildScript.RunTour).
find "$out" -maxdepth 1 -name '*.png' -delete
log="$out/player.log"
rm -f "$log"

cmd=("$exe" -force-glcore -ecosTour "$out" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$log")
if [ "${TOUR_XVFB:-1}" != "0" ]; then
  cmd=(xvfb-run -a -s "-screen 0 1600x900x24" "${cmd[@]}")
fi

rc=0
timeout "$limit" "${cmd[@]}" || rc=$?

shots=$(find "$out" -maxdepth 1 -name '*.png' | wc -l | tr -d ' ')
echo "Tour: saída $rc, $shots prints em $out"
ls -la "$out"

show_log() {
  if [ -f "$log" ]; then
    echo "--- últimas linhas de player.log ---"
    tail -n 40 "$log"
  else
    echo "(player.log não foi criado)"
  fi
}

if [ "$rc" -eq 124 ]; then
  echo "::error::Tour passou de ${limit} s e foi encerrado pelo timeout (jogo travado?)."
  show_log
  exit "$rc"
fi
if [ "$rc" -ne 0 ]; then
  if [ "$rc" -eq 2 ]; then
    echo "::error::Tour declarou falha (saída 2: cena incompleta ou failsafe de 240 s)."
  else
    echo "::error::Jogo saiu com código $rc durante o tour (crash?)."
  fi
  show_log
  exit "$rc"
fi
if [ "$shots" -eq 0 ]; then
  echo "::error::Tour saiu com 0 mas não gerou nenhum print em $out."
  show_log
  exit 1
fi
if ! grep -qF '[Tour] Quit(0)' "$log" 2>/dev/null; then
  echo "::error::player.log não tem '[Tour] Quit(0)': o tour não chegou ao fim."
  show_log
  exit 1
fi
echo "Tour do Cap. 1 completo: $shots prints."
