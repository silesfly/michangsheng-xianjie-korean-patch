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
        private readonly Dictionary<int, Dictionary<string, string>> realm = new Dictionary<int, Dictionary<string, string>>();
        private readonly Dictionary<int, HashSet<string>> codexFields = new Dictionary<int, HashSet<string>>();
        private readonly Dictionary<int, int> bookByRow = new Dictionary<int, int>();
        private readonly Dictionary<string, string> renderedRealm = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<int> skills = new HashSet<int>();
        private readonly Dictionary<int, string> combatNames = new Dictionary<int, string>();
        private readonly HashSet<string> immortalDescriptions = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> effects = new HashSet<string>(StringComparer.Ordinal);

        private readonly Dictionary<string, string> daoTypes = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<int> daoNodes = new HashSet<int>();
        private string talentTitle, talentEffect, talentStory;

        internal RegisteredText(TranslationCatalog catalog) { this.catalog = catalog; }

        internal void Talent(int id, string title, string effect, string story)
        {
            if (id != 9901) return;
            talentTitle = title;
            talentEffect = effect;
            talentStory = story;
        }

        internal string TalentText(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            if (source == talentTitle) return catalog.Translate("RealmBonuses.name", source);
            return source == talentEffect || source == talentStory ? catalog.Literal(source) : source;
        }

        // XianTi binds Newtonsoft 12. Avoid linking the translator's incompatible private v13.
        // Read only the indicated tables and scalar fields via their existing read-only accessors.
        internal static object Member(object row, string key)
        {
            if (row == null) return null;
            var type = row.GetType();
            var field = type.GetField(key, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null) return field.GetValue(row);
            if (row is IDictionary table) return table[key];
            return type.GetProperty("Item", new[] { typeof(string) })?.GetValue(row, new object[] { key });
        }

        internal static string Raw(object row, string key) =>
            Member(Member(row, key), "str") as string;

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

        // Never add a CreatedArtRecipe name to the global string index. Publish
        // only matching rows of the current save, replacing (not merging) IDs.
        private Dictionary<int, string> personal = new Dictionary<int, string>();

        internal void PersonalRows(IEnumerable definitions, Func<string, int, object> read)
        {
            var next = new Dictionary<int, string>();
            foreach (object definition in definitions)
            foreach (string kind in new[] { "Technique", "Ability" })
            {
                if (!true.Equals(Member(definition, kind + "Enabled"))) continue;
                int id = (int)Member(definition, kind + "Id");
                int serial = id - (kind == "Technique" ? 850000 : 860000);
                if (serial < 0 || serial >= 32) continue;
                string name = Member(definition, kind + "Name") as string;
                if (string.IsNullOrEmpty(name)) continue;
                for (int level = 1; level <= 5; level++)
                {
                    int key = level == 1 ? id : id * 10 + level;
                    object row = read(kind == "Technique" ? "StaticSkillJsonData" : "_skillJsonData", key);
                    string desc = Raw(row, "descr");
                    if (!string.IsNullOrEmpty(desc) && desc != name && Raw(row, "name") == name &&
                        Raw(row, "TuJiandescr") == desc) next[key] = desc;
                }
            }
            lock (sources) personal = next;
        }

        // The caller passes only built-in Definitions, never AllDefinitions (includes Personal).
        internal void RealmRow(string table, int id, string name, string desc, string codex)
        {
            if (id <= 0 || string.IsNullOrWhiteSpace(name)) return;
            lock (sources)
            {
                bool item = table == "item";
                if (item) names[id] = name;
                else
                {
                    skills.Add(id);
                    combatNames[id] = name;
                }
                var fields = new Dictionary<string, string> {
                    ["name"] = name, [item ? "desc" : "descr"] = desc,
                    [item ? "desc2" : "TuJiandescr"] = codex
                };
                realm[id] = fields;
                foreach (string source in fields.Values)
                {
                    if (string.IsNullOrEmpty(source) || long.TryParse(source, out _)) continue;
                    string ko = catalog.Registered(source);
                    if (ko == source && item && source == codex && source.Contains("\n需要境界："))
                        ko = Requirement(source, "RealmTechniques.description");
                    if (ko == source) ko = DynamicTextTranslator.Realm(source, catalog.Translate);
                    if (ko != source) renderedRealm[source] = ko;
                }
            }
        }

        internal void RealmCodex(int id, string description)
        {
            lock (sources)
            {
                var allowed = new HashSet<string>(StringComparer.Ordinal);
                for (int level = 1; level <= 5; level++)
                {
                    int key = level == 1 ? id : checked(id * 10 + level);
                    if (!realm.TryGetValue(key, out var row)) continue;
                    allowed.UnionWith(row.Values);
                    bookByRow[key] = 20000000 + id;
                }
                if (allowed.Count == 0) return;
                if (!string.IsNullOrEmpty(description))
                {
                    allowed.Add(description);
                    renderedRealm[description] = catalog.Translate("RealmTechniques.description", description);
                }
                codexFields[id] = allowed;
            }
        }

        internal string CodexQuality(int id, string source)
        {
            lock (sources)
                return codexFields.ContainsKey(id) ? DisplayPatterns.ItemDisplay(source, catalog.Translate) : source;
        }

        internal string Codex(int id, string source)
        {
            lock (sources)
            {
                if (codexFields.TryGetValue(id, out var allowed))
                    return allowed.Contains(source) ? View(source) : source;
                return skills.Contains(id) && !realm.ContainsKey(id) ? View(source) : source;
            }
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
                            string description = Read("Description");
                            Add(description);
                            if (!string.IsNullOrEmpty(description)) immortalDescriptions.Add(description);
                            break;
                        case "skill": case "static": case "rows":
                            int skillId = int.Parse(Read("id"));
                            skills.Add(skillId);
                            combatNames[skillId] = Read("name");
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
                            string type = Read("name"), full = Read("name1");
                            Add(type);
                            Add(full);
                            // 时间 is in the base dictionary, not UpperDao.name. Derive the
                            // tab from the registered full title when no short row exists.
                            string shortTitle = catalog.Registered(type);
                            string title = catalog.Registered(full);
                            const string ending = "의 도";
                            if (shortTitle == type && full == type + "之道" && title.EndsWith(ending, StringComparison.Ordinal))
                                shortTitle = title.Substring(0, title.Length - ending.Length);
                            if (shortTitle != type) daoTypes[type] = daoTypes[shortTitle] = shortTitle;
                            break;
                        case "nodes":
                            daoNodes.Add(int.Parse(Read("id")));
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

        // X:7565/21976 append a period; X:19568 books do not. Only a
        // registered item description is eligible, never a user-defined name.
        private string Requirement(string source, string context)
        {
            const string marker = "\n需要境界：";
            int split = source.LastIndexOf(marker, StringComparison.Ordinal);
            string body = source.Substring(0, split);
            string stage = source.Substring(split + marker.Length);
            bool stop = stage.EndsWith("。", StringComparison.Ordinal);
            if (stop) stage = stage.Substring(0, stage.Length - 1);
            string description = catalog.Translate(context, body);
            string realmName = catalog.Translate("HighRealmBeasts.realmName", stage);
            if (description == body || realmName == stage) return source;
            return description + "\n필요 경지: " + realmName + (stop ? "." : "");
        }

        internal string View(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            lock (sources)
            {
                if (renderedRealm.TryGetValue(source, out var localized)) return localized;
                int end = source.LastIndexOf("\n需要境界：", StringComparison.Ordinal);
                if (end > 0 && source.EndsWith("。", StringComparison.Ordinal) &&
                    immortalDescriptions.Contains(source.Substring(0, end)))
                    return Requirement(source, "ImmortalItems.description");
                string ko = sources.Contains(source) ? catalog.Registered(source) : source;
                if (!attacks.TryGetValue(source, out string rendered)) return ko;
                return rendered != null && (ko == source || ko == rendered) ? rendered : source;
            }
        }

        internal string ItemName(int id, string source, bool custom)
        {
            // Press registers this volume independently of the realm item table.
            if (!custom && id == 8765013 && source == "群仙录") return catalog.Translate("dll.literal", source);
            lock (sources)
                return !custom && names.TryGetValue(id, out var name) && name == source ? View(source) : source;
        }

        internal string CombatName(int id, string source)
        {
            // CreatedArtRecipe: serial 0..31; levels 2..5 use id * 10 + level.
            int root = id >= 1000000 && id % 10 >= 2 && id % 10 <= 5 ? id / 10 : id;
            if ((root >= 850000 && root < 850032) || (root >= 860000 && root < 860032)) return source;
            lock (sources)
                return combatNames.TryGetValue(id, out string name) && name == source ? Skill(id, source) : source;
        }

        internal string SkillProgress(int id, string source)
        {
            // ToolTipsMag.CreateShuXing appends 第 to an already localized cengshuN.
            lock (sources)
            {
                if (!personal.ContainsKey(id) && !realm.ContainsKey(id)) return source;
                return Regex.Replace(source, @"(?<=【진척도】</color>)第([1-5]층)(?=   <color=#c09e5c>【수련 속도】)", "$1");
            }
        }

        internal string Skill(int id, string source)
        {
            lock (sources)
            {
                if (personal.TryGetValue(id, out string desc))
                    return desc == source ? DynamicTextTranslator.Realm(source, catalog.Translate) : source;
                if (!skills.Contains(id)) return source;
                if (realm.TryGetValue(id, out var fields) && !fields.ContainsValue(source))
                {
                    if (!bookByRow.TryGetValue(id, out int book) || !realm.TryGetValue(book, out var item) ||
                        item["desc2"] != source) return source;
                }
                return View(source);
            }
        }

        internal string DaoType(string source)
        {
            lock (sources) return source != null && daoTypes.TryGetValue(source, out string ko) ? ko : source;
        }

        // KoreanUIFixes rebuilds this line from the original DB after the inner Show.
        // Only adapt a known node and an exact type token. Keep the native level and tags.
        internal string Condition(int id, string source)
        {
            lock (sources) if (!daoNodes.Contains(id) || string.IsNullOrEmpty(source)) return source;
            const string prefix = "<color=#ffb143>【습득 조건】</color>";
            const string suffix = "\n<color=#ffb143>【境界要求】</color>炼虚及以上";
            string requirement = catalog.Literal(suffix);
            if (requirement == suffix) return source;
            if (source.EndsWith(suffix, StringComparison.Ordinal))
                source = source.Substring(0, source.Length - suffix.Length) + requirement;
            if (!source.StartsWith(prefix, StringComparison.Ordinal)) return source;
            int end = source.IndexOf("의 도 감오가 ", prefix.Length, StringComparison.Ordinal);
            if (end < 0) return source;
            string name = source.Substring(prefix.Length, end - prefix.Length);
            lock (sources) if (!daoTypes.ContainsKey(name)) return source;
            string body = prefix + DaoType(name) + source.Substring(end);
            return body.Contains("\n") ? body : body + requirement;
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
