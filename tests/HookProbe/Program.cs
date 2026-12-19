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
    const string dungeon = "HighRealmBeastDungeonController";
    Sites(dungeon, "EnsureUi", dungeon + "._cardsRoot", 1);
    Sites(dungeon, "Refresh", dungeon + ".CreateBeastCard", 1);
    Sites(dungeon, "CreateBeastCard", dungeon + ".CreateButton", 1);
    Sites(dungeon, "OpenShop", dungeon + "._cardsRoot", 1);
    Sites(dungeon, "CloseShop", dungeon + "._cardsRoot", 2);
    Sites("RealmAttributeLayout", "Apply", "RealmUiNumbers.ValueText", 1);
    var layout = world.MainModule.GetType("XianTiHeTiMod." + dungeon);
    var ensure = layout.Methods.Single(m => Signature(m) == "Void EnsureUi()");
    var cards = ensure.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "BeastCards");
    var factory = ensure.Body.Instructions.SkipWhile(i => i != cards)
        .TakeWhile(i => i.Operand is not MethodReference m || m.Name != "CreateRect").ToArray();
    if (!targetNames.Contains(Signature(ensure)) ||
        !targetNames.Contains("Void CreateBeastCard(Transform,HighRealmBeastDefinition,Vector2)") ||
        layout.Fields.Single(f => f.Name == "_cardsRoot").FieldType.FullName != "UnityEngine.Transform" ||
        layout.Fields.Single(f => f.Name == "_description").FieldType.FullName != "UnityEngine.UI.Text" ||
        !factory.Where(i => i.OpCode == OpCodes.Ldc_R4).Select(i => (float)i.Operand).TakeLast(4)
            .SequenceEqual(new[] { 0f, -36f, 1110f, 600f }) ||
        factory.Last().Operand is not MethodReference empty || empty.Name != "Empty")
        throw new InvalidDataException("BeastCards factory or controller drift");
    var panels = plugin.GetType("XianJie.Korean.PanelHooks", true);
    var height = panels.GetMethod("BeastHeight", BindingFlags.NonPublic | BindingFlags.Static);
    float Height(float y) => (float)height.Invoke(null, new object[] { y });
    if (Height(224) != 600 || Height(-211) != 600 || Height(-356) != 745 || Height(-501) != 890 ||
        Height(-646) != 1035 || Height(224) != 600)
        throw new InvalidDataException("Dungeon scroll range");
    Console.WriteLine("Dungeon metadata PASS: plain card root, shop toggle, 4 visible rows, 290 units of travel for 12 cards.");
    var systemPanel = game.MainModule.GetType("Tab.TabSystemPanel");
    var panelInit = systemPanel.Methods.Single(m => Signature(m) == "Void Init()");
    var rootType = game.MainModule.GetType("UIBase");
    var path = (string)panels.GetField("ReturnButton", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
    if (path != "Select/返回标题/UnSelect" ||
        panelInit.Body.Instructions.Count(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == path) != 1 ||
        systemPanel.Methods.Count(m => Signature(m) == "Void Show()") != 1 || !targetNames.Contains("Void Show()") ||
        game.MainModule.GetType(systemPanel.BaseType.FullName).BaseType.FullName != rootType.FullName ||
        rootType.Methods.Count(m => Signature(m) == "Transform GetTransform()") != 1 ||
        !targetNames.Contains("Transform GetTransform()") ||
        game.MainModule.GetType("FpBtn").BaseType.FullName != "UnityEngine.MonoBehaviour")
        throw new InvalidDataException("System panel title button drift");
    Sites("TabSystemPanel", "Show", "TabSystemPanel.Init", 1);
    Sites("TabSystemPanel", "Init", "TabSystemPanel.ReturnTittle", 1);
    Sites("CharacterAttributeUiPatch", "Postfix", "XianTiAttributeVitalsUi.Apply", 1);
    Sites("XianTiAttributeVitalsUi", "Apply", "XianTiUi.BuildAttributeText", 1);
    var fit = panels.GetMethod("TitleScale", BindingFlags.NonPublic | BindingFlags.Static);
    Tuple<float, float> ApplyTitle(object label, float x, float y, string text, float w, float line, float size) =>
        (Tuple<float, float>)fit.Invoke(null, new object[] { text, w, line, size, label, x, y });
    float Fit(string text, float w, float line, float size) =>
        ApplyTitle(new object(), 1, 1, text, w, line, size)?.Item1 ?? 1;
    const string title = "제목으로 돌아가기";
    var label = new object();
    var scale = Tuple.Create(1f, .75f);
    for (int pass = 1; pass <= 4; ++pass)
    {
        scale = ApplyTitle(label, scale.Item1, scale.Item2, title, 200, 700, 24);
        if (scale.Item1 != .5f || scale.Item2 != .375f || scale.Item1 * 24 != 12)
            throw new InvalidDataException("Title minimum compounded on pass " + pass);
    }
    // A wider area can grow back to the original scale. A second label has its own baseline.
    var restored = ApplyTitle(label, scale.Item1, scale.Item2, title, 1000, 700, 24);
    var secondLabel = new object();
    var other = ApplyTitle(secondLabel, 2, 1, title, 200, 105, 24);
    if (!other.Equals(ApplyTitle(secondLabel, other.Item1, other.Item2, title, 200, 105, 24)) ||
        restored.Item1 != 1 || restored.Item2 != .75f || Math.Abs(other.Item1 * 105 - 140) > .01 ||
        Math.Abs(other.Item2 * 210 - 140) > .01 || Math.Abs(Fit(title, 200, 210, 24) * 210 - 140) > .01 ||
        Fit(title, 200, 0, 24) != 1 || Fit(title, 0, 210, 24) != 1 || Fit(title, 200, 90, 24) != 1 ||
        Fit(title, 200, 270, 12) != 1 ||
        new[] { "返回标题", "저장", "불러오기", "설정", "단축키", "종료", "제목으로 돌아가기!", null }
            .Any(text => Fit(text, 200, 210, 24) != 1))
        throw new InvalidDataException("Title width, minimum size, scope or idempotence");
    Console.WriteLine("Title clamp PASS: 4 passes at width 200, line 700, size 24 retain scale 0.5 and size 12; restore and separate labels PASS.");
    Console.WriteLine("System panel PASS: return button path, one-line fit, unchanged short labels and native vitals route.");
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
        "NativeTechniqueGrowth|Void RegisterBuffs()", "UpperDao|Void Register(jsonData)",
        "ChaosBodyTalentRegistry|Void EnsureRegistered(Int32,String,Int32,String,String,Int32)"
    };
    foreach (var registration in registrations)
    {
        var spec = registration.Split('|');
        if (!core.MainModule.GetType("XianTiMod." + spec[0]).Methods.Any(m => Signature(m) == spec[1]) ||
            !targetNames.Contains(spec[1])) throw new InvalidDataException(registration);
    }
    Console.WriteLine($"Metadata PASS: {targetNames.Count} direct signatures; 25 callsite checks; {registrations.Length} registrations.");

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
    if (routes.Length < 38 || routes.Single(r => r.Contains("RealmUiNumbers.ValueText")) !=
        "XianTiMod.RealmAttributeLayout|Void Apply(TabShuXingPanel,Avatar,Int32)|PostHuaShenRealmApi.GetDisplayName RealmUiNumbers.ValueText")
        throw new InvalidDataException("Display route inventory incomplete");
    Console.WriteLine($"UI metadata PASS: {routes.Length} methods; {reads} string reads; comparison excluded.");

    if (project == null) return;
    using var policy = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(project, "localization/exclusions.json")));
    using var catalogFile = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Path.ChangeExtension(addon, null), "catalog.ko.json")));
    var literals = catalogFile.RootElement.EnumerateArray().Where(x => x.GetProperty("context").GetString() == "dll.literal")
        .ToDictionary(x => x.GetProperty("source_sha256").GetString(), x => x.GetProperty("ko").GetString());
    var allowed = policy.RootElement.GetProperty("verifiedCallsites");
    var fragments = (string[])plugin.GetType("XianJie.Korean.PanelHooks", true)
        .GetField("Fragments", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
    int replacements = 0;
    foreach (var route in fragments)
    {
        var parts = route.Split('|');
        var method = methods.Single(m => m.DeclaringType.FullName == parts[0] && Signature(m) == parts[1]);
        int count = 0;
        foreach (var i in method.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr))
        {
            string source = (string)i.Operand, hash = Hash(source);
            if (!literals.TryGetValue(hash, out var ko) || source == ko) continue;
            string site = $"{method.Module.Mvid}|{method.FullName}|IL_{i.Offset:x4}";
            if (!allowed.TryGetProperty(hash, out var sites) || !sites.EnumerateArray().Any(s => s.GetString() == site))
                throw new InvalidDataException("Non-display panel load: " + site);
            count++;
        }
        if (count != int.Parse(parts[2])) throw new InvalidDataException("Panel drift: " + route + " got " + count);
        replacements += count;
    }
    if (fragments.Length < 14) throw new InvalidDataException("Panel inventory incomplete");
    Console.WriteLine($"Panel metadata PASS: {fragments.Length} methods; {replacements} display-only fragments.");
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
    using (var core = AssemblyDefinition.ReadAssembly(Path.Combine(data, "raw_mod/plugins/XianTi.dll")))
    {
        var register = core.MainModule.GetType("XianTiMod.ChaosBodyTalentRegistry").Methods
            .Single(m => m.Name == "EnsureRegistered" && m.Parameters.Count == 0);
        var values = register.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr).Select(i => (string)i.Operand).ToArray();
        if (values.Length != 3) throw new InvalidDataException("Talent registration drift");
        string Talent(string source) => (string)Invoke("TalentText", source);
        Invoke("Talent", 1, values[0], values[1], values[2]);
        if (values.Any(s => Talent(s) != s)) throw new InvalidDataException("Foreign talent");
        Invoke("Talent", 9901, values[0], values[1], values[2]);
        if (Talent(values[0]) != "혼돈도조" || values.Any(s => Talent(s) == s) || Talent("功法") != "功法")
            throw new InvalidDataException("Talent display scope");
    }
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
    var dao = Load("embedded_resources/UpperDao");
    Publish(dao, "types", "nodes", "buffs", "discussion");
    const string prefix = "<color=#ffb143>【습득 조건】</color>";
    const string level = "의 도 감오가 초규문경에 도달";
    const string requirement = "\n<color=#ffb143>【경지 요구】</color>연허 이상";
    string Condition(int id, string source) => (string)Invoke("Condition", id, source);
    string other = prefix + "空间" + level;
    if (Condition(-1, other) != other || View("空间") != "공간" || View("轮回") != "윤회")
        throw new InvalidDataException("Dao toggle or foreign node");
    using var nodes = JsonDocument.Parse(Table(dao, "nodes").ToString());
    foreach (var node in nodes.RootElement.EnumerateObject())
    {
        int id = int.Parse(node.Name);
        var label = node.Value.GetProperty("Type")[0].GetInt32() switch {
            201 => ("时间", "시간"), 202 => ("空间", "공간"), 203 => ("轮回", "윤회"), _ => throw new InvalidDataException() };
        string expected = prefix + label.Item2 + level + requirement;
        if ((string)Invoke("DaoType", label.Item1) != label.Item2 || Condition(id, prefix + label.Item1 + level) != expected ||
            Condition(id, expected) != expected || Condition(id, prefix + "other" + level) != prefix + "other" + level ||
            Condition(id, prefix + label.Item1 + level + "\n<color=#ffb143>【境界要求】</color>炼虚及以上") != expected ||
            Condition(id, "unknown") != "unknown")
            throw new InvalidDataException("Dao condition or idempotence: " + id);
    }
    var progress = plugin.GetType("XianJie.Korean.RegistrationHooks", true).GetMethod("Progress",
        BindingFlags.Static | BindingFlags.NonPublic);
    if ((string)progress.Invoke(null, new object[] { "1万/497.66亿" }) != "1만/497.66억" ||
        (string)progress.Invoke(null, new object[] { "123/456" }) != "123/456")
        throw new InvalidDataException("Progress units");
    var statUnits = plugin.GetType("XianJie.Korean.RegistrationHooks", true).GetMethod("StatUnits",
        BindingFlags.Static | BindingFlags.NonPublic);
    string Stat(string s) => (string)statUnits.Invoke(null, new object[] { s });
    foreach (var (source, expected) in new[] {
        ("11.67亿", "11.67억"), ("15.92万", "15.92만"), ("4.35万/월", "4.35만/월"),
        ("-1万/月", "-1만/月"), ("0", "0"), ("1.23兆", "1.23兆"), ("亿", "亿"),
        ("王万", "王万"), ("1万年", "1万年"), ("1万/2亿", "1万/2亿"), ("", ""), (null, null)
    })
        if (Stat(source) != expected || Stat(expected) != expected)
            throw new InvalidDataException("Stat display scope or idempotence");
    Console.WriteLine("Live UI regression PASS: registered talent, dao toggles, conditions, progress, stat units and identity guards.");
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
