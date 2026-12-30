import sys,collections,statistics as st
exec(open('an.py').read().replace("r,lp,g,ab,sh,m,b=l.rstrip('\\n').split('\\t')","r,lp,g,ab,sh,m,b=l.rstrip('\\n').split('\\t')[:7]").split("print('main rooms'")[0].replace("open('a.tsv')","open(sys.argv[1])").replace("print('bench scenes',len(bench))",""))
def heat(s):
    n=K.get(s); a=area.get(s,'')
    if n is None: return 1
    h=0 if n==0 else 1 if n<=5 else 2 if n<=12 else 3
    if a in('Royal Waterways','Deepnest'): return max(h,2) if n>=5 else h
    if a in('Greenpath','Crystal Peak'): return 2 if n>=13 else min(h,1)
    if a=='Fog Canyon': return min(h,2)
    return h
N=len(rows); pc=lambda c:round(100*c/N)
def longest(h,t=2):
    b=c=0
    for x in h: c=c+1 if x>=t else 0; b=max(b,c)
    return b
H=[[heat(s) for s in r[5]] for r in rows]
print(sys.argv[1],'descents',N)
print(' 3+ hot in a row',pc(sum(longest(h)>=3 for h in H)),'% | hot before guardian',pc(sum(h[-1]>=2 for h in H)),'% | more than one huge',pc(sum(h.count(3)>1 for h in H)),'% | no shrine',pc(sum(r[4]==0 for r in rows)),'% | no bench',pc(sum(not any(s in bench for s in r[5]) for r in rows)),'%')
by=collections.defaultdict(dict)
for r in rows: by[r[0]][r[1]]=set(r[5])-{'Crossroads_01'}
x=[len(L[l]&L[l-1]) for L in by.values() for l in L if l-1 in L]; z=collections.defaultdict(list)
for L in by.values():
    for l in L:
        if l-1 in L: z[l].append(len(L[l]&L[l-1]))
print(' main rooms from last descent: avg',round(st.mean(x),2),'none in',round(100*sum(v==0 for v in x)/len(x)),'% | by descent',{l:round(st.mean(v),1) for l,v in sorted(z.items())})
print(' heat by descent (median)',{l:st.median(sum(heat(s) for s in r[5]) for r in rows if r[1]==l) for l in range(1,13)})
late=[r for r in rows if r[1]>=7]; c=[s for r in late for s in r[5][1:]]; print(' Crossroads share in 7-12',round(100*sum(s.startswith('Crossroads_') for s in c)/len(c)),'%')

R=[l.rstrip('\n').split('\t') for l in open(sys.argv[1])]
B=[[int(x) for x in r[7].split(',') if x] for r in R]
print(' BENCH none',round(100*sum(not b for b in B)/len(R)),'% | one in rooms 6-12',round(100*sum(any(6<=x<=12 for x in b) for b in B)/len(R)),'% | by descent none%',{l:round(100*st.mean([not b for r,b in zip(R,B) if r[1]==str(l)])) for l in range(1,13)})
print(' SHRINE none',round(100*sum(r[4]=='0' for r in R)/len(R),1),'% | on rock',round(100*sum(r[8]=='1' for r in R)/len(R)),'% | none by descent',{l:round(100*st.mean([r[4]=='0' for r in R if r[1]==str(l)])) for l in range(1,13)},'rock',{l:round(100*st.mean([r[8]=='1' for r in R if r[1]==str(l)])) for l in range(1,13)})
c=collections.Counter(r[9] for r in R if r[8]=='1'); print(' rocks',len(c),c.most_common(6))
