#!/bin/bash
# Przygotowuje pliki aktualizacji z gotowego Auxel.exe:  ./wydaj.sh folder_repo "Co nowego" "What's new" "更新内容" "Neu" "Novedades" "変更点"
set -e; [ $# -eq 7 ] || { echo "Podaj folder repo i opis zmian: polski, angielski, chiński, niemiecki, hiszpański, japoński"; exit 1; }
# aktualizacja/wersja.json i Ekranik-2.0.0.0.exe zostają bez zmian: to przejście dla wersji 1.x pod dawną nazwą
cd "$(dirname "$0")"; D="$1/aktualizacja"; mkdir -p "$D"
V=$(grep -oP 'AssemblyVersion\("\K[0-9.]+' src/Main.cs); F="Auxel-$V.exe"
# poprzednia wersja zostaje, bo ktoś może mieć jeszcze jej opis z pamięci GitHuba
ls "$D"/Auxel-*.exe 2>/dev/null | grep -v "/$F$" | sort -V | head -n -1 | xargs -r rm -f; cp Auxel.exe "$D/$F"
V="$V" F="$F" PL="$2" EN="$3" ZH="$4" DE="$5" ES="$6" JA="$7" python3 - "$D" <<'P'
import sys,os,json,hashlib
e=os.environ;d=sys.argv[1];b=open(d+'/'+e['F'],'rb').read()
json.dump({'wersja':e['V'],'plik':e['F'],'sha256':hashlib.sha256(b).hexdigest(),'rozmiar':len(b),'zmiany':e['PL'],'zmiany_en':e['EN'],'zmiany_zh':e['ZH'],'zmiany_de':e['DE'],'zmiany_es':e['ES'],'zmiany_ja':e['JA']},open(d+'/auxel.json','w'),ensure_ascii=False,indent=2)
P
