import re,json,collections,statistics as st
src=open('foes.txt').read()
K={k:int(v) for k,v in re.findall(r'\["([^"]+)"\] = (\d+)',src)}
area={};pk={}
for l in open('areas.tsv'):
    a=l.rstrip('\n').split('\t'); area[a[0]]=a[1]; pk[a[0]]=[x for x in a[3].split(',') if x]
raw=open('RandomizerMod/RandomizerMod/Resources/Logic/waypoints.json',encoding='utf-8-sig').read()
W=dict(re.findall(r'"name":\s*"(Bench-[^"]+)",\s*"logic":\s*"([^"]*)"',raw))
bench=set()
for n,l in W.items():
    if n.startswith('Bench-') and l:
        for s in re.findall(r'\b([A-Z][A-Za-z0-9_]+)\[',l): bench.add(s)
        for s in re.findall(r'\b([A-Z][A-Za-z0-9_]+)\b',l):
            if s in area: bench.add(s)
print('bench scenes',len(bench))
rows=[]
for l in open('a.tsv'):
    r,lp,g,ab,sh,m,b=l.rstrip('\n').split('\t'); rows.append((int(r),int(lp),g,int(ab),int(sh),m.split(',')[:-1],b))
def q(x): x=sorted(x); n=len(x); return x[n//10],x[n//2],x[9*n//10]
print('main rooms',collections.Counter(len(r[5]) for r in rows))
T=lambda lp:(lp+2)//3
for t in 1,2,3,4:
    R=[r for r in rows if T(r[1])==t]; c=collections.Counter(area.get(s) for r in R for s in r[5]); n=sum(c.values())
    print('tier',t,[(a,round(100*v/n)) for a,v in c.most_common(9)])
for lp in range(1,13):
    R=[r for r in rows if r[1]==lp]; f=[sum(K.get(s,0) for s in r[5]) for r in R]
    print(lp,len(R),'foes p10/50/90',q(f),'max',max(f),'min',min(f))
P=lambda c:round(100*c/len(rows))
def run(m):
    b=c=0
    for s in m:
        c=c+1 if K.get(s,0)>=10 else 0; b=max(b,c)
    return b
print('runs>=10 foes in a row',sorted(collections.Counter(run(r[5]) for r in rows).items()))
print('>=3 in a row %',P(sum(run(r[5])>=3 for r in rows)))
print('last room before guardian >=10 foes %',P(sum(K.get(r[5][-1],0)>=10 for r in rows)),' empty %',P(sum(K.get(r[5][-1],1)==0 for r in rows)))
print('no shrine %',P(sum(r[4]==0 for r in rows)))
bn=[sum(s in bench for s in r[5]) for r in rows]
print('benches on main',sorted(collections.Counter(bn).items()),'none %',P(sum(x==0 for x in bn)))
big=[sum(K.get(s,0)>=10 for s in r[5]) for r in rows]; print('rooms>=10 per descent',q(big))
em=[sum(K.get(s,1)==0 for s in r[5]) for r in rows]; print('empty per descent',q(em))
prev={}
rep1=rep2=tot=0; by=collections.defaultdict(dict)
for r in rows: by[r[0]][r[1]]=set(r[5])-{'Crossroads_01'}
d=0;x1=[];x2=[]
for r,L in by.items():
    for lp in L:
        if lp-1 in L: x1.append(len(L[lp]&L[lp-1]))
        if lp-1 in L and lp-2 in L: x2.append(len(L[lp]&(L[lp-1]|L[lp-2])))
print('repeats from previous descent',q(x1),st.mean(x1),'from last two',q(x2),st.mean(x2))
u=[len(set().union(*L.values())) for L in by.values() if len(L)==12]; print('distinct rooms per run',q(u))
ho=[s for r in rows for s in r[5] if (K.get(s,0)>=10) and not pk.get(s)]; h=[s for r in rows for s in r[5] if K.get(s,0)>=10]
print('hot rooms with no pickup spot at all %',round(100*len(ho)/len(h)))
c=collections.Counter(s for r in rows for s in r[5]); print(c.most_common(25)); print(len(c))
nb=collections.Counter()
for r in rows: nb[len([b for b in r[6].split(';') if b])]+=1
print('branches',nb)
bs=collections.defaultdict(lambda:[0,0])
for a in ['Royal Waterways','Deepnest',"Kingdom's Edge",'Greenpath','Crystal Peak','Forgotten Crossroads','Fungal Wastes','City of Tears',"Queen's Gardens",'Fog Canyon','Ancient Basin','Resting Grounds','Howling Cliffs']:
    v=[K[s] for s in area if area[s]==a and s in K]; print(a,len(v),'mean',round(st.mean(v),1),'median',st.median(v),'share>=10',round(100*sum(x>=10 for x in v)/len(v)))
