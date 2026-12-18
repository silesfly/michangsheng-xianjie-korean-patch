// Offline IL + pure display probe. No game/mod code, Harmony patch installation or saves.
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

if (args.Length is not (3 or 4))
    throw new ArgumentException("Usage: HookProbe DATA ADDON_DLL FRESH_SCRATCH [PROJECT_ROOT < base-map.json]");
var data = Path.GetFullPath(args[0]);
var addon = Path.GetFullPath(args[1]);
var scratch = Path.GetFullPath(args[2]);
var project = args.Length == 4 ? Path.GetFullPath(args[3]) : null;
var approved = new HashSet<string>();
AssemblyLoadContext.Default.Resolving += (_, name) => name.Name switch
{
    "Mono.Cecil" or "0Harmony" or "MonoMod.Utils" or "MonoMod.RuntimeDetour" =>
        Assembly.LoadFrom(Path.Combine(data, "raw_bepinex/BepInEx/core", name.Name + ".dll")),
    "LitJson" => Assembly.LoadFrom(Path.Combine(data, "raw_mod/plugins/LitJson.dll")),
    _ => null
};
var plugin = Assembly.LoadFrom(addon);
Inspect();
Order();
Catalog();

void Order()
{
    // Exercise the pinned HarmonyX sorter with a deliberately reversed registration order.
    // No PatchAll or dynamic detours on this .NET 8 test host.
    var original = typeof(OrderFixture).GetMethod(nameof(OrderFixture.Slot));
    var first = new HarmonyLib.Patch(new HarmonyLib.HarmonyMethod {
        method = typeof(OrderFixture).GetMethod(nameof(OrderFixture.Core)) }, 1, "local.michangsheng.xianti");
    var later = new HarmonyLib.Patch(new HarmonyLib.HarmonyMethod {
        method = plugin.GetType("XianJie.Korean.SaveDisplayHooks", true)
            .GetMethod("Slot", BindingFlags.NonPublic | BindingFlags.Static), after = new[] { first.owner }
    }, 0, "silesfly.michangsheng.xianjie.korean");
    var sorted = HarmonyLib.PatchProcessor.GetSortedPatchMethods(original, new[] { later, first });
    if (sorted.Count != 2 || sorted[0] != first.PatchMethod || sorted[1] != later.PatchMethod)
        throw new InvalidDataException("HarmonyX slot postfix order");
    Console.WriteLine("HarmonyX sorter PASS: core before addon (fixture, not in-game).");
}

static string Hash(string source) =>
    Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source))).ToLowerInvariant();

