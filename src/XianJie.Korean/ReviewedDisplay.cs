using System;
using System.Text.RegularExpressions;

namespace XianJie.Korean;

// Composes leak-prone display strings exclusively from already-reviewed
// fragments. Any missing fragment aborts composition, leaving the source for
// the audit queue; no new Korean wording is introduced here.
internal static class ReviewedDisplay
{
    private static bool Clean(string value) => !DynamicTextTranslator.HasHan(value);

    private static string Frag(Func<string, string, string> lookup, string source)
    {
        string ko = lookup("panel", source);
        return ko != source && Clean(ko) ? ko : null;
    }

    private static string Name(Func<string, string, string> lookup, string source)
    {
        if (string.IsNullOrEmpty(source) || !DynamicTextTranslator.HasHan(source)) return source;
        string ko = lookup("panel", source);
        if (ko != source && Clean(ko)) return ko;
        if (source.Contains("  ›  "))
        {
            string[] parts = source.Split(new[] { "  ›  " }, StringSplitOptions.None);
            for (int i = 0; i < parts.Length; i++)
            {
                string p = lookup("panel", parts[i]);
                if (p == parts[i] || !Clean(p)) return null;
                parts[i] = p;
            }
            return string.Join("  ›  ", parts);
        }
        return null;
    }

    private static string Actor(Func<string, string, string> lookup, string source)
    {
        string[] words = source.Split(' ');
        for (int i = 0; i < words.Length; i++)
        {
            if (!DynamicTextTranslator.HasHan(words[i])) continue;
            string p = lookup("panel", words[i]);
            if (p == words[i] || !Clean(p)) return null;
            words[i] = p;
        }
        return string.Join(" ", words);
    }

    private static string DotName(Func<string, string, string> lookup, string source)
    {
        if (source.Contains(" · "))
        {
            string[] parts = source.Split(new[] { " · " }, StringSplitOptions.None);
            for (int i = 0; i < parts.Length; i++)
            {
                string p = Name(lookup, parts[i]);
                if (p == null) return null;
                parts[i] = p;
            }
            return string.Join(" · ", parts);
        }
        return Name(lookup, source);
    }

    private static string WarpWhere(Func<string, string, string> lookup, string source)
    {
        Match node = Regex.Match(source, @"\A(.+?) · 节点([0-9]+)\z");
        if (node.Success)
        {
            string place = Name(lookup, node.Groups[1].Value);
            string marker = Frag(lookup, " · 节点");
            if (place != null && marker != null) return place + marker + node.Groups[2].Value;
        }
        Match world = Regex.Match(source, @"\A大地图节点([0-9]+)\z");
        if (world.Success)
        {
            string marker = Frag(lookup, "大地图节点");
            if (marker != null) return marker + " " + world.Groups[1].Value;
        }
        return Name(lookup, source);
    }

