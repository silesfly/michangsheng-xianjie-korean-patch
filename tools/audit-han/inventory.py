from pathlib import Path
import sys,json,re,collections,csv,hashlib
w,d,t=map(Path,sys.argv[1:])
a=w
r=Path(__file__).resolve().parents[2];m=d/'raw_mod'
han=re.compile('[㐀-鿿豈-﫿\U00020000-\U000323af]')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def save(name,items):
 with (a/(name+'.jsonl')).open('w') as f:
  for x in items:print(json.dumps(x,ensure_ascii=False),file=f)
pin=read(r/'manifests/supported-versions.json')['game']
if hashlib.sha256((t/'Managed'/pin['file']).read_bytes()).hexdigest()!=pin['sha256']:
 raise ValueError('Assembly-CSharp changed: re-review indirect call sites')
base=read(t/'base.json')
rows={};skip=[];imgs=[];idx=collections.defaultdict(set)
def add(k,key,s,c='panel',why=''):
 if not han.search(s):return
 if why:skip.append([why,k,key,s]);return
 if k not in ('live','sample','pattern'):idx[s].add(k+':'+key)
 rows.setdefault((k,c,s),set()).add(key)
ledger=read(r/'.local/ledger.json')['rows']
ctx={x['zh']:x['context'] for x in ledger}
for x in ledger:
 if x['group']!='dll':add('data',x['file']+'#'+x['key'],x['zh'],x['context'])
exc=read(r/'localization/exclusions.json');deny=set(exc['metadata']+exc['forbidden'])
def walk(key,x,bad=False):
 if isinstance(x,dict):
  if 'aid' in x and 'help' in x:
   for f,v in [('aid',' · 7日 · 万灵石2 → 千灵石103'),('help',' · 2日 · 千灵石15')]:
    if x[f]:add('sample',key+'/'+f,x[f]+v,'story.choice')
   if x.get('enemy'):add('sample',key+'/enemy','迎战'+x['enemy']+'（炼虚初期） · 胜得千灵石61','story.choice')
  for k,v in x.items():
   add('key',key,k,why='property')
   walk(key+'/'+k,v,bad or k in deny)
 elif isinstance(x,list):
  for i,v in enumerate(x):walk(key+'/'+str(i),v,bad)
 elif isinstance(x,str):add('data',key,x,ctx.get(x,'panel'),'metadata/key' if bad and x not in ctx else '')
for sub in ['StoryPacks','config','embedded_resources']:
 for p in (m/sub).rglob('*'):
  key=str(p.relative_to(m))
  if p.suffix=='.json':walk(key,read(p),'.schema.' in key)
  if p.suffix=='.lua':
   for i,line in enumerate(p.read_text().splitlines(),1):
    for s in re.findall(r"""["'](.*?)["']""",line):add('lua',key+':'+str(i),s.replace('\\n','\n'),ctx.get(s,'panel'),'comment' if line.strip().startswith('--') else '')
indirect=[]
consumers=read(w/'consumers.json')
for line in open(w/'il'):
 k,key,s,callee=json.loads(line)
 if k=='game-indirect':
  # The other copy (@101) is a log. @127 is concatenated with the monster ID
  # before UIPopTip.Pop: exercise the final message, not the prefix.
  if key=='System.Void jsonData::InitAvatarBackpack(JSONObject&,System.Int32)@127':
   if s!='初始化怪物背包出现问题，检查怪物ID:' or not consumers[key].endswith('>UIPopTip::Pop'):
    raise ValueError('backpack popup drift')
   s+='9842'
   callee='UIPopTip::Pop'
  indirect.append([key,s,callee])
  continue
 why='game-not-reached-by-static-IL' if k=='game-other' else 'diagnostic' if ctx.get(s)=='dll.diagnostic' or callee in ['LogError','LogWarning','LogDebug','LogInfo','Log'] else ''
 if k=='game-direct' and why and consumers[key] not in ('UnityEngine.Debug::Log','UnityEngine.Debug::LogWarning','UnityEngine.Debug::LogError'):
  raise ValueError('unverified direct diagnostic: '+key)
 add(k,key,s,ctx.get(s,'panel'),'regex' if s.startswith('(?:') else why)
save('indirect-review',indirect)
save('indirect-input',(['journal.reward' if callee=='UIPopTip::Pop' else 'panel',s] for key,s,callee in indirect))
print('Indirect review required (IL sites):',len(indirect))
for line in open(w/'unity.jsonl'):
 k,key,s=json.loads(line)
 if k=='image':imgs.append([key,s])
 else:add(k,key,s,why='asset-path' if k=='TextAsset' and s.startswith(('./','D:/')) else 'generator' if 'JSONClass' in key else '')
for p in m.rglob('*'):
 if p.suffix in ['.png','.jpg'] and not (r/'assets/localized/local-maps'/p.name).exists():imgs.append(['dlc',str(p.relative_to(m))])