void Inspect()
{
    using var world = AssemblyDefinition.ReadAssembly(Path.Combine(data, "raw_mod/plugins/XianTi.HeTi.dll"));
    using var core = AssemblyDefinition.ReadAssembly(Path.Combine(data, "raw_mod/plugins/XianTi.dll"));
    using var eng = AssemblyDefinition.ReadAssembly(Path.Combine(data, "raw_xunity_en/plugins/EngTranslatorMod.dll"));
    using var output = AssemblyDefinition.ReadAssembly(addon);
    string gameFile = Environment.GetEnvironmentVariable("XJ_GAME") ??
        Path.GetFullPath(Path.Combine(data, "../michangsheng-data/raw/Managed/Assembly-CSharp.dll"));
    using var game = AssemblyDefinition.ReadAssembly(gameFile);
    var dll = File.ReadAllBytes(gameFile);
    if (project != null)
    {
        using var spec = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Path.ChangeExtension(addon, null), "compatibility.json")));
        var pin = spec.RootElement.GetProperty("game");
        if (dll.Length != pin.GetProperty("size").GetInt32() ||
            game.MainModule.Mvid.ToString() != pin.GetProperty("mvid").GetString() ||
            Convert.ToHexString(SHA256.HashData(dll)).ToLowerInvariant() != pin.GetProperty("sha256").GetString())
            throw new InvalidDataException("Game pin mismatch");
    }
    string Signature(MethodDefinition m) =>
        m.ReturnType.Name + " " + m.Name + "(" + string.Join(",", m.Parameters.Select(p => p.ParameterType.Name)) + ")";
    var methods = new[] { world, core, eng, game }.SelectMany(a => a.MainModule.Types).SelectMany(t => t.Methods).ToList();
    var targetNames = new HashSet<string>();
    foreach (var m in output.MainModule.Types.SelectMany(t => t.Methods).Where(m => m.HasBody))
        foreach (var ins in m.Body.Instructions)
            if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string name && name.EndsWith(')') &&
                name.Contains('(') && name.Contains(' ') && !name.Contains('|'))
                targetNames.Add(name);
    foreach (var name in targetNames)
        if (!methods.Any(m => Signature(m) == name))
            throw new InvalidDataException(name);
    if (targetNames.Count < 20) throw new InvalidDataException("Hook signature inventory incomplete");
    void Sites(string type, string method, string member, int count)
    {
        var m = methods.Single(m => m.DeclaringType.Name == type && m.Name == method);
        if (m.Body.Instructions.Count(i => i.Operand is MemberReference r &&
            r.DeclaringType?.Name + "." + r.Name == member) != count)
            throw new InvalidDataException(type + "." + method + ": " + member);
    }
    Sites("ImmortalWorldController", "ShowLine", "ImmortalNpc.Name", 1);
    Sites("ImmortalWorldController", "ShowLine", "ImmortalNpc.Title", 1);
    Sites("ImmortalWorldController", "ShowLine", "SayDialog.SetCharacterName", 1);
    Sites("ImmortalWorldController", "ShowLine", "SayDialog.Say", 1);
    Sites("ImmortalAddress", "Speech", "ImmortalAddress.ForStages", 1);
    Sites("RealmStoryController", "TryStartStory", "Say.SetStandardText", 1);
    Sites("RealmStoryController", "TryShowBreakthroughPopup", "TuPoUIMag.ShowTuPo", 1);
    Sites("AvatarSelectionRealmNameUpdater", "RefreshIfNeeded", "PostHuaShenRealmApi.GetStageDisplayName", 1);
    Sites("Press", "Draw", "String.IndexOf", 2);
    Sites("Press", "Draw", "String.Replace", 2);
    Sites("SaveSlotRealmNamePatch", "Postfix", "SaveSlotRealmNamePatch.ApplyDisplayName", 1);
    Sites("NativeTechniqueLevels", "BuildRow", "NativeTechniqueGrowth.Description", 1);
    Sites("ImmortalWorldController", "ShowInformation", "ImmortalWorldController.InformationPages", 1);
    Sites("ImmortalWorldController", "ShowInformationPage", "ImmortalWorldController.ShowSequence", 1);
    Sites("RealmBreakthroughMiniGame", "Button", "RealmBreakthroughMiniGame.Label", 1);
    if (targetNames.Any(n => n.Contains(" InformationPages(") || n.Contains(" Button(") || n.Contains(" ApplyDisplayName(")) ||
        !targetNames.Contains("SaveSlotData GetAvatarSaveData(Int32,Int32)") ||
        !targetNames.Contains("Void ShowInformation(String,String,List`1,Int32)"))
        throw new InvalidDataException("Unsafe page/identity/slot hook");
    var mainline = output.MainModule.GetType("XianJie.Korean.StoryHooks").Methods.Single(m => m.Name == "Mainline");
    if (!mainline.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "ui_041"))
        throw new InvalidDataException("Speaker identity exception missing");

    var slot = core.MainModule.GetType("XianTiMod.SaveSlotRealmNamePatch");
    if (!slot.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyPatch" &&
        a.ConstructorArguments.Any(p => p.Value is TypeReference t && t.Name == "YSNewSaveSystem") &&
        a.ConstructorArguments.Any(p => p.Value as string == "GetAvatarSaveData")))
        throw new InvalidDataException("Core slot original mismatch");
    string[] registrations = {
        "ImmortalItemApi|Void RegisterRaw()", "ImmortalItemApi|Void EnsureRegistered()",
        "ImmortalLegacyApi|Void RegisterRaw()", "ImmortalLegacyApi|Void EnsureRegistered()",
        "ImmortalCraftingApi|Void RegisterRaw()", "ImmortalCraftingApi|Void EnsureRegistered()",
        "NativeSkillGrowth|Void Ensure()", "NativeTechniqueGrowth|String Description(Int32,String)",
        "NativeTechniqueGrowth|Void RegisterBuffs()", "UpperDao|Void Register(jsonData)"
    };
    foreach (var registration in registrations)
    {
        var spec = registration.Split('|');
        if (!core.MainModule.GetType("XianTiMod." + spec[0]).Methods.Any(m => Signature(m) == spec[1]) ||
            !targetNames.Contains(spec[1])) throw new InvalidDataException(registration);
    }
    Console.WriteLine($"Metadata PASS: {targetNames.Count} direct signatures; 15 callsite checks; {registrations.Length} registrations.");

    var routes = (string[])plugin.GetType("XianJie.Korean.RegistrationHooks", true)
        .GetField("Routes", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    int reads = 0;
    foreach (var route in routes)
    {
        string[] parts = route.Split('|');
        var method = methods.Single(m => m.DeclaringType.FullName == parts[0] && Signature(m) == parts[1]);
        var expected = parts[2].Split(' ');
        string table = null;
        var observed = new List<string>();
        foreach (var code in method.Body.Instructions)
        {
            if (code.Operand is not MemberReference member) continue;
            if (code.OpCode == OpCodes.Ldsfld && member.DeclaringType?.Name == "TuJianDB") table = member.Name;
            string key = member.DeclaringType?.Name + "." + member.Name;
            if (code.OpCode == OpCodes.Ldfld && member is FieldReference f && f.FieldType.Name == "String") { }
            else if ((code.OpCode == OpCodes.Callvirt || code.OpCode == OpCodes.Call) && member is MethodReference call)
            {
                if (call.Name == "get_Item" && call.DeclaringType is GenericInstanceType generic &&
                    generic.GenericArguments.Last().Name == "String")
                    key = generic.Name == "List`1" ? "ListString" : table;
                else if (call.ReturnType.Name != "String") continue;
            }
            else continue;
            if (expected.Any(k => k.TrimStart('!') == key)) observed.Add(key);
        }
        if (!observed.SequenceEqual(expected.Select(k => k.TrimStart('!'))))
            throw new InvalidDataException("Display read drift " + route + ": " + string.Join(" ", observed));
        reads += expected.Count(k => !k.StartsWith('!'));
    }
    if (routes.Length < 21) throw new InvalidDataException("Display route inventory incomplete");
    Console.WriteLine($"UI metadata PASS: {routes.Length} methods; {reads} string reads; comparison excluded.");

    if (project == null) return;
    using var policy = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(project, "localization/exclusions.json")));
    var loads = new Dictionary<string, string>();
    foreach (var module in new[] { core.MainModule, world.MainModule })
        foreach (var method in module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody))
            foreach (var i in method.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr))
                loads.Add($"{module.Mvid}|{method.FullName}|IL_{i.Offset:x4}", Hash((string)i.Operand));
    int checkedSites = 0;
    foreach (var entry in policy.RootElement.GetProperty("verifiedCallsites").EnumerateObject())
    {
        if (!approved.Add(entry.Name) || entry.Value.GetArrayLength() == 0)
            throw new InvalidDataException("Invalid display site list: " + entry.Name);
        foreach (var id in entry.Value.EnumerateArray())
        {
            if (!loads.Remove(id.GetString(), out var actual) || actual != entry.Name)
                throw new InvalidDataException("Missing, duplicate or changed ldstr: " + entry.Name);
            checkedSites++;
        }
    }
    Console.WriteLine($"Display metadata PASS: {approved.Count} literals; {checkedSites} pinned loads.");
}

