using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace XianJie.Korean
{
    // Complete display messages only. # is a number, @ is a catalog-backed name;
    // ~ is an opaque user slot and must never be submitted to the dictionary.
    internal static class DisplayPatterns
    {
        private sealed class Rule
        {
            internal readonly Regex Match;
            internal readonly string Slots;
            internal readonly string Text;
            internal Rule(string shape, string text)
            {
                var pattern = new System.Text.StringBuilder(@"\A");
                Slots = "";
                for (int index = 0; index < shape.Length; index++)
                {
                    char c = shape[index];
                    // A rich-text colour's leading hash is not a numeric slot.
                    if ((c == '#' && (index == 0 || shape[index - 1] != '=')) || c == '@' || c == '~')
                    {
                        Slots += c;
                        pattern.Append(c == '#' ? @"([0-9][0-9,.]{0,24}(?:亿|万|兆|京)?)" : @"([^\r\n<>]{1,2048}?)");
                    }
                    else pattern.Append(Regex.Escape(c.ToString()));
                }
                Match = new Regex(pattern.Append(@"\z").ToString(), RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(50));
                Text = text;
            }
        }

        private static readonly Dictionary<char, List<Rule>> Rules = new Dictionary<char, List<Rule>>();

        private static void Add(string shape, string text)
        {
            if (!Rules.TryGetValue(shape[0], out var rules))
                Rules.Add(shape[0], rules = new List<Rule>());
            rules.Add(new Rule(shape, text));
            // Prefer the more specific stage/verb over the generic 需达到…。
            rules.Sort((a, b) => b.Match.ToString().Length.CompareTo(a.Match.ToString().Length));
        }

        private static readonly Dictionary<string, string> Grades = new Dictionary<string, string> {
            ["原阶"]="기본 등급", ["灵阶"]="영품", ["仙阶"]="선품", ["太乙阶"]="태을품",
            ["大罗阶"]="대라품", ["道阶"]="도품", ["混沌阶"]="혼돈품", ["天阶"]="천품"
        };

        static DisplayPatterns()
        {
            foreach (string role in new[] { "弟子", "外门弟子", "内门弟子", "亲传弟子", "长老", "太上长老", "掌门" })
            {
                string title = new Dictionary<string,string> { ["弟子"]="제자", ["外门弟子"]="외문제자", ["内门弟子"]="내문제자",
                    ["亲传弟子"]="친전제자", ["长老"]="장로", ["太上长老"]="태상장로", ["掌门"]="장문인" }[role];
                Add("@ · " + role, "{0} · " + title);
            }
            foreach (string gap in new[] { "", " " })
            {
                string stats = "　战力" + gap + "#　阵力" + gap + "#　灵蕴 # 缕";
                Add("自主" + stats, "독립　전력 {0}　진력 {1}　영온 {2}가닥");
                Add("山门由@占领" + stats, "{0}의 산문 점령　전력 {1}　진력 {2}　영온 {3}가닥");
                Add("臣服于@" + stats, "{0}에 복속　전력 {1}　진력 {2}　영온 {3}가닥");
            }
            foreach (var outcome in new Dictionary<string,string> {
                ["遭守军击退。"]="수비군에 격퇴됐습니다.", ["攻占山门。"]="산문을 점령했습니다.",
                ["未能迫降。"]="복속에 실패했습니다.", ["夺得灵蕴#缕。"]="영온 {2}가닥을 빼앗았습니다.",
                ["破去守山阵一重，阵力余#。"]="수산진 한 겹을 돌파했습니다. 남은 진력: {2}." })
                Add("@进攻@，" + outcome.Key, "__ATTACK__" + outcome.Value);
            foreach (var grade in Grades)
                foreach (var quality in new Dictionary<string,string> { ["下品"]="하품", ["中品"]="중품", ["上品"]="상품" })
                    Add(grade.Key + quality.Key, grade.Value + " " + quality.Value);
            Add("@破境，晋入@。", "{0} 돌파, {1} 경지에 오르다.");
            Add("仙域委托", "선역 의뢰");
            Add("邀请故交", "옛 벗 초대");
            Add("好感达到140（信赖）的普通NPC可免费入宗。剧情人物、受邀同行及任务锁定者不在此列。", "호감도 140(신뢰) 이상인 일반 NPC는 무료로 입문할 수 있습니다. 이야기 인물, 초대한 동행과 임무에 묶인 인물은 제외합니다.");
            Add("太上长老议兵免耗声望。每季可提议一次，需二十缕灵蕴。", "태상장로는 출병 제안 시 명성을 소모하지 않습니다. 분기마다 한 번 제안할 수 있으며 영온 20가닥이 필요합니다.");
            Add("@向@发兵，耗二十缕灵蕴、本宗声望#。是否发兵？", "{0}에서 {1} 방면으로 영온 20가닥과 본종 명성 {2}점을 소모하여 출병하시겠습니까?");
            Add("仙界淬炼至六品药力／材料能量，保留原有属性。", "선계에서 정련해 약력과 재료 에너지를 육품까지 높이고 원래 속성은 유지합니다.");
            Add("#/# · 可突破", "{0}/{1} · 돌파 가능");
            Add("#/# · 待渡飞升天劫", "{0}/{1} · 비승 천겁 대기");
            Add("#/# · 待完成破境任务", "{0}/{1} · 돌파 임무 진행 필요");
            Add("道则 # / 6：@生何行？　失配 # / 3", "도칙 {0} / 6: {1}이 생하는 오행은?　오답 {2} / 3");
            Add("道则 # / 6：@克何行？　失配 # / 3", "도칙 {0} / 6: {1}이 극하는 오행은?　오답 {2} / 3");
            Add("破境属性：@", "돌파 속성: {0}");
            Add("领域：@", "영역: {0}");
            Add("#灵石", "영석 {0}개");
            Add("千灵石：#　万灵石：#", "천영석: {0}개　만영석: {1}개");
            Add("宗主：~　门人：# / #", "종주: {0}　문인: {1} / {2}");
            Add("议事堂 #级　传法阁 #级　灵田 #级", "의사당 {0}급　전법각 {1}급　영전 {2}급");
            Add("掌门：暂缺　长老：#人", "장문인: 공석　장로: {0}명");
            Add("掌门：~　长老：#人", "장문인: {0}　장로: {1}명");
            Add("每月净得千灵石 #、万灵石 #。按月自动结算，跨月至多补结12个月。", "월 순수입: 천영석 {0}개, 만영석 {1}개. 매월 자동 정산하며 최대 12개월분까지 소급합니다.");
            Add("每十年补充10名炼气、筑基弟子，总人数上限50；距离下次开山尚有 #个月。", "10년마다 연기·축기 제자 10명을 충원하며 정원은 50명입니다. 다음 개산까지 {0}개월 남았습니다.");
            Add("本次已结算 # 个月。", "이번에 {0}개월분을 정산했습니다.");
            Add("共有#位故交可邀。", "초대할 수 있는 옛 벗은 {0}명입니다.");
            Add("你在本界已属@，须回原宗办理退宗。", "이미 이 세계에서 {0} 소속입니다. 기존 종문에서 먼저 탈퇴해야 합니다.");
            Add("本宗声望 #，可用贡献 #，累计功绩 #", "본종 명성 {0}, 사용 가능한 공헌도 {1}, 누적 공적 {2}");
            Add("每月俸禄 #灵石，待领 #灵石。至多补发十年；晋升前按旧职位结算。", "월 봉록 영석 {0}개, 미수령 영석 {1}개. 최대 10년분까지 소급하며 승급 전에는 이전 직책으로 정산합니다.");
            Add("击败：@，所得180贡献、180千灵石与18万灵石。", "격파: {0}. 보상: 공헌도 180, 천영석 180개, 만영석 18개.");
            Add("已击败：@，所得180贡献、180千灵石与18万灵石。", "격파 완료: {0}. 보상: 공헌도 180, 천영석 180개, 만영석 18개.");
            Add("· @ → @", "· {0} → {1}");
            Add("✓ @ → @", "✓ {0} → {1}");
            Add("需@。", "필요 경지: {0}.");
            Add("需@。野府可直接闭关，丹房等设施可按原版修复。", "필요 경지: {0}. 야외 동부에서는 바로 폐관할 수 있으며 단방 등은 본편처럼 수리할 수 있습니다.");
            Add("@ · @　声望 #　灵蕴 # 缕", "{0} · {1}　명성 {2}　영온 {3}가닥");
            Add("@ · 本宗", "{0} · 본종");
            Add("@ · 失守", "{0} · 함락");
            Add("@ · 附庸", "{0} · 속국");
            Add("@ · @，耗二十缕灵蕴、门派声望100点。是否发兵？", "{0} · {1}. 영온 20가닥과 문파 명성 100점을 소모하여 출병하시겠습니까?");
            Add("@ · @，耗二十缕灵蕴。是否发兵？", "{0} · {1}. 영온 20가닥을 소모하여 출병하시겠습니까?");
            Add("@向@发兵，耗二十缕灵蕴、本宗声望#点。是否发兵？", "{0}에서 {1} 방면으로 영온 20가닥과 본종 명성 {2}점을 소모하여 출병하시겠습니까?");
            Add("@向@发兵，耗二十缕灵蕴。是否发兵？", "{0}에서 {1} 방면으로 영온 20가닥을 소모하여 출병하시겠습니까?");
            Add("本宗声望 #　灵蕴 # 缕　战力 #", "본종 명성 {0}　영온 {1}가닥　전력 {2}");
            Add("本宗战力#　灵蕴 # 缕。占山每季收二十缕，臣服后改纳十缕。", "본종 전력 {0}　영온 {1}가닥. 점령 시 분기마다 20가닥, 복속 후에는 10가닥을 받습니다.");
            Add("灵脉每季凝聚三十缕灵蕴，发兵耗二十缕。占山每季收二十缕，臣服后改纳十缕。", "영맥은 분기마다 영온 30가닥을 응집하며 출병 시 20가닥을 소모합니다. 점령 시 분기마다 20가닥, 복속 후에는 10가닥을 받습니다.");
            Add("@·@：完成【@】。", "{0} · {1}: 【{2}】 완료.");
            Add("群 仙 录    ·    #年#月刊", "군 선 록    ·    {0}년 {1}월호");
            Add("@在册门人较上次清点增#人，现有#人。", "{0}의 등록 문인이 지난 집계보다 {1}명 늘어 현재 {2}명입니다.");
            Add("@在册门人较上次清点减#人，现有#人。", "{0}의 등록 문인이 지난 집계보다 {1}명 줄어 현재 {2}명입니다.");
            Add("@出关，已入@。", "{0} 출관, {1} 경지에 오르다.");
            Add("@现身@。", "{0}, {1}에서 모습을 드러내다.");
            Add("@的货单载有@。", "{0}의 물품 목록에 {1} 기재.");
            foreach (var rank in Grades)
            {
                Add("@ · " + rank.Key, "{0} · " + rank.Value);
                Add(rank.Key + " · #种", rank.Value + " · {0}종");
                foreach (var target in Grades)
                    Add(rank.Key + "  →  " + target.Key, rank.Value + "  →  " + target.Value);
            }
            Add("@ · #种", "{0} · {1}종");
            Add("@ · #种（尚需#日）", "{0} · {1}종({2}일 남음)");
            Add("@ ×#（需@）", "{0} ×{1}(필요 경지: {2})");
            Add("@ ×#", "{0} ×{1}");
            Add("锻造@", "{0} 단조");
            Add("容量#，耐久100。", "용량 {0}, 내구도 100.");
            Add("@×#、@×#、@×#，另需#千灵石；耗时7日。", "{0} ×{1}, {2} ×{3}, {4} ×{5}. 추가 비용: 천영석 {6}개. 7일 소요.");
            Add("@·洞府地契", "{0} · 동부 문서");
            Add("@·探访洞府", "{0} · 동부 방문");
            Add("@·租房与休憩", "{0} · 객실 임대 및 휴식");
            Add("@（已谈）", "{0}(대화 완료)");
            Add("@（交情需#）", "{0}(교분 {1} 필요)");
            Add("打听近况（已谈）", "근황 묻기(대화 완료)");
            Add("打听近况（交情需#）", "근황 묻기(교분 {0} 필요)");
            Add("申请@", "{0} 승급 신청");
            Add("境界：@", "경지: {0}");
            Add("累计功绩：# / #", "누적 공적: {0} / {1}");
            Add("灵界：@ · @", "영계: {0} · {1}");
            Add("仙界：@ · @", "선계: {0} · {1}");
            Add("灵界：未加入", "영계: 미가입");
            Add("仙界：未加入", "선계: 미가입");
            Add("本宗贡献 #", "본종 공헌도 {0}");
            Add("收入 #灵石", "수입: 영석 {0}개");
            Add("支付 #灵石", "지불: 영석 {0}개");
            Add("# / #　共 # 项", "{0} / {1}　총 {2}개");
            Add("# 积分", "{0}점");
            Add("@　品质 #　物品ID #", "{0}　품질 {1}　물품 ID {2}");
            Add("目标：@　筛选：@", "목표: {0}　필터: {1}");
            Add("@材料：#份，每份灵韵#", "{0} 재료: {1}개, 개당 영운 {2}");
            Add("@ ×#份", "{0} ×{1}개");
            Add("需达到@", "필요 경지: {0}");
            Add("灵石：#", "영석: {0}개");
            Add("十品以上妖兽材料：灵韵#", "십품 이상 요수 재료: 영운 {0}");
            Add("当前典籍：# / 32", "현재 전적: {0} / 32");
            Add("仙体 #亿/#亿", "선체 {0}억/{1}억");
            Add("气血 #/#", "기혈 {0}/{1}");
            Add("每年，于#月1日至28日开拍，每届可参加一次。", "매년 {0}월 1~28일에 경매가 열리며, 회차마다 한 번 참여할 수 있습니다.");
            Add("每隔#年，于#月1日至28日开拍，每届可参加一次。", "{0}년마다 {1}월 1~28일에 경매가 열리며, 회차마다 한 번 참여할 수 있습니다.");
            Add("入场费#灵石，可寄卖3件拍品。", "입장료는 영석 {0}개이며, 물품 3점을 위탁할 수 있습니다.");
            Add("按原版灵石竞价与结算。", "본편과 동일하게 영석으로 입찰하고 정산합니다.");
            Add("已将剧情判定境界设为@。真实修为、属性与战斗能力没有改变；重新进入剧情后生效。", "스토리 판정 경지를 {0} 경지로 설정했습니다. 실제 수위, 속성 및 전투 능력은 변하지 않습니다. 스토리에 다시 진입하면 적용됩니다.");
            Add("可进阶", "승급 가능");
            Add("@：# → #层", "{0}: {1} → {2}중");
            Add("原阶效果：@", "기본 등급 효과: {0}");
            Add("本品进阶：", "승급 효과:");
            Add("灵韵：#。用于洞府进阶台；不投入普通丹炉或炼器台。", "영운: {0}. 동부 승급대에서 사용하며 일반 단로나 연기대에는 넣지 않습니다.");
            Add("灵阶需七品以上材料、灵韵2；仙阶需十品以上材料、灵韵32。可混用，优先消耗低品；超出所需的灵韵不返还。", "영품은 칠품 이상 재료와 영운 2, 선품은 십품 이상 재료와 영운 32가 필요합니다. 혼용 시 낮은 품계부터 소모하며 초과 영운은 반환하지 않습니다.");
            Add("从上界妖兽身上取得的@材料，保留原材的阴阳与五维属性。", "상계 요수에게서 얻은 {0} 재료. 원재료의 음양과 다섯 속성을 유지합니다.");
            Add("已完成：@。", "완료: {0}.");
            Add("确认@", "{0} 확인");
            Add("@（还需#日）", "{0}(남은 기간: {1}일)");
            Add("@（已完成）", "{0}(완료)");
            Add("@（交付）", "{0}(완료 보고)");
            Add("@（接取）", "{0}(수락)");
            Add("@ · #日", "{0} · {1}일");
            Add("@ ×# 已提升至@。", "{0} ×{1} 승급 완료: {2}.");
            Add("# / # 页 · #组", "{0} / {1}쪽 · {2}묶음");
            Add("@ · 第#层", "{0} · 제{1}층");
            Add("@ · 第#层（境界未解锁）", "{0} · 제{1}층(경지 미달)");
            Add("@（九品）", "{0}(9품)");
            Add("气血上限 +#　修炼速度 +#%", "기혈 상한 +{0}　수련 속도 +{1}%");
            Add("完成后此处的其他处置将关闭。", "완료하면 이곳의 다른 처리 방법을 선택할 수 없습니다.");
            Add("非战斗时恢复 #亿 点气血、#亿 点仙体；不增加上限或丹毒。", "비전투 시 기혈 {0}억 점, 선체 {1}억 점 회복. 상한이나 단독은 늘지 않습니다.");
            Add("耗时 # 日", "{0}일 소요");
            Add("耗时 # 日；消耗 @ ×#", "{0}일 소요, {1} ×{2} 소모");
            Add("收获：@ ×#、修为 #", "보상: {0} ×{1}, 수위 {2}");
            Add("收获：修为 #", "보상: 수위 {0}");
            Add("收获：@ ×#", "보상: {0} ×{1}");
            Add("耗时：#日　消耗：#千灵石", "소요: {0}일　소모: 천영석 {1}개");
            Add("耗时：#日　", "소요: {0}일　");
            Add("消耗：#千灵石", "소모: 천영석 {0}개");
            Add("还需等候 # 日。", "{0}일 더 기다려야 합니다.");
            Add("修为 +#亿；需自行突破，不增加丹毒。", "수위 +{0}억. 직접 돌파해야 하며 단독은 늘지 않습니다.");
            Add("非战斗时恢复 # 点气血、#亿 点仙体；不增加上限或丹毒。", "비전투 시 기혈 {0}점, 선체 {1}억 점 회복. 상한이나 단독은 늘지 않습니다.");
            foreach (var grade in new Dictionary<string, string> { ["下品"]="하품", ["中品"]="중품",
                ["上品"]="상품", ["极品"]="극품", ["天品"]="천품" })
            {
                string ko = grade.Value;
                Add(grade.Key + "灵脉 · #级", ko + " 영맥 · {0}급");
                Add(grade.Key + "灵脉 · #级（人界同等设施的#倍）", ko + " 영맥 · {0}급(인간계 동급 시설의 {1}배)");
                Add("升至" + grade.Key + "灵脉 · #级（人界同等设施的#倍）", ko + " 영맥 · {0}급으로 승급(인간계 동급 시설의 {1}배)");
                Add("@已升至" + grade.Key + "灵脉 · #级", "{0}: " + ko + " 영맥 · {1}급으로 승급했습니다.");
            }
            Add("材料与秘籍直接放入背包。每次可选择一种；同一地点、同类活动共享冷却。", "재료와 비급은 소지품에 바로 들어갑니다. 한 번에 한 종류만 선택할 수 있으며 같은 장소의 같은 종류 활동은 대기 시간을 공유합니다.");
            Add("消耗：@。是否领悟？", "소모: {0}. 깨닫겠습니까?");
            Add("奖励：#千灵石", "보상: 천영석 {0}개");
            Add("耗时 # 日。", "{0}일 소요.");
            Add("消耗#灵石，是否继续？", "영석 {0}개를 소모합니다. 계속하시겠습니까?");
            Add("升至@", "{0}까지 승급");
            Add("升至@（人界同等设施的#倍）", "{0}까지 승급(인간계 동급 시설의 {1}배)");
            Add("此地尚未立契。先勘察灵脉，再击败@即可开辟；已有胜绩有效。", "아직 계약하지 않은 곳입니다. 영맥을 조사하고 {0} 격파 후 개척할 수 있습니다. 기존 승리 기록도 인정됩니다.");
            Add("五行：@", "오행: {0}");
            Add("第三词条：@", "세 번째 속성: {0}");
            Add("创制《~》并领悟一层？\n消耗灵石#，以及@。\n方案创制后固定，仍需自行装备、闭关修炼。", "《{0}》을 창제하고 1층을 깨닫겠습니까?\n영석 {1}개와 {2} 소모.\n창제 후 변경할 수 없으며 직접 장착하고 폐관 수련해야 합니다.");
            Add("初成\n@\n\n圆满\n@", "초성\n{0}\n\n원만\n{1}");
            Add("修为+1亿（仅化神后期修为圆满后可服用）", "수위 +1억(화신 후기 수위 원만 이후에만 복용 가능)");
            Add("在#年#月#日你与@论道时，对@产生了感悟", "{0}년 {1}월 {2}일, {3} " +
                KoreanParticles.With("도우", "과", "와") + " 논도하다가 {4}에 대한 깨달음을 얻었다.");
            Add("受到的伤害降低 #%；另保留重元甲的护身法诀。", "받는 피해 {0}% 감소. 중원갑의 호신 법결은 유지됩니다.");
            Add("服用@：@", "{0} 복용: {1}");
            Add("背包中没有可进阶的原版丹药。", "소지품에 승급 가능한 본편 단약이 없습니다.");
            Add("背包中没有可进阶的原版法宝。", "소지품에 승급 가능한 본편 법보가 없습니다.");
            Add("将「@」×# 提升为@，消耗@？", "「{0}」 ×{1} 승급 목표: {2}. {3} 소모하시겠습니까?");
            Add("仙界 · 大境界突破小游戏：开启  ✓", "선계 · 대경지 돌파 미니게임: 켜짐  ✓");
            Add("仙界 · 大境界突破小游戏：关闭", "선계 · 대경지 돌파 미니게임: 꺼짐");
            Add("领悟《@》，可在功法/神通界面装备。", "《{0}》 깨달음 완료. 공법·신통 화면에서 장착할 수 있습니다.");
            Add("已将剧情判定境界设为@。重新进入剧情后生效。", "스토리 판정 경지를 {0} 경지로 설정했습니다. 스토리에 다시 진입하면 적용됩니다.");
            Add("每年，于#月1日至28日开拍", "매년 {0}월 1~28일 경매 개최");
            Add("每隔#年，于#月1日至28日开拍", "{0}년마다 {1}월 1~28일 경매 개최");
            Add("等候至#年#月#日，耗时#日。", "{0}년 {1}월 {2}일까지 대기했습니다. {3}일 소요.");
            Add("道友见字如晤。@。本届已备妥品目，恭候莅临。\n地点：@，请找@办理入场。\n入场费@，可寄售三件物品，每届只能参加一次。以灵石竞价，按原版规则结算。附上本届品目，若已错过日期，请等候下一届通知。", "도우께 문안드립니다. {0}. 이번 경매의 출품 준비를 마치고 도우를 기다립니다.\n장소: {1}. {2}에게 입장을 신청하세요.\n입장료는 {3}입니다. 물품 세 점까지 위탁할 수 있으며 회당 한 번만 참가할 수 있습니다. 영석으로 입찰하며 본편 규칙에 따라 정산합니다. 이번 출품 목록을 동봉합니다. 기한이 지났다면 다음 안내를 기다려 주세요.");
            Add("点击修缮 · # 灵石", "수리하기 · 영석 {0}개");
            Add("游历遭遇·@", "유력 중 조우 · {0}");
            Add("探索·@　点击相邻格移动 / WASD　兽：战斗　碑：调查　宝：物资", "탐색·{0}　인접 칸 클릭 / WASD로 이동　짐승: 전투　비석: 조사　보물: 물자");
            Add("各类悟道经验已臻圆满。悟道点 +#。", "모든 오도 경험이 원만에 이르렀습니다. 오도점 +{0}.");
            Add("各类悟道经验已满。悟道点 +#。", "모든 오도 경험이 가득 찼습니다. 오도점 +{0}.");
            Add("仙域委托\n千灵石：#　万灵石：#", "선역 의뢰\n천영석: {0}　만영석: {1}");
            Add("回看 · @", "다시 보기 · {0}");
            Add("查证 · @", "검증 · {0}");
            Add("汇齐凭据 · @", "증거 취합 · {0}");
            Add("自定义音乐：开", "사용자 음악: 켜짐");
            Add("自定义音乐：关", "사용자 음악: 꺼짐");
            Add("已到访：@", "방문 완료: {0}");
            Add("尚未到访：@", "미방문: {0}");
            Add("前往：@", "이동: {0}");
            Add("击败：@", "격파: {0}");
            Add("已击败：@", "격파 완료: {0}");
            Add("尚无胜绩：@", "승리 기록 없음: {0}");
            Add("宗门事务·@", "종문 사무·{0}");
            Add("行动：@    状态：@", "행동: {0}    상태: {1}");
            Add("身份：@    标签：@", "신분: {0}    분류: {1}");
            Add("闭关三十日，依当前主修功法与传法阁，预计获得修为 #。", "30일 폐관합니다. 현재 주수 공법과 전법각에 따른 예상 획득 수위: {0}.");
            const string appoint = "{0}에게 {1} 직위를 맡기시겠습니까? {2} 종주는 언제든 다시 임면할 수 있습니다.";
            Add("将~任命为@？@宗主可随时再次任免。", appoint);
            Add("将~任命为@？宗主可随时再次任免。", appoint.Replace("{2} ", ""));
            Add("养护@ · 耐久#", "{0} 정비 · 내구도 {1}");
            Add("上界场景·@", "상계 장면·{0}");
            Add("自建宗门：未建立", "직접 세운 종문: 없음");
            Add("自建宗门：~", "직접 세운 종문: {0}");
            Add("拜入@，从外门弟子做起。下界师承保留；灵界、仙界各可加入一宗，自建宗门另行保留。职位、贡献和宗务按各宗分别记录。", "{0}에 외문제자로 입문합니다. 하계의 사승은 유지되며 영계와 선계에서 각각 한 종문에 가입할 수 있습니다. 직접 세운 종문은 별도로 유지됩니다. 직위·공헌도·종무는 종문별로 기록됩니다.");
            Add("提议发兵 · 免声望", "출병 제안 · 명성 소모 없음");
            Add("提议发兵 · 100声望", "출병 제안 · 명성 100");
            Add("交付 @ ×3，所得120贡献、120千灵石与12万灵石。", "{0} ×3 납품. 보상: 공헌도 120, 천영석 120개, 만영석 12개.");
            Add("进入客房（尚未租住）", "객실 입장(아직 빌리지 않음)");
            Add("客房每月#灵石；余下#日。", "객실은 매달 영석 {0}개. 남은 기간: {1}일.");
            Add("租住后可休息、闭关修炼、参悟功法神通与突破。租期随世界时间流逝，离店后仍计时；可按月续租。", "객실을 빌리면 휴식·폐관 수련·공법과 신통 참오·돌파가 가능합니다. 대여 기간은 객잔을 떠나도 게임 시간에 따라 줄며 한 달씩 연장할 수 있습니다.");
            Add("开辟洞府（需勘察并击败守兽）", "동부 개척(조사 후 수호수 격파 필요)");
            Add("开辟@并立下洞府地契？", "{0} 개척 후 동부 토지 문서를 작성하시겠습니까?");
            Add("支付#灵石，购置@？", "영석 {0}개를 내고 {1} 구매를 진행하시겠습니까?");
            Add("背包丹药：@ # / #", "소지 단약: {0} {1} / {2}");
            Add("道祖命格修改可设置的NPC境界范围为化神后期至真仙后期（高阶阶段 0–#）。", "도조 명격 변경에서 설정 가능한 NPC 경지는 화신 후기부터 진선 후기까지입니다(고위 단계 0–{0}).");
            Add("安置伤者（#/2），每处一日。", "부상자 안치({0}/2), 한 곳당 하루.");
            Add("下一步：@", "다음 단계: {0}");
            Add("已创制并领悟《~》，可在功法／神通界面装备，闭关修炼至五层。", "《{0}》 창제 및 깨달음 완료. 공법·신통 화면에서 장착하고 폐관 수련으로 5층까지 올릴 수 있습니다.");
            Add("我的典籍 · # / 32", "내 전적 · {0} / 32");
            Add("对@的感悟", "{0}에 관한 깨달음");
            Add("需达到@。", "필요 경지: {0}.");
            Add("需达到@方可炼制。", "{0}에 이르러야 연단할 수 있습니다.");
            Add("炼制完成，获得《@》。", "연단을 마치고 《{0}》 획득.");
            Add("修为 +#；需自行突破，不增加丹毒。", "수위 +{0}. 직접 돌파해야 하며 단독은 늘지 않습니다.");
            Add("非战斗时恢复 # 点气血、# 点仙体；不增加上限或丹毒。", "비전투 시 기혈 {0}점, 선체 {1}점 회복. 상한이나 단독은 늘지 않습니다.");
            Add("清除 # 点丹毒。", "단독 {0}점 제거.");
            Add("无需灵气，造成 # 点仙伤，每回合一次。", "영기 소모 없이 선상 {0}점을 입힙니다. 턴당 1회.");
            Add("仙术伤害 +#%；另保留定神珠的凝神法诀。同类取最高值。", "선술 피해 +{0}%. 정신주의 응신 법결도 유지합니다. 같은 효과는 가장 높은 수치만 적용됩니다.");
            Add("需达到@方可使用。", "{0}에 이르러야 사용할 수 있습니다.");
            Add("缺少@ ×#份。", "{0} ×{1}개 부족.");
            Add("进阶数量：# / 背包 #", "승급 수량: {0} / 보유 {1}");
            Add("可用灵韵：灵阶 #（每件2）　仙阶 #（每件32）；优先消耗低品材料", "사용 가능한 영운: 영품 {0}(개당 2)　선품 {1}(개당 32). 낮은 품계의 재료부터 소모합니다.");
            Add("修为已经圆满，是否突破至@？\n突破仅消耗本阶所需修为，溢出修为将继续保留。", "수위가 원만에 이르렀습니다. {0} 경지로 돌파하시겠습니까?\n이번 단계에 필요한 수위만 소모하며 남은 수위는 유지됩니다.");
            Add("丹毒：原值的#%", "단독: 원래 수치의 {0}%");
            Add("耐药：@独立计次，同种同阶共用，次数上限沿用原丹药", "내성: {0} 별도 집계. 같은 종류와 등급끼리는 횟수를 공유하며 상한은 기존 단약과 같습니다.");
            Add("法宝伤害：# → #", "법보 피해: {0} → {1}");
            Add("阴婴 # / 10　　阳婴 # / 10　　步数 # / 12", "음영 {0} / 10　　양영 {1} / 10　　수 {2} / 12");
            Add("仙元 # / 12　　浊气 #　　步数 # / 14", "선원 {0} / 12　　탁기 {1}　　수 {2} / 14");
            Add("已归元 # / 9　　步数 # / 24", "귀원 {0} / 9　　수 {1} / 24");
            Add("成功凝炼 # / 4　　失手 # / 3", "응련 성공 {0} / 4　　실패 {1} / 3");
            Add("脉序：一→二→三→六→五→四→七→八→九　　已通 # / 9", "맥 순서: 1→2→3→6→5→4→7→8→9　　개통 {0} / 9");
            Add("下一道：@　　已接引 # / #　　误引 # / 3", "다음: {0}　　접인 {1} / {2}　　오류 {3} / 3");
            Add("需达到@才能研读此书。", "{0}에 이르러야 이 책을 읽을 수 있습니다.");
            Add("受到的伤害降低#%", "받는 피해 {0}% 감소");
            Add("高阶神通伤害提高#%", "고위 신통 피해 {0}% 증가");
            Add("高阶神通气血与仙体回复提高#%", "고위 신통의 기혈 및 선체 회복량 {0}% 증가");
            Add("造成#点高阶伤害", "고위 피해 {0} 부여");
            Add("恢复#点气血", "기혈 {0} 회복");
            Add("恢复#点仙体", "선체 {0} 회복");
            Add("（损耗#）", "(손실 {0})");
            Add("消耗1点仙灵力：金木水火土灵气各增加#点。", "선령력 1점 소모: 금·목·수·화·토 영기가 각각 {0}점 증가합니다.");
            Add("灵脉 · #级", "영맥 · {0}급");
            Add("灵石不足，还差#灵石。", "영석이 {0}개 부족합니다.");
            Add("真实境界：@（不会被修改）", "실제 경지: {0}(변경되지 않음)");
            Add("NPC # 当前仍然存活，无需复活。", "NPC {0}은 아직 살아 있어 되살릴 필요가 없습니다.");
            Add("敕令已生效：NPC # 已按死亡前的属性、背包、外观与所在区域复活，并延长200年寿元。", "칙령 발효: NPC {0}의 사망 전 능력치·소지품·외모·위치를 복원하고 수명을 200년 늘려 부활시켰습니다.");
            Add("找不到重要NPC绑定ID # 的原版模板。", "중요 NPC 연결 ID {0}의 원본 틀을 찾지 못했습니다.");
            Add("敕令已生效：重要NPC已复活。新运行时NPC ID为 #，绑定ID为 #。", "칙령 발효: 중요 NPC가 부활했습니다. 새 NPC ID는 {0}, 연결 ID는 {1}입니다.");
            Add("敕令已生效：原版固定NPC # 已按基础模板复活，并延长200年寿元。", "칙령 발효: 본편 고정 NPC {0}을 기본 상태로 되살리고 수명을 200년 늘렸습니다.");
            Add("纪元NPC重建进度：#/#", "기원 NPC 재구성 진행도: {0}/{1}");
            Add("法天象地已激活：本回合所有技能伤害×#，受到伤害降低#%！", "법천상지 발동: 이번 턴 모든 기술 피해 ×{0}, 받는 피해 {1}% 감소!");
            Add("击败 @，获得 @。当前积分：#。", "{0} 격파, {1} 획득. 현재 점수: {2}.");
            Add("兑换成功：@ ×1，消耗 @。", "교환 완료: {0} ×1, {1} 소모.");
            Add("原版妖兽模板 # 不存在，请检查副本 JSON。", "본편 요수 원형 {0}이 없습니다. 던전 JSON을 확인하세요.");
            Add("等候开拍 · #日", "경매 시작까지 대기 · {0}일");
            Add("千灵石 +#，万灵石 +#。", "천영석 +{0}, 만영석 +{1}.");
            Add("万灵石不足，需 # 枚；可在灵药圃或探索副本采集。", "만영석이 부족합니다. {0}개가 필요하며 영약포나 탐색 던전에서 얻을 수 있습니다.");
            Add("支线推进：@。任务手册已更新。", "지선 진행: {0}. 임무 수첩을 갱신했습니다.");
            Add("游历遭遇·#待处理", "유력 중 조우 · 미처리 {0}건");
            Add("击溃@，此次遭遇已平息。千灵石+#，万灵石+#。", "{0} 격파로 이번 조우가 끝났습니다. 천영석 +{1}, 만영석 +{2}.");
            Add("探索所得：千灵石 +#，万灵石 +#。", "탐색 보상: 천영석 +{0}, 만영석 +{1}.");
            Add("拜访道友 · #位", "도우 방문 · {0}명");
            Add("此试炼需达到@。", "이 시련의 필요 경지: {0}.");
            Add("仙道传承\n可用：@\n领悟后请在原版功法、神通界面装备。", "선도 전승\n사용 가능: {0}\n깨달은 뒤 본편 공법·신통 화면에서 장착하세요.");
            Add("未知物品（#）", "알 수 없는 물품({0})");
            Add("此物需达到@。", "이 물품의 필요 경지: {0}.");
            Add("此处须达到@方可进入。", "{0}에 이르러야 이곳에 들어갈 수 있습니다.");
            Add("此地需达到@。", "이 지역의 필요 경지: {0}.");
            Add("此仙路需达到@。", "이 선로의 필요 경지: {0}.");
            Add("经@前往@·@？", "{0} 경유, {1}·{2} 방면으로 가시겠습니까?");
            Add("通灵古道尚未回应。需达到@。", "통령고도가 아직 응답하지 않습니다. 필요 경지: {0}.");
            Add("踏入通灵古道，前往@？", "통령고도를 통해 {0} 방면으로 가시겠습니까?");
            Add("由@返回宁州通灵古道？", "{0}에서 영주 통령고도로 돌아가시겠습니까?");
            Add("灵田 #级，每月出产 # 枚万灵石。已结算至当前月份。", "영전 {0}급, 매달 만영석 {1}개 생산. 이번 달까지 정산했습니다.");
            Add("为“~”选择驻地。确认后扣除500千灵石和20枚万灵石，并启用当地的宗门山门。", "‘{0}’의 주둔지를 정합니다. 확인하면 천영석 500개와 만영석 20개를 소모하여 현지 산문을 엽니다.");
            Add("在@开宗立派，号~，自任宗主。", "{0}에 {1} 문파를 세우고 직접 종주가 되었습니다.");
            Add("已立宗。山门位于@。 ", "종문을 세웠습니다. 산문 위치: {0}. ");
            Add("（#/5） · #千灵石 / #万灵石", "({0}/5) · 천영석 {1}개 / 만영석 {2}개");
            Add("门人名册（共#人）", "문인 명부(총 {0}명)");
            Add("十年开山，已有#名炼气、筑基弟子入门（#/50）。", "십 년 만에 산문을 열어 연기·축기 제자 {0}명이 입문했습니다({1}/50).");
            Add("已加入~，列为弟子。", JoinedSect);
            Add("邀请~加入“~”？入宗后迁居山门，保留原有境界、背包和关系；原有门派身份将解除。", "{0}에게 ‘{1}’ 입문을 권하시겠습니까? 산문으로 이주하며 경지·소지품·관계는 유지되지만 이전 문파 신분은 사라집니다.");
            Add("任免完成：~现任@。", "임면 완료: {0}의 새 직위는 {1}입니다.");
            Add("取得@×#\n耗时#日，千灵石#；此项活动完成后休养#日。", "{0} ×{1} 획득\n{2}일 소요, 천영석 {3}개. 완료 후 {4}일 휴식.");
            Add("此处尚需休养#日。", "이곳은 {0}일 더 쉬어야 합니다.");
            Add("已取得@×#。", "{0} ×{1} 획득.");
            Add("养护至100耐久，消耗@×2、#千灵石，耗时1日。", "내구도 100까지 정비. {0} ×2, 천영석 {1}개 소모, 1일 소요.");
            Add("已铸成@。", "{0} 주조 완료.");
            Add("拜入@，列为外门弟子。", "{0}에 외문제자로 입문합니다.");
            Add("已拜入@，可向宗门执事领取宗务。", "{0} 입문 완료. 종문 집사에게 종무를 받을 수 있습니다.");
            Add("辞别@，离开师门。", "{0}에 작별을 고하고 사문을 떠납니다.");
            Add("领得俸禄 @。", "봉록 {0} 수령.");
            Add("已晋升为@太上长老。", "{0} 태상장로로 승진했습니다.");
            Add("已晋升@。", "승진 완료: {0}.");
            Add("升任@。", "승진: {0}.");
            Add("宗务已交付，获得#千灵石、#万灵石，功绩记入本宗名册。", "종무를 마치고 천영석 {0}개, 만영석 {1}개를 받았습니다. 공적은 종문 명부에 기록됩니다.");
            Add("受@护山印，升任太上长老。", "{0} 호산인을 받아 태상장로로 승진했습니다.");
            Add("使用宗门静室闭关30日，地脉为人界的#倍，另有宗门加成#%，消耗30贡献。", "종문 정실에서 30일 폐관. 지맥은 인간계의 {0}배, 종문 추가 효과 {1}%, 공헌도 30 소모.");
            Add("消耗@，购买@ ×1。以灵石结算。", "{0} 소모, {1} ×1 구매. 영석으로 정산합니다.");
            Add("休息结束，已调养#日。", "휴식 완료. {0}일 동안 몸을 돌봤습니다.");
            Add("购置洞府 · #灵石", "동부 구매 · 영석 {0}개");
            Add("已取得@，洞府设施与地契随角色保存。", "{0} 획득. 동부 시설과 토지 문서는 캐릭터와 함께 저장됩니다.");
            Add("主线酬谢：灵石 #、修为 #", "주선 보상: 영석 {0}개, 수위 {1}");
            Add("夺得灵蕴#缕。", "영온 {0}가닥을 빼앗았습니다.");
            Add("破去守山阵一重，阵力余#。", "수산진 한 겹을 돌파했습니다. 남은 진력: {0}.");
            Add("收取贡赋 · #灵石", "공물 징수 · 영석 {0}개");
            Add("正在清理 # 位无社交关系的随机NPC……", "교류 관계가 없는 무작위 NPC {0}명을 정리하는 중…");
            Add("清理完成：移除无社交随机NPC # 位、无关系死亡快照 # 份。重要人物与社交记录保留；请确认后再保存。", "정리 완료: 교류가 없는 무작위 NPC {0}명과 무관한 사망 기록 {1}건을 제거했습니다. 주요 인물과 교류 기록은 유지됩니다. 확인 후 저장하세요.");
            Add("接取【@】？目标见任务手册。", "【{0}】 의뢰를 받으시겠습니까? 목표는 임무 수첩에서 확인하세요.");
            Add("交付@×#完成此委托？", "{0} ×{1} 납품으로 이 의뢰를 완료하시겠습니까?");
            Add("【@】交付核对", "【{0}】 납품 확인");
            Add("时间法则已生效：游戏日期回溯至#年#月#日。", "시간 법칙 발동: 게임 날짜를 {0}년 {1}월 {2}일로 되돌렸습니다.");
            Add("未找到NPC # 的有效位置；目标可能已经死亡、离开世界或正处于剧情临时场景。", "NPC {0}의 위치를 찾을 수 없습니다. 사망했거나 세계를 떠났거나 임시 스토리 장면에 있을 수 있습니다.");
            Add("空间法则已生效：瞬移至 ~ 所在的@。", "공간 법칙 발동: {0}의 위치인 {1} 방면으로 순간이동했습니다.");
            Add("空间法则已生效：抵达@。", "공간 법칙 발동: {0} 도착.");
            Add("原版大地图中不存在节点 #。", "본편 대지도에 지점 {0}이 없습니다.");
            Add("空间法则已生效：瞬移至@。", "공간 법칙 발동: {0} 순간이동 완료.");
            Add("没有找到姓名或称号匹配“~”的 NPC。", "이름이나 칭호가 ‘{0}’에 맞는 NPC가 없습니다.");
            Add("另有#名", "그 외 {0}명");
            Add("找不到NPC # 的存档数据。", "NPC {0}의 저장 데이터를 찾을 수 없습니다.");
            Add("已读取 ~（NPC #）的命格。", "{0}(NPC {1})의 명격을 불러왔습니다.");
            Add("本次可清理无社交关系的随机NPC # 位，并整理无关系死亡快照。\n先保存当前槽位检查点；如需撤回，请在清理后再次存档前读取检查点。是否继续？", "교류가 없는 무작위 NPC {0}명과 무관한 사망 기록을 정리할 수 있습니다.\n현재 슬롯에 복구 지점을 먼저 저장합니다. 되돌리려면 정리 후 다시 저장하기 전에 복구 지점을 불러오세요. 계속하시겠습니까?");
            Add("共找到 # 名 NPC，当前显示前 # 名；请输入姓名或 ID 继续筛选。", "NPC {0}명 중 처음 {1}명을 표시합니다. 이름이나 ID로 범위를 좁히세요.");
            Add("共找到 # 条记录，当前显示前 # 条；请输入更完整的姓名继续筛选。", "기록 {0}건 중 처음 {1}건을 표시합니다. 더 정확한 이름으로 범위를 좁히세요.");
            Add("当前日期　# 年 # 月 # 日", "현재 날짜　{0}년 {1}월 {2}일");
            Add("确认备战，击败@。", "전투 준비를 확인하고 {0} 격파.");
            Add("接下「@」的差事？", "「{0}」 의뢰를 수락하시겠습니까?");
            Add("已传送至@。", "{0} 전송 완료.");
            Add("是否花费#灵石传送至@？", "영석 {0}개를 써서 {1} 방면으로 전송하시겠습니까?");
            Add("群仙录送达 # 期，已收入旧卷。", "군선록 {0}권이 도착하여 지난 호에 보관했습니다.");
            Add("初始化怪物背包出现问题，检查怪物ID:#", "요수의 가방을 초기화하지 못했습니다. 요수 ID를 확인하세요: {0}");
            Add("灵气供给 <color=#99d0d1>#(#+#)</color>/月", "영기 공급 <color=#99d0d1>{0}({1}+{2})</color>/월");
            Add("灵气供给 <color=#99d0d1>#</color>/月", "영기 공급 <color=#99d0d1>{0}</color>/월");
            Add("剩#年#月", "{0}년 {1}개월 남음");
            Add("剩#月", "{0}개월 남음");
            Add("探索度 #%", "탐색도 {0}%");
            Add("       #布阵升级（需阵道-@）", "       {0} 진법 승급(필요 진도: {1})");
            Add("# (满)", "{0} (최대)");
            Add("额外提升生命值+#", "최대 기혈 추가 증가 +{0}");
            Add("气血+#、修炼速度+#%", "기혈 +{0}, 수련 속도 +{1}%");
            Add("淬体：生命上限+# 遁速+#", "췌체: 최대 기혈 +{0} 둔속 +{1}");
            Add("塑魂：神识+# 资质+# 悟性+#", "소혼: 신식 +{0} 자질 +{1} 오성 +{2}");
            Add("是否花费#灵石布置@?", "영석 {0}개를 들여 {1} 배치를 진행하시겠습니까?");
            Add("在炼制丹药时由于药引错误，药性未能中和，仅炼制成#颗@。", "연단 중 약인을 잘못 써서 약성이 중화되지 못해 {1} {0}알만 만들었다.");
            Add("你在@的声望提升了#", "{0}에서의 명성이 {1} 상승했습니다.");
            Add("你在@的声望下降了#", "{0}에서의 명성이 {1} 하락했습니다.");
            Add("没有仓库数据:~", "창고 데이터 없음: {0}");
            Add("错误的技能ID:#", "잘못된 기술 ID: {0}");
            Add("错误的物品ID:#", "잘못된 물품 ID: {0}");
            Add("错误的秘术ID:#", "잘못된 비술 ID: {0}");
            Add("[cab25b]境界：[-][fff0a4]@\n[cab25b]时长：[-][fff0a4]#年#月#日",
                "[cab25b]경지: [-][fff0a4]{0}\n[cab25b]기간: [-][fff0a4]{1}년 {2}월 {3}일");
            Add("兑换了~x#", "{0} ×{1} 교환 완료");
            Add("<color=#FF0000>@</color>任务已开启", "<color=#FF0000>{0}</color> 임무 시작");
        }

        // SlotBase and BaseItem append an error to the existing description of item 10000.
        // Accept only a complete numeric suffix. Leave an unknown description intact.
        internal static string ItemError(string source, Func<string,string,string> lookup)
        {
            if (string.IsNullOrEmpty(source)) return source;
            int pos = source.LastIndexOf("错误的", StringComparison.Ordinal);
            if (pos < 0) return source;
            string suffix = source.Substring(pos);
            if (!Regex.IsMatch(suffix, @"\A错误的(?:物品|技能|秘术)ID:[0-9]+\z")) return source;
            string error = Render(suffix, lookup);
            if (error == suffix) return source;
            if (pos == 0) return error;
            string description = source.Substring(0, pos);
            if (DynamicTextTranslator.HasHan(description)) description = lookup("panel", description);
            if (string.IsNullOrEmpty(description) || DynamicTextTranslator.HasHan(description)) return source;
            return description + (char.IsWhiteSpace(description[description.Length - 1]) ? "" : " ") + error;
        }

        internal static string ItemDisplay(string source, Func<string,string,string> lookup)
        {
            if (string.IsNullOrEmpty(source)) return source;
            if (source.Contains("\n本品进阶：\n") || source.Contains("\n仙界淬炼至") ||
                source.StartsWith("从上界妖兽身上取得的", StringComparison.Ordinal))
                return Lines(source, lookup);
            return Render(source, lookup);
        }

        internal static string Lines(string source, Func<string,string,string> lookup)
        {
            string whole = ReviewedDisplay.Translate(source, lookup);
            if (whole != source) return whole;
            var lines = source.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string row = lines[i];
                if (!DynamicTextTranslator.HasHan(row)) continue;
                if (row.StartsWith("自建宗门：", StringComparison.Ordinal))
                {
                    string owner = row.Substring(5);
                    lines[i] = "직접 세운 종문: " + (owner == "未建立" ? "없음" : owner);
                    continue;
                }
                string exact = lookup("panel", row);
                if (exact == row && i > 0)
                {
                    string literal = lookup("panel", "\n" + row);
                    if (literal.StartsWith("\n", StringComparison.Ordinal)) exact = literal.Substring(1);
                }
                if (exact == row && i + 1 < lines.Length)
                {
                    string literal = lookup("panel", row + "\n");
                    if (literal.EndsWith("\n", StringComparison.Ordinal)) exact = literal.Substring(0, literal.Length - 1);
                }
                lines[i] = exact != row ? exact : Render(row, lookup);
            }
            return string.Join("\n", lines);
        }

        // SiXuManager wraps the saved title in colour; SiXuData constructs a
        // separate type + 之道 label, even for 剑道/丹道 etc. Never edit either DTO.
        internal static string Insight(string source, Func<string,string,string> lookup)
        {
            if (string.IsNullOrEmpty(source) || (!DynamicTextTranslator.HasHan(source) &&
                !source.Contains("의 도 감오") && !source.Contains("지도의 감오") && !source.Contains("의 도의 감오 상승"))) return source;
            // ClickLingGuangCell writes two separately prefixed labels. Strip
            // only their exact ldstr (or its EngTranslatorMod replacement).
            foreach (string prefix in new[] { "<color=#DE5900>思绪：</color>", "<color=#DE5900>사념:</color>",
                "<color=#DE5900>说明：</color>", "<color=#DE5900>설명:</color> " })
            {
                if (!source.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string body = source.Substring(prefix.Length);
                bool note = prefix.Contains("思绪") || prefix.Contains("사념");
                if (note ? !body.Contains("论道时，对") : !body.Contains("感悟提升") && !body.Contains("지도의 감오")) return source;
                if (body.StartsWith("<color=#DE5900>", StringComparison.Ordinal)) return source;
                string result = Insight(body, lookup);
                return result == body ? source : (note ? "<color=#DE5900>사념:</color>" : "<color=#DE5900>설명:</color> ") + result;
            }
            var color = Regex.Match(source, @"\A(<color=#[a-fA-F0-9]{6}>)([^<>]+)</color>\z");
            string raw = color.Success ? color.Groups[2].Value : source;
            string Dao(string name) => lookup("panel", "体剑气阵丹器".IndexOf(name[0]) >= 0 ? name[0] + "道" : name);
            string ko = raw;
            const string topic = @"(?:[金木水火土神体剑气阵丹器]|时间|空间|轮回)之道";
            const string amount = @"(<color=#[a-fA-F0-9]{6}>[0-9]+(?:[.,][0-9]+)?</color>)";
            var effect = Regex.Match(raw, @"\A对(" + topic + ")的感悟提升" + amount + @"点\z");
            // KoreanUIFixes.SiXuEffect.Rewrite runs on the saved description
            // before SetGanWu. Only normalize known discussion topics.
            var mixed = Regex.Match(raw, @"\A(?:~에 대한\s*)?([金木水火土神体剑气阵丹器]|时间|空间|轮回|시간|공간|윤회)\s*(?:의 도 감오|지도의 감오가?|의 도의 감오 상승)\s*\+?" + amount + @"(?:点|점(?: 상승)?)?\z");
            var turns = Regex.Match(raw, @"\A\(剩余([零〇一二三四0-4])(?:回合|회합)\)\z");
            var grade = Regex.Match(raw, @"\A([一二三四五六1-6])品\z");
            var level = Regex.Match(raw, @"\A([^<>:\r\n]{1,64}) 悟道经验：([0-9]+/[0-9]+)\z");
            if (effect.Success)
                ko = Dao(effect.Groups[1].Value) + " " + lookup("panel", "感悟") + " +" + effect.Groups[2].Value;
            else if (mixed.Success)
            {
                string key = mixed.Groups[1].Value.Replace("시간", "时间").Replace("공간", "空间").Replace("윤회", "轮回");
                ko = Dao(key + "之道") + " " + lookup("panel", "感悟") + " +" + mixed.Groups[2].Value;
            }
            else if (turns.Success)
            {
                string digit = turns.Groups[1].Value.Replace("〇", "零");
                int number = "零一二三四".IndexOf(digit, StringComparison.Ordinal);
                string template = lookup("panel", "剩余N回合");
                if (template != null && template.Contains("N"))
                    ko = "(" + template.Replace("N", number < 0 ? digit : number.ToString()) + ")";
            }
            else if (grade.Success)
            {
                int i = "一二三四五六".IndexOf(raw[0]);
                ko = (i < 0 ? raw[0].ToString() : (i + 1).ToString()) + lookup("panel", "品");
            }
            else if (level.Success)
                ko = lookup("panel", level.Groups[1].Value) + " " + lookup("panel", "悟道经验") + ": " + level.Groups[2].Value;
            else if (Regex.IsMatch(raw, @"\A" + topic + @"\z")) ko = Dao(raw);
            else if (Regex.IsMatch(raw, @"\A悟道点\+[0-9]+\([0-9]+/[0-9]+\)\z")) ko = "오도점" + raw.Substring(3);
            else if (Regex.IsMatch(raw, @"\A\([0-9]+/极限\)\z")) ko = raw.Replace("极限", "최대");
            else if (Regex.IsMatch(raw, @"\A[0-9]+日后\z")) ko = raw.Replace("日后", "일 후");
            else if (Regex.IsMatch(raw, @"\A剩[0-9]+[年月日]\z"))
                ko = raw.Substring(1).Replace("年", "년").Replace("月", "개월").Replace("日", "일") + " 남음";
            else if (Regex.IsMatch(raw, @"\A[0-9]+年[0-9]+月(?:[0-9]+日)?\z"))
                ko = raw.Replace("年", "년 ").Replace("月", "개월 ").Replace("日", "일").TrimEnd();
            else if (raw.Contains("论道时，对"))
            {
                // The base UI translator can rewrite the date and both slots
                // synchronously in Text.set_text, before the panel postfix runs.
                string canonical = Regex.Replace(raw, @"\A在([0-9]+)년 *([0-9]+)월 *([0-9]+)일你与", "在$1年$2月$3日你与");
                ko = Render(canonical, lookup);
            }
            else if (raw.EndsWith("的感悟", StringComparison.Ordinal) &&
                (raw.StartsWith("对", StringComparison.Ordinal) || raw.StartsWith("~에 대한", StringComparison.Ordinal)))
                ko = Render(Regex.Replace(raw, @"\A~에 대한\s*", "对"), lookup);
            else if (raw.Length <= 16) ko = lookup("panel", raw);
            if (string.IsNullOrEmpty(ko) || DynamicTextTranslator.HasHan(ko)) return source;
            return color.Success ? color.Groups[1].Value + ko + "</color>" : ko;
        }

        internal static string Render(string source, Func<string,string,string> lookup)
        {
            try { return MatchDisplay(source, lookup, true); }
            catch (RegexMatchTimeoutException) { return source; }
        }

        private static string MatchDisplay(string source, Func<string,string,string> lookup, bool nested)
        {
            if (string.IsNullOrEmpty(source) || source.Length > 4096) return source;
            // Roster / ProcessMonth prepend the player-chosen sect name without a separator.
            // Match only these complete suffixes; never resolve the name as a dictionary key.
            if (nested && (source.Contains("门人名册（共") || source.Contains("十年开山，已有") ||
                source.Contains("已立宗。山门位于") || source.EndsWith("，列为弟子。", StringComparison.Ordinal)))
            {
                var roster = Regex.Match(source, @"\A([^\r\n<>]+)(门人名册（共[0-9]+人）|十年开山，已有[0-9]+名炼气、筑基弟子入门（[0-9]+/50）。|已立宗。山门位于[^\r\n<>]+。 |已加入[^\r\n<>]+，列为弟子。)\z");
                if (roster.Success)
                {
                    string raw = roster.Groups[2].Value;
                    string prefix = roster.Groups[1].Value;
                    if (raw.StartsWith("已加入", StringComparison.Ordinal))
                    {
                        string sect = raw.Substring(3, raw.Length - 3 - "，列为弟子。".Length);
                        return ResolveName(prefix, lookup) + " " + string.Format(JoinedSect, sect);
                    }
                    string suffix = MatchDisplay(raw, lookup, false);
                    if (Clean(suffix)) return prefix + " " + suffix;
                }
            }
            if (source.Contains("年") && source.Contains("月 ") && source.Contains("进攻"))
            {
                var date = Regex.Match(source, @"\A([0-9]+)年([0-9]+)月 ([^\r\n]+)\z");
                if (date.Success)
                {
                    string body = MatchDisplay(date.Groups[3].Value, lookup, false);
                    if (!DynamicTextTranslator.HasHan(body))
                        return date.Groups[1].Value + "년 " + date.Groups[2].Value + "월 " + body;
                }
            }
            if (source.Contains("、") && source.Contains(" ×") && !source.Contains("\n"))
            {
                string listBody = source, listTail = "";
                const string clipped = "…（确认时查看完整清单）";
                bool clippedSource = listBody.EndsWith(clipped, StringComparison.Ordinal);
                if (clippedSource)
                {
                    string clippedKo = lookup("panel", clipped);
                    if (clippedKo == clipped || DynamicTextTranslator.HasHan(clippedKo)) return source;
                    listBody = listBody.Substring(0, listBody.Length - clipped.Length);
                    if (listBody.EndsWith("、", StringComparison.Ordinal)) listBody = listBody.Substring(0, listBody.Length - 1);
                    listTail = "、" + clippedKo;
                }
                if (clippedSource)
                {
                    var clippedParts = new List<string>(listBody.Split('、'));
                    while (clippedParts.Count > 1 && !Regex.IsMatch(clippedParts[clippedParts.Count - 1], @"\A.+ ×[0-9]+\z"))
                        clippedParts.RemoveAt(clippedParts.Count - 1);
                    listBody = string.Join("、", clippedParts);
                }
                if (Regex.IsMatch(listBody, @"\A[^、\n]+ ×[0-9]+(?:、[^、\n]+ ×[0-9]+)+\z"))
                {
                    var parts = listBody.Split('、');
                    for (int i = 0; i < parts.Length; i++)
                    {
                        string part = MatchDisplay(parts[i], lookup, false);
                        if (DynamicTextTranslator.HasHan(part)) return source;
                        parts[i] = part;
                    }
                    return string.Join(", ", parts) + listTail;
                }
            }
            if (source.StartsWith("获得：", StringComparison.Ordinal) && source.EndsWith("。", StringComparison.Ordinal))
            {
                string[] loot = source.Substring(3, source.Length - 4).Split('、');
                for (int i = 0; i < loot.Length; ++i)
                {
                    var item = Regex.Match(loot[i], @"\A([^<>\r\n×]+) ×([0-9]+)\z");
                    if (!item.Success) return source;
                    string name = lookup("panel", item.Groups[1].Value);
                    if (DynamicTextTranslator.HasHan(name)) return source;
                    loot[i] = name + " ×" + item.Groups[2].Value;
                }
                return "획득: " + string.Join(", ", loot) + ".";
            }
            if (source.EndsWith("。", StringComparison.Ordinal) && source.Contains(" 获得千灵石"))
            {
                var reward = Regex.Match(source, @"\A([^\r\n]+。) 获得千灵石([0-9]+)。\z");
                if (!reward.Success) return source;
                string outcome = lookup("panel", reward.Groups[1].Value);
                if (outcome == reward.Groups[1].Value || DynamicTextTranslator.HasHan(outcome)) return source;
                return outcome + " 천영석 " + reward.Groups[2].Value + "개를 획득했습니다.";
            }
            if (source.StartsWith("气血+", StringComparison.Ordinal) &&
                (source.Contains("灵根权重+") || source.Contains("\n")))
            {
                string[] rows = source.Split('\n');
                if (rows.Length > 2) return source;
                string[] parts = rows[0].Split('、');
                if (parts.Length < 2 || (rows.Length == 2 && rows[1].Length == 0)) return source;
                string first = parts[0] + "、" + parts[1];
                if (!Regex.IsMatch(first, @"\A气血\+[0-9]+、修炼速度\+[0-9]+%\z")) return source;
                string text = Render(first, lookup);
                if (text == first) return source;
                for (int j = 2; j < parts.Length; j++)
                {
                    Match root = Regex.Match(parts[j], @"\A([^<>\r\n]{1,32})灵根权重\+([0-9]+)\z");
                    if (!root.Success) return source;
                    string school = root.Groups[1].Value;
                    if (DynamicTextTranslator.HasHan(school)) school = lookup("panel", school);
                    text += ", " + school + " 영근 가중치 +" + root.Groups[2].Value;
                }
                if (rows.Length == 2) text += "\n" + lookup("panel", rows[1]);
                return DynamicTextTranslator.HasHan(text) ? source : text;
            }
            char key = source[0] >= '0' && source[0] <= '9' ? '#' : source[0];
            if (Rules.TryGetValue(key, out var candidates))
            {
                string value = Apply(candidates, source, lookup, nested);
                if (value != source) return value;
            }
            string generic = key == '@' ? source : Apply(Rules['@'], source, lookup, nested);
            if (generic != source) return generic;
            string fallback = Fallback(source, lookup);
            if (fallback != source) return fallback;
            return ReviewedDisplay.Translate(source, lookup);
        }

        private const string JoinedSect = "{0}에 제자로 입문했습니다.";
        private static bool Clean(string value) => !DynamicTextTranslator.HasHan(value);

        // Resolve a display slot that is itself assembled from reviewed config values:
        // location paths, item lists, or a single name followed by counts.
        private static string ResolveComposite(string value, Func<string,string,string> lookup)
        {
            if (string.IsNullOrEmpty(value) || !DynamicTextTranslator.HasHan(value)) return value;
            string direct = lookup("panel", value);
            if (direct != value && Clean(direct)) return direct;
            if (value.Contains(" → "))
            {
                string[] parts = value.Split(new[] { " → " }, StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++)
                {
                    string part = parts[i];
                    string translated = lookup("panel", part);
                    if (translated == part) translated = MatchDisplay(part, lookup, false);
                    if (translated == part || !Clean(translated)) return null;
                    parts[i] = translated;
                }
                return string.Join(" → ", parts);
            }
            if (value.Contains("、"))
            {
                string[] parts = value.Split('、');
                for (int i = 0; i < parts.Length; i++)
                {
                    string part = parts[i];
                    string translated = lookup("panel", part);
                    if (translated == part)
                    {
                        Match count = Regex.Match(part, @"\A(.+?) ×([0-9]+)\z");
                        if (count.Success)
                        {
                            string name = lookup("panel", count.Groups[1].Value);
                            if (name != count.Groups[1].Value && Clean(name))
                                translated = name + " ×" + count.Groups[2].Value;
                        }
                    }
                    if (translated == part) translated = MatchDisplay(part, lookup, false);
                    if (translated == part || !Clean(translated)) return null;
                    parts[i] = translated;
                }
                return string.Join(", ", parts);
            }
            Match suffix = Regex.Match(value, @"\A(.+?) ([0-9]+(?: / [0-9]+)?)\z");
            if (suffix.Success)
            {
                string name = lookup("panel", suffix.Groups[1].Value);
                if (name != suffix.Groups[1].Value && Clean(name))
                    return name + " " + suffix.Groups[2].Value;
            }
            return null;
        }

        private static string LookupFragment(string text, Func<string,string,string> lookup)
        {
            string direct = lookup("panel", text);
            if (direct != text && Clean(direct)) return direct;
            string leadKey = "\n" + text;
            string lead = lookup("panel", leadKey);
            if (lead != leadKey && lead.StartsWith("\n", StringComparison.Ordinal))
            {
                lead = lead.Substring(1);
                if (Clean(lead)) return lead;
            }
            return text;
        }

        private static string ResolveName(string name, Func<string,string,string> lookup)
        {
            if (!DynamicTextTranslator.HasHan(name)) return name;
            string direct = LookupFragment(name, lookup);
            if (direct != name) return direct;
            if (name.Contains(" "))
            {
                string[] words = name.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    string word = LookupFragment(words[i], lookup);
                    if (word == words[i] || !Clean(word)) return name;
                    words[i] = word;
                }
                return string.Join(" ", words);
            }
            string rendered = MatchDisplay(name, lookup, false);
            return rendered != name && Clean(rendered) ? rendered : name;
        }

        // Compose only from existing reviewed fragments (lookup, Terms, catalog literals).
        // Never invent a translation for an absent fragment; unresolved rows keep their source.
        private static string Fallback(string source, Func<string,string,string> lookup)
        {
            if (string.IsNullOrEmpty(source) || source.Contains("\n") || !DynamicTextTranslator.HasHan(source)) return source;
            if (Grades.TryGetValue(source, out var grade)) return grade;
            int colon = source.IndexOf('：');
            if (colon > 0 && colon <= 12 && colon + 1 < source.Length)
            {
                string label = source.Substring(0, colon + 1), body = source.Substring(colon + 1);
                string labelKo = lookup("panel", label);
                if (labelKo == label || !Clean(labelKo))
                {
                    string bare = source.Substring(0, colon);
                    string bareKo = DynamicTextTranslator.Token("panel", bare, lookup);
                    labelKo = bareKo != bare && Clean(bareKo) ? bareKo + "：" : null;
                }
                if (labelKo != null && !DynamicTextTranslator.HasHan(body)) return labelKo + body;
                if (labelKo != null)
                {
                    string bodyKo = lookup("panel", body);
                    if (bodyKo == body || !Clean(bodyKo)) bodyKo = ResolveComposite(body, lookup);
                    if (bodyKo == null || bodyKo == body || !Clean(bodyKo))
                    {
                        string rendered = MatchDisplay(body, lookup, true);
                        if (rendered != body && Clean(rendered)) bodyKo = rendered;
                    }
                    if (bodyKo == null || bodyKo == body || !Clean(bodyKo))
                    {
                        string token = DynamicTextTranslator.Token("panel", body, lookup);
                        if (token != body && Clean(token)) bodyKo = token;
                    }
                    if (bodyKo != null && bodyKo != body && Clean(bodyKo)) return labelKo + bodyKo;
                }
            }
            if (source.StartsWith("前往目标·", StringComparison.Ordinal))
            {
                const string marker = "前往目标·";
                string literal = lookup("panel", marker);
                string title = ResolveName(source.Substring(marker.Length), lookup);
                if (literal != marker && Clean(literal) && title != source.Substring(marker.Length) && Clean(title))
                    return literal + title;
            }
            foreach (string prefix in new[] { "经界门前往", "前往", "返回" })
            {
                if (!source.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string rest = source.Substring(prefix.Length);
                string prefixKo = lookup("panel", prefix);
                string restKo = lookup("panel", rest);
                if (restKo == rest) restKo = MatchDisplay(rest, lookup, false);
                if (prefixKo != prefix && Clean(prefixKo) && restKo != rest && Clean(restKo))
                    return prefixKo + (prefixKo.EndsWith(" ", StringComparison.Ordinal) ? "" : ": ") + restKo;
            }
            if (source.StartsWith("✓ ", StringComparison.Ordinal))
            {
                string name = ResolveName(source.Substring(2), lookup);
                if (name != source.Substring(2) && Clean(name)) return "✓ " + name;
            }
            if (source.EndsWith("（已离世）", StringComparison.Ordinal))
            {
                const string mark = "（已离世）";
                string suffix = lookup("panel", mark);
                string rawName = source.Substring(0, source.Length - mark.Length);
                string name = ResolveName(rawName, lookup);
                if (suffix != mark && Clean(suffix) && rawName.Length > 0)
                    return name + suffix;
            }
            // Unknown NPC names must not prevent translation of the role and stage.
            Match member = Regex.Match(source, @"\A([^·<>\r\n]+) · (弟子|长老|掌门)(?: · ([^·<>\r\n]+))?\z");
            if (member.Success)
            {
                // An action label such as 登记晋升 · 长老 is not an NPC name.
                string selector = ReviewedDisplay.Translate(source, lookup);
                if (selector != source) return selector;
                string role = lookup("panel", member.Groups[2].Value);
                string stage = member.Groups[3].Success ? ResolveName(member.Groups[3].Value, lookup) : "";
                if (Clean(role) && Clean(stage))
                    return ResolveName(member.Groups[1].Value, lookup) + " · " + role + (stage == "" ? "" : " · " + stage);
            }
            Match owed = Regex.Match(source, @"\A尚缺本宗声望 ([0-9]+) 点。\z");
            if (owed.Success)
            {
                string prefix = lookup("panel", "尚缺本宗声望 "), point = lookup("panel", "点。");
                if (prefix != "尚缺本宗声望 " && Clean(prefix) && point != "点。" && Clean(point))
                    return prefix + owed.Groups[1].Value + point;
            }
            const string launch = "选定目标后发兵，耗二十缕灵蕴";
            if (source.StartsWith(launch, StringComparison.Ordinal))
            {
                string prefix = lookup("panel", launch), rest = source.Substring(launch.Length);
                string suffix = LookupFragment(rest, lookup);
                if (prefix != launch && Clean(prefix) && suffix != rest && Clean(suffix)) return prefix + suffix;
            }
            var attack = Regex.Match(source, @"\A(.+?)进攻(.+?)，(.+?)(奉表臣服，每季纳贡。|收复山门，自立门户。)\z");
            if (attack.Success)
            {
                string a = ResolveName(attack.Groups[1].Value, lookup), b = ResolveName(attack.Groups[2].Value, lookup);
                string c = ResolveName(attack.Groups[3].Value, lookup), phrase = lookup("panel", attack.Groups[4].Value);
                string key = attack.Groups[4].Value;
                if (a != attack.Groups[1].Value && b != attack.Groups[2].Value && Clean(a) && Clean(b) &&
                    Clean(c) && c != attack.Groups[3].Value && phrase != key && Clean(phrase))
                    return KoreanParticles.AttackPrefix(a, b) + c + phrase;
            }
            if (source.StartsWith("先修至", StringComparison.Ordinal) && source.EndsWith("。", StringComparison.Ordinal))
            {
                string inner = source.Substring(3, source.Length - 4);
                string stage = DynamicTextTranslator.Token("panel", inner, lookup);
                if (Clean(stage) && (stage != inner || !DynamicTextTranslator.HasHan(inner)))
                    return "먼저 " + stage + "까지 수련하세요.";
            }
            if (source.Contains("。"))
            {
                var sentences = Regex.Matches(source, @"[^。]*。|[^。]+$");
                if (sentences.Count > 1)
                {
                    string joined = "";
                    bool ok = true;
                    foreach (Match match in sentences)
                    {
                        string segment = match.Value;
                        if (segment.Length == 0) continue;
                        string translated = LookupFragment(segment, lookup);
                        if (translated == segment)
                        {
                            string rendered = MatchDisplay(segment, lookup, false);
                            if (rendered != segment && Clean(rendered)) translated = rendered;
                        }
                        if (translated == segment)
                        {
                            string token = DynamicTextTranslator.Token("panel", segment, lookup);
                            if (token != segment && Clean(token.TrimEnd())) translated = token.TrimEnd();
                        }
                        if (translated == segment || !Clean(translated)) { ok = false; break; }
                        joined += (joined.Length == 0 ? "" : " ") + translated;
                    }
                    if (ok && joined.Length > 0) return joined;
                }
            }
            if (source.Contains(" → "))
            {
                string path = ResolveComposite(source, lookup);
                if (path != null && Clean(path)) return path;
            }
            if (source.Contains(" · "))
            {
                string[] parts = source.Split(new[] { " · " }, StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++)
                {
                    string part = parts[i];
                    string translated = ResolveName(part, lookup);
                    if (translated == part || !Clean(translated)) return source;
                    parts[i] = translated;
                }
                return string.Join(" · ", parts);
            }
            return source;
        }

        private static string Apply(List<Rule> candidates, string source, Func<string,string,string> lookup, bool nested)
        {
            foreach (var rule in candidates)
            {
                var match = rule.Match.Match(source);
                if (!match.Success) continue;
                var args = new object[rule.Slots.Length];
                for (int i = 0; i < args.Length; i++)
                {
                    string s = match.Groups[i + 1].Value;
                    string value = s;
                    if (rule.Slots[i] == '@' && DynamicTextTranslator.HasHan(s))
                    {
                        string found = lookup("panel", s);
                        if (found != s) value = found;
                        else value = ResolveComposite(s, lookup) ?? s;
                    }
                    else if (rule.Slots[i] == '~' && DynamicTextTranslator.HasHan(s) &&
                             (source.StartsWith("掌门：", StringComparison.Ordinal) ||
                              source.StartsWith("宗主：", StringComparison.Ordinal)))
                    {
                        string found = lookup("panel", s);
                        if (found != s) value = found;
                    }
                    if (i == 0 && s == "暂缺" && source.StartsWith("掌门：", StringComparison.Ordinal)) value = "공석";
                    if (rule.Slots[i] == '#' && DynamicTextTranslator.HasHan(value)) value = DynamicTextTranslator.Units(value);
                    if (rule.Slots[i] == '@' && Grades.TryGetValue(s, out string grade)) value = grade;
                    // CreatedArtRecipe.Preview combines two generated level descriptions.
                    if (nested && source.StartsWith("初成\n", StringComparison.Ordinal) &&
                        (s.StartsWith("第1层。", StringComparison.Ordinal) || s.StartsWith("第5层。", StringComparison.Ordinal)))
                        value = DynamicTextTranslator.Realm(s, lookup);
                    if (nested && i == 2 && source.StartsWith("创制《", StringComparison.Ordinal))
                    {
                        string[] costs = s.Split('、');
                        for (int j = 0; j < costs.Length; ++j)
                            costs[j] = MatchDisplay(costs[j].Replace("×", " ×"), lookup, false);
                        value = string.Join(", ", costs);
                    }
                    if (nested && i == 3 && source.StartsWith("将「", StringComparison.Ordinal))
                        value = MatchDisplay(s, lookup, false);
                    // Salary and shop confirmations embed ImmortalCurrency.Format, not a name.
                    if (nested && i == 0 && rule.Slots[i] == '@' && value == s &&
                        (source.StartsWith("领得俸禄 ", StringComparison.Ordinal) ||
                         source.EndsWith(" ×1。以灵石结算。", StringComparison.Ordinal)) &&
                        Regex.IsMatch(s, @"\A[0-9]+灵石\z"))
                        value = MatchDisplay(s, lookup, false);
                    // ApplyPill passes EffectText, not just a dictionary key.
                    if (nested && i == 1 && rule.Slots[i] == '@' && value == s &&
                        source.StartsWith("服用", StringComparison.Ordinal))
                        value = MatchDisplay(s, lookup, false);
                    args[i] = value;
                }
                string result;
                if (rule.Text.StartsWith("__ATTACK__", StringComparison.Ordinal))
                {
                    string outcome = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        rule.Text.Substring("__ATTACK__".Length), args);
                    string attacker = args[0] as string ?? args[0].ToString();
                    string defender = args[1] as string ?? args[1].ToString();
                    result = KoreanParticles.AttackPrefix(attacker, defender) + outcome;
                }
                else
                    result = string.Format(System.Globalization.CultureInfo.InvariantCulture, rule.Text, args);
                if (!DynamicTextTranslator.HasHan(result)) return result;
                // The user-chosen recipe name is an opaque user-name slot; keep the
                // reviewed template even when that single slot still contains Han.
                if (rule.Slots.IndexOf('~') >= 0 && (source.StartsWith("创制《", StringComparison.Ordinal) ||
                    source.StartsWith("已创制并领悟《", StringComparison.Ordinal) ||
                    source.StartsWith("为“", StringComparison.Ordinal) ||
                    source.StartsWith("掌门：", StringComparison.Ordinal))) return result;
                return source;
            }
            return source;
        }
    }
}
