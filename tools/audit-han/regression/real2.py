"""Independent real-config inputs for sites whose audit inputs used generic/invalid hole values."""
import json, sys, re, itertools
from pathlib import Path
W=Path(sys.argv[1]); D=Path(sys.argv[2])
rd=lambda p: json.loads(Path(p).read_text(encoding='utf-8-sig'))
cfg=lambda n: rd(D/'raw_mod/config'/('XianTi.'+n+'.json'))
Wd=cfg('ImmortalWorld'); LM=cfg('ImmortalLocalMaps'); NP=cfg('ImmortalNpcs'); B=cfg('HighRealmBeasts'); RS=cfg('ImmortalResidences'); RT=cfg('RealmTechniques'); CR=cfg('ImmortalCrafting')
G=D.parent/'michangsheng-data/Res/Effect/json'
items=rd(G/'d_items.py.datas.json'); scenes=rd(G/'d_Map.py.SceneName.json'); zt=rd(G/'d_AvatarAI.py.NPCzhuangtai.json')
node={n['id']:n for n in Wd['nodes']}; dom={d['id']:d for d in Wd['domains']}
STAGES=["化神后期"]+[r+s for r in ('炼虚','合体','大乘','真仙','金仙','太乙','大罗','道祖','混沌道祖') for s in ('初期','中期','后期')]
RANKS=['外门弟子','内门弟子','亲传弟子','长老','太上长老']
NING=['金虹剑派','竹山宗','离火门','星河剑派','化尘教']
GR=['下品','中品','上品','极品','天品']
sects=[node[s['node']]['name'] for s in LM['sects']]
npcs=[n['name'] for n in NP['npcs']]
caves=[c['name'] for c in RS['caves']]
P='홍길동'
rows=[]
def add(site, routes, text, note=''):
    for r in routes.split(','): rows.append({'site':site,'route':r,'text':text,'note':note})
# --- Trail: root node name then local map names joined by "  ›  "
maps={}
for m in LM['maps']:
    maps[m.get('id') or m.get('node')]=m
def trail(key):
    out=[]; seen=set(); cur=maps.get(key)
    while cur is not None and id(cur) not in seen:
        seen.add(id(cur))
        out.append(node[cur['node']]['name'] if not cur.get('parent') else cur.get('name',''))
        cur=maps.get(cur['parent']) if cur.get('parent') else None
    return '  ›  '.join(out[::-1])
trails=[]
for k in maps:
    try: trails.append(trail(k))
    except KeyError: pass
trails=list(dict.fromkeys(t for t in trails if t))
for t in trails: add('H:15255','panel',t+'  （离开：返回上层）')
# --- auction letter (H:7150)
npc_by_id={n['id']:n['name'] for n in NP['npcs']}
for a in LM['auctions']:
    sch=('每年' if a['intervalYears']==1 else f"每隔{a['intervalYears']}年")+f"，于{a['month']}月1日至28日开拍"
    key=next((k for k,m in maps.items() if m.get('node')==a['node'] and not m.get('parent')), a['node'])
    tr=trail(key) if key in maps else node[a['node']]['name']
    host=npc_by_id.get(a['host'], a['host'])
    add('H:7150','task,msg,panel,action-info',f"道友见字如晤。{a['name']}{sch}。本届已备妥品目，恭候莅临。\n地点：{tr}，请找{host}办理入场。\n入场费{a['fee']*1000}灵石，可寄售三件物品，每届只能参加一次。以灵石竞价，按原版规则结算。附上本届品目，若已错过日期，请等候下一届通知。")
# --- cave vein (H:544/591/610/605)
mults=['2','2.5','1.25','12.5','3']
for i,c in enumerate(caves):
    for q in range(5):
        g=GR[q]; l=(i+q)%6+1; g2=GR[min(4,q+(l==6))]; l2=1 if l==6 else l+1
        m1=mults[(i+q)%5]; m2=mults[(i+q+1)%5]
        add('H:544','panel,msg,story.choice',f'{g}灵脉 · {l}级（人界同等设施的{m1}倍）')
        add('H:591','msg',f'{c}\n{g}灵脉 · {l}级（人界同等设施的{m1}倍）\n升至{g2}灵脉 · {l2}级（人界同等设施的{m2}倍）\n消耗{(q+1)*120000}灵石，是否继续？')
        add('H:610','msg,journal.reward',f'{c}已升至{g2}灵脉 · {l2}级')
