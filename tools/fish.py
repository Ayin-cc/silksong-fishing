from join import *
import collections
MZ={int(a):b for a,b in (l.split('\t') for l in open('out/enum.txt',encoding='utf-8').read().split('#Reelbug/LureTypes')[0].splitlines()[1:] if '\t' in l)}
gs=next((k,v) for k,v in O.items() if isinstance(v,dict) and 'mapZoneDefaultGroups' in v)
dflt=[ref(gs[0][0],g) for g in gs[1]['mapZoneDefaultGroups']]
mk=ref(gs[0][0],gs[1]['masterList']); ml=O[mk]
lst=next(v for v in ml.values() if isinstance(v,list) and v)
fish=[]
for e in lst:
    k=ref(mk[0],e if 'm_PathID' in e else next(iter(e.values()))); v=O[k]
    if not v['showInCollection']: continue
    ck=ref(k[0],v['collectibleItem']); c=O.get(ck)
    if not c or 'region' not in c: continue
    rg=O.get(ref(ck[0],c['region']))
    fish.append(dict(key=k,ref=v['m_Name'],item=c['m_Name'],zh=t(c['displayName']),en=t(c['displayName'],'EN'),desc=t(c['description']),hint=t(rg['hintDescription']) if rg else None,region=rg['m_Name'] if rg else None,lure=v['requiredLureType'],diff=v['catchDifficulty'],size=v['size'],tier=c['rewardTier'],aff=[O.get(ref(k[0],x),{}).get('m_Name') for x in v['affinityTools']],dis=[O.get(ref(k[0],x),{}).get('m_Name') for x in v['disaffinityTools']],groups=[]))
G={}
for k,v in O.items():
    if k[0]==F['groups'] and isinstance(v,dict) and 'reelbugGroup' in v: G[k]=dict(name=v['m_Name'],m=[(ref(k[0],x['Reelbug']),x['Probability']) for x in v['reelbugGroup']],src=[])
def gk(s): a,b=s.split(':'); return (a,int(b))
miss=0
for s in src:
    scene=s[0].split('/')[-1][:-7]; 
    if not s[0].startswith('scenes'): continue
    for which,g in (('main',s[6]),('rare',s[7])):
        key=gk(g)
        if key[1]==0:
            if which=='rare': continue
            key=dflt[zone.get(scene,0)]; w='default'
        else: w=which
        if key not in G: miss+=1; continue
        G[key]['src'].append(dict(scene=scene,zone=MZ.get(zone.get(scene,0)),obj=s[1],act=s[2],x=float(s[3]),y=float(s[4]),reject=s[5],w=w,ch=s[8]))
def prob(g,fk,lure):
    tot=sum(p for f,p in g['m'] if O[f]['requiredLureType'] in(-1,lure)); 
    return next((p for f,p in g['m'] if f==fk),0)/tot if tot else 0
for f in fish:
    for k,g in G.items():
        if any(x==f['key'] for x,_ in g['m']):
            f['groups'].append((g['name'],prob(g,f['key'],max(0,f['lure'])),g['src']))
    f['groups'].sort(key=lambda a:-a[1])
