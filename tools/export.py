from fish import *
def tn(n):
    v=next((v for k,v in O.items() if k[0]==F['tools'] and isinstance(v,dict) and v.get('m_Name')==n),None)
    if not v: return n
    if 'displayName' in v: return t(v['displayName'])
    return next((t(x['DisplayName']) for q in v.values() if isinstance(q,list) for x in q if isinstance(x,dict) and 'DisplayName' in x),n)
out={'_note':'由 tools/export.py 从游戏本体生成；名称和描述在游戏内运行时读取，这里的中文名只为方便查看',
 'tools':[
  {'id':'Magnetite Dice','zh':tn('Magnetite Dice'),'scope':'all','effect':'咬钩兴趣分 +5（满分约 100），更容易触发短等待'},
  {'id':'Weighted Anklet','zh':tn('Weighted Anklet'),'scope':'all','effect':'连打阶段每次的时限 ×1.5'},
  {'id':'Quick Sling','zh':tn('Quick Sling'),'scope':'all','effect':'抛竿蓄力更快（满蓄等待 1 秒降到 0.75 秒）'}],
 'affinityEffect':'兴趣分 +10；等待时间 ×0.7–0.95；提竿时限 ×1.5','repulsionEffect':'兴趣分 −10；等待时间 ×1.1–1.2',
 'edgeRule':'鱼饵离岸边 4 格内时，杂物的抽取权重 ×10','fish':[]}
for f in fish:
    out['fish'].append(dict(id=f['item'],ref=f['ref'],zh=f['zh'],en=f['en'],region=f['region'],lure={-1:'any',2:'locket'}.get(f['lure'],f['lure']),difficulty=f['diff'],size=f['size'],tier=f['tier'],
      attract=[[a,tn(a)] for a in f['aff'] if a],repel=[[a,tn(a)] for a in f['dis'] if a],
      groups=[dict(name=g[0],chance=round(g[1],4),spots=[dict(scene=s['scene'],zone=s['zone'],x=round(s['x'],1),y=round(s['y'],1),kind=s['w'],active=s['act']) for s in g[2]]) for g in f['groups']]))
json.dump(out,open('out/fish_db.json','w',encoding='utf-8'),ensure_ascii=False,indent=1)
print(len(out['fish']),out['tools']); print([(f['zh'],[a[1] for a in f['attract']],[a[1] for a in f['repel']]) for f in out['fish'] if f['attract'] or f['repel']])
print(sum(1 for f in out['fish'] if not any(g['spots'] for g in f['groups'])),'种没有地点')