for n in (1,300,120000,4800000): add('H:605','msg,journal.reward',f'灵石不足，还差{n}灵石。')
for c in caves: add('H:25937','story.choice','进入'+c)
# --- created art confirmation (XT:1641): user-authored art name, base item names, "name×n"
mat=[v['name'] for v in items.values() if v.get('type') in (6,8) and v.get('name')]
for i,(nm) in enumerate(('청운결','청운검','天衍诀')):
    for k in (1,2,4):
        ing='、'.join(f'{mat[(i*37+j*11)%len(mat)]}×{j+2}' for j in range(k))
        for cost in ('120,000','1,200,000','36,000,000'):
            add('X:1641','msg',f'创制《{nm}》并领悟一层？\n消耗灵石{cost}，以及{ing}。\n方案创制后固定，仍需自行装备、闭关修炼。', nm)
# --- discovery (H:14717/14755/14694)
def nameof(i): return items.get(str(i),{}).get('name') or str(i)
for m in LM['maps']:
    for s in m.get('sites',[]):
        d=s.get('discovery')
        if not d: continue
        add('H:14717','story.choice',f"{d['survey']} · {d['surveyDays']}日")
        add('H:14755','msg',f"{d['survey']}\n耗时 {d['surveyDays']} 日。")
        for o in d.get('options',[]):
            det=f"耗时 {o['days']} 日"+(f"；消耗 {nameof(o['costItemId'])} ×{o['costCount']}" if o.get('costItemId',0)>0 else '')+"\n收获："+(f"{nameof(o['rewardItemId'])} ×{o['rewardCount']}" if o.get('rewardItemId',0)>0 else '')+('、' if o.get('rewardItemId',0)>0 and o.get('experience',0)>0 else '')+(f"修为 {o['experience']:,}" if o.get('experience',0)>0 else '')
            add('H:14755','msg',f"{o['label']}\n{det}\n完成后此处的其他处置将关闭。")
            add('H:14694','action-info,msg',det)
# --- space law teleport (H:32154 / 32089)
scn=[next((x for k,x in v.items() if isinstance(x,str) and k.lower() in ('mapname','eventname','name')),None) for v in (scenes.values() if isinstance(scenes,dict) else scenes) if isinstance(v,dict)]; scn=[x for x in scn if x]
scn=list(dict.fromkeys(scn))
locs=scn[:12]+[f'{s} · 节点{n}' for s,n in zip(scn[12:20],(1,3,7,12,20,31,2,5))]+['大地图节点12','未知地点']
for i,l in enumerate(locs):
    add('H:32154','msg',f'空间法则已生效：瞬移至 {npcs[i*7%len(npcs)]} 所在的{l}。')
    add('H:32154','msg',f'空间法则已生效：瞬移至 {P} 所在的{l}。')
for s,n in zip(scn[:10],range(1,11)): add('H:32089','panel',f'{s} · 节点{n}')
# --- npc card action/status (H:19772)
acts=['引路与城中联络','主持拍卖','照看商铺']+sorted({n.get('title','') for n in NP['npcs'] if n.get('title')})
states=list(dict.fromkeys(next((x for x in (v.values() if isinstance(v,dict) else v) if isinstance(x,str)),None) for v in (zt.values() if isinstance(zt,dict) else zt)))
states=[s for s in states if isinstance(s,str)]
for i,a in enumerate(acts): add('H:19772','npc.card',f'行动：{a}    状态：{states[i%len(states)]}')
# --- sect war council title (H:30733) and front
for s in sects+NING: add('H:30733','action-info,panel,sect-info',s+' · 议兵')
# --- journal entries: dated lines and features
school=sects+NING; titles=['外门弟子','内门弟子','亲传弟子','长老','大长老','掌门','执事','太上长老']
J=[]
for i,s in enumerate(school):
    t=titles[i%len(titles)]
    J+= [('personal',f'{P}拜入{s}，列为外门弟子。'),('personal',f'{P}辞别{s}，离开师门。'),('personal',f'{P}升任{s}{RANKS[i%5]}。'),('personal',f'{P}受{s}护山印，升任太上长老。'),
         ('obs',f'{P}离开{s}。'),('obs',f'{P}拜入{s}，任{t}。'),('obs',f'{P}拜入{s}。'),('obs',f'{P}卸任{s}{t}。'),('obs',f'{P}改任{s}{t}。'),
         ('census',f'{s}在册门人较上次清点{"增减"[i%2]}{i+1}人，现有{17+i}人。')]
