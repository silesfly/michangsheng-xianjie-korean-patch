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
                        info[i] = lookup(context, info[i]);
                    return string.Join("\n", info);
                }
            }
            string full = lookup(context, source);
            if (source == null || source != full || !source.Contains("\n")) return full;
            string[] lines = source.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = lookup(context, lines[i]);
            string result = string.Join("\n", lines);
            return DynamicTextTranslator.HasHan(result) ? source : result;
        }
    }
}
