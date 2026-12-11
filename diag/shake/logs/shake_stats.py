import re,sys,math
def load(p):
    R=[]
    for l in open(p):
        if '[ShakeDiag]' not in l or ' render ' in l: continue
        d=dict(re.findall(r'(\w+)=([^\s]+)',l))
        r={k:(float(v) if re.match(r'^-?[\d.]+$',v) else v) for k,v in d.items()}
        R.append(r)
    return R
def stats(rows,key='dx'):
    v=[r[key] for r in rows]
    if not v: return 'n=0'
    return f"n={len(v)} max|dx|={max(abs(x) for x in v):.5f} rms={math.sqrt(sum(x*x for x in v)/len(v)):.5f}"
for tag in ('before','after'):
    R=load(f'diag/shake/logs/{tag}_p5.txt')[1:]
    # (a) straight: grounded, ts=1, kmh>150, no cue; take longest run, cap 180 frames
    best=[];cur=[]
    for r in R:
        if r['grounded']=='True' and r['ts']>0.99 and r['kmh']>150 and r['cue']=='False': cur.append(r)
        else:
            if len(cur)>len(best): best=cur
            cur=[]
    if len(cur)>len(best): best=cur
    a=best[:180]
    b=[r for r in R if r['ts']<0.99]
    c=[r for r in R if r['grounded']=='False']
    print(f"== {tag} p5")
    print(f" (a) straight s={a[0]['s']:.0f}-{a[-1]['s']:.0f} kmh={min(r['kmh'] for r in a):.0f}-{max(r['kmh'] for r in a):.0f}: {stats(a)}" if a else " (a) none")
    if b: print(f" (b) slowmo s={b[0]['s']:.0f}-{b[-1]['s']:.0f} frames {int(b[0]['f'])}-{int(b[-1]['f'])}: {stats(b)}  over0.003={sum(abs(r['dx'])>0.003 for r in b)}")
    else: print(" (b) none")
    if c: print(f" (c) air s={c[0]['s']:.0f}-{c[-1]['s']:.0f}: {stats(c)} over0.003={sum(abs(r['dx'])>0.003 for r in c)}")
    print(f"     (a) over0.003={sum(abs(r['dx'])>0.003 for r in a)}; hitch frames (raw=22) max|dx|={max((abs(r['dx']) for r in a if r['raw']>21),default=0):.5f}")
    # B: cam advance / (speed*dt)
    ratios=[r['camAdv']/(r['speed']*r['dt']/1000) for r in a if r['speed']*r['dt']>0]
    if ratios: print(f" (B) camAdv/(speed*dt): min={min(ratios):.3f} max={max(ratios):.3f} zeroish={sum(x<0.5 for x in ratios)} doubleish={sum(x>1.5 for x in ratios)}")
    if b:
        print("     slowmo dx seq:", ' '.join(f"{r['dx']:+.4f}" for r in b[:24]))
    P=load(f'diag/shake/logs/{tag}_p2.txt')[1:]
    dr=[(abs(((P[i]['roll']-P[i-1]['roll'])+180)%360-180),P[i]['s']) for i in range(1,len(P))]
    m=max(dr)
    sb=[x for x in dr if 146<=x[1]<=224]
    print(f"== {tag} p2 roll: max per-frame change {m[0]:.3f} deg at s={m[1]:.1f}; within 146-224: {max(sb)[0]:.3f}; roll range {min(r['roll'] for r in P):.2f}..{max(r['roll'] for r in P):.2f}; cues={sum(1 for i in range(1,len(P)) if P[i]['cue']=='True' and P[i-1]['cue']=='False')}")