for i,n in enumerate(Wd['nodes'][:20]): J.append(('personal',f"{P}在{n['name']}开宗立派，号청운문，自任宗主。"))
for i,st in enumerate(['炼气初期','筑基中期','金丹后期','元婴初期','化神后期']+STAGES[1:8]): J.append(('break',f'{P}破境，晋入{st}。'))
for i,n in enumerate(NP['npcs'][:30]):
    J.append(('dead',f"{n.get('title','')} {n['name']}（{STAGES[10+i%18]}）辞世。"))
    J.append(('breakout',f"{n['name']}出关，已入{STAGES[10+i%18]}。"))
for kind,t in J:
    add('J:'+kind,'journal-body','217年3月   '+t)
    if kind in ('obs','census','dead','personal'):
        add('J:yaowen:'+kind,'journal-body','本期要闻\u3000飞书所载\n\u3000\u3000'+t+'\n\u3000\u3000传音符传得快，诸家所述却时有出入。本报先录可考的一笔，至于前因，待后来者携信相证。')
    if kind in ('break','breakout'):
        add('J:wendao:'+kind,'journal-body','问道录\u3000出关的日子\n\u3000\u3000'+t+'本卷收得破境消息共3则。有人问本报，何以只记出关，不记入定？前者尚有贺客为证，后者连同门也未必知道。一炉香烧尽，山外已换了几代守门人。')
# --- error popups: literal + .NET exception message
errs=['飞升剧情启动失败：','跳过渡劫失败：','复活NPC失败：','纪元重建失败，重新载入刚才的检查点即可恢复：','纪元NPC世界重建失败，请读取操作前检查点：','时间法则写入游戏日期失败：','传送失败，已恢复原位置：','空间法则传送失败：','空间法则传送至无尽海域失败：','空间法则进入NPC所在场景失败：','空间法则进入NPC所在副本失败：','读取NPC命格失败：','写入NPC命格失败：','传送失败，已保留灵石并恢复位置：']
for e in errs:
    for msg in ('Object reference not set to an instance of an object','The given key was not present in the dictionary.','Index was out of range. Must be non-negative and less than the size of the collection.\nParameter name: index'):
        add('ERR','msg,journal.reward',e+msg)
# --- technique title (XT:13905), numbers
for x in RT['realms']+RT['additional']:
    add('X:13905','panel',f"{x['technique']['name']} · 第5层")
for t in ('3年4月','0年7月','12年0月'): add('X:13822','panel',t)
for t in ('3000灵石','120000000灵石','0灵石'): add('H:9603','panel,msg',t)
for t in ('1.2亿','3亿','12.35万','1.5万'): add('X:15492','panel,msg',t)
for a,b in (('2','50'),('1.5','30'),('3','75')): add('H:4499','msg',f'法天象地已激活：本回合所有技能伤害×{a}，受到伤害降低{b}%！')
for n in (1,2,5): add('H:365','msg',f'消耗1点仙灵力：金木水火土灵气各增加{n}点。'); add('H:20353','sect-info,action-info',f'灵田 {n}级，每月出产 {n*2} 枚万灵石。已结算至当前月份。')
for p in (25,50,75): add('X:11113','panel,registered-display',f'丹毒：原值的{p}%')
with (W/'r2-input.jsonl').open('w') as f, (W/'r2-meta.jsonl').open('w') as g:
    for r in rows:
        print(json.dumps([r['route'],r['text']],ensure_ascii=False),file=f); print(json.dumps(r,ensure_ascii=False),file=g)
print(len(rows),'inputs',len({r['site'] for r in rows}),'sites; trails',len(trails),'scenes',len(scn),'states',states[:8])