void Catalog()
{
    if (Directory.Exists(scratch)) throw new IOException("Supply a fresh scratch path");
    Directory.CreateDirectory(scratch);
    var type = plugin.GetType("XianJie.Korean.TranslationCatalog", true);
    object Row(string zh, string context, string ko) => new {
        source_sha256 = Hash(zh), context, ko
    };
    File.WriteAllText(Path.Combine(scratch, "catalog.ko.json"), JsonSerializer.Serialize(new[] {
        Row("同", "a", "하나"), Row("同", "b", "둘"), Row("唯一", "ui", "유일"), Row("说明", "item", "설명")
    }));
    File.WriteAllText(Path.Combine(scratch, "templates.ko.json"), JsonSerializer.Serialize(new[] {
        Row("甲·物", "name", "갑·{base}"),
        Row("仙界重炼的甲·物。说明\n需要境界：真仙初期。", "desc2", "{name} / {description}")
    }));
    Func<string,string> fallback = s => s == "物" ? "물건" : null;
    var constructor = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single();
    var catalog = constructor.Invoke(new object[] { scratch, fallback });
    var translate = type.GetMethod("Translate", BindingFlags.NonPublic | BindingFlags.Instance);
    string Lookup(string context, string zh) => (string)translate.Invoke(catalog, new object[] { context, zh });
    void Check(string context, string zh, string expected)
    {
        if (Lookup(context, zh) != expected)
            throw new InvalidDataException("Lookup failed: " + context);
    }
    Check("a", "同", "하나");
    Check("b", "同", "둘");
    Check("unknown", "同", "同");
    Check("unknown", "唯一", "유일");
    Check("name", "物", "물건");
    Check("name", "甲·物", "갑·물건");
    Check("desc2", "仙界重炼的甲·物。说明\n需要境界：真仙初期。", "갑·물건 / 설명");
    Check("ui", "missing", "missing");
    Console.WriteLine("Catalog PASS: 8 lookups.");

    if (project == null) return;
    // The pinned base map is test input only. Never write it to the fixture or Workshop tree.
    if (!Console.IsInputRedirected) throw new ArgumentException("Pipe the local base map to stdin");
    var map = JsonSerializer.Deserialize<Dictionary<string, string>>(Console.OpenStandardInput());
    fallback = source => map.GetValueOrDefault(source);
    string folder = Path.ChangeExtension(addon, null);
    catalog = constructor.Invoke(new object[] { folder, fallback });
    using var ledger = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(project, ".local/ledger.json")));
    var required = new Dictionary<(string, string), string>();
    foreach (var row in ledger.RootElement.GetProperty("rows").EnumerateArray())
    {
        string context = row.GetProperty("context").GetString();
        string zh = row.GetProperty("zh").GetString();
        string hash = Hash(zh);
        if (context == "dll.diagnostic" || (context == "dll.literal" && !approved.Remove(hash))) continue;
        required.Add((context, hash), zh);
    }
    Check("story.speaker", "沈青禾", "심청화");
    var registered = plugin.GetType("XianJie.Korean.RegisteredText", true);
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    object index = registered.GetConstructors(flags).Single().Invoke(new[] { catalog });
    object Invoke(string method, params object[] arguments) => registered.GetMethod(method, flags).Invoke(index, arguments);
    string View(string source) => (string)Invoke("View", source);
    // Test with the real publisher tables; the Newtonsoft assembly here is a local test reader,
    // not a reference in the addon or part of the release.
    var json = Assembly.LoadFrom(Path.Combine(data, "raw_xunity_en/plugins/XUnity.AutoTranslator/Translators/FullNET/Newtonsoft.Json.dll"));
    var jobject = json.GetType("Newtonsoft.Json.Linq.JObject");
    var item = jobject.GetProperty("Item", new[] { typeof(string) });
    object Load(string relative) => jobject.GetMethod("Parse", new[] { typeof(string) }).Invoke(null,
        new object[] { File.ReadAllText(Path.Combine(data, "raw_mod", relative + ".json")) });
    object Table(object root, string key) => item.GetValue(root, new object[] { key });
    var legacy = Table(Load("config/XianTi.ImmortalLegacy"), "tables");
    var firstItem = Table(Table(legacy, "item"), "10000001");
    string original = Table(firstItem, "name").ToString();
    if (View(original) != original) throw new InvalidDataException("Translation before registration");
    void Publish(object document, params string[] tables)
    {
        string before = document.ToString();
        foreach (string key in tables) Invoke("Publish", key, Table(document, key));
        if (before != document.ToString()) throw new InvalidDataException("Publisher mutated");
    }
    Publish(legacy, "item", "skill", "static");
    Publish(Load("config/XianTi.ImmortalCrafting"), "items");
    var growth = Load("embedded_resources/NativeSkillGrowth");
    Publish(growth, "rows", "buffs");
    Publish(Load("embedded_resources/NativeTechniqueGrowth"), "descriptions", "buffs");
    Publish(Load("embedded_resources/UpperDao"), "types", "nodes", "buffs", "discussion");
    if ((string)Invoke("ItemName", 10000001, original, true) != original ||
        (string)Invoke("ItemName", -1, original, false) != original ||
        (string)Invoke("ItemName", 10000001, original, false) == original ||
        View("沈青禾") != "沈青禾" || View("功法") != "功法")
        throw new InvalidDataException("Registration scope or custom item guard");
    var sample = Table(Table(growth, "rows"), "12000022");
    string raw = Table(sample, "descr").ToString(), hp = Table(sample, "HP").ToString();
    string translated = Lookup("NativeSkillGrowth.descr", raw);
    if (translated == raw || !raw.Contains("（attack）") ||
        (string)Invoke("Skill", 12000022, raw) != translated || (string)Invoke("Skill", -1, raw) != raw ||
        View(raw.Replace("（attack）", hp)) != translated.Replace("（attack）", hp))
        throw new InvalidDataException("Skill scope/HP display alias");
    int lookups = 0, expanded = 0, routed = 0, effects = 0;
    foreach (var name in new[] { "catalog.ko.json", "templates.ko.json" })
    {
        using var entries = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(folder, name)));
        foreach (var entry in entries.RootElement.EnumerateArray())
        {
            string context = entry.GetProperty("context").GetString();
            string hash = entry.GetProperty("source_sha256").GetString();
            string ko = entry.GetProperty("ko").GetString();
            if (!required.Remove((context, hash), out var zh)) throw new InvalidDataException("Unexpected row: " + hash);
            if (ko.Contains("{base}") || ko.Contains("{description}"))
            {
                string text = Lookup(context, zh);
                if (string.IsNullOrWhiteSpace(text) || text == zh || text.Contains("{base}") || text.Contains("{name}") ||
                    text.Contains("{description}") || text.Any(c => c >= '\u4e00' && c <= '\u9fff'))
                    throw new InvalidDataException("Unresolved composition: " + hash);
                expanded++;
            }
            else Check(context, zh, ko);
            if (name == "templates.ko.json")
            {
                string actual = View(zh);
                if (actual == zh || actual != Lookup(context, zh)) throw new InvalidDataException("Unrouted template: " + hash);
                routed++;
            }
            if (context == "UpperDao.xiaoguo")
            {
                var text = (string)Invoke("DaoEffect", zh);
                string[] Tokens(string value) => System.Text.RegularExpressions.Regex.Matches(value, @"（[^（）]*r[^（）]*）")
                    .Select(m => m.Value).ToArray();
                if (text == zh || text.Replace('（', '(').Replace('）', ')') != ko ||
                    !Tokens(zh).SequenceEqual(Tokens(text)))
                    throw new InvalidDataException("Dao formula mismatch " + hash);
                effects++;
            }
            lookups++;
        }
    }
    if (approved.Count != 0 || required.Count != 0 || expanded == 0)
        throw new InvalidDataException("Incomplete package or registry");
    if (routed != 12412 || effects != 33) throw new InvalidDataException("Registration coverage incomplete");
    Console.WriteLine($"Registration PASS: {routed} published template lookups; {effects} dao effects; originals unchanged.");
    Console.WriteLine($"Package PASS: {lookups} lookups; {expanded} dynamic expansions.");
}

static class OrderFixture
{
    public static object Slot(int avatarIndex, int slot) => null;
    public static void Core(object __result) { }
}
