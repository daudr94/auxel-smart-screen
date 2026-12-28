#!/usr/bin/env python3
"""Nowy język: python3 jezyki/braki.py de  -> wypisuje polskie teksty (i angielskie obok), których nie ma jeszcze w jezyki/de.tsv.
Plik języka ma dwie kolumny rozdzielone tabulatorem: polski, tłumaczenie. Język pojawia się w programie sam, gdy ma 97% tekstów."""
import os, sys
d = os.path.dirname(os.path.abspath(__file__)); rows = [l.split('\t') for l in open(d + '/jezyki.tsv', encoding='utf-8').read().split('\n') if l.count('\t') == 2]
f = f'{d}/{sys.argv[1]}.tsv'; done = {l.split('\t')[0] for l in open(f, encoding='utf-8').read().split('\n') if l.count('\t') == 1 and l.split('\t')[1]} if os.path.exists(f) else set()
miss = [r for r in rows if r[0] not in done]; print('\n'.join(r[0] + '\t' + r[1] for r in miss)); print(f'{sys.argv[1]}: {len(rows) - len(miss)}/{len(rows)}', file=sys.stderr)