    internal static string Translate(string source, Func<string, string, string> lookup)
    {
        if (string.IsNullOrEmpty(source) || !DynamicTextTranslator.HasHan(source)) return source;
        string kopatch = lookup("__kopatch", source);
        if (kopatch != source && !DynamicTextTranslator.HasHan(kopatch)) return kopatch;

        // RealmWorldAbilityController.SetStatus receives ID-first rows from
        // BuildNpcMatchSummary. The payload contains names, never a lookup key.
        const string matches = "找到多个匹配 NPC，请输入数字 ID：";
        if (source.StartsWith(matches, StringComparison.Ordinal))
        {
            string prefix = Frag(lookup, matches);
            string payload = source.Substring(matches.Length);
            if (prefix != null && Regex.IsMatch(payload, @"\A[0-9]+ [^；\r\n]+(?:；[0-9]+ [^；\r\n]+)+(?:；另有[0-9]+名)?\z"))
            {
                string[] rows = payload.Split('；');
                for (int i = 0; i < rows.Length; i++)
                {
                    int space = rows[i].IndexOf(' ');
                    if (space < 0) rows[i] = DisplayPatterns.Render(rows[i], lookup);
                    else
                    {
                        string[] parts = rows[i].Substring(space + 1).Split('·');
                        for (int j = 0; j < parts.Length; j++) parts[j] = Name(lookup, parts[j]) ?? parts[j];
                        rows[i] = rows[i].Substring(0, space + 1) + string.Join("·", parts);
                    }
                }
                return prefix + string.Join("；", rows);
            }
        }
        Match decree = Regex.Match(source, @"\A道祖敕命已生效：NPC ([0-9]+) 的境界、寿元、战斗属性与悟道已更新。(?: 当前为([^。\r\n]+)。)?\z");
        if (decree.Success)
        {
            string head = Frag(lookup, "道祖敕命已生效：NPC ");
            string update = Frag(lookup, " 的境界、寿元、战斗属性与悟道已更新。");
            string current = Frag(lookup, " 当前为");
            string stage = Name(lookup, decree.Groups[2].Value);
            if (head != null && update != null && (!decree.Groups[2].Success || (current != null && stage != null)))
                return head + decree.Groups[1].Value + update + (decree.Groups[2].Success ? current + stage + "." : "");
        }

        // Auction invitation template (H:7150).
        Match auction = Regex.Match(source,
            @"\A道友见字如晤。(.+?)((?:每年|每隔[0-9]+年)，于[0-9]+月1日至28日开拍)。本届已备妥品目，恭候莅临。\n地点：(.+?)，请找(.+?)办理入场。\n入场费([0-9]+)灵石，可寄售三件物品，每届只能参加一次。以灵石竞价，按原版规则结算。附上本届品目，若已错过日期，请等候下一届通知。\z");
        if (auction.Success)
        {
            string n = Name(lookup, auction.Groups[1].Value);
            string schedule = DisplayPatterns.Render(auction.Groups[2].Value, lookup);
            string place = Name(lookup, auction.Groups[3].Value);
            string host = Name(lookup, auction.Groups[4].Value);
            string fee = DisplayPatterns.Render(auction.Groups[5].Value + "灵石", lookup);
            if (n != null && Clean(schedule) && place != null && host != null && Clean(fee))
            {
                string a = Frag(lookup, "道友见字如晤。");
                string b = Frag(lookup, "。本届已备妥品目，恭候莅临。\n地点：");
                string c = Frag(lookup, "，请找");
                string d = Frag(lookup, "办理入场。\n入场费");
                string e = Frag(lookup, "，可寄售三件物品，每届只能参加一次。以灵石竞价，按原版规则结算。附上本届品目，若已错过日期，请等候下一届通知。");
                if (a != null && b != null && c != null && d != null && e != null)
                    return a + n + schedule + b + place + c + host + d + fee + e;
            }
        }

        // Exception popups whose Chinese prefix is a reviewed panel fragment.
        string[] errorPrefixes =
        {
            "传送失败，已保留灵石并恢复位置：", "传送失败，已恢复原位置：",
            "写入NPC命格失败：", "复活NPC失败：", "时间法则写入游戏日期失败：",
            "空间法则传送失败：", "空间法则传送至无尽海域失败：",
            "空间法则进入NPC所在副本失败：", "空间法则进入NPC所在场景失败：",
            "纪元NPC世界重建失败，请读取操作前检查点：",
            "纪元重建失败，重新载入刚才的检查点即可恢复：",
            "读取NPC命格失败：", "跳过渡劫失败：", "飞升剧情启动失败："
        };
        foreach (string prefix in errorPrefixes)
        {
            if (!source.StartsWith(prefix, StringComparison.Ordinal)) continue;
            string tail = source.Substring(prefix.Length);
            string p = Frag(lookup, prefix);
            if (p != null && !DynamicTextTranslator.HasHan(tail)) return p + tail;
        }

        // Space law teleport (H:32154).
        Match warp = Regex.Match(source, @"\A空间法则已生效：瞬移至 (.+?) 所在的(.+?)。\z");
        if (warp.Success)
        {
            string who = Name(lookup, warp.Groups[1].Value);
            string where = WarpWhere(lookup, warp.Groups[2].Value);
            string a = Frag(lookup, "空间法则已生效：瞬移至 ");
            string b = Frag(lookup, " 所在的");
            if (who != null && where != null && a != null && b != null) return a + who + b + where + ".";
        }

        // Prefixed selector labels and sect/event compositions built from
        // reviewed literal fragments plus config name lookups.
        foreach (string prefix in new[] { "申请入门 · ", "进入考核 · ", "登记晋升 · " })
        {
            if (!source.StartsWith(prefix, StringComparison.Ordinal)) continue;
            string label = Frag(lookup, prefix);
            string rest = Name(lookup, source.Substring(prefix.Length));
            if (label != null && rest != null) return label + rest;
        }

        Match trade = Regex.Match(source, @"\A(.+?) · 万灵石交易\z");
        if (trade.Success)
        {
            string where = Name(lookup, trade.Groups[1].Value);
            string tail = Frag(lookup, " · 万灵石交易");
            if (where != null && tail != null) return where + tail;
        }

        Match guard = Regex.Match(source, @"\A(.+?)护阵长老\z");
        if (guard.Success)
        {
            string where = Name(lookup, guard.Groups[1].Value);
            string role = Frag(lookup, "护阵长老");
            if (where != null && role != null) return where + " " + role;
        }

        Match exam = Regex.Match(source, @"\A(.+?)考核·(.+)\z");
        if (exam.Success)
        {
            string who = Name(lookup, exam.Groups[1].Value);
            string mark = Frag(lookup, "考核·");
            string what = Name(lookup, exam.Groups[2].Value);
            if (who != null && mark != null && what != null) return who + " " + mark + what;
        }

        Match founded = Regex.Match(source, @"\A(.+?)已立宗。山门位于(.+?)。( ?)\z");
        if (founded.Success)
        {
            string who = Name(lookup, founded.Groups[1].Value);
            string middle = Frag(lookup, "已立宗。山门位于");
            string where = Name(lookup, founded.Groups[2].Value);
            if (who != null && middle != null && where != null)
                return who + middle + where + "." + founded.Groups[3].Value;
        }

        Match joined = Regex.Match(source, @"\A(.+?)已加入(.+?)，列为弟子。\z");
        if (joined.Success)
        {
            string who = Name(lookup, joined.Groups[1].Value);
            string verb = Frag(lookup, "已加入");
            string sect = Name(lookup, joined.Groups[2].Value);
            string tail = Frag(lookup, "，列为弟子。");
            if (who != null && verb != null && sect != null && tail != null)
                return who + verb + sect + tail;
        }

        Match promoted = Regex.Match(source, @"\A(.+?)升任(.+?)(外门弟子|内门弟子|亲传弟子|长老|大长老|太上长老|掌门|执事)。\z");
        if (promoted.Success)
        {
            string who = Name(lookup, promoted.Groups[1].Value);
            string verb = Frag(lookup, "升任");
            string sect = Name(lookup, promoted.Groups[2].Value);
            string rank = Frag(lookup, promoted.Groups[3].Value);
            if (who != null && verb != null && sect != null && rank != null)
                return who + verb + sect + rank + ".";
        }

        Match farewell = Regex.Match(source, @"\A(.+?)辞别(.+?)，离开师门。\z");
        if (farewell.Success)
        {
            string who = Name(lookup, farewell.Groups[1].Value);
            string verb = Frag(lookup, "辞别");
            string sect = Name(lookup, farewell.Groups[2].Value);
            string tail = Frag(lookup, "，离开师门。");
            if (who != null && verb != null && sect != null && tail != null)
                return who + verb + sect + tail;
        }

        Match need = Regex.Match(source, @"\A十品以上材料不足：需要灵韵([0-9]+)\z");
        if (need.Success)
        {
            string head = Frag(lookup, "十品以上材料不足：需要灵韵");
            if (head != null) return head + need.Groups[1].Value;
        }

        Match hunt = Regex.Match(source, @"\A击败 (.+?)，获得 ([0-9]+)(.+?)。当前积分：([0-9]+)。\z");
        if (hunt.Success)
        {
            string who = Name(lookup, hunt.Groups[1].Value);
            string a = Frag(lookup, "击败 ");
            string b = Frag(lookup, "，获得 ");
            string unit = Frag(lookup, hunt.Groups[3].Value);
            string c = Frag(lookup, "。当前积分：");
            if (who != null && a != null && b != null && unit != null && c != null)
                return a + who + b + hunt.Groups[2].Value + unit + c + hunt.Groups[4].Value + ".";
        }

        Match exchange = Regex.Match(source, @"\A兑换成功：(.+?) ×1，消耗 ([0-9]+)(.+?)。\z");
        if (exchange.Success)
        {
            string item = Name(lookup, exchange.Groups[1].Value);
            string a = Frag(lookup, "兑换成功：");
            string b = Frag(lookup, " ×1，消耗 ");
            string unit = Frag(lookup, exchange.Groups[3].Value);
            if (item != null && a != null && b != null && unit != null)
                return a + item + b + exchange.Groups[2].Value + unit + ".";
        }

        Match freight = Regex.Match(source, @"\A货物([0-9]+)\z");
        if (freight.Success)
        {
            string head = Frag(lookup, "货物");
            if (head != null) return head + freight.Groups[1].Value;
        }

        Match body = Regex.Match(source, @"\A仙体 ([0-9]+)/([0-9]+)(?:（损耗([0-9]+)）)?\z");
        if (body.Success)
        {
            string head = Frag(lookup, "仙体 ");
            string loss = body.Groups[3].Success ? Frag(lookup, "（损耗") : "";
            if (head != null && loss != null)
                return head + body.Groups[1].Value + "/" + body.Groups[2].Value +
                    (body.Groups[3].Success ? loss + body.Groups[3].Value + ")" : "");
        }

        Match every = Regex.Match(source, @"\A每隔([0-9]+)年\z");
        if (every.Success)
        {
            string a = Frag(lookup, "每隔"), b = Frag(lookup, "年");
            if (a != null && b != null) return a + every.Groups[1].Value + b;
        }

        Match worldNode = Regex.Match(source, @"\A大地图节点([0-9]+)\z");
        if (worldNode.Success)
        {
            string head = Frag(lookup, "大地图节点");
            if (head != null) return head + " " + worldNode.Groups[1].Value;
        }

        Match chapter = Regex.Match(source, @"\A(灵界|仙界)·第([0-9]+)章·(.+)\z");
        if (chapter.Success)
        {
            string realm = Frag(lookup, chapter.Groups[1].Value);
            string mark = Frag(lookup, "章·");
            string title = Name(lookup, chapter.Groups[3].Value);
            string numberWord = Frag(lookup, "第");
            if (realm != null && mark != null && title != null && numberWord != null)
                return realm + "·" + numberWord + chapter.Groups[2].Value + mark + title;
        }

        Match stageOnly = Regex.Match(source, @"\A(.+?)只能在自己的普通行动阶段使用。\z");
        if (stageOnly.Success)
        {
            string head = Name(lookup, stageOnly.Groups[1].Value);
            string tail = Frag(lookup, "只能在自己的普通行动阶段使用。");
            if (head != null && tail != null) return head + " " + tail;
        }

        Match qian = Regex.Match(source, @"\A千灵石 \+([0-9]+)。\z");
        if (qian.Success)
        {
            string head = Frag(lookup, "千灵石 +");
            if (head != null) return head + qian.Groups[1].Value + ".";
        }

        Match rate = Regex.Match(source, @"\A([0-9,]+)灵石/年\z");
        if (rate.Success)
        {
            string cur = Frag(lookup, "灵石"), per = Frag(lookup, "/年");
            if (cur != null && per != null) return rate.Groups[1].Value + cur + per;
        }
        Match perYear = Regex.Match(source, @"\A([0-9]+)/年\z");
        if (perYear.Success)
        {
            string per = Frag(lookup, "/年");
            if (per != null) return perYear.Groups[1].Value + per;
        }
        Match roleYear = Regex.Match(source, @"\A(.+?)/年\z");
        if (roleYear.Success)
        {
            string role = Name(lookup, roleYear.Groups[1].Value);
            string per = Frag(lookup, "/年");
            if (role != null && per != null) return role + per;
        }

        Match level = Regex.Match(source, @"\A(.+?)（([0-9]+)/5） · ([0-9]+)千灵石 / ([0-9]+)万灵石\z");
        if (level.Success)
        {
            string head = Name(lookup, level.Groups[1].Value);
            string levelBody = DisplayPatterns.Render("（" + level.Groups[2].Value + "/5） · " +
                level.Groups[3].Value + "千灵石 / " + level.Groups[4].Value + "万灵石", lookup);
            if (head != null && !DynamicTextTranslator.HasHan(levelBody)) return head + " " + levelBody;
        }

        Match favor = Regex.Match(source, @"\A(.+?) · 好感([0-9]+)\z");
        if (favor.Success)
        {
            string head = DotName(lookup, favor.Groups[1].Value);
            string mark = Frag(lookup, " · 好感");
            if (head != null && mark != null) return head + mark + favor.Groups[2].Value;
        }

        Match maintained = Regex.Match(source, @"\A(.+?)已养护至100耐久。\z");
        if (maintained.Success)
        {
            string who = Name(lookup, maintained.Groups[1].Value);
            string tail = Frag(lookup, "已养护至100耐久。");
            if (who != null && tail != null) return who + " " + tail;
        }

        Match occupied = Regex.Match(source, @"\A山门由(.+?)(占领)?\z");
        if (occupied.Success)
        {
            string who = Name(lookup, occupied.Groups[1].Value);
            string head = Frag(lookup, "山门由");
            string tail = occupied.Groups[2].Success ? Frag(lookup, "占领") : "";
            if (who != null && head != null && tail != null)
                return head + who + (occupied.Groups[2].Success ? " " + tail : "");
        }
        Match submits = Regex.Match(source, @"\A臣服于(.+)\z");
        if (submits.Success)
        {
            string who = Name(lookup, submits.Groups[1].Value);
            string head = Frag(lookup, "臣服于");
            if (who != null && head != null) return head + who;
        }

        Match lossPair = Regex.Match(source, @"\A([0-9.]+[亿万兆京]?)/([0-9.]+[亿万兆京]?)（损耗([0-9.]+[亿万兆京]?)）\z");
        if (lossPair.Success)
        {
            string mark = Frag(lookup, "（损耗");
            if (mark != null)
            {
                string Number(string value) => value.EndsWith("兆", StringComparison.Ordinal) ||
                    value.EndsWith("京", StringComparison.Ordinal)
                    ? value.Substring(0, value.Length - 1) + lookup("dll.literal", value.Substring(value.Length - 1))
                    : DynamicTextTranslator.Units(value);
                string pairA = Number(lossPair.Groups[1].Value);
                string pairB = Number(lossPair.Groups[2].Value);
                string pairC = Number(lossPair.Groups[3].Value);
                if (Clean(pairA + pairB + pairC))
                    return pairA + "/" + pairB + mark + pairC + ")";
            }
        }

        Match bind = Regex.Match(source, @"\A　绑定 ([0-9]+)\z");
        if (bind.Success)
        {
            string head = Frag(lookup, "　绑定 ");
            if (head != null) return head + bind.Groups[1].Value;
        }

        Match gain = Regex.Match(source, @"\A获得：([0-9]+)。\z");
        if (gain.Success)
        {
            string head = Frag(lookup, "获得：");
            if (head != null) return head + gain.Groups[1].Value + ".";
        }

        Match blocked = Regex.Match(source, @"\A(.+?)截住去路，主动向你出手！\z");
        if (blocked.Success)
        {
            string who = Name(lookup, blocked.Groups[1].Value);
            string tail = Frag(lookup, "截住去路，主动向你出手！");
            if (who != null && tail != null) return who + " " + tail;
        }

        Match promoteStart = Regex.Match(source, @"\A升任(.+?)(外门弟子|内门弟子|亲传弟子|长老|大长老|太上长老|掌门|执事)。\z");
        if (promoteStart.Success)
        {
            string verb = Frag(lookup, "升任");
            string sect = Name(lookup, promoteStart.Groups[1].Value);
            string rank = Frag(lookup, promoteStart.Groups[2].Value);
            if (verb != null && sect != null && rank != null)
                return verb + sect + rank + ".";
        }

        Match vitals = Regex.Match(source, @"\A仙体 ([0-9.万亿]+)/([0-9.万亿]+)\n气血 ([0-9.万亿]+)/([0-9.万亿]+)\z");
        if (vitals.Success)
        {
            string head = Frag(lookup, "仙体 "), tail = Frag(lookup, "\n气血 ");
            if (head != null && tail != null)
            {
                string a = DynamicTextTranslator.Units(vitals.Groups[1].Value);
                string b = DynamicTextTranslator.Units(vitals.Groups[2].Value);
                string c = DynamicTextTranslator.Units(vitals.Groups[3].Value);
                string d = DynamicTextTranslator.Units(vitals.Groups[4].Value);
                if (Clean(a + b + c + d))
                    return head + a + "/" + b + tail + c + "/" + d;
            }
        }

        Match flowHit = Regex.Match(source, @"\A按施法前(敌方|自身)【(.+?)】层数提高伤害，每层5%，最多25%；结算后叠加1层。上界神通叠层最高32层，不削减已有层数\z");
        if (flowHit.Success)
        {
            string a = Frag(lookup, "按施法前");
            string who = Frag(lookup, flowHit.Groups[1].Value);
            string flow = Name(lookup, flowHit.Groups[2].Value);
            string tail = Frag(lookup, "】层数提高伤害，每层5%，最多25%；结算后叠加1层。上界神通叠层最高32层，不削减已有层数");
            if (a != null && who != null && flow != null && tail != null)
                return a + who + "【" + flow + tail;
        }

        // Compact numeric units (X:15492), composed with the existing unit table.
        if (Regex.IsMatch(source, @"\A([0-9]+(?:\.[0-9]+)?)(亿|万)\z"))
        {
            string unit = DynamicTextTranslator.Token("panel", source, lookup);
            if (unit != source && Clean(unit)) return unit;
        }

        // Scene field "name · 节点N" (H:32089).
        Match node = Regex.Match(source, @"\A(.+?) · 节点([0-9]+)\z");
        if (node.Success)
        {
            string who = Name(lookup, node.Groups[1].Value);
            string a = Frag(lookup, " · 节点");
            if (who != null && a != null) return who + a + node.Groups[2].Value;
        }

        // "name · 议兵" (H:30733).
        Match war = Regex.Match(source, @"\A(.+?) · 议兵\z");
        if (war.Success)
        {
            string who = Name(lookup, war.Groups[1].Value);
            string a = Frag(lookup, " · 议兵");
            if (who != null && a != null) return who + a;
        }

        // "进入<洞府>" (H:25937).
        Match enter = Regex.Match(source, @"\A进入(.+)\z");
        if (enter.Success)
        {
            string where = Name(lookup, enter.Groups[1].Value);
            string a = Frag(lookup, "进入");
            if (where != null && a != null) return a + " " + where;
        }

        // Manual creation confirmation (X:1641): the user-chosen recipe name is
        // intentionally opaque; the rest is composed from reviewed fragments.
        Match recipe = Regex.Match(source,
            @"\A创制《(.+?)》并领悟一层？\n消耗灵石([0-9,]+)，以及(.+?)。\n方案创制后固定，仍需自行装备、闭关修炼。\z");
        if (recipe.Success)
        {
            string[] costs = recipe.Groups[3].Value.Split('、');
            for (int i = 0; i < costs.Length; i++)
            {
                Match c = Regex.Match(costs[i], @"\A(.+?)×([0-9]+)\z");
                if (c.Success)
                {
                    string item = Name(lookup, c.Groups[1].Value);
                    if (item == null) return source;
                    costs[i] = item + "×" + c.Groups[2].Value;
                }
                else
                {
                    string item = Name(lookup, costs[i]);
                    if (item == null) return source;
                    costs[i] = item;
                }
            }
            string a = Frag(lookup, "创制《");
            string b = Frag(lookup, "》并领悟一层？\n消耗灵石");
            string c1 = Frag(lookup, "，以及");
            string d = Frag(lookup, "。\n方案创制后固定，仍需自行装备、闭关修炼。");
            if (a != null && b != null && c1 != null && d != null)
                return a + recipe.Groups[1].Value + b + recipe.Groups[2].Value + c1 +
                    string.Join("、", costs) + d;
        }

        string journalEvent = JournalEvent(source, lookup);
        return journalEvent ?? source;
    }

