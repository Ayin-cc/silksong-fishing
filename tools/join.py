import re,glob,json,html,os,collections
T={}
for f in glob.glob('lang/*.xml'):
    lang,sheet=os.path.basename(f)[:-4].split('_',1); s=open(f,encoding='utf-8',errors='replace').read()
    for k,v in re.findall(r'<entry name="([^"]+)">(.*?)</entry>',s,re.S): T[f'{lang}|{sheet}|{k}']=html.unescape(v)
json.dump(T,open('out/text.json','w',encoding='utf-8'),ensure_ascii=False)
def t(ls,l='ZH'): return T.get(f"{l}|{ls['Sheet']}|{ls['Key']}", '?'+ls['Sheet']+'/'+ls['Key'])
cab={}; src=[]; zone={}
for l in open('out/scan.tsv',encoding='utf-8'):
    p=l.rstrip('\n').split('\t')
    if p[0]=='CAB': cab[p[1]]=p[2]
    elif p[0]=='SRC': src.append(p[1:])
    elif p[0]=='ZONE': zone[p[1].split('/')[-1][:-7]]=int(p[2])
O={}; EXT={}
for n in ('groups','refs','regions','items','bugs','gs','master','tools','board','ctg','crests','mat','matl','meml'):
    for f in json.load(open(f'out/{n}.json',encoding='utf-8')):
        EXT[f['file']]=[e.split('/')[-1] for e in f['ext']]
        for o in f['objs']: O[(f['file'],int(o['id']))]=o['v']
F={n:json.load(open(f'out/{n}.json',encoding='utf-8'))[0]['file'] for n in ('groups','refs','regions','items','bugs','gs','master','tools','board','ctg','crests','mat','matl','meml')}
def ref(file,p): return (file if p['m_FileID']==0 else EXT[file][p['m_FileID']-1], p['m_PathID'])
