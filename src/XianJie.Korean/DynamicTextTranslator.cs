using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace XianJie.Korean
{
    // For display arguments with known provenance only. Never use on an arbitrary tree or saved name.
    internal static class DynamicTextTranslator
    {
        private static readonly Dictionary<string, string> Terms = new Dictionary<string, string>
        {
            ["攻城魔兽"]="공성 마수", ["通报巡守并护送路人"]="순찰대에 알리고 행인 호송",
            ["以境界威压镇退"]="경지의 위압으로 격퇴",
            ["主线"]="주선", ["支线"]="지선", ["仙界委托"]="선계 의뢰", ["仙路长明"]="선로장명",
            ["听岚客栈大堂重新择宗"]="청람객잔 대청에서 종문 다시 선택", ["确认备战，守住东门。"]="전투 준비를 마치고 동문을 지키세요.",
            ["回城向沈青禾复命。"]="성으로 돌아가 심청화에게 보고하세요.", ["返回山门核验入门记录。"]="산문으로 돌아가 입문 기록을 확인하세요.",
            ["返回山门向执事复命。"]="산문으로 돌아가 집사에게 보고하세요.", ["从灵界登仙阵前往太初仙域。"]="영계 등선진에서 태초선역으로 이동하세요.",
            ["当前目标"]="현재 목표", ["需交付万灵石"]="필요 만영석", ["结局"]="결말",
            ["地点"]="장소", ["目标"]="목표", ["已到访"]="방문 완료", ["前往"]="이동", ["已击败"]="처치 완료",
            ["击败"]="처치", ["万灵石"]="만영석", ["交付丹药"]="단약 전달", ["交付"]="전달",
            ["询问委托"]="의뢰 문의", ["告示"]="게시판", ["拜访道友"]="도우 방문", ["委托"]="의뢰",
            ["所择宗门"]="선택한 종문", ["进场自动触发，取消后重进或点告示续办。"]="입장하면 자동으로 시작합니다. 취소했다면 다시 입장하거나 게시판에서 이어가세요.",
            ["境界"]="경지", ["年龄"]="나이", ["寿元"]="수명", ["灵体上限"]="영체 상한", ["仙体上限"]="선체 상한",
            ["气血上限"]="기혈 상한", ["资质"]="자질", ["悟性"]="오성", ["遁速"]="둔속", ["神识"]="신식",
            ["行动"]="행동", ["状态"]="상태", ["好感"]="호감", ["关系"]="관계", ["性格"]="성격",
            ["身份"]="신분", ["标签"]="태그", ["种族"]="종족", ["性别"]="성별", ["灵根"]="영근",
            ["鬼"]="귀", ["魔"]="마", ["妖"]="요", ["人"]="인간", ["未知"]="불명", ["女"]="여", ["男"]="남",
            ["灵石"]="영석", ["金"]="금", ["木"]="목", ["水"]="수", ["火"]="화", ["土"]="토", ["剑"]="검", ["任意"]="모든",
            ["正常"]="정상", ["相识"]="안면이 있는 사이", ["正道"]="정도", ["邪道"]="사도", ["散修"]="산수",
            ["驻地"]="주둔지", ["驻地道友"]="주둔지 도우", ["驻地 도우"]="주둔지 도우", ["驻地도우"]="주둔지 도우",
            ["修士"]="수사", ["引灵使"]="인령사", ["道侣"]="도려", ["结义"]="의형제", ["师父"]="사부", ["徒弟"]="제자",
            ["引路与城中联络"]="길 안내 및 성내 연락", ["主持拍卖"]="경매 진행", ["照看商铺"]="상점 관리",
            ["不限时"]="기한 없음", ["已完成"]="완료", ["任务进度"]="임무 진행도", ["任务描述"]="임무 설명",
            ["剩余时间"]="남은 시간", ["传闻时间"]="소문 기한", ["传闻描述"]="소문 설명", ["事件状态"]="사건 상태",
            ["返回宁州"]="영주로 돌아가기", ["界环阵槽"]="계환진 홈", ["静修处"]="정수처",
            ["所需境界"]="필요 경지", ["需要境界"]="필요 경지", ["消耗"]="소모", ["已领悟"]="이미 깨달음",
            ["功法"]="공법", ["神通"]="신통", ["是否领悟？"]="깨닫겠습니까?", ["敌方"]="적", ["自身"]="자신",
            ["尘"]="진", ["灼烧"]="작열", ["中毒"]="중독", ["凝神"]="응신", ["葵水"]="계수", ["剑气"]="검기",
            ["聚气"]="취기", ["霜冻"]="빙결", ["蓄力"]="축력"
        };

        private static readonly Regex Parts = new Regex(
            @"(</?(?:b|i|color|size|material)(?:=[^<>]*)?>|\r?\n| {2,}| · | → | / |[：:（）()·；])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex Chapter = new Regex(
            @"^主线 *· *(?:([^·]+?) *· *)?第([0-9零〇一二三四五六七八九十百千两]+)章 *· *(.+)$");
        private static readonly Regex Han = new Regex(@"[\u3400-\u9fff]");
        private static readonly Regex Unit = new Regex(@"(?<=[0-9亿万억만])[亿万年月层阶日]");
        internal static string ElementArray(string value, Func<string,string,string> lookup)
        {
            if (string.IsNullOrEmpty(value)) return value;
            var parts = new System.Collections.Generic.List<string>();
            foreach (char c in value)
            {
                if ("金木水火土剑".IndexOf(c) < 0) return value;
                string translated = Token("panel", c.ToString(), lookup);
                if (translated == c.ToString() || HasHan(translated)) return value;
                parts.Add(translated);
            }
            return string.Concat(parts);
        }

        internal static string Token(string context, string s, Func<string,string,string> lookup)
        {
            if (string.IsNullOrEmpty(s) || !Han.IsMatch(s)) return s;
            string ko = lookup(context, s);
            if (ko != s) return ko;
            if (Terms.TryGetValue(s, out ko)) return ko;
            if (Regex.IsMatch(s, @"^\d+灵石。是否领悟？$"))
                return s.Substring(0, s.IndexOf('灵')) + " " + Token(context, "灵石", lookup) + ". " + Token(context, "是否领悟？", lookup);
            if (s.StartsWith("先修至", StringComparison.Ordinal))
            {
                int end = s.IndexOf('。');
                if (end > 3)
                {
                    string rest = s.Substring(end + 1);
                    string tail = rest.Length == 0 ? "" : lookup(context, rest);
                    if (rest.Length > 0 && tail == rest) tail = DisplayPatterns.Render(rest, lookup);
                    if (rest.Length == 0 || (tail != rest && !HasHan(tail)))
                        return "먼저 " + Token(context, s.Substring(3, end - 3), lookup) + "까지 수련하세요." +
                            (tail.Length > 0 ? " " + tail : "");
                }
            }
            if (Regex.IsMatch(s, @"^交付万灵石 \d+$")) return "만영석 전달 " + s.Substring(6);
            if (s.EndsWith("上限", StringComparison.Ordinal) && s.Length > 2)
            {
                string stat = s.Substring(0, s.Length - 2);
                string translated = lookup(context, stat);
                if (stat != translated) return translated + " 상한";
            }
            if (Regex.IsMatch(s, @"^[金木水火土]\d+$"))
                return Token(context, s.Substring(0, 1), lookup) + s.Substring(1);
            return Unit.Replace(s, m => "억만년월층단일"["亿万年月层阶日".IndexOf(m.Value[0])].ToString());
        }

        private const string ProgressMark = "\n查证进度 ";

        // Step text the mod publishes as «标题\n场景路径\n目标：…\n境界：…\n查证进度 0/2\n· …». Labels
        // come from the reviewed story.choice rows and findings from story.info; a missing row keeps
        // the whole original block instead of composing new Korean from the pieces.
        private static string Progress(string source, Func<string,string,string> lookup)
        {
            int at = source.IndexOf(ProgressMark, StringComparison.Ordinal);
            string head = Compose("task", source.Substring(0, at), lookup);
            string mark = lookup("dll.literal", ProgressMark);
            if (HasHan(head) || mark == ProgressMark) return null;
            string[] rows = source.Substring(at + ProgressMark.Length).Split('\n');
            if (!Regex.IsMatch(rows[0], @"\A[0-9]+/[0-9]+\z")) return null;
            for (int i = 1; i < rows.Length; i++)
            {
                bool done = rows[i].StartsWith("✓ ", StringComparison.Ordinal);
                if (!done && !rows[i].StartsWith("· ", StringComparison.Ordinal)) return null;
                int colon = done ? rows[i].IndexOf('：') : rows[i].Length;
                if (colon < 3) return null;
                string label = lookup("story.choice", rows[i].Substring(2, colon - 2));
                if (HasHan(label) || label.Length == 0 || label == rows[i].Substring(2, colon - 2)) return null;
                if (!done)
                {
                    rows[i] = "· " + label;
                    continue;
                }
                string finding = lookup("story.info", rows[i].Substring(colon + 1));
                if (HasHan(finding) || finding.Length == 0 || finding == rows[i].Substring(colon + 1)) return null;
                rows[i] = "✓ " + label + ": " + finding;
            }
            return head + mark + string.Join("\n", rows);
        }

        internal static bool HasHan(string value) => !string.IsNullOrEmpty(value) && Han.IsMatch(value);

        internal static string Units(string value) =>
            Unit.Replace(value, m => "억만년월층단일"["亿万年月层阶日".IndexOf(m.Value[0])].ToString());

        internal static string Format(string context, string source, Func<string,string,string> lookup)
        {
            if (!HasHan(source)) return source;
            string result = Compose(context, source, lookup);
            if (!HasHan(result)) return result;
            if (context == "story.choice" && result != source &&
                Regex.IsMatch(source, @"\A[^·<>\r\n]+(?:（已离世）| · (?:弟子|长老|掌门) · [^·<>\r\n]+)\z"))
                return result;
            // The mod's own ProcessMonth / ChooseHome / TryInvite messages can also
            // reach UIPopTip after the mod caller has already localized the suffix.
            if (context == "journal.reward" && result != source &&
                (source.Contains("十年开山，已有") || source.Contains("已立宗。山门位于") ||
                 source.EndsWith("，列为弟子。", StringComparison.Ordinal))) return result;
            if (context == "npc.card")
            {
                string cardRendered = DisplayPatterns.Render(source, lookup);
                if (cardRendered != source && !HasHan(cardRendered)) return cardRendered;
            }
            // Commit complete translated rows, not speculative substitutions inside a row.
            if (source.Contains("\n") && (context == "story.choice" || context == "panel" || context == "task") &&
                !Regex.IsMatch(source, @"\A[\u3400-\u9fff](?:\n[\u3400-\u9fff])+\z"))
                return DisplayPatterns.Lines(source, lookup);
            return source;
        }

        private static string Compose(string context, string source, Func<string,string,string> lookup)
        {
            // ImmortalInvestigations.Progress appends the investigation block to the step text
            // (XianTi.HeTi.decompiled.cs:14265): «\n查证进度 N/M\n» and then one line per item,
            // «· 라벨» until its evidence is found and «✓ 라벨：결과» afterwards. The detail window
            // and the tracker read the same registered step text, so one rule covers both.
            if (context == "task" && source.IndexOf(ProgressMark, StringComparison.Ordinal) > 0)
            {
                string block = Progress(source, lookup);
                if (block != null) return block;
            }
            if (context == "journal.rank")
            {
                string ranked = Regex.Replace(source, @"\A([^\r\n]+) · 第([0-9]+)名\z", "$1 · $2위");
                if (ranked != source) return ranked;
                return DisplayPatterns.Render(source, lookup);
            }
            if (context == "journal.reward")
            {
                string exactReward = lookup(context, source);
                if (exactReward != source) return exactReward;
                // UIPopTip.CreateTipObject has already assembled the final message.
                if (source == "获得一条新的传闻") return lookup("panel", source);
                if (source.StartsWith("下一步：", StringComparison.Ordinal)) return DisplayPatterns.Render(source, lookup);
                if (source.StartsWith("初始化怪物背包出现问题，检查怪物ID:", StringComparison.Ordinal) ||
                    source.StartsWith("没有仓库数据:", StringComparison.Ordinal) ||
                    source.StartsWith("你在", StringComparison.Ordinal) || source.StartsWith("兑换了", StringComparison.Ordinal) ||
                    source.StartsWith("群仙录送达 ", StringComparison.Ordinal) || source.EndsWith("</color>任务已开启", StringComparison.Ordinal))
                    return DisplayPatterns.Render(source, lookup);
                Match limit = Regex.Match(source, @"\A(神识大于|生命值)([0-9]+(?:\.[0-9]+)?)(%以下才能使用|才能使用)\z");
                if (limit.Success)
                {
                    string key = limit.Groups[1].Value + "{0}" + limit.Groups[3].Value;
                    string display = lookup("panel", key);
                    if (display != key) return display.Replace("{0}", limit.Groups[2].Value);
                }
                string rewardRendered = DisplayPatterns.Render(source, lookup);
                if (rewardRendered != source) return rewardRendered;
                return Regex.Replace(source, @"\A群仙录 x ([0-9]+) 획득\z", "군선록 x $1 획득");
            }
            // Already-paged journal text from the base dialogue renderer. Keep page counters
            // and the entire objective together, never translate arbitrary inline fragments.
            if (context == "panel" && source.StartsWith("선로장명（", StringComparison.Ordinal))
            {
                Match page = Regex.Match(source, @"\A(선로장명（[0-9]+/[0-9]+）)\n所需境界：([^\n]+)\n查证进度 ([0-9]+/[0-9]+)\n· ([^\n]+)\z");
                if (page.Success)
                    return page.Groups[1].Value + "\n필요 경지: " + lookup("HighRealmBeasts.realmName", page.Groups[2].Value) +
                        "\n검증 진행도 " + page.Groups[3].Value + "\n· " + lookup("story.info", page.Groups[4].Value);
            }
            const string back = "  （离开：返回上层）";
            if (context == "panel" && source.EndsWith(back, StringComparison.Ordinal))
            {
                string[] path = source.Substring(0, source.Length - back.Length)
                    .Split(new[] { "  ›  " }, StringSplitOptions.None);
                for (int i = 0; i < path.Length; i++)
                    path[i] = lookup(i == 0 ? "ImmortalWorld.name" : "ImmortalLocalMaps.name", path[i]);
                return string.Join("  ›  ", path) + "  (나가기: 상위 지역으로)";
            }
            // ImmortalNativeWorld builds one vertical TextMesh, not a list of independent labels.
            if (context == "panel" && Regex.IsMatch(source, @"\A[\u3400-\u9fff](?:\n[\u3400-\u9fff])+\z"))
            {
                string name = source.Replace("\n", "");
                string translated = lookup("ImmortalWorld.name", name);
                return translated == name ? source : string.Join("\n", translated.ToCharArray());
            }
            if (context == "panel")
            {
                // Press.Draw: date and section are joined after the publisher creates the book.
                Match header = Regex.Match(source, @"\A([0-9]+)年([0-9]+)月刊    ·    (两界纪事|破境录|仙门风云|高人行踪|坊市货讯|故人录|万仙榜)\z");
                if (header.Success)
                    return header.Groups[1].Value + "년 " + header.Groups[2].Value + "월호    ·    " +
                        lookup("journal.label", header.Groups[3].Value);
                Match saved = Regex.Match(source, @"\A藏报  ([0-9]+)  卷\z");
                if (saved.Success) return "보관 중인 소식지 " + saved.Groups[1].Value + "권";
                Match next = Regex.Match(source, @"\A下期送达  ([0-9]+)年([0-9]+)月\z");
                if (next.Success) return "다음 호 배달: " + next.Groups[1].Value + "년 " + next.Groups[2].Value + "월";
            }
            if (context == "panel" && source.StartsWith("道友的名帖", StringComparison.Ordinal))
            {
                Match issue = Regex.Match(source, @"\A(道友的名帖还在册上。下回送报是)([0-9]+)年([0-9]+)月(，便是闭关百年，也少不了一卷。)\z");
                if (issue.Success)
                    return lookup(context, issue.Groups[1].Value) + issue.Groups[2].Value + "년 " +
                        issue.Groups[3].Value + "월" + lookup(context, issue.Groups[4].Value);
            }
            if (context == "story.choice")
            {
                string T(string key) => Token(context, key, lookup);
                Match battle = Regex.Match(source, @"\A迎战([^（）]+)（([^（）]+)） · 胜得千灵石([0-9]+)\z");
                if (battle.Success)
                    return T(battle.Groups[1].Value) + " 상대하기(" + T(battle.Groups[2].Value) +
                        ") · 승리 시 천영석 " + battle.Groups[3].Value + "개";
                Match job = Regex.Match(source, @"\A([^·\r\n]+) · (?:([0-9]+)日 · )?(?:万灵石([0-9]+) → )?千灵石([0-9]+)\z");
                if (job.Success)
                    return T(job.Groups[1].Value) + " · " +
                        (job.Groups[2].Success ? job.Groups[2].Value + "일 · " : "") +
                        (job.Groups[3].Success ? "만영석 " + job.Groups[3].Value + "개 → " : "") +
                        "천영석 " + job.Groups[4].Value + "개";
            }
            if (string.IsNullOrEmpty(source) || !Han.IsMatch(source)) return source;
            string full = lookup(context, source);
            if (full != source) return full;
            if (context == "panel" || context == "story.choice" || context == "task")
            {
                string rendered = DisplayPatterns.Render(source, lookup);
                if (rendered != source) return rendered;
            }
            if (context == "story.choice" && source.Contains("\n")) return DisplayPatterns.Lines(source, lookup);
            var lines = source.Split('\n');
            for (int i = 0; i < lines.Length; ++i)
            {
                string line = lines[i];
                string exact = lookup(context, line);
                if (exact != line) { lines[i] = exact; continue; }
                if (lines.Length > 1 && context == "panel")
                {
                    string rendered = DisplayPatterns.Render(line, lookup);
                    if (rendered != line) { lines[i] = rendered; continue; }
                }
                // ImmortalNativeTasks.Register prefixes the intact chapter title (including ·).
                const string campaign = "支线·仙路长明·";
                if (context == "task" && line.StartsWith(campaign, StringComparison.Ordinal))
                {
                    string key = line.Substring(campaign.Length);
                    string title = lookup(context, key);
                    if (title != key && !HasHan(title))
                    {
                        lines[i] = Token(context, "支线", lookup) + " · " + Token(context, "仙路长明", lookup) +
                            " · " + title.Replace("·", " · ");
                        continue;
                    }
                }
                var chapter = context == "task" ? Chapter.Match(line) : Match.Empty;
                if (chapter.Success)
                {
                    string realm = chapter.Groups[1].Value;
                    string number = chapter.Groups[2].Value;
                    string name = chapter.Groups[3].Value;
                    string key = "第" + number + "章·" + name;
                    string title = lookup(context, key);
                    if (title == key)
                    {
                        string digits = Regex.Replace(number, "[^0-9]", m =>
                            "영영일이삼사오육칠팔구십백천이"["零〇一二三四五六七八九十百千两".IndexOf(m.Value[0])].ToString());
                        title = "제" + digits + "장 · " + Token(context, name, lookup);
                    }
                    else title = title.Replace("·", " · ");
                    lines[i] = Token(context, "主线", lookup) + " · " +
                        (realm.Length == 0 ? "" : Token(context, realm, lookup) + " · ") + title;
                    continue;
                }
                var parts = Parts.Split(line);
                for (int j = 0; j < parts.Length; j += 2)
                {
                    string value = parts[j].Trim();
                    if (value.Length == 0) continue;
                    string translated = Token(context, value, lookup);
                    if (translated != value) parts[j] = parts[j].Replace(value, translated);
                }
                lines[i] = string.Concat(parts);
            }
            return string.Join("\n", lines);
        }

        internal static string Show(string context, string source)
        {
            if (string.IsNullOrEmpty(source) || !Han.IsMatch(source)) return source;
            try { return Format(context, source, Plugin.Show); }
            catch (Exception) { return source; }
        }

        // RealmTechniqueTable.Apply{Technique,Ability}Level: translate only published descriptions.
        // Preserve the actual numbers (including the mod's own rounding and compact notation).
        internal static string Realm(string source, Func<string,string,string> lookup)
        {
            const string context = "RealmTechniques.description";
            string T(string s) => Token(context, s, lookup);
            string full = lookup(context, source);
            if (full != source) return full;
            if (!Regex.IsMatch(source, @"^第[1-5]层。")) return Format(context, source, lookup);
            string result = Regex.Replace(source, @"^第([1-5])层。", "$1층. ");
            result = Regex.Replace(result, @"主修修炼速度：(\d+)/月。装备后", "주 수련 속도: 월 $1. 장착 시 ");
            result = Regex.Replace(result, @"受到的伤害降低(\d+)%", "받는 피해 $1% 감소");
            result = Regex.Replace(result, @"高阶神通伤害提高(\d+)%", "고위 신통 피해 $1% 증가");
            result = Regex.Replace(result, @"高阶神通气血与仙体回复提高(\d+)%", "고위 신통의 기혈 및 선체 회복량 $1% 증가");
            result = Regex.Replace(result, @"施展有灵气消耗的(任意|[金木水火土剑]系)神通后，(敌方|自身)获得【([^】]+)】×(\d+)（本功法最多补至(\d+)层；同状态功法取最高值；原版神通同样生效）",
                m => "영기를 소모하는 " + (m.Groups[1].Value == "任意" ? T("任意") : T(m.Groups[1].Value.Substring(0,1)) + "계") +
                     " 신통 시전 후 " + T(m.Groups[2].Value) + "에게 【" + T(m.Groups[3].Value) + "】×" +
                     m.Groups[4].Value + " 부여(최대 " + m.Groups[5].Value + "층까지 보충, 같은 상태는 가장 높은 효과만 적용, 본편 신통에도 적용)");
            result = Regex.Replace(result, @"造成([^；。]+)点高阶伤害", "고위 피해 $1 부여");
            result = Regex.Replace(result, @"恢复([^；。]+)点(气血|仙体)", m =>
                (m.Groups[2].Value == "气血" ? "기혈 " : "선체 ") + m.Groups[1].Value + " 회복");
            result = Regex.Replace(result, @"按施法前(敌方|自身)【([^】]+)】层数提高伤害，每层5%，最多25%；结算后叠加1层。上界神通叠层最高32层，不削减已有层数",
                m => "시전 전 " + T(m.Groups[1].Value) + "의 【" + T(m.Groups[2].Value) +
                     "】 층당 피해 5% 증가(최대 25%). 정산 후 1층 추가. 상계 신통은 최대 32층까지 중첩되며 기존 중첩은 감소하지 않음");
            result = Regex.Replace(result, @"消耗(\d+)点([金木水火土])灵气。", m => T(m.Groups[2].Value) + " 영기 " + m.Groups[1].Value + " 소모.");
            result = result.Replace("每回合限用一次。", " 매 턴 1회만 사용 가능.")
                .Replace("同类功法加成取最高值。", "같은 종류의 공법은 가장 높은 보너스만 적용.").Replace("；", "; ").Replace("。", ". ");
            result = Unit.Replace(result, m => "억만년월층단일"["亿万年月层阶日".IndexOf(m.Value[0])].ToString());
            return HasHan(result) ? source : result;
        }
    }
}