    internal static string JournalEvent(string text, Func<string, string, string> lookup)
    {
        if (string.IsNullOrEmpty(text) || !DynamicTextTranslator.HasHan(text)) return null;

        Match death = Regex.Match(text, @"\A(.+?)（(.+?)）辞世。\z");
        if (death.Success)
        {
            string who = Actor(lookup, death.Groups[1].Value);
            string stage = Frag(lookup, death.Groups[2].Value);
            string suffix = Frag(lookup, "辞世。");
            if (who != null && stage != null && suffix != null)
                return who + "（" + stage + "）" + suffix;
        }

        Match pledge = Regex.Match(text, @"\A(.+?)拜入(.+?)，列为外门弟子。\z");
        if (pledge.Success)
        {
            string who = Actor(lookup, pledge.Groups[1].Value);
            string sect = Name(lookup, pledge.Groups[2].Value);
            string a = Frag(lookup, "拜入");
            string b = Frag(lookup, "，列为外门弟子。");
            if (who != null && sect != null && a != null && b != null) return who + a + sect + b;
        }

        Match farewell = Regex.Match(text, @"\A(.+?)辞别(.+?)，离开师门。\z");
        if (farewell.Success)
        {
            string who = Actor(lookup, farewell.Groups[1].Value);
            string sect = Name(lookup, farewell.Groups[2].Value);
            string a = Frag(lookup, "辞别");
            string b = Frag(lookup, "，离开师门。");
            if (who != null && sect != null && a != null && b != null) return who + a + sect + b;
        }

        Match seal = Regex.Match(text, @"\A(.+?)受(.+?)护山印，升任太上长老。\z");
        if (seal.Success)
        {
            string who = Actor(lookup, seal.Groups[1].Value);
            string sect = Name(lookup, seal.Groups[2].Value);
            string a = Frag(lookup, "受");
            string b = Frag(lookup, "护山印，升任太上长老。");
            if (who != null && sect != null && a != null && b != null) return who + a + sect + b;
        }

        Match promote = Regex.Match(text, @"\A(.+?)升任(.+?)(外门弟子|内门弟子|亲传弟子|长老|大长老|太上长老|掌门|执事)。\z");
        if (promote.Success)
        {
            string who = Actor(lookup, promote.Groups[1].Value);
            string sect = Name(lookup, promote.Groups[2].Value);
            string rank = Frag(lookup, promote.Groups[3].Value);
            string a = Frag(lookup, "升任");
            if (who != null && sect != null && rank != null && a != null) return who + a + sect + rank + ".";
        }

        Match found = Regex.Match(text, @"\A(.+?)在(.+?)开宗立派，号(.+?)，自任宗主。\z");
        if (found.Success)
        {
            string who = Actor(lookup, found.Groups[1].Value);
            string node = Name(lookup, found.Groups[2].Value);
            string sect = Name(lookup, found.Groups[3].Value);
            string a = Frag(lookup, "在");
            string b = Frag(lookup, "开宗立派，号");
            string c = Frag(lookup, "，自任宗主。");
            if (who != null && node != null && sect != null && a != null && b != null && c != null)
                return who + a + node + b + sect + c;
        }

        Match joinSimple = Regex.Match(text, @"\A(.+?)拜入(.+?)。\z");
        if (joinSimple.Success)
        {
            string who = Actor(lookup, joinSimple.Groups[1].Value);
            string sect = Name(lookup, joinSimple.Groups[2].Value);
            string a = Frag(lookup, "拜入");
            if (who != null && sect != null && a != null) return who + a + sect + ".";
        }
        return null;
    }
}
