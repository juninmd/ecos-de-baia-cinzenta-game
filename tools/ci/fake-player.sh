#!/usr/bin/env bash
# Player falso para testar run-tour.sh sem Unity. Lê -ecosTour <pasta> e -logFile <arquivo>
# como o jogo e se comporta conforme FAKE_TOUR:
#   ok        3 prints, log com "[Tour] Quit(0)", saída 0
#   declarada log com "[Tour] Quit(2)", saída 2 (cena incompleta / failsafe)
#   crash     um print e morre com SIGSEGV (saída 139)
#   trava     não termina (o timeout tem que pegar)
#   semprints log com "[Tour] Quit(0)", saída 0, nenhum PNG
#   cortado   2 prints, log sem a linha final, saída 0
set -u
dir=prints; log=/dev/null
while [ $# -gt 0 ]; do
  case "$1" in
    -ecosTour) dir=$2; shift ;;
    -logFile) log=$2; shift ;;
  esac
  shift
done
mkdir -p "$dir"
png() { printf '\x89PNG\r\n\x1a\n' > "$dir/$1.png"; echo "[Tour] Print: $dir/$1.png" >> "$log"; }
case "${FAKE_TOUR:-ok}" in
  ok) png 01_cutscene_chegada; png 02_exploracao; png 03_fim; echo "[Tour] Quit(0) chamado." >> "$log"; exit 0 ;;
  declarada) echo "[Tour] cena sem Player; abortando." >> "$log"; echo "[Tour] Quit(2) chamado." >> "$log"; exit 2 ;;
  crash) png 01_cutscene_chegada; echo "Caught fatal signal - signo:11" >> "$log"; kill -SEGV $$ ;;
  trava) png 01_cutscene_chegada; sleep 3600 ;;
  semprints) echo "[Tour] Quit(0) chamado." >> "$log"; exit 0 ;;
  cortado) png 01_cutscene_chegada; png 02_exploracao; exit 0 ;;
esac
