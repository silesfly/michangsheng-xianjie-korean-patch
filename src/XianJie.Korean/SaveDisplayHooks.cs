using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace XianJie.Korean
{
    internal static class SaveDisplayHooks
    {
        private static readonly string[] Realms =
            { "연허", "합체", "대승", "진선", "금선", "태을", "대라", "도조", "혼돈도조" };
        private static readonly string[] Phases = { "초기", "중기", "후기" };
        private static string[] original;
        private static FieldInfo levelText, hasSave;

        internal static void Install(PresentationHooks hooks)
        {
            var self = typeof(SaveDisplayHooks);
            original = (string[])AccessTools.Field(hooks.Core("PostHuaShenRealmApi"), "StageNames").GetValue(null);
            if (original.Length != 28) throw new InvalidOperationException("Unexpected realm table");
            var slot = hooks.Runtime.Game.GetType("SaveSlotData", true);
            levelText = slot.GetField("AvatarLevelText");
            hasSave = slot.GetField("HasSave");
            if (levelText?.FieldType != typeof(string) || hasSave?.FieldType != typeof(bool))
                throw new MissingFieldException("Slot label");
            // The core postfix on this original calls ApplyDisplayName internally. Ordering a
            // patch on that helper relative to a patch on a different method has no effect.
            hooks.Patch(hooks.Runtime.Game.GetType("YSNewSaveSystem", true),
                        "SaveSlotData GetAvatarSaveData(Int32,Int32)", self,
                        postfix: nameof(Slot), after: Compatibility.CoreId);
            hooks.Patch(hooks.Core("AvatarSelectionRealmNameUpdater"), "Void RefreshIfNeeded()", self,
                        transpiler: nameof(AvatarLabel));
            var press = hooks.World("QunXianLu.Press");
            hooks.Patch(press, "Void Draw()", self, transpiler: nameof(Draw));
            hooks.Patch(press, "Void Label(String,Single,Single,Single,Single,Int32,Color,Action,Boolean)",
                        self, prefix: nameof(Label));
        }

        private static string Stage(string text)
        {
            int stage = Array.IndexOf(original, text);
            if (stage < 1 || stage > 27) return text;
            int i = stage - 1;
            return Realms[i / 3] + " " + Phases[i % 3];
        }

        private static void Slot(object __result)
        {
            if (__result == null || !(bool)hasSave.GetValue(__result)) return;
            var raw = (string)levelText.GetValue(__result);
            var display = Stage(raw);
            if (display != raw) levelText.SetValue(__result, display);
        }

        // The original 0.4s throttle, UpdatedCells, chosen slot and empty-cell tests run untouched.
        private static IEnumerable<CodeInstruction> AvatarLabel(IEnumerable<CodeInstruction> instructions)
        {
            int edits = 0;
            foreach (var code in instructions)
            {
                yield return code;
                if (code.operand is MethodInfo m && m.Name == "GetStageDisplayName" &&
                    m.DeclaringType.Name == "PostHuaShenRealmApi")
                {
                    yield return CodeInstruction.Call(typeof(SaveDisplayHooks), nameof(Stage));
                    edits++;
                }
            }
            if (edits != 1) throw new InvalidOperationException("Avatar label callsite drift");
        }

        private static string JournalBody(string body)
        {
            try { return LocalizeJournal(body, Plugin.Show); }
            catch (Exception) { return body; }
        }

        // Journal.Print is persisted in Books. Reconstruct the reviewed report key only
        // in Press.Draw's local copy, before its 32-character pagination.
        internal static string LocalizeJournal(string body, Func<string,string,string> lookup)
        {
            // Press.Death.After reports a dynamic title, name, stage and a fixed event suffix.
            // Keep the prefix opaque, including any player-supplied part of an actor's name.
            var lines = new List<string>(body.Split('\n'));
            const string death = "辞世。";
            for (int i = 0; i < lines.Count; ++i)
            {
                var text = lines[i];
                const string indent = "　　";
                if (i + 1 < lines.Count && lines[i + 1].StartsWith(indent, StringComparison.Ordinal))
                {
                    // Journal.Feature's default essays are keyed by both lines, including the indent.
                    string paragraph = text + "\n" + lines[i + 1];
                    string translated = lookup("journal.body", paragraph);
                    if (translated != paragraph)
                    {
                        lines[i] = translated;
                        lines.RemoveAt(i + 1);
                        continue;
                    }
                    var header = System.Text.RegularExpressions.Regex.Match(text,
                        @"^(卷首特稿　|[0-9]+年[0-9]+月   )((?:灵界|仙界)来书 · )(.+)$");
                    if (header.Success)
                    {
                        string key = header.Groups[3].Value + "｜" + lines[i + 1].Substring(indent.Length);
                        string article = lookup("journal.body", key);
                        int split = article.IndexOf('｜');
                        if (article != key && split > 0)
                        {
                            string lead = header.Groups[1].Value;
                            lines[i] = (lead == "卷首特稿　" ? lookup("journal.body", lead) :
                                lead.Replace("年", "년 ").Replace("月", "월")) +
                                lookup("journal.body", header.Groups[2].Value) + article.Substring(0, split);
                            lines[++i] = indent + article.Substring(split + 1);
                            continue;
                        }
                    }
                }
                var date = System.Text.RegularExpressions.Regex.Match(text, @"\A([0-9]+)年([0-9]+)月   (.+)\z");
                string entry = date.Success ? date.Groups[3].Value : text;
                string shown = entry;
                if (entry.EndsWith("）" + death, StringComparison.Ordinal))
                {
                    int lead = 0;
                    while (lead < entry.Length && (entry[lead] == '　' || entry[lead] == ' ')) ++lead;
                    string prefix = entry.Substring(0, lead), line = entry.Substring(lead);
                    int start = line.LastIndexOf('（');
                    shown = prefix + line.Substring(0, line.Length - death.Length) + " 별세.";
                    if (start > 0)
                    {
                        string actor = line.Substring(0, start);
                        string actorKo = ActorName(actor, lookup);
                        string stageKo = lookup("panel", line.Substring(start + 1, line.Length - start - 2 - death.Length));
                        if (!DynamicTextTranslator.HasHan(stageKo) && !DynamicTextTranslator.HasHan(actorKo))
                            shown = prefix + actorKo + "（" + stageKo + "） 별세.";
                    }
                }
                else if (date.Success)
                {
                    // Journal.Observe: player names are opaque, even if identical to a place.
                    string actorShown = ActorEvent(entry, lookup);
                    if (actorShown != entry) shown = actorShown;
                    else if (entry.Contains(" · "))
                    {
                        int dot = entry.IndexOf(" · ", StringComparison.Ordinal);
                        string journalActor = entry.Substring(0, dot), journalBody = entry.Substring(dot + 3);
                        string shownBody = lookup("panel", journalBody);
                        if ((shownBody == journalBody || DynamicTextTranslator.HasHan(shownBody)) &&
                            journalActor.Length > 0 && journalBody.Contains(journalActor))
                        {
                            // Base dictionary templates keep {name}; restore the actor after lookup.
                            string template = journalBody.Replace(journalActor, "{name}");
                            string fromTemplate = lookup("panel", template);
                            if (fromTemplate != template)
                            {
                                string rendered = fromTemplate.Replace("{name}", journalActor);
                                if (!DynamicTextTranslator.HasHan(rendered)) shownBody = rendered;
                            }
                        }
                        if (shownBody == journalBody) shownBody = DisplayPatterns.Render(journalBody, lookup);
                        if (shownBody != journalBody && !DynamicTextTranslator.HasHan(shownBody))
                            shown = journalActor + " · " + shownBody;
                    }
                    else shown = DisplayPatterns.Render(entry, lookup);
                    if (DynamicTextTranslator.HasHan(shown))
                    {
                        string eventKo = ReviewedDisplay.JournalEvent(entry, lookup);
                        if (eventKo != null) shown = eventKo;
                    }
                }
                else if (entry == "山门战记　阵破之后" || entry == "问道录　出关的日子" || entry == "本期要闻　飞书所载")
                    shown = lookup("journal.body", entry + "\n" + indent).TrimEnd();
                else if (entry.StartsWith(indent, StringComparison.Ordinal) && i > 0)
                {
                    string content = entry.Substring(indent.Length);
                    int end = content.IndexOf('。');
                    if (end > 0)
                    {
                        string lead = DisplayPatterns.Render(content.Substring(0, end + 1), lookup);
                        if (DynamicTextTranslator.HasHan(lead))
                        {
                            string line = content.Substring(0, end + 1);
                            string actorKo = ActorEvent(line, lookup);
                            if (actorKo != line) lead = actorKo;
                            else
                            {
                                string eventKo = ReviewedDisplay.JournalEvent(line, lookup);
                                if (eventKo != null) lead = eventKo;
                            }
                        }
                        string tail = content.Substring(end + 1);
                        var count = System.Text.RegularExpressions.Regex.Match(tail, @"\A本卷收得破境消息共([0-9]+)(则。.+)\z");
                        if (count.Success)
                            tail = lookup("journal.body", "本卷收得破境消息共") + count.Groups[1].Value +
                                lookup("journal.body", count.Groups[2].Value);
                        else tail = lookup("journal.body", tail);
                        if (!DynamicTextTranslator.HasHan(lead + tail)) shown = indent + lead + tail;
                    }
                    if (shown == entry) shown = lookup("journal.body", "\n" + entry).TrimStart('\n');
                }
                else if (entry.StartsWith("群 仙 录", StringComparison.Ordinal))
                    shown = DisplayPatterns.Render(entry, lookup);
                else
                {
                    shown = lookup("journal.body", entry);
                    if (shown == entry) shown = DisplayPatterns.Render(entry, lookup);
                    if (DynamicTextTranslator.HasHan(shown))
                    {
                        string actorKo = ActorEvent(entry, lookup);
                        if (actorKo != entry) shown = actorKo;
                        else
                        {
                            string eventKo = ReviewedDisplay.JournalEvent(entry, lookup);
                            if (eventKo != null) shown = eventKo;
                        }
                    }
                }
                lines[i] = (date.Success ? date.Groups[1].Value + "년 " + date.Groups[2].Value + "월   " : "") + shown;
            }
            return string.Join("\n", lines);
        }

        private static string ActorEvent(string entry, Func<string,string,string> lookup)
        {
            var actor = System.Text.RegularExpressions.Regex.Match(entry,
                @"\A(.+?)(破境，晋入|离开|拜入|改任|卸任)(.+)。\z");
            if (!actor.Success || entry.Contains(" · ")) return entry;
            string name = actor.Groups[1].Value, role = actor.Groups[3].Value;
            string actorKo = lookup("journal.actor", name);
            if (actorKo != name && !DynamicTextTranslator.HasHan(actorKo)) name = actorKo;
            string shown = entry;
            switch (actor.Groups[2].Value)
            {
                case "破境，晋入": shown = name + " 돌파, " + lookup("panel", role) + " 경지에 오르다."; break;
                case "离开": shown = name + ", " + lookup("panel", role) + "에서 떠나다."; break;
                case "拜入":
                    string[] parts = role.Split(new[] { "，任" }, StringSplitOptions.None);
                    shown = name + ", " + lookup("panel", parts[0]) + " 입문" +
                        (parts.Length == 2 ? ", " + lookup("panel", parts[1]) + " 임명" : "") + ".";
                    break;
                default:
                    foreach (string title in new[] { "外门弟子", "内门弟子", "亲传弟子", "太上长老", "大长老", "长老", "掌门", "执事", "弟子" })
                        if (role.EndsWith(title, StringComparison.Ordinal))
                        {
                            shown = name + ", " + lookup("panel", role.Substring(0, role.Length - title.Length)) +
                                " " + lookup("panel", title) + (actor.Groups[2].Value == "改任" ? " 취임." : " 사임.");
                            break;
                        }
                    break;
            }
            if (DynamicTextTranslator.HasHan(shown.Substring(name.Length))) return entry;
            return shown;
        }

        private static string ActorName(string actor, Func<string,string,string> lookup)
        {
            string translated = lookup("panel", actor);
            if (translated != actor && !DynamicTextTranslator.HasHan(translated)) return translated;
            if (actor.Contains(" "))
            {
                string[] words = actor.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    string word = lookup("panel", words[i]);
                    if (word == words[i] || DynamicTextTranslator.HasHan(word)) return actor;
                    words[i] = word;
                }
                return string.Join(" ", words);
            }
            return actor;
        }

        // Press.Draw has two String.IndexOf calls (header, next section), then normalizes
        // escaped newlines and CR before splitting into 32-character lines. Only that local is adapted.
        private static IEnumerable<CodeInstruction> Draw(IEnumerable<CodeInstruction> instructions)
        {
            int lookups = 0, replacements = 0;
            foreach (var code in instructions)
            {
                yield return code;
                if (!(code.operand is MethodInfo m) || m.DeclaringType != typeof(string)) continue;
                if (m.Name == "IndexOf") lookups++;
                if (lookups == 2 && m.Name == "Replace" && ++replacements == 2)
                    yield return CodeInstruction.Call(typeof(SaveDisplayHooks), nameof(JournalBody));
            }
            if (lookups != 2 || replacements != 2) throw new InvalidOperationException("Journal pagination drift");
        }

        private static void Label(ref string __0, float __1, bool __8)
        {
            // Body fragments and the ranking name column are user data, never dictionary keys.
            if (!__8 && __1 != 365f) __0 = Plugin.Show("journal.label", __0);
        }
    }
}
