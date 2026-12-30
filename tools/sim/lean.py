import re,sys,statistics as st
K={k:int(v) for k,v in re.findall(r'\["([^"]+)"\] = (\d+)',open('foes.txt').read())}
for f in sys.argv[1:]:
    R=[l.rstrip('\n').split('\t')[5].split(',')[:-1] for l in open(f)]
    L=[[K.get(s,9)<=2 for s in r] for r in R]
    print(f,len(R),'lean rooms avg',round(st.mean(map(sum,L)),2),'max',max(map(sum,L)),'| more than 3:',round(100*sum(sum(x)>3 for x in L)/len(L)),'% | two in a row:',round(100*sum(any(a and b for a,b in zip(x,x[1:])) for x in L)/len(L)),'%')
