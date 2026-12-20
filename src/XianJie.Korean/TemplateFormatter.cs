using System;

namespace XianJie.Korean
{
    internal static class TemplateFormatter
    {
        // These are display-only substitutions; the original strings still identify the item.
        internal static string Expand(string source, string pattern, Func<string, string, string> resolve)
        {
            if (pattern.Contains("{base}"))
            {
                int dot = source.IndexOf('·');
                if (dot < 1 || dot == source.Length - 1) return source;
                string suffix = source.Substring(dot + 1);
                string name = resolve("legacy.base", suffix);
                return name == suffix ? source : pattern.Replace("{base}", name);
            }
            if (!pattern.Contains("{description}")) return pattern;
            const string intro = "仙界重炼的";
            int end = source.LastIndexOf("\n需要境界：", StringComparison.Ordinal);
            int stop = source.IndexOf('。');
            if (!source.StartsWith(intro, StringComparison.Ordinal) || stop <= intro.Length || end <= stop + 1)
                return source;
            string rawName = source.Substring(intro.Length, stop - intro.Length);
            string rawDesc = source.Substring(stop + 1, end - stop - 1);
            string display = resolve("ImmortalLegacy.name", rawName);
            string text = resolve("ImmortalLegacy.description", rawDesc);
            if (rawName == display || rawDesc == text) return source;
            return pattern.Replace("{name}", display).Replace("{description}", text);
        }

        // Process whole statements before pagination; never match the tail of a page or a name substring.
        internal static string Lines(string context, string source)
        {
            return Information(null, context, source, Plugin.Show);
        }

        internal static string Information(string title, string context, string source, Func<string,string,string> lookup)
        {
            // ImmortalPlayerSect.Show repeats the user name on the residence line. Never
            // pass either slot (or the composite message containing them) to a dictionary.
            if (title == "宗门事务" && source != null)
            {
                int home = source.IndexOf("\n驻地：", StringComparison.Ordinal);
                int owner = source.IndexOf("\n宗主：", StringComparison.Ordinal);
                if (home > 0 && owner > home)
                {
                    string[] info = source.Split('\n');
                    const string arrow = " → ";
                    string suffix = arrow + info[0];
                    if (info[1].StartsWith("驻地：", StringComparison.Ordinal) &&
                        info[1].EndsWith(suffix, StringComparison.Ordinal))
                    {
                        string node = info[1].Substring(3, info[1].Length - 3 - suffix.Length);
                        string[] path = node.Split(new[] { arrow }, StringSplitOptions.None);
                        for (int i = 0; i < path.Length; i++)
                            path[i] = lookup(context, path[i]);
                        info[1] = "주둔지：" + string.Join(arrow, path) + suffix;
                    }
                    for (int i = 2; i < info.Length; i++)
                        info[i] = DisplayPatterns.Lines(info[i], lookup);
                    return string.Join("\n", info);
                }
            }
            // ImmortalCampaign.Journal must be translated before InformationPages splits it.
            if (title == "仙路长明" && source != null &&
                (source.Contains("\n\n当前目标：") || source.Contains("\n结局：")))
            {
                const string progress = "\n查证进度 ";
                int offset = source.IndexOf(progress, StringComparison.Ordinal);
                if (offset < 0) return TaskHooks.Render(source, true, lookup);
                string[] rows = source.Substring(offset + progress.Length).Split('\n');
                if (!System.Text.RegularExpressions.Regex.IsMatch(rows[0], @"\A[0-9]+/[0-9]+\z")) return source;
                for (int i = 1; i < rows.Length; i++)
                {
                    bool done = rows[i].StartsWith("✓ ", StringComparison.Ordinal);
                    if (!done && !rows[i].StartsWith("· ", StringComparison.Ordinal)) return source;
                    int colon = done ? rows[i].IndexOf('：') : rows[i].Length;
                    if (colon <= 2) return source;
                    rows[i] = rows[i].Substring(0, 2) + lookup("story.info", rows[i].Substring(2, colon - 2)) +
                        (done ? ": " + lookup("story.info", rows[i].Substring(colon + 1)) : "");
                }
                string report = TaskHooks.Render(source.Substring(0, offset), true, lookup) +
                    lookup("dll.literal", progress) + string.Join("\n", rows);
                return DynamicTextTranslator.HasHan(report) ? source : report;
            }
            // SpiritMainline.Journal combines localized UI prefixes with unlocalized task data.
            if ((title == "灵界风云" || title == "灵界风云·续篇") && source != null)
            {
                const string goal = "현재 목표: ", place = "\n장소: ";
                int start = source.IndexOf(place, StringComparison.Ordinal);
                if (source.StartsWith(goal, StringComparison.Ordinal) && start > goal.Length)
                {
                    string task = source.Substring(goal.Length, start - goal.Length) + "\n" +
                        source.Substring(start + place.Length);
                    string display = TaskHooks.Render(task, true, lookup);
                    int split = display.IndexOf('\n');
                    if (split > 0 && !DynamicTextTranslator.HasHan(display))
                        return goal + display.Substring(0, split) + place + display.Substring(split + 1);
                    return source;
                }
            }
            // ImmortalEncounters.Open builds a narration from three separate config fields.
            if (context == "story.dialogue" && source != null)
            {
                var intro = System.Text.RegularExpressions.Regex.Match(source,
                    @"\A([^·\r\n]+) · ([^·\r\n]+)\n([^\r\n]+)\z");
                if (intro.Success)
                {
                    string opening = lookup("ImmortalLocalMaps.opening", intro.Groups[3].Value);
                    string display = lookup("ImmortalWorld.name", intro.Groups[1].Value) + " · " +
                        lookup("ImmortalLocalMaps.name", intro.Groups[2].Value) + "\n" + opening;
                    if (!DynamicTextTranslator.HasHan(display)) return display;
                }
            }
            string full = lookup(context, source);
            if (source == null || source != full) return full;
            if (context == "story.info")
                return source.Contains("\n") ? DisplayPatterns.Lines(source, lookup) : DisplayPatterns.Render(source, lookup);
            if (!source.Contains("\n")) return source;
            string[] lines = source.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = lookup(context, lines[i]);
            string result = string.Join("\n", lines);
            return DynamicTextTranslator.HasHan(result) ? source : result;
        }
    }
}
