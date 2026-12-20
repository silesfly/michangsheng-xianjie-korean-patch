using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using LitJson;

namespace XianJie.Korean
{
    internal sealed class TranslationCatalog
    {
        private readonly Dictionary<string, string> exact = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> unique = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Func<string, string> baseLookup;
        private readonly HashSet<string> registered = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        private const int CacheLimit = 1024;

        internal TranslationCatalog(string folder, Func<string, string> fallback)
        {
            baseLookup = fallback;
            // Hash-indexed shared UI strings are only valid at presentation boundaries.
            // Do not put them in unique, registered, or the base game's dictionary.
            using (var stream = typeof(TranslationCatalog).Assembly.GetManifestResourceStream("XianJie.Korean.panel.ko.json"))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                var labels = JsonMapper.ToObject<Dictionary<string,string>>(reader.ReadToEnd());
                foreach (var pair in labels)
                {
                    if (pair.Key.Length != 64 || string.IsNullOrWhiteSpace(pair.Value) || DynamicTextTranslator.HasHan(pair.Value))
                        throw new InvalidDataException("Invalid shared panel row");
                    exact.Add("panel:" + pair.Key, pair.Value);
                }
            }
            foreach (var file in new[] { "catalog.ko.json", "templates.ko.json" })
            {
                var entries = JsonMapper.ToObject(File.ReadAllText(Path.Combine(folder, file)));
                for (int i = 0; i < entries.Count; ++i)
                {
                    var entry = entries[i];
                    var hash = (string)entry["source_sha256"];
                    var context = (string)entry["context"];
                    var ko = (string)entry["ko"];
                    if (hash.Length != 64 || string.IsNullOrEmpty(context) || string.IsNullOrWhiteSpace(ko)
                        || context == "dll.diagnostic")
                        throw new InvalidDataException("Invalid catalog row");
                    exact.Add(context + ":" + hash, ko);
                    switch (context.Split('.')[0])
                    {
                        case "RealmTechniques": case "RealmAbilities": case "RealmBonuses":
                        case "RealmStories": case "CultivationPill":
                        case "ImmortalItems": case "ImmortalCrafting": case "ImmortalLegacy":
                        case "NativeSkillGrowth": case "NativeTechniqueGrowth": case "UpperDao":
                            registered.Add(hash);
                            break;
                    }
                    if (!unique.TryGetValue(hash, out var other)) unique.Add(hash, ko);
                    else if (other != ko) unique[hash] = null;
                }
            }
        }

        internal string Hash(string value)
        {
            lock (hashes)
            {
                if (hashes.TryGetValue(value, out var hash)) return hash;
                using (var sha = SHA256.Create())
                    hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
                if (hashes.Count >= CacheLimit) hashes.Clear();
                if (value.Length <= 1024) hashes.Add(value, hash);
                return hash;
            }
        }

        // Never fall through to a global/base lookup for a game UI field. Only composition
        // dependencies inside a reviewed template may consult the read-only base dictionary.
        internal string Registered(string source)
        {
            var hash = Hash(source);
            if (!registered.Contains(hash) || !unique.TryGetValue(hash, out var ko) || ko == null) return source;
            return TemplateFormatter.Expand(source, ko, Translate);
        }

        // Unlike Translate, never fall through to another context or the base dictionary.
        internal string Literal(string source) =>
            !string.IsNullOrEmpty(source) && exact.TryGetValue("dll.literal:" + Hash(source), out var ko) ? ko : source;

        internal string Translate(string context, string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            var hash = Hash(source);
            if (!exact.TryGetValue(context + ":" + hash, out var ko))
                unique.TryGetValue(hash, out ko);
            if (ko == null) return baseLookup(source) ?? source;
            return TemplateFormatter.Expand(source, ko, Translate);
        }
    }
}
