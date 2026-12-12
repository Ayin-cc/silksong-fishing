import json,sys,base64,struct
d=json.load(open(f'out/{sys.argv[1]}.json',encoding='utf-8')); f=d['fsm']
print('FSM',f['name'],'start',f['startState'],'template',d.get('fsmTemplate'))
vs=f['variables']
for k,v in vs.items():
    if isinstance(v,list) and v and isinstance(v[0],dict): print(k,[(x.get('name'),x.get('value')) if not isinstance(x.get('value'),dict) else x.get('name') for x in v])
print('GLOBAL',[(t['fsmEvent']['name'] if isinstance(t['fsmEvent'],dict) else t['fsmEvent'],t['toState']) for t in f['globalTransitions']])
def by(x):
    return base64.b64decode(x[4:]) if isinstance(x,str) and x.startswith('b64:') else bytes(x or [])
for s in f['states']:
    a=s['actionData']; print(f"\n## {s['name']}  ->",[(t['fsmEvent']['name'],t['toState']) for t in s['transitions']])
    names=a['actionNames']; st=a['actionStartIndex']; en=by(a['actionEnabled']) if isinstance(a['actionEnabled'],str) else a['actionEnabled']
    B=by(a['byteData']); P=a['paramName']; DT=a['paramDataType']; DP=a['paramDataPos']; DS=a['paramByteDataSize']
    for i,n in enumerate(names):
        e=st[i+1] if i+1<len(names) else len(P); out=[]
        for j in range(st[i],e):
            t=DT[j]; pos=DP[j]; sz=DS[j]; v=None
            try:
                r=B[pos:pos+sz]
                if t in(0,): v=struct.unpack('<i',r)[0]
                elif t==1: v=bool(r[0])
                elif t==2: v=round(struct.unpack('<f',r)[0],4)
                elif t==7: v=struct.unpack('<i',r)[0]
                elif t in(15,16,17) and sz==0:
                    x=a[{15:'fsmFloatParams',16:'fsmIntParams',17:'fsmBoolParams'}[t]][pos]; v=('$'+x['name']) if x['name'] else (round(x['value'],4) if t==15 else x['value'])
                elif t in(15,16):
                    nm=r[5:].decode('utf8','replace'); v='$'+nm if nm else (round(struct.unpack('<f',r[:4])[0],4) if t==15 else struct.unpack('<i',r[:4])[0])
                elif t==17: nm=r[2:].decode('utf8','replace'); v='$'+nm if nm else bool(r[0])
                elif t==39: x=a['fsmVarParams'][pos]; v='VAR:'+str(x.get('variableName') or {k:x[k] for k in x if k in('floatValue','intValue','boolValue','stringValue') and x[k]})
                elif t==18: x=a['fsmStringParams'][pos]; v=x['name'] or x['value']
                elif t==23: v='EV:'+r.decode('utf8','replace')
                elif t==19: x=a['fsmGameObjectParams'][pos]; v='GO:'+str(x['name'])
                elif t==20: x=a['fsmOwnerDefaultParams'][pos]; v='OWN:'+(str(x['gameObject']['name']) if x['ownerOption'] else 'self')
                elif t==24: x=a['fsmObjectParams'][pos]; v='OBJ:'+str(x['name'])
                else: v=f't{t}:'+r[:40].decode('latin1') if sz else f't{t}'
            except Exception as ex: v=f'?{t}'
            out.append(f'{P[j]}={v!r}' if not isinstance(v,str) else f'{P[j]}={v}')
        print('  ','' if (en[i] if i<len(en) else 1) else '(off)',n.split('.')[-1],'; '.join(o for o in out if not o.endswith('=')))
