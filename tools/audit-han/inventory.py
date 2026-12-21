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
  # H:32731 joins the optional suffix directly, not via an extra numeric slot.
  # Exercise the true branch here; assemble.py checks both branches on msg.
  source_digest=hashlib.sha256(l.encode()).hexdigest()
  if key=='XianTi.HeTi.decompiled.cs:32731':
   if source_digest!='ab8d95ff1e9d9bee9faa57ef35edcdb1f8be756809ae38416ac16fcd42a7124d':
    raise ValueError('NPC decree expression drift')
   head,updated,current,stop=pat.split('□')
   candidate=head+'20001'+updated+current+'炼虚初期'+stop
  # Supplemental regression only; never score this as a real UI input.
  add('pattern',key,candidate.replace('\\u3000','　'),'synthetic-panel')
  # Keep source identity and the actual component literals, not just the
  # synthetic string produced by concatenating every quote on a C# line.
  literals=[json.loads('"'+v+'"') for v in re.findall(r'"((?:[^"\\]|\\.)*)"',l) if han.search(v)]
  origins[key]=[source_digest,p.name.replace('.decompiled.cs','.dll'),literals]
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
# These rows run the actual display entry point. Do not infer a successful
# composition from the individual quoted pieces of a source line.
def config(name):
 return read(m/'config'/('XianTi.Immortal'+name+'.json'))
game=d.parent/'michangsheng-data/Res/Effect/json'
items=read(game/'d_items.py.datas.json')
def item(i):return items[str(i)]['name']
def assembled(site,text,route):add('assembled',site,text,route)
world=config('World')
maps=config('LocalMaps')['maps']
for node in world['nodes']+maps:
 for action in node.get('actions',[]):
  label=action['label']
  assembled('HeTi:13947','已完成：'+label+'。','msg')
  assembled('HeTi:13802','确认'+label,'story.choice')
  days,cost=action.get('days',0),action.get('cost',0)
  detail=(f'耗时：{days}日　' if days else '')+(f'消耗：{cost}千灵石' if cost else '')
  if detail:assembled('HeTi:13799',label+'\n'+detail,'action-info')
  if action.get('cooldownDays'):
   assembled('HeTi:13163',label+'（还需1日）','story.choice')
   assembled('HeTi:13799',label+'\n'+detail+'\n还需等候 1 日。','action-info')
for q in world['quests']+config('Npcs')['quests']:
 name=q['name']
 for suffix in ('（已完成）','（交付）','（接取）'):
  assembled('HeTi:14021',name+suffix,'story.choice')
 if q.get('breakthroughStage'):
  assembled('HeTi:31851','接取【'+name+'】？目标见任务手册。','msg')
  assembled('HeTi:31853',f"交付{item(q['requiredItemId'])}×{q['requiredItemCount']}完成此委托？",'msg')
 else:assembled('HeTi:14031',f"{name}\n{q['description']}\n奖励：{q['rewardMerit']}千灵石",'msg')
for scene in maps:
 for event in scene.get('grid',{}).get('events',[]):
  loot=[f"{item(i['itemId'])} ×{i['count']}" for i in event.get('items',[])]
  if loot:assembled('HeTi:12518','获得：'+'、'.join(loot)+'。','msg')
 for site in scene['sites']:
  x=site.get('discovery')
  if not x:continue
  assembled('HeTi:14717',f"{x['survey']} · {x['surveyDays']}日",'story.choice')
  assembled('HeTi:14755/survey',f"{x['survey']}\n耗时 {x['surveyDays']} 日。",'msg')
  for o in x['options']:
   detail=f"{o['label']}\n耗时 {o['days']} 日"
   if o.get('costItemId'):detail+=f"；消耗 {item(o['costItemId'])} ×{o['costCount']}"
   rewards=[]
   if o.get('rewardItemId'):rewards.append(f"{item(o['rewardItemId'])} ×{o['rewardCount']}")
   if o.get('experience'):rewards.append(f"修为 {o['experience']:,}")
   assembled('HeTi:14755/option',detail+'\n收获：'+'、'.join(rewards)+'\n完成后此处的其他处置将关闭。','msg')
