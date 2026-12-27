# Petle, od ktorych zalezy szybkosc: po jednej wersji na kazda mozliwa nozke WR (P3.0 1 2 3 5)
o=['\t.module hot','\t.area CSEG (CODE)','P1 = 0x90']
for b in (0,1,2,3,5):
    wr='0x%02X'%(0xB0+b)
    st=lambda s:[f'\tmov P1,{s}',f'\tclr {wr}',f'\tsetb {wr}']
    o+=[f'\t.globl _rle{b}',f'_rle{b}:']+[f'd{b}$:' if 0 else f'dec{b}:','\tmovx a,@dptr','\tinc dptr',f'\tjz fin{b}',f'\tjb acc.7,run{b}','\tmov r7,a']
    o+=[f'lit{b}:','\tmovx a,@dptr','\tinc dptr']+st('a')+['\tmovx a,@dptr','\tinc dptr']+st('a')+[f'\tdjnz r7,lit{b}',f'\tsjmp dec{b}']
    o+=[f'run{b}:','\tanl a,#0x7f','\tmov r7,a','\tmovx a,@dptr','\tinc dptr','\tmov r5,a','\tmovx a,@dptr','\tinc dptr','\tmov r6,a']
    o+=[f'rl{b}:']+st('r5')+st('r6')+[f'\tdjnz r7,rl{b}',f'\tsjmp dec{b}',f'fin{b}:','\tret']

# Nowy dekoder (polecenie 201). Zera konczy paczke; 1..127 pikseli wprost; 128|n powtorzen; 128 i 0x40|n: n bajtow po 4 bity barwy i 4 bity dlugosci.
# Inne rozkazy po 128 oddaje do C: zwraca adres rozkazu albo 0 na koncu paczki.
o+=['\t.globl _pal']
for b in (0,1,2,3,5):
    wr='0x%02X'%(0xB0+b)
    st=lambda s:[f'\tmov P1,{s}',f'\tclr {wr}',f'\tsetb {wr}']
    o+=[f'\t.globl _dec{b}',f'_dec{b}:','\tmovx a,@dptr','\tinc dptr',f'\tjz end{b}',f'\tjb acc.7,drun{b}','\tmov r7,a']
    o+=[f'dlit{b}:','\tmovx a,@dptr','\tinc dptr']+st('a')+['\tmovx a,@dptr','\tinc dptr']+st('a')+[f'\tdjnz r7,dlit{b}',f'\tsjmp _dec{b}']
    o+=[f'end{b}:','\tmov dptr,#0','\tret']
    o+=[f'drun{b}:','\tanl a,#0x7f',f'\tjz op{b}','\tmov r7,a','\tmovx a,@dptr','\tinc dptr','\tmov r5,a','\tmovx a,@dptr','\tinc dptr','\tmov r6,a']
    # po cztery piksele w jednym obiegu; odstepy miedzy zboczami takie same jak dotad
    o+=['\tmov a,r7','\tanl a,#3','\tmov r4,a','\tmov a,r7','\trr a','\trr a','\tanl a,#0x1f',f'\tjz rest{b}','\tmov r7,a',f'quad{b}:']+(st('r5')+st('r6'))*4+[f'\tdjnz r7,quad{b}']
    o+=[f'rest{b}:','\tmov a,r4',f'\tjz _dec{b}',f'one{b}:']+st('r5')+st('r6')+[f'\tdjnz r4,one{b}',f'\tljmp _dec{b}']
    o+=[f'op{b}:','\tmovx a,@dptr',f'\tjb acc.6,nib{b}','\tret']
    o+=[f'nib{b}:','\tinc dptr','\tanl a,#0x3f','\tmov r4,a',f'nl{b}:','\tmovx a,@dptr','\tinc dptr','\tmov r3,a','\tanl a,#0x0f','\tinc a','\tmov r7,a','\tmov a,r3','\tswap a','\tanl a,#0x0f','\trl a','\tadd a,#_pal','\tmov r0,a','\tmov a,@r0','\tmov r5,a','\tinc r0','\tmov a,@r0','\tmov r6,a']
    o+=[f'np{b}:']+st('r5')+st('r6')+[f'\tdjnz r7,np{b}',f'\tdjnz r4,nl{b}',f'\tljmp _dec{b}']
# Przerwanie USB. Najczestszy przypadek, paczka z obrazem do pustego bufora, musi skonczyc sie w ok. 2 us: inaczej nastepna paczka
# dostaje odmowe, a komputer ponawia ja dopiero po 250 us. Wszystko inne robi zwykla procedura w C.
o+='\t.globl _usbfast\n\t.globl _usbslow\n\t.globl _full\n\t.globl _wrp\n\t.globl _len\n_usbfast:\n\tpush psw\n\tpush acc\n\tmov a,0xD9\n\tanl a,#0x7f\n\tcjne a,#0x42,slow\n\tmov a,_full\n\tjnz slow\n\tinc _full\n\tmov psw,#8\n\tmov a,_wrp\n\tadd a,#_len\n\tmov r0,a\n\tmov @r0,0xDB\n\tclr 0xD9\n\txrl _wrp,#1\n\tpop acc\n\tpop psw\n\treti\nslow:\n\tpop acc\n\tpop psw\n\tljmp _usbslow'.split('\n')
open('hot.asm','w').write('\n'.join(o)+'\n')
