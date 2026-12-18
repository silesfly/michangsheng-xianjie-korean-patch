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
            string full = Plugin.Show(context, source);
            if (source == null || source != full || !source.Contains("\n")) return full;
            string[] lines = source.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = Plugin.Show(context, lines[i]);
            return string.Join("\n", lines);
        }
    }
}
