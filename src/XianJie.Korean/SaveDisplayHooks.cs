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

        private static string JournalBody(string body) => LocalizeJournal(body, Plugin.Show);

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
                if (text.EndsWith("）" + death, StringComparison.Ordinal))
                    lines[i] = text.Substring(0, text.Length - death.Length) + " 별세.";
                else
                    lines[i] = lookup("journal.body", text);
            }
            return string.Join("\n", lines);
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
