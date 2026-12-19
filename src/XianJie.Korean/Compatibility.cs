using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using LitJson;

namespace XianJie.Korean
{
    internal sealed class Compatibility
    {
        internal const string CoreId = "local.michangsheng.xianti";
        internal const string WorldId = CoreId + ".heti";
        private const string Release = "2082e25ab9e9c439ed93edb6131094370efa886395fb3f7666faa3f6013b989c";
        private readonly string koreanDir;
        private volatile Dictionary<string, string>[] dictionaries;
        internal readonly Type Main;
        internal readonly Assembly Core, World, Game;

        internal Compatibility(string folder)
        {
            var map = JsonMapper.ToObject(File.ReadAllText(Path.Combine(folder, "compatibility.json")));
            if (typeof(BaseUnityPlugin).Assembly.GetName().Version.ToString() != "5.4.17.0" ||
                typeof(Harmony).Assembly.GetName().Version.ToString() != "2.5.5.0" ||
                !AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "BepInEx.Workshop"))
                throw new InvalidDataException("WorkshopLoader/BepInEx/Harmony mismatch");

            const string gameMvid = "8e743e72-3fa9-4e41-a334-f42d8cff4e75";
            const string gameHash = "b21484ea3764de825dcdc2cac27d72246d625a189b139137656bd4642cad36af";
            Game = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "Assembly-CSharp");
            if ((string)map["game"]["mvid"] != gameMvid || (string)map["game"]["sha256"] != gameHash ||
                Game.ManifestModule.ModuleVersionId.ToString() != gameMvid || HashFile(Game.Location) != gameHash)
                throw new InvalidDataException("Unsupported game assembly");

            var plugins = Chainloader.PluginInfos;
            Core = Verify(plugins[CoreId], map["core"], "1.50.3",
                "7d7b9e6d-c3c9-4fa1-aaa5-5e1a5f0da0dd", "94a844b8d456d463802912d4777ae8686be39b73346c0ab0c18fc48b71d5bbf8");
            World = Verify(plugins[WorldId], map["world"], "2.58.2",
                "80a177f6-584f-4bcb-bdbe-b275c15396e1", "7057bf078be122b6f502a8bef144e74c8d860e01cdf8bdc11fd33340d108ca5f");
            var root = Directory.GetParent(Path.GetDirectoryName(plugins[CoreId].Location)).FullName;
            if (!SamePath(Path.GetDirectoryName(plugins[WorldId].Location), Path.Combine(root, "plugins")) ||
                (string)map["manifest"]["sha256"] != Release ||
                HashFile(Path.Combine(root, "release-manifest.json")) != Release)
                throw new InvalidDataException("Release manifest mismatch");

            koreanDir = Path.GetDirectoryName(plugins["a.mcs.korean.addon"].Location);
            Main = plugins["Cadenza.IWOL.EnMod"].Instance.GetType().Assembly.GetType("EngTranslatorMod.Main", true);
            foreach (string id in new[] { "mcs.korean.uifixes", "mcs.korean.fontfallback" })
                if (!plugins.ContainsKey(id)) Plugin.Log.LogWarning("Optional dependency missing: " + id);
        }

        private static string HashFile(string file)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(file))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        private static Assembly Verify(PluginInfo plugin, JsonData spec, string version, string mvid, string hash)
        {
            Assembly asm = plugin.Instance.GetType().Assembly;
            if (plugin.Metadata.Version.ToString() != version || !SamePath(asm.Location, plugin.Location) ||
                asm.GetName().Version.ToString() != (string)spec["assemblyVersion"] ||
                asm.ManifestModule.ModuleVersionId.ToString() != mvid || (string)spec["mvid"] != mvid ||
                (string)spec["sha256"] != hash || HashFile(plugin.Location) != hash)
                throw new InvalidDataException("Unsupported build: " + plugin.Metadata.GUID);
            return asm;
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }

        internal void CheckBase()
        {
            dictionaries = null;
            try
            {
                var actual = (string)Main.GetField("sourceDir").GetValue(null);
                var maps = new[] { "TextAssetDict", "UILabelsDict", "FungusSayDict", "FungusMenuDict", "etcDict", "translationDict" }
                    .Select(name => Main.GetField(name)?.GetValue(null) as Dictionary<string, string>).ToArray();
                if (SamePath(actual, koreanDir) && Directory.Exists(Path.Combine(actual, "Translations")) &&
                    maps[0] != null && maps[0].TryGetValue("功法", out string art) && art == "공법" &&
                    maps[0].TryGetValue("悟道", out string dao) && dao == "오도")
                {
                    // EN 0.5 FileToDictionary pattern12 intentionally drops 神识. Only an ABSENT
                    // sentinel may fall back to the installed static scan, never a conflicting live value.
                    var scan = ReadStaticKeys(koreanDir);
                    bool liveMind = maps[0].TryGetValue("神识", out string mind);
                    if ((liveMind || scan.TryGetValue("神识", out mind)) && mind == "신식")
                    {
                        dictionaries = maps.Concat(new[] { scan }).ToArray();
                        // Workshop's disk logger can filter warnings; hook installation alone is not proof.
                        Plugin.Log.LogInfo("Korean base verified: 功法→공법, 悟道→오도, 神识→신식 (" +
                                           (liveMind ? "TextAssetDict" : "KoreanFixes_Scan.txt") + ").");
                        return;
                    }
                }
            }
            catch (Exception) { /* A failed read must never leave an old dictionary active. */ }
            Plugin.Log.LogWarning("Korean base not active or EN collision. Base lookup disabled.");
        }

        private static Dictionary<string, string> ReadStaticKeys(string plugins)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            var path = Path.Combine(Directory.GetParent(plugins).FullName, "Translation", "en", "Text", "KoreanFixes_Scan.txt");
            if (File.Exists(path))
                foreach (var line in File.ReadLines(path))
                {
                    int sep = line.IndexOf('=');
                    if (sep < 1) continue;
                    string key = line.Substring(0, sep);
                    // Three legacy source names occur only in XUnity, not in the ¤ dictionary.
                    if (key == "神识" || key == "神" || key == "体" || key == "阵")
                        result[key] = line.Substring(sep + 1);
                }
            return result;
        }

        internal string Lookup(string source)
        {
            var current = dictionaries;
            if (current == null) return null;
            foreach (var map in current)
                if (map != null && map.TryGetValue(source, out string value) && !string.IsNullOrWhiteSpace(value))
                    return value;
            return null;
        }
    }
}