basis={a['id']:10 if a.get('kind')=='spirit' else 100 for a in world['domains']}
nodes={a['id']:basis[a['domain']] for a in world['nodes']}
for cave in config('Residences')['caves']:
 name=cave['name'];factor=nodes[cave['node']]
 for grade,level,percent,cost in [('下品',2,120,10000),('中品',1,125,50000)]:
  label=f'{grade}灵脉 · {level}级'
  assembled('HeTi:591',f'{name}\n下品灵脉 · 1级（人界同等设施的{factor}倍）\n升至{label}（人界同等设施的{factor*percent/100:g}倍）\n消耗{factor*cost}灵石，是否继续？','msg')
  assembled('HeTi:610',name+'已升至'+label,'msg')
for p in config('Legacy')['items']:
 if p['type']==5:assembled('Core:8990','服用'+p['name']+'：'+p['description'],'msg')
for p in config('Items')['items']:
 for mode in ('plain','grouped','compact'):
  def number(n):
   if mode=='compact' and n>=100000000:return f'{n/100000000:.2f}'.rstrip('0').rstrip('.')+'亿'
   return f'{n:,}' if mode=='grouped' else str(n)
  if p['kind']=='cultivation':effect=f"修为 +{number(p['amount'])}；需自行突破，不增加丹毒。"
  elif p['kind']=='restore':effect=f"非战斗时恢复 {number(p['healthRestore'])} 点气血、{number(p['bodyRestore'])} 点仙体；不增加上限或丹毒。"
  elif p['kind']=='detox':effect=f"清除 {p['amount']} 点丹毒。"
  else:continue
  assembled('Core:7845','服用'+p['name']+'：'+effect,'msg')
for row in items.values():
 if row.get('type') in (0,1,2,5) and row.get('name'):
  for rank in ('灵阶','仙阶'):
   assembled('Core:9528',f"{row['name']} ×{3 if row['type']==5 else 1} 已提升至{rank}。",'msg')
for row in read(game/'d_staticSkill.py.datas.json').values():
 if row.get('Skill_Lv',0)>=5:
  name=re.sub('[0-9]','',row['name'])
  assembled('Core:13905',f"{name} · 第{row['Skill_Lv']}层",'panel')
