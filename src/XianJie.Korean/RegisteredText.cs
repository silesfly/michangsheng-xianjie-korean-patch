using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;

namespace XianJie.Korean
{
    // The index owns strings and IDs, never a game row, JObject, or a translated DB clone.
    // A hash alone is not a license to translate: a supported registration must publish it.
    internal sealed class RegisteredText
    {
        private readonly TranslationCatalog catalog;
        private readonly HashSet<string> sources = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> attacks = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<int, string> names = new Dictionary<int, string>();
        private readonly HashSet<int> skills = new HashSet<int>();
        private readonly HashSet<string> effects = new HashSet<string>(StringComparer.Ordinal);

        internal RegisteredText(TranslationCatalog catalog) { this.catalog = catalog; }

        // XianTi binds Newtonsoft 12. Avoid linking the translator's incompatible private v13.
        // Read only the indicated tables and scalar fields via their existing read-only accessors.
        internal static object Member(object row, string key)
        {
            var type = row.GetType();
            var field = type.GetField(key, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null) return field.GetValue(row);
            if (row is IDictionary table) return table[key];
            return type.GetProperty("Item", new[] { typeof(string) })?.GetValue(row, new object[] { key });
        }

        private static IEnumerable<object> Values(object rows)
        {
            if (rows is IDictionary table) rows = table.Values;
            if (rows.GetType().FullName == "Newtonsoft.Json.Linq.JObject")
            {
                var properties = (IEnumerable)rows.GetType().GetMethod("Properties", Type.EmptyTypes).Invoke(rows, null);
                foreach (object property in properties)
                    yield return property.GetType().GetProperty("Value").GetValue(property);
            }
            else foreach (object row in (IEnumerable)rows) yield return row;
        }

        internal void Technique(int id, string source)
        {
            if (string.IsNullOrEmpty(source)) return;
            lock (sources)
            {
                skills.Add(id);
                sources.Add(source);
            }
        }

        internal void Publish(string table, object rows)
        {
            if (table == "descriptions")
            {
                var properties = (IEnumerable)rows.GetType().GetMethod("Properties", Type.EmptyTypes).Invoke(rows, null);
                foreach (object property in properties)
                    Technique(int.Parse(property.GetType().GetProperty("Name").GetValue(property).ToString()),
                        property.GetType().GetProperty("Value").GetValue(property).ToString());
                return;
            }
            lock (sources)
                foreach (object row in Values(rows))
                {
                    string Read(string field) => Member(row, field)?.ToString();
                    void Add(string text, string hp = null)
                    {
                        if (string.IsNullOrEmpty(text)) return;
                        sources.Add(text);
                        if (hp == null || !text.Contains("（attack）")) return;
                        // Some display getters have already substituted HP. Index ONLY their exact
                        // rendered variant and decline to guess when two variants disagree.
                        string rendered = text.Replace("（attack）", hp);
                        string ko = catalog.Registered(text);
                        if (ko == text) return;
                        ko = ko.Replace("（attack）", hp);
                        if (attacks.TryGetValue(rendered, out string other) && other != ko) ko = null;
                        attacks[rendered] = ko;
                    }
                    switch (table)
                    {
                        case "item": case "items":
                            string name = Read("name");
                            names[int.Parse(Read("id"))] = name;
                            Add(name);
                            Add(Read("desc"));
                            Add(Read("desc2"));
                            break;
                        case "Items":
                            names[int.Parse(Read("Id"))] = Read("Name");
                            Add(Read("Name"));
                            Add(Read("Description"));
                            break;
                        case "skill": case "static": case "rows":
                            skills.Add(int.Parse(Read("id")));
                            string hp = Read("HP");
                            Add(Read("name"));
                            Add(Read("descr"), hp);
                            Add(Read("TuJiandescr"), hp);
                            break;
                        case "buffs":
                            Add(Read("name"));
                            Add(Read("descr"));
                            break;
                        case "types":
                            Add(Read("name"));
                            Add(Read("name1"));
                            break;
                        case "nodes":
                            Add(Read("name"));
                            Add(Read("desc"));
                            Add(Read("xiaoguo"));
                            effects.Add(Read("xiaoguo"));
                            break;
                        case "discussion":
                            for (int i = 1; i <= 5; ++i) Add(Read("Desc" + i));
                            break;
                        default: throw new InvalidOperationException("Unknown display table: " + table);
                    }
                }
        }

        internal string View(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            lock (sources)
            {
                string ko = sources.Contains(source) ? catalog.Registered(source) : source;
                if (!attacks.TryGetValue(source, out string rendered)) return ko;
                return rendered != null && (ko == source || ko == rendered) ? rendered : source;
            }
        }

        internal string ItemName(int id, string source, bool custom)
        {
            lock (sources)
                return !custom && names.TryGetValue(id, out var name) && name == source ? View(source) : source;
        }

        internal string Skill(int id, string source)
        {
            lock (sources) return skills.Contains(id) ? View(source) : source;
        }

        // The original UpperDaoDiscussionUi regex runs AFTER this display-only conversion.
        // Reinsert its exact full-width formula tokens; do not recalculate any game values here.
        internal string DaoEffect(string source)
        {
            if (source == null) return null;
            lock (sources) if (!effects.Contains(source)) return source;
            string ko = View(source);
            if (ko == source) return source;
            foreach (Match token in Regex.Matches(source, @"（[0-9+.⌊⌋r/]*r[0-9/⌋]*）"))
            {
                string normalized = token.Value.Replace('（', '(').Replace('）', ')');
                int pos = ko.IndexOf(normalized, StringComparison.Ordinal);
                if (pos < 0) return source;
                ko = ko.Remove(pos, normalized.Length).Insert(pos, token.Value);
            }
            return ko;
        }
    }
}