patterns={}
origins={}
for p in (d/'decompiled').glob('XianTi*/*.cs'):
 for i,l in enumerate(p.read_text().splitlines(),1):
  if not han.search(l) or not re.search(r'\+|\.Format\(|\.Concat\(|\.Join\(|\$"',l):continue
  pat='□'.join(re.findall(r'"((?:[^"\\]|\\.)*)"',l))
  if not han.search(pat):continue
  key=p.name+':'+str(i);patterns.setdefault(pat,[]).append(key)
  if re.search(r'Log(Error|Info|Warning|Debug)|throw new ',l):add('pattern',key,pat,why='diagnostic');continue
  candidate=re.sub(r'\{\d+(?::[^}]+)?\}','12',pat.replace('□','12').replace('\\n','\n'))
  add('pattern',key,candidate.replace('\\u3000','　'))
  # Keep source identity and the actual component literals, not just the
  # synthetic string produced by concatenating every quote on a C# line.
  literals=[json.loads('"'+v+'"') for v in re.findall(r'"((?:[^"\\]|\\.)*)"',l) if han.search(v)]
  origins[key]=[hashlib.sha256(l.encode()).hexdigest(),p.name.replace('.decompiled.cs','.dll'),literals]
save('pattern-lines',origins.items())
for x in read(m/'config/XianTi.ImmortalWorld.json')['nodes']+[{'name':'玉骨寒潭'},{'name':'玄荒天城'}]:
 add('sample','vertical:'+x['name'],'\n'.join(x['name']))
for s in ['通报巡守并护送路人 · 1日 · 千灵石12','来一份新报（30灵石）','长订，五年一期（共500灵石）','翻阅旧报','告辞','协助修补护城禁制 · 1日 · 万灵石2 → 千灵石30']:add('sample','choice',s,'story.choice')
for s in ['217年11月刊    ·    两界纪事','藏报  15  卷','下期送达  222年11月','道友的名帖还在册上。下回送报是217年11月，便是闭关百年，也少不了一卷。']:add('sample','news',s)
# Real assembled cases independent of quoted-line approximation. In particular
# HeTi:12086-93 uses one outcome and an optional reward, not all switch arms.
for s in ['巡守接过消息，路人已被带往安全处。','你的威压罩住阵脚，来犯者弃阵而逃。']:
 add('assembled','HeTi:12086-93',s+' 获得千灵石12。','msg')
add('assembled','HeTi:12086-93','你绕过纷争，继续游历。','msg')
for row in read(m/'config/XianTi.ImmortalLocalMaps.json')['encounters']:
 for field in ('outcome','helpOutcome'):
  if row.get(field):add('assembled','HeTi:12086-93:'+row['id'],row[field]+' 获得千灵石31。','msg')
add('assembled','HeTi:40462','群仙录送达 3 期，已收入旧卷。','msg')
for s in ['灵气供给 <color=#99d0d1>75(50+25)</color>/月','灵气供给 <color=#99d0d1>50</color>/月','剩3年4月','剩7月']:
 add('assembled','UILingTianPanel.RefreshUI',s,'finished')
# ID 10000 (BaseItem.Create and SlotBase.UpdateUI) and JieDanData 143/144,
# with the default HP path (no TianFuID 13). No player saves are needed.
for label in ('物品','技能','秘术'):
 add('assembled','SlotBase.UpdateUI:'+label,'显示物品时出现异常，请检查是否有Mod错误等。按住Ctrl+E将删除出现异常的物品。错误的'+label+'ID:17291','item-error')
for ident,hp,speed,aura in [(143,250,16,1),(144,270,18,2)]:
 add('assembled','BigTuPoResultIMag.ShowSuccess:'+str(ident),f'气血+{hp}、修炼速度+{speed}%\n战斗初始灵气数+{aura}','finished')
import os
cap=Path(os.environ.get("XJ_CAPTURE",r/'.local/rc-evidence/live-5090/v021'))
mapping=[];counts=[]
for f in sorted(cap.glob('*.labels')):
 n=h=tj=0
 for l in f.read_text().splitlines():
  if l.count('\t')<2:continue
  pos,path,s=l.split('\t',2);z=len(han.findall(s))
  if not z:continue
  n+=1;h+=z
  if 'TuJian' in path:tj+=z
  clean=re.sub('<[^>]+>','',s).replace('\\n','\n')
  c='journal.rank' if '第1名' in s else 'journal.reward' if '획득' in s else 'msg' if '差事？' in s else 'panel'
  refs={}
  for token in re.findall('[㐀-鿿]+',clean):
   orig='万象图鉴' if token=='象图鉴' else token
   matches=[orig] if orig in idx else sorted((x for x in idx if orig in x),key=len)
   refs[token]=[matches[0],sorted(idx[matches[0]])[:3]] if matches else []
  mapping.append([f.stem,pos,path,s,refs])
  add('live',f.stem+':'+path,clean,c)
 counts.append([f.stem,n,h,tj,h-tj])
expected={x[0]:list(map(int,x[1:])) for x in list(csv.reader(open(cap/'screen-counts.tsv'),delimiter='\t'))[1:] if x}
if not counts or not expected:raise ValueError("Missing live evidence")
observed={x[0]:x[1:] for x in counts}
save('screen-diff',[[k,observed.get(k),expected.get(k)] for k in sorted(expected.keys() | observed.keys()) if observed.get(k)!=expected.get(k)])
save('mapping',mapping);save('excluded',skip);save('images',imgs);save('patterns',patterns.items())
save('inventory',([k,c,s,sorted(keys),s in base] for (k,c,s),keys in rows.items()))
save('inputs',([c,s] for k,c,s in rows))
print(collections.Counter(k for k,c,s in rows),len(imgs),len(skip),len(mapping),len(counts),sum(x[2] for x in counts),sum(x[3] for x in counts))
print({k for *_,refs in mapping for k,v in refs.items() if not v})