for count in (0,1,12,13,37):
 pages=max(1,(count+11)//12)
 for page in range(1,pages+1):assembled('Core:9919',f'{page} / {pages} 页 · {count}组','panel')
for row in read(game/'d_staticSkill.py.JieDanData.json').values():
 if row['JinDanQuality']==9:
  desc=row.get('desc') or '原版金丹被动'
  assembled('HeTi:835',f"{row['name']}（九品）\n气血上限 +{row['HP']}　修炼速度 +{row['EXP']}%\n{desc}",'panel')
# Pinned cross-review reproduction. No dependency on private probe files.
stages=['化神后期']+[realm+step for realm in ('炼虚','合体','大乘','真仙','金仙','太乙','大罗','道祖','混沌道祖') for step in ('初期','中期','后期')]
craft=config('Crafting')
definitions={x['id']:x for group in (craft['items'],craft['furnaces'],craft['recipes'],config('Items')['items'],config('Legacy')['items']) for x in group if 'name' in x}
tiers={x['id']:x['name'] for x in config('Items')['tiers']}
def material(i):
 return definitions[i]['name'] if i in definitions else item(i)
def choice(site,text):assembled(site,text,'story.choice')
def info(site,text):assembled(site,text,'action-info')
def panel(site,text):assembled(site,text,'panel')
def popup(site,text):assembled(site,text,'msg')
for src in config('Production')['sources']:
 live=[i for i in src['items'] if i not in (9903901,9903902)]
 caption=f"{src['label']} · {len(live)}种"
 choice('HeTi:22397',caption)
 choice('HeTi:22397',caption+f"（尚需{src['cooldownDays']}日）")
 info('HeTi:22461',src['label']+'\n材料与秘籍直接放入背包。每次可选择一种；同一地点、同类活动共享冷却。')
 for tier,n in sorted(collections.Counter(definitions.get(i,{}).get('tier',4) for i in live).items()):
  choice('HeTi:22423',tiers.get(tier,'天阶')+f' · {n}种')
 for i in live:
  name=material(i)
  count=src['count']
  stage=stages[definitions.get(i,{}).get('minimumStage',10)]
  choice('HeTi:22439',f'{name} ×{count}')
  choice('HeTi:22439',f'{name} ×{count}（需{stage}）')
  popup('HeTi:22445',f"取得{name}×{count}\n耗时{src['days']}日，千灵石{src['merit']}；此项活动完成后休养{src['cooldownDays']}日。")
  popup('HeTi:22502',f'已取得{name}×{count}。')
info('HeTi:22402','此处可按目录收取仙材、誊录秘籍。各项活动分别休养，冷却保存在存档中。')
for furnace in craft['furnaces']:
 name=furnace['name']
 choice('HeTi:22526','锻造'+name)
 choice('HeTi:22584','养护'+name+' · 耐久37')
 ingredients='、'.join(f'{material(i)}×{n}' for i,n in zip(furnace['ingredients'],furnace['counts'],strict=True))
 popup('HeTi:22532',f"{name} · {tiers[furnace['tier']]}\n容量{furnace['capacity']}，耐久100。\n{ingredients}，另需{furnace['merit']}千灵石；耗时7日。")
for npc in config('Npcs')['npcs']:
 for topic in npc.get('topics',[]):
  choice('HeTi:13523',topic['label'])
  choice('HeTi:13523',topic['label']+'（已谈）')
  if topic.get('minimumAffinity'):choice('HeTi:13523',f"{topic['label']}（交情需{topic['minimumAffinity']}）")
residences=config('Residences')
for inn in residences['inns']:
 choice('HeTi:25741',inn['name']+'·租房与休憩')
for cave in residences['caves']:
 name=cave['name']
 choice('HeTi:25752',name+('·探访洞府' if cave.get('guard') else '·洞府地契'))
 popup('HeTi:26017',f'开辟{name}并立下洞府地契？' if cave.get('guard') else f"支付{cave['price']}灵石，购置{name}？")
ranks=['外门弟子','内门弟子','亲传弟子','长老','太上长老']
for nx,merit in enumerate((300,1200,3600,9000),1):
 for status in ('内门登记无需斗法考核。' if nx==1 else '斗法考核已通过。','须亲自击败考核幻身；取消、逃跑与失败不计通过。'):
  info('HeTi:24841',f'申请{ranks[nx]}\n境界：{stages[10+nx]}\n累计功绩：120 / {merit}\n{status}')
for sect in [n['name'] for n in world['nodes'] if '宗' in n['name'] or '宫' in n['name']][:4]:
 for rank in ranks:
  info('HeTi:24579',f'灵界：{sect} · {rank}\n本宗贡献 120\n\n仙界：未加入\n\n自建宗门：未建立\n\n灵界、仙界各可加入一个宗门；自建宗门独立保留。职位、俸禄、宗务与贡献分别计算。')
for rank,target in [('原阶','灵阶'),('原阶','仙阶'),('灵阶','仙阶')]:
 panel('Core:9963',rank+'  →  '+target)
for status in ('材料不足','可进阶','需达到真仙初期。','需达到真仙初期'):
 for req in ('七品以上妖兽材料 · 灵韵2','十品以上妖兽材料 · 灵韵32'):
  panel('Core:9967',status+'\n'+req+' ×3份')
  popup('Core:10000','将「续命丹」×3 提升为仙阶，消耗'+req+' ×3份？')
panel('Core:9969','可进阶\n'+'、'.join(material(i)+' ×2' for i in craft['furnaces'][0]['ingredients']))
summary='可用灵韵：灵阶 12（每件2）　仙阶 64（每件32）；优先消耗低品材料'
for rank in ('灵阶','仙阶'):
 for mode in ('可进阶','全部'):panel('Core:9920',f'目标：{rank}　筛选：{mode}\n'+summary)
grades='七品 八品 九品 十品 十一品 十二品 十三品 十四品 十五品'.split()
popup('Core:10133',summary+'\n'+'\n'.join(f'{grade}材料：{i}份，每份灵韵{2**(i+1)}' for i,grade in enumerate(grades)))
panel('Core:9970','进阶数量：3 / 背包 12')
for amount in ('收入 12000灵石','支付 3000灵石'):panel('HeTi:10309',amount)
# Representative rendered values per source expression. Never use the
# joined-quote approximation as evidence of a display translation.
def literals(site):
 return origins[site][2]
def heti(n):
 return literals('XianTi.HeTi.decompiled.cs:'+str(n))
def core(n):
 return literals('XianTi.decompiled.cs:'+str(n))
def example(site):
 return next((ctx,text) for (kind,ctx,text),sites in rows.items() if kind=='assembled' and site in sites)
def column(route,cases):
 for site,text in cases.items():
  if site in probes:raise ValueError(site)
  probes[site]=(route,text)
probes={}
for n in (7845,8990,9528,9919,9920,9967,9969,9970,10133,13905):
 probes['C'+str(n)]=example('Core:'+str(n))
for n in (835,13163,13523,13799,22397,22423,22439,22532,22584,24579,24841,25752,26017):
 probes['H'+str(n)]=example('HeTi:'+str(n))
for code,site in [('H544','HeTi:591'),('H12093','HeTi:12086-93'),('H14694','HeTi:14755/option'),('H14755','HeTi:14755/survey'),('H24581','HeTi:24579')]:
 probes[code]=example(site)
column('panel',{
 'C1546':'五行：金','C1568':'第三词条：太乙解锁','C1574':'灵石：1,200,000\n十品以上妖兽材料：灵韵64\n当前典籍：3 / 32',
 'C1686':'我的典籍 · 3 / 32','C1690':'功法 · 무명','C9695':'法宝','C9954':'背包中没有可进阶的原版丹药。',
 'C11107':'战斗状态：2 → 4层','C11160':'法宝伤害：2 → 4',
 'C13946':'下一层 · 第6层（境界未解锁）\n매 턴 금속성 피해 증가',
 'C15261':'5000/5000 · 可突破','C17480':'道则 1 / 6：金生何行？　失配 0 / 3',
 'C17850':'引阴 +2','C17944':'3 · 浊','C18125':'仙界 · 大境界突破小游戏：开启  ✓',
 'C23240':'仙体 1.2亿/1.5亿\n气血 12000/15000','C13822':'1年2月',
 'H179':'仙灵力','H184':'轮回法则','H189':'混沌法则','H4149':'法天象地',
 'H864':'금역\n破境属性：기혈 +30\n领域：방어력 증가',
 'H1546':'已将剧情判定境界设为炼气初期。真实修为、属性与战斗能力没有改变；重新进入剧情后生效。',
 'H3559':'纪元NPC重建进度：3/40','H5850':'1 / 3　共 30 项','H5885':'丹药　品质 5　物品ID 5502','H5886':'120 积分',
 'H9603':'12000灵石','H10309':'收入 12000灵石','H11174':'点击修缮 · 12,000 灵石',
 'H12605':'宝\n遗落行囊','H16834':'自定义音乐：开','H19211':'灵界·青岚城',
 'H25110':'宗务','H25111':'领取俸禄','H25112':'晋升考核',
 'H39618':'道友的名帖还在册上。下回送报是217年11月，便是闭关百年，也少不了一卷。',
 'H39982':'217年11月刊    ·    两界纪事','H40072':'藏报  15  卷'})
column('finished',{'C5776':'在1024年3月5日你与林沐心论道时，对剑道产生了感悟'})
column('msg',{
 'C1641':'创制《무명》并领悟一层？\n消耗灵石1,200,000，以及青冥·精铁×3。\n方案创制后固定，仍需自行装备、闭关修炼。',
 'C8849':'需达到真仙初期。','C19362':'领悟《虚天炼神诀》，可在功法/神通界面装备。',
 'H7984':'等候至1024年3月5日，耗时12日。','H12759':'各类悟道经验已臻圆满。悟道点 +100。',
 'H30021':'主线酬谢：灵石 120000、修为 5000000','H30392':'太玄剑宗 · 攻占山门，耗二十缕灵蕴、门派声望100点。是否发兵？',
 'H30802':'太玄剑宗向长生谷发兵，耗二十缕灵蕴、本宗声望100。是否发兵？','H35410':'下一步：回城向沈青禾复命。'})
column('registered-display',{
 'C2072':'修为+1亿（仅化神后期修为圆满后可服用）','C2545':'修为+1亿（仅化神后期修为圆满后可服用）',
 'C7635':'약재\n仙界淬炼至六品药力／材料能量，保留原有属性。',
 'C7751':'修为 +1亿；需自行突破，不增加丹毒。','C7752':'非战斗时恢复 200000 点气血、30000000 点仙体；不增加上限或丹毒。',
 'C7753':'清除 25 点丹毒。','C7754':'无需灵气，造成 50000 点仙伤，每回合一次。','C7755':'受到的伤害降低 5%；另保留重元甲的护身法诀。',
 'C7951':'仙阶下品','C8175':'仙阶中品','C8576':'仙阶上品','C19670':'太乙阶上品',
 'C11271':'原阶效果：기혈 +10\n本品进阶：\n法宝伤害：2 → 4','C11296':'原阶效果：기혈 +10\n本品进阶：\n战斗状态：2 → 4层',
 'C24123':'从上界妖兽身上取得的七品材料，保留原材的阴阳与五维属性。\n灵韵：2。用于洞府进阶台；不投入普通丹炉或炼器台。\n灵阶需七品以上材料、灵韵2；仙阶需十品以上材料、灵韵32。可混用，优先消耗低品；超出所需的灵韵不返还。'})
tech='第5层。主修修炼速度：8100/月。装备后受到的伤害降低5%；施展有灵气消耗的任意神通后，自身获得【凝神】×3（本功法最多补至32层；同状态功法取最高值；原版神通同样生效）。同类功法加成取最高值。'
skill='第5层。造成50000点高阶伤害；按施法前自身【剑气】层数提高伤害，每层5%，最多25%；结算后叠加1层。上界神通叠层最高32层，不削减已有层数。消耗6点金灵气。'
column('realm',{'C20548':tech,'C20605':tech,'C20606':tech,'C20573':skill,'C20575':skill})
column('npc.card',{'H6462':'种族：人族    性别：女','H6463':'灵根：金10  木15  水30  火20  土25',
 'H19790':'灵根：未知','H19769':'气血上限：15000','H19772':'行动：引灵使    状态：正常',
 'H19774':'身份：驻地 도우    标签：修士','H19789':'种族：人族    性别：男'})
column('story.choice',{'H11950':'迎战攻城魇兽（炼虚初期） · 胜得千灵石61','H11966':'协助修补护城禁制 · 1日 · 万灵石2 → 千灵石30',
 'H14142':'功法·虚天炼神诀（已领悟）','H14298':'查证 · 问清失名者与经手人','H14331':'汇齐凭据 · 继续',
 'H20621':'도우 · 长老 · 真仙初期','H24659':'提议发兵 · 100声望','H25791':'进入客房（尚未租住）',
 'H25966':'开辟洞府（需勘察并击败守兽）','H30353':'太玄剑宗 · 本宗'})
column('task',{'H17836':'地点：所择宗门','H17858':'已到访：太初仙域 → 接引台','H17862':'已击败：焚寂天凰',
 'H17884':'宗门事务·太玄剑宗','H29877':'主线·灵界·第5章·白峰断路','H35370':'安置伤者（1/2），每处一日。',
 'H35396':'听岚客栈大堂重新择宗\n回城向沈青禾复命。\n进场自动触发，取消后重进或点告示续办。'})
campaign=read(m/'StoryPacks/ImmortalMainline/mainline.json')
intro=campaign['introduction']+'\n\n当前目标：接下名册调查\n地点：太初仙域 → 接引台 → 仙籍殿\n所需境界：真仙初期'
column('campaign',{'H9121':intro,'H14265':intro+'\n查证进度 0/2\n· 问清失名者与经手人\n· 核验原卷封存'})
column('sect-info',{'H20444':'무명\n驻地：青岚城 → 무명\n宗主：도우　门人：10 / 50\n议事堂 1级　传法阁 1级　灵田 1级\n掌门：暂缺　长老：0人\n每月净得千灵石 10、万灵石 2。按月自动结算，跨月至多补结12个月。\n每十年补充10名炼气、筑基弟子，总人数上限50；距离下次开山尚有 120个月。\n千灵石：30　万灵石：5'})
war='太玄剑宗进攻长生谷，遭守军击退。'
news='1024年3月 '+war
column('action-info',{'H7627':'每年，于3月1日至28日开拍，每届可参加一次。\n入场费12000灵石，可寄卖3件拍品。\n按原版灵石竞价与结算。\n本届正在开拍。',
 'H8015':'每隔5年，于3月1日至28日开拍，每届可参加一次。\n入场费12000灵石，可寄卖3件拍品。\n按原版灵石竞价与结算。\n尚未到开拍日期。',
 'H12717':heti(12717)[1]+heti(12717)[3],'H14002':'仙域委托\n千灵石：20　万灵石：5',
 'H20697':'도우 · 长老'+heti(20697)[0],'H20760':'闭关三十日，依当前主修功法与传法阁，预计获得修为 10,000。',
 'H21087':heti(21087)[0]+'共有3位故交可邀。','H24652':'太玄剑宗\n'+heti(24652)[0],
 'H24722':'太玄剑宗 · 外门弟子\n\n本宗声望 100，可用贡献 10，累计功绩 100\n每月俸禄 10000灵石，待领 20000灵石。至多补发十年；晋升前按旧职位结算。',
 'H24908':'击败：焚寂天凰，所得180贡献、180千灵石与18万灵石。',
 'H24912':'领取后到访：\n· 太初仙域 → 接引台\n所得150贡献、150千灵石与15万灵石。',
 'H25972':'听岚别院\n'+heti(25972)[2]+'\n需炼虚初期。',
 'H30346':'太玄剑宗 · 长老　声望 100　灵蕴 20 缕\n须晋升长老，方可议兵。',
 'H30359':'太玄剑宗 · 长老　声望 100　灵蕴 20 缕\n本季已议兵，下季再议。\n'+news,
 'H30379':'山门由太玄剑宗占领　战力 20　阵力 3　灵蕴 20'+heti(30413)[3],
 'H30413':'自主　战力 20　阵力 3　灵蕴 20'+heti(30413)[3],
 'H30461':war,'H30544':news,'H30695':heti(30695)[1]+news,
 'H30733':'本宗声望 120　灵蕴 20 缕　战力 30\n太上长老议兵免耗声望。每季可提议一次，需二十缕灵蕴。\n'+news,
 'H30769':'臣服于长生谷　战力20　阵力3　灵蕴 20 缕',
 'H30843':'自主　战力20　阵力3　灵蕴 20 缕\n本宗战力30　灵蕴 40 缕。占山每季收二十缕，臣服后改纳十缕。',
 'H31842':'接引台·陆衡：完成【初入仙域】。','H31863':'已到访：接引台',
 'H31867':'尚无胜绩：焚寂天凰','H31869':'背包丹药：朝元丹 1 / 2'})
report=next(s for k,c,s in rows if k=='XianTi.HeTi.dll' and s.startswith('引灵台夜雨倒悬｜'))
article='灵界来书 · '+report.replace('｜','\n　　')
column('journal-body',{'H39153':'217年11月   '+article,'H38104':'12年3月   '+article,
 'H39040':'卷首特稿　'+article,'H39045':heti(39045)[0]+war+heti(39045)[1],
 'H39050':heti(39050)[0]+'陆衡破境，晋入真仙初期。'+heti(39050)[1]+'1'+heti(39050)[2],
 'H39055':heti(39055)[0]+'陆衡现身接引台。'+heti(39055)[1],
 'H39067':'217年11月   도우破境，晋入真仙初期。','H39073':'217年11月   도우离开太玄剑宗。',
 'H39077':'217年11月   도우拜入太玄剑宗，任外门弟子。','H39082':'217年11月   도우改任太玄剑宗长老。',
 'H39096':'217年11月   太玄剑宗在册门人较上次清点增2人，现有30人。',
 'H39123':'群 仙 录    ·    217年11月刊\n','H39342':'217年11月   도우（真仙初期）辞世。',
 'H39345':'217年11月   도우（真仙初期）辞世。','H39366':'217年11月   도우 · 도우의 기록',
 'H40631':'217年11月   陆衡出关，已入真仙初期。','H40638':'217年11月   陆衡现身接引台。',
 'H40660':'217年11月   听岚客栈的货单载有玄参。'})
column('journal.rank',{'H40024':'도우 · 第1名'})
# Only these six expression families have no player-facing result.
internal={'H14333','H9194','H21719','H22938','H23168','H27131','H27161'}
review=read(Path(__file__).with_name('review.json'))['synthetic']
contracts=[]
for (kind,route,value),sites in rows.items():
 if kind!='pattern':continue
 digest=hashlib.sha256(value.encode()).hexdigest()
 if digest not in review:continue
 for site in sorted(sites):
  key=('H' if 'HeTi' in site else 'C')+site.split(':')[1]
  if key in internal:
   if review[digest]['consumer']!='config/identifier/predicate':raise ValueError(site)
   continue
  ctx,source=probes.pop(key)
  if ctx not in review[digest]['runner'].split(', '):raise ValueError(('consumer mismatch',site))
  contracts.append([digest,site,ctx,source])
if probes:raise ValueError(('unbound examples',list(probes)))
save('contracts',contracts)
save('contract-input',([ctx,text] for _,_,ctx,text in contracts))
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
