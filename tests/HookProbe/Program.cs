// Offline IL + pure display probe. Calls only the pinned base combat formatter,
// never Unity callbacks, Harmony patch installation, game startup or saves.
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
// The game's Managed directory is the real assembly set. XJ_MANAGED names it, XJ_GAME names one
// file inside it, and the snapshot's DumpedAssemblies is the fallback that ships only the
// CoreModule. On a real Managed copy the plugin build takes Managed/UnityEngine.dll and therefore
// never builds the forwarder, so that copy must be used here as well.
string ManagedCopy()
{
    if (Environment.GetEnvironmentVariable("XJ_MANAGED") is string managed && managed.Length != 0)
        return Path.GetFullPath(managed);
    if (Environment.GetEnvironmentVariable("XJ_GAME") is string game && game.Length != 0)
        return Path.GetDirectoryName(Path.GetFullPath(game));
    return null;
}
string Dumped() => Path.GetFullPath(Path.Combine(data, "raw_bepinex/BepInEx/DumpedAssemblies/觅长生"));
string Managed(string file) => Path.Combine(ManagedCopy() ?? Dumped(), file);
string GameFile()
{
    if (Environment.GetEnvironmentVariable("XJ_GAME") is string given && given.Length != 0)
        return Path.GetFullPath(given);
    if (ManagedCopy() is string managed) return Path.Combine(managed, "Assembly-CSharp.dll");
    return Path.GetFullPath(Path.Combine(data, "../michangsheng-data/raw/Managed/Assembly-CSharp.dll"));
}
AssemblyLoadContext.Default.Resolving += (_, name) => name.Name switch
{
    "Mono.Cecil" or "0Harmony" or "MonoMod.Utils" or "MonoMod.RuntimeDetour" or "BepInEx" =>
        Assembly.LoadFrom(Path.Combine(data, "raw_bepinex/BepInEx/core", name.Name + ".dll")),
    "LitJson" => Assembly.LoadFrom(Path.Combine(data, "raw_mod/plugins/LitJson.dll")),
    // Managed first, then the forwarder that only exists when Managed lacked the facade.
    // XJ_UNITY still overrides everything.
    "UnityEngine" => Assembly.LoadFrom(Facade()),
    "UnityEngine.CoreModule" => Assembly.LoadFrom(Managed("UnityEngine.CoreModule.dll")),
    _ => null
};
// One parse of the game's WuDao type table: the base-topic check below reads the shipped names
// from it instead of repeating names that can drift from the data.
using var wuDaoTypes = JsonDocument.Parse(File.ReadAllBytes(
    Path.Combine(data, "../michangsheng-data/Res/Effect/json/d_WuDao.py.wudaoType.json")));
string WuDaoName(int id) => wuDaoTypes.RootElement.GetProperty(id.ToString()).GetProperty("name1").GetString();
string Facade()
{
    var candidates = new List<string>();
    if (Environment.GetEnvironmentVariable("XJ_UNITY") is string chosen && chosen.Length != 0) candidates.Add(chosen);
    candidates.Add(Managed("UnityEngine.dll"));
    // The facade is a build artifact, so walk up from the probe and from the addon until the
    // artifacts bin directory that holds bin/UnityEngine.Forwarder/<config>/UnityEngine.dll.
    foreach (string start in new[] { Environment.CurrentDirectory, project ?? Environment.CurrentDirectory,
                 AppContext.BaseDirectory, Path.GetDirectoryName(addon) })
    {
        string root = Path.GetFullPath(start);
        for (int up = 0; up < 4 && root != null; up++)
        {
            // The forwarder sits under the build artifacts, so allow <root>/build/bin and <root>/bin
            // as well as <root> itself, then walk up to the directory that contains them.
            foreach (string prefix in new[] { "", "build/bin/", "bin/" })
                foreach (string config in new[] { "release", "debug", "Release", "Debug" })
                    candidates.Add(Path.Combine(root, prefix, "UnityEngine.Forwarder", config, "UnityEngine.dll"));
            root = Path.GetDirectoryName(root.TrimEnd(Path.DirectorySeparatorChar));
        }
    }
    string found = candidates.FirstOrDefault(File.Exists);
    if (found == null)
        throw new InvalidDataException("UnityEngine facade not found; build src/UnityEngine.Forwarder or set XJ_UNITY. Tried: " +
            string.Join("; ", candidates));
    return found;
}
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

static string Consumer(Instruction load)
{
    // Track the depth above this literal, not simply the next call (which may build a later argument).
    int depth = 0;
    for (var i = load.Next; i != null; i = i.Next)
    {
        if (i.OpCode == OpCodes.Br || i.OpCode == OpCodes.Br_S)
        {
            var target = (Instruction)i.Operand;
            if (target.Offset <= i.Offset) break;
            i = target.Previous;
            continue;
        }
        if (i.OpCode == OpCodes.Ret) return "ret";
        var call = i.Operand as MethodReference;
        int pop = i.OpCode.StackBehaviourPop switch {
            StackBehaviour.Pop0 => 0,
            StackBehaviour.Varpop when call != null => call.Parameters.Count +
                (call.HasThis && i.OpCode != OpCodes.Newobj ? 1 : 0),
            var op => op.ToString().Split('_').Length
        };
        if (pop > depth)
            return call != null ? call.DeclaringType.Name + "." + call.Name : i.OpCode.Name;
        depth -= pop;
        depth += i.OpCode.StackBehaviourPush switch {
            StackBehaviour.Push0 => 0, StackBehaviour.Push1_push1 => 2,
            StackBehaviour.Varpush when call?.ReturnType.Name == "Void" && i.OpCode != OpCodes.Newobj => 0,
            _ => 1
        };
    }
    throw new InvalidDataException("Unresolved consumer: " + load);
}

void Inspect()
{
    using var world = AssemblyDefinition.ReadAssembly(Path.Combine(data, "raw_mod/plugins/XianTi.HeTi.dll"));
    using var core = AssemblyDefinition.ReadAssembly(Path.Combine(data, "raw_mod/plugins/XianTi.dll"));
    using var eng = AssemblyDefinition.ReadAssembly(Path.Combine(data, "raw_xunity_en/plugins/EngTranslatorMod.dll"));
    using var output = AssemblyDefinition.ReadAssembly(addon);
    using var game = AssemblyDefinition.ReadAssembly(GameFile());
    var publisher = output.MainModule.GetType("XianJie.Korean.RegistrationHooks");
    var observer = publisher.Methods.Single(m => m.Name == "ObserveRealm");
    if (!observer.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "Personal") ||
        !publisher.NestedTypes.SelectMany(t => t.Methods).Where(m => m.HasBody && m.Name.Contains("ObserveRealm"))
            .SelectMany(m => m.Body.Instructions).Any(i => i.Operand is MethodReference call &&
                call.DeclaringType.Name == "RegisteredText" && call.Name == "PersonalRows"))
        throw new InvalidDataException("Personal registration observer missing");
    var dll = File.ReadAllBytes(game.MainModule.FileName);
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
    // The label-only initializer contains UI captions like "NPC ID(필수)", not hook signatures.
    foreach (var m in output.MainModule.Types.SelectMany(t => t.Methods).Where(m => m.HasBody &&
                 !(m.IsConstructor && (m.DeclaringType.FullName == "XianJie.Korean.PanelLabels" ||
                                       m.DeclaringType.FullName == "XianJie.Korean.KopatchLabels"))))
        foreach (var ins in m.Body.Instructions)
            if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string name && name.EndsWith(')') &&
                System.Text.RegularExpressions.Regex.IsMatch(name, @"\A[A-Za-z0-9_`\[\]]+ [A-Za-z0-9_]+\(") && !name.Contains('|'))
                targetNames.Add(name);
    foreach (var name in targetNames)
        if (!methods.Any(m => Signature(m) == name))
            throw new InvalidDataException(name);
    if (targetNames.Count < 20) throw new InvalidDataException("Hook signature inventory incomplete");
    int siteCount = 0;
    void Sites(string type, string method, string member, int count)
    {
        siteCount++;
        var m = methods.Single(m => m.DeclaringType.Name == type && m.Name == method);
        if (m.Body.Instructions.Count(i => i.Operand is MemberReference r &&
            r.DeclaringType?.Name + "." + r.Name == member) != count)
            throw new InvalidDataException(type + "." + method + ": " + member);
    }
    foreach (var (typeName, target, handler) in new[] {
        ("XianTiUi", "String BodyText(Avatar)", "BodyLoss"),
        ("CyEmail", "String GetContent(String,EmailData)", "Auction"),
        ("FpUIMag", "Void Init()", "BattleName"),
        ("SiXuTypeCell", "Void SetContent(String,Int32,String)", "Thought"),
        ("SiXuTypeCell", "Void setContent(String,String)", "Thought"),
        ("UISiXuItem", "Void SetData(SiXuData)", "ThoughtRow"),
        ("UIBiGuanGanWuPanel", "Void SetGanWu(SiXuData)", "ThoughtDetail"),
        ("UIBiGuanTuPoPanel", "Void SetTuPo(UIIconShow,String)", "RetreatTime"),
        ("LunDaoSuccess", "Void Init()", "Discussion"),
        ("LunDaoHuiHe", "Void upDateHuiHeText()", "Rounds"),
        ("LunDaoSuccess+<>c__DisplayClass10_0", "Void <MoreSlider>b__8()", "DiscussionEnd"),
        ("RealmWorldAbilityController", "Void SetStatus(String)", "LawStatus"),
        ("UILingTianPanel", "Void RefreshUI()", "Farm"),
        ("UIJuLingZhenPanel", "Void RefreshUI()", "ArrayCost"),
        ("UIMapSeaName", "Void SetTanSuoDuShow(Boolean)", "Sea"),
        ("UINPCInfoPanel", "Void SetNPCInfo()", "Favor"),
        ("TuPo.BigTuPoResultIMag", "Void ShowSuccess(Int32)", "Breakthrough"),
        ("UINPCEventSVItem", "Void SetEvent(String,String)", "EventText"),
        ("QiYu.QiYuOption", "Void Init(String,UnityAction)", "LeaveOption"),
        ("DongFuScene", "Void BuyArea(Int32,String,Int32)", "Sinks"),
        ("AvatarInfoFile", "String getSaveFirstText(GameObject,Int32,Int32)", "SaveCaption"),
        ("UIPopTip", "UIPopTipItem CreateTipObject(PopTipData)", "Reward") })
    {
        var binder = output.MainModule.GetType("XianJie.Korean.WorldUiHooks");
        var install = binder.Methods.Single(m => m.Name == "Install").Body.Instructions;
        bool bound = install.Where(i => i.Operand as string == typeName).Any(start =>
        {
            var argsAtSite = install.SkipWhile(i => i != start).TakeWhile(i =>
                i.Operand is not MethodReference call || call.Name != "Patch").Select(i => i.Operand as string).ToList();
            return argsAtSite.Contains(target) && argsAtSite.Contains(handler);
        });
        var owner = typeName == "XianTiUi" ? core.MainModule.GetType("XianTiMod.XianTiUi")
            : typeName == "RealmWorldAbilityController" ? world.MainModule.GetType("XianTiHeTiMod." + typeName)
            : game.MainModule.GetType(typeName.Replace('+', '/'));
        if (!owner.Methods.Any(m => Signature(m) == target) ||
            !binder.Methods.Any(m => m.Name == handler) || !bound)
            throw new InvalidDataException("Display binding: " + typeName + " " + target);
    }
    var callback = game.MainModule.GetType("LunDaoSuccess/<>c__DisplayClass10_0");
    if (!callback.Fields.Any(f => f.Name == "<>4__this" && f.FieldType.Name == "LunDaoSuccess") ||
        !callback.Methods.Single(m => m.Name == "<MoreSlider>b__8").Body.Instructions.Any(i => i.Operand as string == "({0}/极限)"))
        throw new InvalidDataException("LunDao slider callback drift");
    Sites("SiXuTypeCell", "SetContent", "SiXuTypeCell.SiXuContent", 1);
    Sites("UIBiGuanGanWuPanel", "SetGanWu", "UIBiGuanGanWuPanel.ShuoMingText", 1);
    Sites("UISiXuItem", "SetData", "UISiXuItem.PinJieText", 1);
    Sites("RealmWorldAbilityController", "SetStatus", "Text.set_text", 1);
    Sites("UILingTianPanel", "RefreshUI", "UILingTianPanel.LingLiSpeedText", 2);
    Sites("UILingTianPanel", "RefreshUI", "UILingTianPanel.LvPingShengYuTime", 2);
    Sites("jsonData", "InitAvatarBackpack", "UIPopTip.Pop", 1);
    Sites("Skill", "ShowScroll", "Skill.skill_Name", 2);
    Sites("Skill", "ShowScroll", "UIFightJiLu.AddText", 1);
    if (output.MainModule.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody)
            .SelectMany(m => m.Body.Instructions).Any(i => i.Operand as string == "YSGame.Fight.UIFightJiLu"))
        throw new InvalidDataException("Duplicate combat log hook");
    Sites("UIPopTip", "CreateTipObject", "Text.set_text", 1);
    Sites("DongFuScene", "BuyArea", "USelectBox.Show", 1);
    Sites("ImmortalWorldController", "ShowLine", "ImmortalNpc.Name", 1);
    Sites("ImmortalWorldController", "ShowLine", "ImmortalNpc.Title", 1);
    Sites("ImmortalWorldController", "ShowLine", "SayDialog.SetCharacterName", 1);
    Sites("ImmortalWorldController", "ShowLine", "SayDialog.Say", 1);
    Sites("ImmortalAddress", "Speech", "ImmortalAddress.ForStages", 1);
    Sites("RealmStoryController", "TryStartStory", "Say.SetStandardText", 1);
    Sites("RealmStoryController", "TryShowBreakthroughPopup", "TuPoUIMag.ShowTuPo", 1);
    Sites("AvatarSelectionRealmNameUpdater", "RefreshIfNeeded", "PostHuaShenRealmApi.GetStageDisplayName", 1);
    Sites("Press", "Talk", "SayDialog.set_StoryText", 1);
    Sites("Press", "Talk", "SayDialog.SetCharacterName", 1);
    Sites("Press", "Talk", "Press.Option", 4);
    Sites("Press", "Draw", "String.IndexOf", 2);
    Sites("Press", "Draw", "String.Replace", 2);
    Sites("Journal", "Feature", "String.Replace", 1);
    Sites("Journal", "Print", "String.Replace", 1);
    Sites("UpperGazette", "Publish", "UpperGazette.Reports", 2);
    Sites("ImmortalNpcInformation", "Render", "HighRealmBeastDetails.Lines", 1);
    Sites("ImmortalPlayerSect", "Show", "ImmortalWorldController.Show", 1);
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
    // The mod publishes its tasks through ImmortalNativeTasks.Register into TaskJsonData with
    // Type = 1 only, so the request/rumour tab (NTaskAllType) never holds a mod title and the list
    // caption table needs no request-space row. RequestSpace() keeps the two ID spaces apart.
    var nativeTasks = world.MainModule.GetType("XianTiHeTiMod.ImmortalNativeTasks")
        ?? throw new InvalidDataException("ImmortalNativeTasks missing");
    var taskRegister = nativeTasks.Methods.Single(m => m.Name == "Register" && m.Parameters.Count == 4 && m.IsStatic);
    var taskBody = taskRegister.Body.Instructions;
    // Il2Cpp-stripped references show up as a string literal, a plain build as the FieldReference
    // itself, so both spellings of NTaskAllType count as a request-space write.
    if (!taskBody.Any(i => i.Operand is FieldReference field && field.Name == "TaskJsonData") ||
        !taskBody.Any(i => i.OpCode == OpCodes.Stfld && i.Operand is FieldReference type && type.Name == "Type" &&
            i.Previous?.OpCode == OpCodes.Ldc_I4_1) ||
        taskBody.Any(i => i.Operand is string literal && literal == "NTaskAllType") ||
        taskBody.Any(i => i.Operand is FieldReference requestSpace && requestSpace.Name == "NTaskAllType"))
        throw new InvalidDataException("Task registration space");
    Console.WriteLine("Task registration PASS: Register(Int32,String,String,List`1) stores TaskJsonData Type 1, no request-space row.");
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
        "RealmTechniqueTable|Void EnsureRegistered()", "CultivationPillApi|Void RegisterRawItem()",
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
    Sites("ImmortalLocalMap", "CreateSite", "ImmortalPlayerSect.SiteName", 1);
    Sites("ImmortalLocalMap", "RefreshSiteNames", "ImmortalPlayerSect.SiteName", 1);
    Sites("ImmortalNpcInformation", "Render", "ImmortalNpcInfoLayout.Show", 2);
    Sites("SceneTextureCache", "Acquire", "SceneTextureCache.VersionKey", 1);
    Sites("TaskDescManager", "setCurTaskDesc", "TaskIndexCell.setContent", 3);
    Sites("TaskUIManager", "initZhuXianAndChuanWen", "TaskRenWuCell.setTaskInfo", 1);
    Sites("TaskUIManager", "initZhuXianAndChuanWen", "TaskRenWuCell.setWeTuoInfo", 1);
    Sites("TaskUIManager", "initWeiTuo", "TaskRenWuCell.setWeTuoInfo", 1);
    Sites("RealmTechniqueTable", "EnsureRegistered", "RealmTechniqueBooks.Register", 1);
    Sites("RealmTechniqueTable", "EnsureRegistered", "RealmTechniqueTable.RegisterTypedEntries", 1);
    Sites("RealmTechniqueTable", "EnsureRegistered", "RealmTechniqueTable.RegisterRawEntries", 1);
    Sites("UIMiniTaskPanel", "RefreshTask", "Text.set_text", 2);
    var cache = world.MainModule.GetType("XianTiHeTiMod.SceneTextureCache");
    if (cache.NestedTypes.SelectMany(t => t.Methods).Where(m => m.HasBody && m.Name.Contains("<Acquire>"))
        .SelectMany(m => m.Body.Instructions).Count(i => i.Operand is MethodReference call &&
            call.DeclaringType.FullName == cache.FullName && call.Name == "Load") != 1)
        throw new InvalidDataException("Scene lease loader changed");
    foreach (string route in new[] {
        "ImmortalNativeTasks|Void Register(Int32,String,String,List`1)",
        "ImmortalPlayerSect|String SiteName(ImmortalLocalSite,ImmortalSectState)",
        "ImmortalNpcInfoLayout|Void Show(Font,Color,String[])", "ImmortalNpcInformation|Void Render(UINPCInfoPanel)",
        "SceneTextureCache|Texture2D Load(String)", "UINPCInfoPanel|Void RefreshUI(UINPCData)",
        "TaskUIManager|Void initTaskList(Int32)",
        "SelectLunTi|Void Init()",
        "TaskDescManager|Void setCurTaskDesc(JSONObject)", "TaskDescManager|Void setChuanMiaoShu(JSONObject)",
        "TaskDescManager|Void setChuanWenWenTuo(JSONObject)", "TaskDescManager|Void setWeiTuoDesc(JSONObject)",
        "TaskDescManager|String getShengYuShiJi(JSONObject)", "UIMiniTaskPanel|Void RefreshTask()",
        "UIMiniTaskPanel|Void RefreshChuanWen()", "UIMiniTaskPanel|Void RefreshWeiTuo()",
        "SSVItem|Void set_ShowText(String)",
        "CreatedArtPanel|Text Label(Transform,String,String,Vector2,Vector2,Int32)",
        "ItemAdvancementPanel|Text Label(Transform,String,String,Vector2,Vector2,Int32)",
        "Press|Void Option(String,Action)",
        "Press|Void Label(String,Single,Single,Single,Single,Int32,Color,Action,Boolean)",
        "ChaosDaoZuLegacyChoiceController|Void Show()", "CultivationConcealmentController|Void Refresh()",
        "HighRealmBeastDungeonController|Void Refresh()"
    })
    {
        var parts = route.Split('|');
        if (!targetNames.Contains(parts[1]) || methods.Count(m => m.DeclaringType.Name == parts[0] &&
            Signature(m) == parts[1]) != 1) throw new InvalidDataException(route);
    }
    Console.WriteLine($"Metadata PASS: {targetNames.Count} direct signatures; {siteCount} callsite checks; {registrations.Length} registrations.");
    // Inventory the compiled installation calls, not method declarations or
    // translated sample strings. A registration must be reachable from Awake.
    var boundaries = new HashSet<string>();
    var installedTypes = output.MainModule.GetType("XianJie.Korean.Plugin").Methods.Single(m => m.Name == "Awake")
        .Body.Instructions.Select(i => i.Operand).OfType<MethodReference>().Where(m => m.Name == "Install")
        .Select(m => m.DeclaringType.Name).ToHashSet();
    foreach (var owner in output.MainModule.Types.Where(t => installedTypes.Contains(t.Name) || t.Name == "PanelHooks"))
    {
        var install = owner.Methods.Single(m => m.Name == "Install");
        if (owner.Name == "PanelHooks" && (!installedTypes.Contains("RegistrationHooks") ||
            !output.MainModule.GetType("XianJie.Korean.RegistrationHooks").Methods.Single(m => m.Name == "Install")
                .Body.Instructions.Any(i => i.Operand is MethodReference call &&
                    call.DeclaringType.Name == owner.Name && call.Name == "Install") ||
            !install.Body.Instructions.Any(i => i.Operand is FieldReference f && f.Name == "Fragments") ||
            !install.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "DisplayFragments") ||
            !install.Body.Instructions.Any(i => i.Operand is MethodReference patch && patch.Name == "Patch")))
            throw new InvalidDataException("Missing panel fragment dispatcher");
        var argsAtCall = new List<string>();
        foreach (var op in install.Body.Instructions)
        {
            if (op.OpCode == OpCodes.Ldstr) argsAtCall.Add((string)op.Operand);
            if (op.Operand is not MethodReference call || call.Name != "Patch" ||
                call.DeclaringType.Name != "PresentationHooks") continue;
            foreach (var arg in argsAtCall.Where(a => a.Contains('(')).TakeLast(1))
                foreach (var handler in owner.Methods.Where(m => argsAtCall.Contains(m.Name) && m.HasBody &&
                    m.Body.Instructions.Any(i => i.OpCode.Code is Code.Call or Code.Callvirt or Code.Newobj)))
                    boundaries.Add(owner.Name + "." + handler.Name + ":" + arg.Split('(')[0].Split(' ').Last());
            argsAtCall.Clear();
        }
    }
    var panelType = output.MainModule.GetType("XianJie.Korean.PanelHooks");
    var button = panelType.Methods.Single(m => m.Name == "AbilityButton").Body.Instructions;
    if (!button.Any(i => i.Operand as string == "Row") ||
        !button.Any(i => i.Operand is MethodReference m && m.Name == "AbilityRow") ||
        !output.MainModule.GetType("XianJie.Korean.WorldUiHooks").Methods.Single(m => m.Name == "BattleName")
            .Body.Instructions.Any(i => i.Operand as string == "TipsText"))
        throw new InvalidDataException("Missing completed Row/TipsText dispatch");
    var hooks = plugin.GetType("XianJie.Korean.WorldUiHooks", true);
    foreach (var (module, field) in new[] { (core.MainModule, "CoreSites"), (world.MainModule, "WorldSites") })
    {
        var tokens = (int[])hooks.GetField(field, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        int[] requiredSinks = field == "CoreSites"
            ? new[] { 0x060005a9, 0x06000172, 0x060001a4, 0x060001cc, 0x06000695, 0x0600027f }
            : new[] { 0x060006e8, 0x060006e9, 0x06000043, 0x060002c6, 0x060002ec, 0x0600088e, 0x06000315 };
        var dispatcher = output.MainModule.GetType("XianJie.Korean.WorldUiHooks").Methods.Single(m => m.Name == "Install").Body.Instructions;
        if (!installedTypes.Contains("WorldUiHooks") ||
            !dispatcher.Any(i => i.Operand is FieldReference f && f.Name == field) ||
            dispatcher.Count(i => i.Operand is MethodReference call && call.Name == "PatchDisplay") != 2)
            throw new InvalidDataException("Missing sink dispatcher: " + field);
        if (requiredSinks.Except(tokens).Any()) throw new InvalidDataException("Missing assembled UI consumer " + field);
        var owners = new HashSet<string>();
        int calls = 0;
        if (tokens.Length == 0 || tokens.Length != tokens.Distinct().Count()) throw new InvalidDataException(field);
        foreach (int token in tokens)
        {
            var method = (MethodDefinition)module.LookupToken(token);
            if (method.HasGenericParameters || method.DeclaringType.HasGenericParameters) throw new InvalidDataException(method.FullName);
            owners.Add(method.DeclaringType.FullName.Split('/')[0]);
            int before = calls;
            foreach (var i in method.Body.Instructions)
            {
                if (i.Operand is not MethodReference call) continue;
                string name = call.DeclaringType.FullName + "." + call.Name;
                string expected = name switch {
                    "UnityEngine.UI.Text.set_text" or "UnityEngine.TextMesh.set_text" or "TMPro.TMP_Text.set_text" => "String",
                    "UIPopTip.Pop" => "String,PopTipIconType", "USelectBox.Show" => "String,UnityAction,UnityAction", _ => null };
                if (expected == null) continue;
                if (string.Join(",", call.Parameters.Select(p => p.ParameterType.Name)) != expected)
                    throw new InvalidDataException(method.FullName + " " + call.FullName);
                string renderer = call.Name == "set_text" || method.Name.StartsWith("<Arts>", StringComparison.Ordinal)
                    ? "panel" : "msg";
                boundaries.Add(field + ":" + token.ToString("x8") + "/" + renderer);
                calls++;
            }
            if (before == calls) throw new InvalidDataException("No approved sink: " + method.FullName);
            boundaries.Add(field + ":" + token.ToString("x8"));
        }
        Console.WriteLine($"{field} PASS: {owners.Count} classes, {tokens.Length} callers, {calls} display operands.");
    }

    var routes = (string[])plugin.GetType("XianJie.Korean.RegistrationHooks", true)
        .GetField("Routes", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    // Small-callee guard. 20 bytes is a PROVISIONAL threshold: it is the smallest body verified
    // to be pre-empted by a caller-side transpiler so far (.local/rc-evidence/inline-repro, game
    // Mono only, no task window yet). A loop or exception handler keeps a body from being inlined,
    // so those stay allowed. The listed targets already exist and are NOT moved in this change.
    bool Inlinable(MethodDefinition m)
    {
        if (m.Body == null || m.Body.CodeSize >= 20 || m.Body.HasExceptionHandlers) return false;
        foreach (var i in m.Body.Instructions)
        {
            if (i.Operand is Instruction target && target.Offset <= i.Offset &&
                i.OpCode.FlowControl is FlowControl.Branch or FlowControl.Cond_Branch) return false;
            if (i.Operand is Instruction[] table && table.Any(t => t.Offset <= i.Offset)) return false;
        }
        return true;
    }
    var inlineExceptions = new (string Type, string Signature, string Why)[]
    {
        ("XianTiHeTiMod.ImmortalWorldController", "Void ShowInformation(String,String,List`1,Int32)",
         "outer message boundary: Show delegates here, so this is the only whole-message hook (StoryHooks.cs:26)"),
        ("XianTiHeTiMod.SpiritMainline", "String Text(String)",
         "the UI key is the identity argument to ImmortalDialogueLine.Speech; moving it changes the rank order (StoryHooks.cs:35)"),
        ("NpcController", "Void NpcSayWord(String)", "existing discussion prefix, not moved this change (RegistrationHooks.cs:135)"),
        ("PlayerController", "Void PlayerSayWord(String)", "existing discussion prefix, not moved this change (RegistrationHooks.cs:134)"),
        // Six display boundaries are small on purpose. The risk table has no caller hooked by us
        // or by a dependency, and the order test below re-derives that instead of trusting it.
        ("XianTiHeTiMod.ImmortalEncounters", "Void Tip(String)", "display boundary: inline-risk.tsv lists no hooked caller and the order test below enforces it"),
        ("XianTiHeTiMod.ImmortalWorldController", "Void Tip(String)", "display boundary: inline-risk.tsv lists no hooked caller and the order test below enforces it"),
        ("XianTiHeTiMod.ImmortalLocalDiscoveries", "Void Tip(String)", "display boundary: inline-risk.tsv lists no hooked caller and the order test below enforces it"),
        ("XianTiHeTiMod.ImmortalProduction", "Void Tip(String)", "display boundary: inline-risk.tsv lists no hooked caller and the order test below enforces it"),
        ("XianTiHeTiMod.ImmortalRealmSects", "Void Tip(String)", "display boundary: inline-risk.tsv lists no hooked caller and the order test below enforces it"),
        ("XianTiHeTiMod.ImmortalResidences", "Void Tip(String)", "display boundary: inline-risk.tsv lists no hooked caller and the order test below enforces it"),
        // MainUIMag.OpenTuJian() (11 bytes), CreatedArtPanel.Awake() (7) and UIBase.GetTransform()
        // (12) are small, but no installer patches them: the codex postfix targets
        // YSGame.TuJian.TuJianManager and the other two are Target lookups. They stay off this
        // list; a future hook on them fails the guard instead.
    };
    var inlineAllowed = inlineExceptions.Select(e => (e.Type, e.Signature)).ToHashSet();
    int reads = 0;
    foreach (var route in routes)
    {
        string[] parts = route.Split('|');
        var method = methods.Single(m => m.DeclaringType.FullName == parts[0] && Signature(m) == parts[1]);
        if (Inlinable(method) && !inlineAllowed.Contains((method.DeclaringType.FullName, parts[1])))
            throw new InvalidDataException("Small hooked route: " + parts[0] + " " + parts[1]);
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
                if (key == "Inventory2.GetItemName" && (call.HasThis || call.Parameters.Count != 2 ||
                    call.Parameters[0].ParameterType.FullName != "GUIPackage.item" || call.Parameters[1].ParameterType.Name != "String"))
                    throw new InvalidDataException("Item display overload drift");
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
        if (installedTypes.Contains("RegistrationHooks"))
            foreach (var read in expected.Where(k => !k.StartsWith('!')))
                boundaries.Add(parts[0] + ":" + read);
    }
    if (!routes.Contains("GUIPackage.Skill|Void ShowScroll(Entity,Entity,Int32)|Skill.skill_Name Skill.skill_Name"))
        throw new InvalidDataException("Combat name read coverage");
    if (routes.Length < 38 || routes.Single(r => r.Contains("RealmUiNumbers.ValueText")) !=
        "XianTiMod.RealmAttributeLayout|Void Apply(TabShuXingPanel,Avatar,Int32)|PostHuaShenRealmApi.GetDisplayName RealmUiNumbers.ValueText")
        throw new InvalidDataException("Display route inventory incomplete");
    // Resolve hook targets from the installer IL itself: the type name comes from the literal
    // that feeds Core/World/Type.GetType/a Game-style local helper, or from a tracked local or
    // field. Patch-carrying local helpers (Observe/Watch) are emitted at their call sites.
    bool Signature_Shape(string value) => value.EndsWith(')') &&
        System.Text.RegularExpressions.Regex.IsMatch(value, @"\A[A-Za-z0-9_`\[\]]+ [A-Za-z0-9_]+\(") && !value.Contains('|');
    MethodReference FollowingCall(Instruction start)
    {
        for (var i = start.Next; i != null && i.Offset - start.Offset <= 12; i = i.Next)
            if (i.Operand is MethodReference call) return call;
        return null;
    }
    MethodDefinition FindMethod(AssemblyDefinition asm, MethodReference reference) =>
        asm.MainModule.GetTypes().SelectMany(t => t.Methods).FirstOrDefault(m => m.Name == reference.Name &&
            m.DeclaringType.FullName.Replace('/', '+') == reference.DeclaringType.FullName.Replace('/', '+') &&
            m.Parameters.Count == reference.Parameters.Count);
    string HelperAsm(MethodDefinition helper)
    {
        if (helper == null || !helper.HasBody) return null;
        foreach (var i in helper.Body.Instructions)
            if (i.Operand is FieldReference f && f.DeclaringType.Name == "Compatibility" && f.Name is "Game" or "Core" or "World")
                return f.Name.ToLowerInvariant();
        return null;
    }
    bool Carries(MethodDefinition method) => method != null && method.HasBody &&
        method.Body.Instructions.Any(i => i.Operand is MethodReference c &&
            c.DeclaringType.Name == "PresentationHooks" && c.Name == "Patch");
    string Full(string asm, string name)
    {
        var module = asm switch { "core" => core, "world" => world, "eng" => eng, _ => game };
        var found = module.MainModule.GetType(name);
        if (found == null && asm == "core") found = core.MainModule.GetType("XianTiMod." + name);
        if (found == null && asm == "world") found = world.MainModule.GetType("XianTiHeTiMod." + name);
        return found?.FullName ?? name;
    }
    var hookTargets = new HashSet<(string Type, string Sig)>();
    var unresolved = new List<string>();
    var watchPairs = new List<(string Type, string Sig)>();
    foreach (var owner in output.MainModule.Types.Where(t => t.Methods.Any(m => m.Name is "Install" or "ObserveRealm")))
    foreach (var method in owner.Methods.Where(m => m.HasBody && (m.Name == "Install" || m.Name == "ObserveRealm")))
    {
        var locals = new Dictionary<int, (string Asm, string Type)>();
        var fields = new Dictionary<string, (string Asm, string Type)>();
        (string Asm, string Type)? pending = null;
        var pendingTargets = new List<(string Type, string Sig)>();
        // Observer targets: Core(name + "Table") / World(...) take an item from a literal string
        // array in the same installer, so the type list is recovered from that array, not guessed.
        var pendingTypes = new List<(string Asm, string Type)>();
        var arrays = new List<List<string>>();
        bool arrayOpen = false;
        string lastLiteral = null;
        int LocalIndex(Instruction i) => i.OpCode.Code switch
        {
            Code.Ldloc_0 or Code.Stloc_0 => 0, Code.Ldloc_1 or Code.Stloc_1 => 1,
            Code.Ldloc_2 or Code.Stloc_2 => 2, Code.Ldloc_3 or Code.Stloc_3 => 3,
            _ => (i.Operand as VariableDefinition)?.Index ?? -1
        };
        foreach (var op in method.Body.Instructions)
        {
            if (op.OpCode == OpCodes.Ldstr)
            {
                string name = (string)op.Operand;
                lastLiteral = name;
                if (arrayOpen && arrays.Count > 0) arrays[arrays.Count - 1].Add(name);
                var consumer = FollowingCall(op);
                if (consumer?.DeclaringType?.Name == "PresentationHooks" && consumer.Name is "Core" or "World")
                {
                    pending = (consumer.Name == "Core" ? "core" : "world", name);
                    continue;
                }
                if (consumer?.DeclaringType?.Name == "Assembly" && consumer.Name == "GetType")
                {
                    pending = pending?.Asm is string asm0 ? (asm0, name) : ((string, string)?)null;
                    continue;
                }
                if (consumer != null && consumer.Name != "Patch" &&
                    HelperAsm(FindMethod(output, consumer)) is string asm2)
                {
                    pending = (asm2, name);
                    continue;
                }
                if (consumer?.DeclaringType?.Name == "PresentationHooks" && consumer.Name == "Target")
                {
                    pendingTargets.Clear();
                    pending = null;
                    continue;
                }
                if (Signature_Shape(name))
                {
                    // A signature with no resolved owner is a wiring gap, not a hook we may skip.
                    if (pendingTypes.Count != 0)
                    {
                        foreach (var (asm3, host3) in pendingTypes) pendingTargets.Add((Full(asm3, host3), name));
                        pendingTypes.Clear();
                    }
                    else if (pending is { Type: string host }) pendingTargets.Add((Full(pending.Value.Asm, host), name));
                    else unresolved.Add(owner.Name + ":" + name);
                    // Never let one signature's type leak into the next call's arguments.
                    pending = null;
                    continue;
                }
                // A literal that feeds an ordinary call (GetField("id"), a comparison, a table name)
                // ends the type chain; carrying it forward attributed later signatures to that type.
                pending = null;
                continue;
            }
            else if (op.OpCode == OpCodes.Newarr && op.Operand is TypeReference element && element.Name == "String")
            {
                arrays.Add(new List<string>());
                arrayOpen = true;
            }
            // The initialiser is "newarr; dup; ldc.i4.N; ldstr item; stelem.ref ..."; anything else
            // ends it, so later literals in the method cannot join the array.
            else if (op.OpCode != OpCodes.Dup && op.OpCode != OpCodes.Stelem_Ref &&
                     !op.OpCode.Name.StartsWith("ldc", StringComparison.Ordinal))
                arrayOpen = false;
            if (op.OpCode.Code is Code.Ldloc_0 or Code.Ldloc_1 or Code.Ldloc_2 or Code.Ldloc_3 or Code.Ldloc_S or Code.Ldloc)
            {
                int index = LocalIndex(op);
                pending = locals.TryGetValue(index, out var local) ? local : ((string, string)?)null;
            }
            else if (op.OpCode.Code is Code.Stloc_0 or Code.Stloc_1 or Code.Stloc_2 or Code.Stloc_3 or Code.Stloc_S or Code.Stloc)
            {
                int index = LocalIndex(op);
                if (pending is { } stored) locals[index] = stored;
                pending = null;
                pendingTargets.Clear();
            }
            else if (op.OpCode == OpCodes.Ldsfld)
                pending = op.Operand is FieldReference f1 && fields.TryGetValue(f1.FullName, out var field) ? field : ((string, string)?)null;
            else if (op.OpCode == OpCodes.Stsfld)
            {
                if (pending is { } stored && op.Operand is FieldReference f2) fields[f2.FullName] = stored;
                pending = null;
                pendingTargets.Clear();
            }
            else if (op.OpCode == OpCodes.Ldfld && op.Operand is FieldReference chain &&
                     chain.DeclaringType.Name == "Compatibility" && chain.Name == "Main")
                pending = ("eng", "EngTranslatorMod.Main");
            else if (op.OpCode == OpCodes.Ldfld && op.Operand is FieldReference face &&
                     face.DeclaringType.Name == "Compatibility" && face.Name is "Game" or "Core" or "World")
                // The assembly is the field, so the type name is the next GetType literal.
                // Treating every Assembly.GetType as the game assembly misnamed Core/World targets.
                pending = (face.Name.ToLowerInvariant(), null);
            if (op.Operand is not MethodReference call) continue;
            if (call.DeclaringType.Name == "PresentationHooks" && call.Name is "Core" or "World" &&
                pending is null && arrays.Count > 0 && lastLiteral is string suffix &&
                op.Previous?.Operand is MethodReference concat && concat.Name == "Concat")
            {
                string asm4 = call.Name == "Core" ? "core" : "world";
                foreach (string item in arrays[arrays.Count - 1]) pendingTypes.Add((asm4, item + suffix));
            }
            // Watch(name, marker, tables, params signatures) hands the type through a local
            // function, so the literal pairs are read from the call site instead: the signature
            // array is the last string[] (its `newarr` is nearest to the call) and the type and
            // marker are the two plain literals before it. Leaving them unresolved would hide the
            // owner type that each of the nine patches targets.
            if (call.Name == "Watch" || call.Name.Contains(">g__Watch"))
            {
                // Walk back over the argument pushes: array items are the literals followed by
                // stelem.ref, the owner and marker are the two remaining literals, and a previous
                // call marks the start of this statement.
                var plain = new List<string>();
                for (var back = op.Previous; back != null; back = back.Previous)
                {
                    if (back.OpCode == OpCodes.Ldstr && back.Next?.OpCode != OpCodes.Stelem_Ref)
                        plain.Add((string)back.Operand);
                    if (plain.Count == 2) break;
                    if (back.OpCode.Code is Code.Call or Code.Callvirt or Code.Calli or Code.Ret ||
                        back.OpCode.Code is Code.Stloc_0 or Code.Stloc_1 or Code.Stloc_2 or Code.Stloc_3 or
                            Code.Stloc_S or Code.Stloc or Code.Stsfld)
                        break;
                }
                if (plain.Count != 2) throw new InvalidDataException("Watch owner name not found: " + owner.Name);
                if (arrays.Count == 0) throw new InvalidDataException("Watch signature array not found: " + owner.Name);
                foreach (string signature in arrays[^1])
                {
                    // The signature literals were first seen as unattributed; this call site is
                    // their owner, so they must not stay in the unresolved list.
                    unresolved.Remove(owner.Name + ":" + signature);
                    var pair = (Type: Full("core", plain[1]), Sig: signature);
                    watchPairs.Add(pair);
                    hookTargets.Add(pair);
                }
                // Those arrays belonged to this call only; keeping them would let a later
                // Concat helper read a stale table list.
                arrays.Clear();
                pending = null;
                pendingTargets.Clear();
                pendingTypes.Clear();
                continue;
            }
            if (call.DeclaringType.Name == "PresentationHooks" && call.Name == "Patch")
            {
                foreach (var target in pendingTargets) hookTargets.Add(target);
                pending = null;
                pendingTargets.Clear();
                pendingTypes.Clear();
            }
            else if (Carries(FindMethod(output, call)))
            {
                foreach (var target in pendingTargets) hookTargets.Add(target);
                pending = null;
                pendingTargets.Clear();
                pendingTypes.Clear();
            }
        }
        // A type or signature left mid-flight is a resolver gap, never something to drop.
        if (pendingTypes.Count != 0)
            throw new InvalidDataException("Computed hook target without a signature: " +
                string.Join(",", pendingTypes.Select(t => t.Type)));
        if (pendingTargets.Count != 0)
            throw new InvalidDataException("Hook signature left without its Patch call: " +
                string.Join(",", pendingTargets.Select(t => t.Type + " " + t.Sig)));
    }
    foreach (string route in routes)
    {
        string[] parts = route.Split('|');
        hookTargets.Add((parts[0], parts[1]));
    }
    foreach (string fragment in (string[])plugin.GetType("XianJie.Korean.PanelHooks", true)
        .GetField("Fragments", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))
    {
        string[] parts = fragment.Split('|');
        hookTargets.Add((parts[0], parts[1]));
    }
    // PatchDisplay is called from WorldUiHooks with MethodDef tokens, not signature literals. The
    // token arrays are the inventory, so resolve every token instead of trusting the comment.
    var displayBoundaries = new List<(string Type, string Sig)>();
    foreach (var (field, module) in new[] { ("CoreSites", core.MainModule), ("WorldSites", world.MainModule) })
    {
        int[] tokens = (int[])plugin.GetType("XianJie.Korean.WorldUiHooks", true)
            .GetField(field, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        foreach (int token in tokens)
        {
            MethodDefinition target = null;
            try { target = module.GetTypes().SelectMany(t => t.Methods).FirstOrDefault(m => m.MetadataToken.ToInt32() == token); }
            catch (Exception ex) { throw new InvalidDataException("Display token " + field + " 0x" + token.ToString("x8") + ": " + ex.GetType().Name); }
            var spot = (Type: target.DeclaringType.FullName, Sig: Signature(target));
            hookTargets.Add(spot);
            displayBoundaries.Add(spot);
        }
    }
    // Every assembly these hooks patch is named by the installer IL. A literal we cannot attribute
    // is a target the guard cannot inspect, so the guard fails instead of skipping it.
    if (unresolved.Count != 0)
        throw new InvalidDataException("Unresolved hook target literal: " + string.Join("; ", unresolved));
    // The nine Watch registrations are pinned as type+signature pairs: a renamed signature, a new
    // owner type or a dropped pair fails here, where a signature list that is only counted would
    // still look plausible.
    var expectedWatchPairs = new (string Type, string Sig)[]
    {
        ("XianTiMod.ImmortalItemApi", "Void RegisterRaw()"),
        ("XianTiMod.ImmortalItemApi", "Void EnsureRegistered()"),
        ("XianTiMod.ImmortalCraftingApi", "Void RegisterRaw()"),
        ("XianTiMod.ImmortalCraftingApi", "Void EnsureRegistered()"),
        ("XianTiMod.ImmortalLegacyApi", "Void RegisterRaw()"),
        ("XianTiMod.ImmortalLegacyApi", "Void EnsureRegistered()"),
        ("XianTiMod.NativeSkillGrowth", "Void Ensure()"),
        ("XianTiMod.NativeTechniqueGrowth", "Void RegisterBuffs()"),
        ("XianTiMod.UpperDao", "Void Register(jsonData)"),
    };
    if (watchPairs.Count != expectedWatchPairs.Length || watchPairs.Distinct().Count() != watchPairs.Count ||
        !expectedWatchPairs.All(expected => watchPairs.Contains(expected)))
        throw new InvalidDataException("Watch hook pairs changed: " +
            string.Join("; ", watchPairs.Select(p => p.Type + " " + p.Sig)));
    Console.WriteLine("Targets resolved by installer IL: " + hookTargets.Count + "; display tokens: " + displayBoundaries.Count +
        "; Watch pairs pinned: " + watchPairs.Count + "; unresolved literals: " + unresolved.Count + ".");

    int smallTargets = 0;
    var smallOffenders = new List<string>();
    foreach (var (type, sig) in hookTargets)
    {
        // Every module the installers patch must be searched; EngTranslatorMod lives in the base
        // translator assembly, not in the game or in the XianTi modules.
        var owner = new[] { core.MainModule, world.MainModule, eng.MainModule, game.MainModule }
            .Select(module => module.GetType(type.Replace('+', '/')))
            .FirstOrDefault(t => t != null);
        var member = owner?.Methods.FirstOrDefault(m => Signature(m) == sig);
        // An uninspectable target is a missing hook or a resolver bug; never skip it silently.
        if (member == null) throw new InvalidDataException("Hook target not found: " + type + " " + sig);
        if (!Inlinable(member)) continue;
        if (!inlineAllowed.Contains((owner.FullName, sig))) smallOffenders.Add(owner.FullName + " " + sig);
        else smallTargets++;

    }
    if (smallOffenders.Count != 0) throw new InvalidDataException("Small hook target: " + string.Join("; ", smallOffenders));
    foreach (var exception in inlineExceptions)
        if (!hookTargets.Contains((exception.Type, exception.Signature)) ||
            !methods.Any(m => m.DeclaringType.FullName == exception.Type && Signature(m) == exception.Signature && Inlinable(m)))
            throw new InvalidDataException("Stale small-hook exception: " + exception.Type + " " + exception.Signature);
    // Order condition for the small display boundaries. PatchDisplay runs inside
    // WorldUiHooks.Install, after every hook installer, so any caller we patch would be compiled
    // before its callee's transpiler is attached. Re-derive: no caller of a Tip page may be a hook
    // target (which would have to move first), and PatchDisplay must only be called from there.
    var smallBoundaries = inlineExceptions.Where(e => e.Type.StartsWith("XianTiHeTiMod.Immortal", StringComparison.Ordinal) &&
        e.Signature == "Void Tip(String)").Select(e => e.Type).ToArray();
    foreach (string boundary in smallBoundaries)
    {
        string simple = boundary.Substring(boundary.LastIndexOf('.') + 1);
        foreach (var module in new[] { core.MainModule, world.MainModule, eng.MainModule, game.MainModule })
            foreach (var caller in module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody))
            {
                bool calls = caller.Body.Instructions.Any(i => i.Operand is MethodReference call && call.Name == "Tip" &&
                    call.DeclaringType.Name == simple && call.DeclaringType.Namespace == "XianTiHeTiMod" &&
                    call.Parameters.Count == 1 && call.Parameters[0].ParameterType.Name == "String");
                if (calls && hookTargets.Contains((caller.DeclaringType.FullName, Signature(caller))))
                    throw new InvalidDataException("Caller of " + boundary + ".Tip is hooked earlier: " + caller.FullName);
            }
    }
    var displayCallers = output.MainModule.GetType("XianJie.Korean.WorldUiHooks").Methods
        .Where(m => m.HasBody && m.Body.Instructions.Any(i => i.Operand is MethodReference c && c.Name == "PatchDisplay"))
        .Select(m => m.Name).ToArray();
    if (displayCallers.Length != 1 || displayCallers[0] != "Install")
        throw new InvalidDataException("PatchDisplay is not confined to WorldUiHooks.Install: " + string.Join(",", displayCallers));
    // Installers must patch the outer method they claim, with the named postfix, and the plugin
    // start path must call them. Registration inventory alone cannot prove a live connection.
    void RequireInstall(string host, string typeLiteral, string sig, string postfix)
    {
        var type = output.MainModule.GetType("XianJie.Korean." + host);
        var install = type?.Methods.SingleOrDefault(m => m.Name == "Install" && m.HasBody);
        if (install == null) throw new InvalidDataException("Missing installer: " + host + ".Install");
        var codes = install.Body.Instructions.ToList();
        int ti = codes.FindIndex(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == typeLiteral);
        int si = codes.FindIndex(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == sig);
        if (ti < 0 || si <= ti) throw new InvalidDataException(host + ".Install does not patch " + typeLiteral + " " + sig);
        int patch = codes.FindIndex(si, i => i.Operand is MethodReference c && c.Name == "Patch" && c.DeclaringType.Name == "PresentationHooks");
        if (patch < 0 || patch - si > 8) throw new InvalidDataException(host + ".Install does not call Patch after " + sig);
        var strings = codes.Skip(si + 1).Take(patch - si - 1).Where(i => i.OpCode == OpCodes.Ldstr).ToList();
        if (strings.Count != 1 || (string)strings[0].Operand != postfix)
            throw new InvalidDataException(host + ".Install wiring drift: expected postfix " + postfix);
        if (!type.Methods.Any(m => m.Name == postfix && m.IsStatic))
            throw new InvalidDataException("Missing postfix handler: " + host + "." + postfix);
    }
    RequireInstall("TaskHooks", "TaskUIManager", "Void initTaskList(Int32)", "List");
    // The list postfix must shape captions itself; Translate alone is the old v0.2.3 behaviour
    // that still wrapped under the unread badge.
    var listPostfix = output.MainModule.GetType("XianJie.Korean.TaskHooks").Methods.Single(m => m.Name == "List" && m.HasBody);
    if (!listPostfix.Body.Instructions.Any(i => i.Operand is MethodReference c &&
            c.DeclaringType.Name == "TaskHooks" && c.Name == "ListTitle"))
        throw new InvalidDataException("initTaskList postfix does not shape list captions");
    RequireInstall("DiscussionHooks", "SelectLunTi", "Void Init()", "Init");
    var awake = output.MainModule.GetType("XianJie.Korean.Plugin").Methods.Single(m => m.Name == "Awake" && m.HasBody);
    int CallIndex(string host) => awake.Body.Instructions.ToList().FindIndex(i => i.Operand is MethodReference c &&
        c.Name == "Install" && c.DeclaringType.Name == host);
    int taskIndex = CallIndex("TaskHooks"), discussionIndex = CallIndex("DiscussionHooks"),
        worldIndex = CallIndex("WorldUiHooks"), assetIndex = CallIndex("AssetHooks");
    if (taskIndex < 0 || discussionIndex < 0) throw new InvalidDataException("Plugin.Awake does not call the display installers");
    if (!(taskIndex < worldIndex && discussionIndex < worldIndex && worldIndex < assetIndex))
        throw new InvalidDataException("Install order changed: display boundaries must be last but for assets");
    if (!awake.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "HookHits") ||
        !awake.Body.Instructions.Any(i => i.Operand is MethodReference c && c.Name == "EnableCounting") ||
        !output.MainModule.GetType("XianJie.Korean.PresentationHooks").Methods.Single(m => m.Name == "Count")
            .Body.Instructions.Any(i => i.OpCode == OpCodes.Ldsfld && i.Operand is FieldReference f && f.Name == "counting"))
        throw new InvalidDataException("Hook hit counting is not opt-in");
    if (!output.MainModule.GetType("XianJie.Korean.PresentationHooks").Methods.Any(m => m.Name == "ReportHits") ||
        !output.MainModule.GetType("XianJie.Korean.Plugin").Methods.Single(m => m.Name == "LateUpdate")
            .Body.Instructions.Any(i => i.Operand is MethodReference call && call.Name == "ReportHits"))
        throw new InvalidDataException("Hook hit diagnostics missing");
    Console.WriteLine($"Inline guard PASS: {targetNames.Count} signatures; {smallTargets} documented small targets; hook hit report wired.");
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
        boundaries.Add("PanelFragments:" + method.DeclaringType.Name + "." + method.Name);
    }
    if (fragments.Length < 14) throw new InvalidDataException("Panel inventory incomplete");
    if (Environment.GetEnvironmentVariable("XJ_UI_BINDINGS") is string report)
        File.WriteAllText(report, JsonSerializer.Serialize(boundaries.OrderBy(x => x)));
    Console.WriteLine($"Panel metadata PASS: {fragments.Length} methods; {replacements} display-only fragments.");
    var loads = new Dictionary<string, Instruction>();
    foreach (var module in new[] { core.MainModule, world.MainModule })
        foreach (var method in module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody))
            foreach (var i in method.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr))
                loads.Add($"{module.Mvid}|{method.FullName}|IL_{i.Offset:x4}", i);
    // A raw ldstr may be a key, diagnostic or format fragment. Keep this inventory
    // separate from the reviewed display gate; do not count raw overlap as UI coverage.
    var inventory = new Dictionary<string,HashSet<string>>();
    foreach (var module in new[] { core.MainModule, world.MainModule, game.MainModule })
    {
        var values = module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody)
            .SelectMany(m => m.Body.Instructions).Where(i => i.OpCode == OpCodes.Ldstr)
            .Select(i => (string)i.Operand).Where(s => s.Any(c => c >= '\u3400' && c <= '\u9fff')).ToHashSet();
        inventory.Add(module.Name, values);
        Console.WriteLine($"Raw Han ldstr: {module.Name} {values.Count} unique.");
    }
    Console.WriteLine($"Raw Han ldstr: {inventory.Values.SelectMany(s => s).Distinct().Count()} unique union.");
    using var approvedRows = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(project,
        "localization/workbatches/09_v020_missing_ui.json")));
    var gather = loads.Values.Single(i => (string)i.Operand == "采集");
    string gatherHash = Hash("采集");
    if (gather.Previous.OpCode != OpCodes.Ldfld ||
        gather.Previous.Operand is not FieldReference { Name: "Kind", DeclaringType.Name: "ImmortalNode" } ||
        Consumer(gather) != "String.op_Equality" ||
        !policy.RootElement.GetProperty("nonDisplay").TryGetProperty(gatherHash, out _) ||
        catalogFile.RootElement.EnumerateArray().Any(x => x.GetProperty("source_sha256").GetString() == gatherHash))
        throw new InvalidDataException("Node Kind comparison must not be displayed");
    int direct = 0, composed = 0;
    foreach (var row in approvedRows.RootElement.EnumerateArray())
    {
        var hash = row.GetProperty("source_sha256").GetString();
        var load = loads[row.GetProperty("callsite").GetString()];
        // Direct UI calls and intermediate display values are different evidence.
        // Never treat a comparison, dictionary lookup or unknown consumer as a display call.
        switch (Consumer(load))
        {
            case "GameObejetUtils.SetText": case "Text.set_text": case "UIPopTip.Pop":
            case "USelectNum.Show": case "ImmortalWorldController.Show": case "ImmortalWorldController.Tip":
            case "LianXuDomainController.ShowTip": case "TribulationContinuation.TryPop":
            case "ChaosDaoZuLegacyChoiceController.CreateButton": case "CreatedArtPanel.Button":
            case "HighRealmBeastDungeonController.CreateButton": case "ItemAdvancementPanel.Button":
            case "RealmAbilityUiFactory.Create": case "RealmWorldAbilityController.CreateButton":
            case "RealmWorldAbilityController.CreateLabeledInput":
                direct++;
                break;
            case "String.Concat": case "String.Replace": case "String.get_Chars":
            case "Choice..ctor": case "ImmortalDialogueLine.Speech":
            case "List`1.Add": case "Dictionary`2.Add": case "JSONObject.SetField":
            case "ret": case "stelem.ref": case "stfld": case "stind.ref": case "stloc.s":
                composed++;
                break;
            default: throw new InvalidDataException("Unreviewed literal consumer: " + hash);
        }
        var rule = row.GetProperty("context").GetString() switch {
            "dll.dynamic" => "dynamicCallsites", "dll.literal" => "verifiedCallsites",
            "dll.message" or "dll.ui" => "uiCallsites", _ => throw new InvalidDataException(hash)
        };
        if (policy.RootElement.GetProperty(rule).GetProperty(hash).EnumerateArray().Single().GetString()
            != row.GetProperty("callsite").GetString()) throw new InvalidDataException("Wrong context " + hash);
    }
    Console.WriteLine($"P2-4 PASS: Kind equality excluded; batch 09 {direct} UI calls, {composed} intermediate consumers.");
    int checkedSites = 0;
    foreach (string rule in new[] { "verifiedCallsites", "uiCallsites", "dynamicCallsites" })
    foreach (var entry in policy.RootElement.TryGetProperty(rule, out var sitesByHash)
        ? sitesByHash.EnumerateObject().ToArray() : Array.Empty<JsonProperty>())
    {
        if (policy.RootElement.GetProperty("nonDisplay").TryGetProperty(entry.Name, out _) ||
            !approved.Add(entry.Name) || entry.Value.GetArrayLength() == 0)
            throw new InvalidDataException("Invalid display site list: " + entry.Name);
        foreach (var id in entry.Value.EnumerateArray())
        {
            if (!loads.Remove(id.GetString(), out var actual) || Hash((string)actual.Operand) != entry.Name)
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
        if (context == "dll.diagnostic" || (context is "dll.literal" or "dll.message" or "dll.ui" or "dll.dynamic" && !approved.Remove(hash))) continue;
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
    const BindingFlags stat = BindingFlags.NonPublic | BindingFlags.Static;
    object Pure(string typeName, string method, params object[] args) =>
        plugin.GetType("XianJie.Korean." + typeName, true).GetMethod(method, stat).Invoke(null, args);
    Func<string,string,string> resolve = Lookup;
    bool Chinese(string s) => s.Any(c => c >= '\u3400' && c <= '\u9fff');
    // Build display fixtures from the real publisher config, without executing the mod.
    string Stage(JsonElement entry, int levelNo, bool passive)
    {
        long Number(string field) => entry.TryGetProperty(field, out var p) ? p.GetInt64() : 0;
        long AtLevel(string field) => Number(field) * levelNo / 5;
        var lines = new List<string>();
        string start = $"第{levelNo}层。";
        if (passive)
        {
            if (Number("incomingDamageReductionPercent") > 0) lines.Add($"受到的伤害降低{AtLevel("incomingDamageReductionPercent")}%");
            if (Number("outgoingDamageBonusPercent") > 0) lines.Add($"高阶神通伤害提高{AtLevel("outgoingDamageBonusPercent")}%");
            int element = (int)Number("passiveElement");
            string school = element < 0 ? "任意" : "金木水火土剑"[element] + "系";
            var buff = Number("passiveBuff");
            string target = buff is 1 or 2 or 9 ? "敌方" : "自身";
            lines.Add($"施展有灵气消耗的{school}神通后，{target}获得【{entry.GetProperty("passiveName").GetString()}】×{(levelNo+1)/2}（本功法最多补至{(buff == 15 ? 3 : 32)}层；同状态功法取最高值；原版神通同样生效）");
            return start + $"主修修炼速度：{Number("cultivationSpeedPerLevel") * levelNo}/月。装备后" +
                   string.Join("；", lines) + "。同类功法加成取最高值。";
        }
        if (Number("damage") > 0) lines.Add($"造成{AtLevel("damage")}点高阶伤害");
        if (Number("healAmount") > 0) lines.Add($"恢复{AtLevel("healAmount")}点气血");
        if (Number("restoreXianTiAmount") > 0) lines.Add($"恢复{AtLevel("restoreXianTiAmount")}点仙体");
        if (Number("flowBuff") > 0)
            lines.Add($"按施法前{(Number("flowBuff") <= 2 ? "敌方" : "自身")}【{entry.GetProperty("flowName").GetString()}】层数提高伤害，每层5%，最多25%；结算后叠加1层。上界神通叠层最高32层，不削减已有层数");
        return start + string.Join("；", lines) + $"。消耗{Number("auraCost")}点{"金木水火土"[(int)Number("auraElement")]}灵气。";
    }
    var ids = new HashSet<int>();
    using var arts = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/config/XianTi.RealmTechniques.json")));
    foreach (var row in arts.RootElement.GetProperty("realms").EnumerateArray().Concat(
             arts.RootElement.GetProperty("additional").EnumerateArray()))
    foreach (string kind in new[] { "technique", "ability" })
    {
        var art = row.GetProperty(kind);
        if (!art.GetProperty("enabled").GetBoolean()) continue;
        int id = art.GetProperty("id").GetInt32();
        string name = art.GetProperty("name").GetString();
        string desc = art.GetProperty("description").GetString();
        int book = id + 20000000;
        string bookText = desc + "\n需要境界：炼虚";
        Invoke("RealmRow", "item", book, name, id.ToString(), bookText);
        if ((string)Invoke("ItemName", book, name, true) != name || View(id.ToString()) != id.ToString() ||
            Chinese((string)Invoke("ItemName", book, name, false)) || Chinese(View(bookText)))
            throw new InvalidDataException($"Realm book {book} name={View(name)} text={View(bookText)}");
        for (int levelNo = 1; levelNo <= 5; ++levelNo)
        {
            int key = levelNo == 1 ? id : checked(id * 10 + levelNo);
            if (!ids.Add(key)) throw new InvalidDataException("Realm ID collision");
            string stage = Stage(art, levelNo, kind == "technique");
            Invoke("RealmRow", kind == "technique" ? "StaticSkillJsonData" : "_skillJsonData", key, name, stage, stage);
            string actual = (string)Invoke("Skill", key, stage);
            string Numbers(string text) => string.Join("|", System.Text.RegularExpressions.Regex.Matches(text, @"\d+").Select(m => m.Value));
            if ((string)Invoke("CombatName", key, name) != (string)Invoke("Skill", key, name) ||
                (string)Invoke("CombatName", key, "青岚城") != "青岚城")
                throw new InvalidDataException("Combat name identity " + key);
            if (Chinese(actual) || Numbers(stage) != Numbers(actual) || !actual.StartsWith(levelNo + "층") || Chinese((string)Invoke("Skill", key, name)) ||
                (string)Invoke("Skill", -1, stage) != stage || (string)Invoke("Skill", key, "空间") != "空间")
                throw new InvalidDataException($"Realm skill {key}: {actual}");
        }
        Invoke("RealmCodex", id, desc);
        foreach (string grade in new[] { "灵阶下品", "仙阶上品" })
            if (Chinese((string)Invoke("CodexQuality", id, grade)) ||
                (string)Invoke("CodexQuality", -1, grade) != grade || (string)Invoke("Codex", id, grade) != grade)
                throw new InvalidDataException("Codex quality scope " + id);
        if (Chinese((string)Invoke("Codex", id, desc)) || (string)Invoke("Codex", 850001, name) != name ||
            Chinese((string)Invoke("Skill", id, bookText)))
            throw new InvalidDataException($"Realm codex {id}: {View(desc)}");
    }
    // CreatedArtRecipe.Build tier 0, serial 0; mimic JSONObject.str, never
    // pre-register the name. Reusing the ID after changing saves must fail closed.
    const string personalDesc = "第5层。主修修炼速度：10800/月。装备后高阶神通气血与仙体回复提高20%。同类功法加成取最高值。";
    const string chosen = "青岚城";
    var recipe = new Dictionary<string,object> {
        ["TechniqueEnabled"] = true, ["TechniqueId"] = 850000, ["TechniqueName"] = chosen };
    var personalRow = new Dictionary<string,object>();
    foreach (string field in new[] { "name", "descr", "TuJiandescr" })
        personalRow[field] = new Dictionary<string,string> { ["str"] = field == "name" ? chosen : personalDesc };
    Func<string,int,object> readPersonal = (table, key) =>
        table == "StaticSkillJsonData" && key == 8500005 ? personalRow : null;
    Invoke("PersonalRows", new[] { recipe }, readPersonal);
    if (Chinese((string)Invoke("Skill", 8500005, personalDesc)) ||
        (string)Invoke("Skill", 8500005, chosen) != chosen ||
        (string)Invoke("Skill", 850000, personalDesc) != personalDesc ||
        (string)Invoke("Skill", 8500005, personalDesc + "!") != personalDesc + "!")
        throw new InvalidDataException("Personal ID/name boundary");
    const string progressLine = "<color=#c09e5c>【진척도】</color>第5층   <color=#c09e5c>【수련 속도】</color>10800";
    if ((string)Invoke("SkillProgress", 8500005, progressLine) != progressLine.Replace("第", "") ||
        (string)Invoke("SkillProgress", -1, progressLine) != progressLine)
        throw new InvalidDataException("Personal tooltip level");
    Invoke("PersonalRows", Array.Empty<object>(), readPersonal);
    if ((string)Invoke("Skill", 8500005, personalDesc) != personalDesc)
        throw new InvalidDataException("Stale personal ID");
    if (ids.Count != 320) throw new InvalidDataException("Expected 320 realm IDs");
    Invoke("RealmRow", "item", 9901001, "鸿蒙仙元丹", "修为+1亿（仅化神后期修为圆满后可服用）", "");
    if ((string)Invoke("ItemName", 9901001, "鸿蒙仙元丹", false) != "홍몽선원단" ||
        (string)Invoke("ItemName", 9901001, "鸿蒙仙元丹", true) != "鸿蒙仙元丹" ||
        Chinese(View("修为+1亿（仅化神后期修为圆满后可服用）"))) throw new InvalidDataException("Pill registration guard");
    Console.WriteLine("Realm PASS: 64 books, 320 config-derived level fixtures, numbers, codex, pill, custom and foreign guards.");
    string Format(string value) => (string)Pure("DynamicTextTranslator", "Format", "npc.card", value, resolve);
    string[] card = { "境界：炼虚 · 32%", "年龄：123年    寿元：1.2亿年", "灵体上限：15万", "资质：13    悟性：12",
        "遁速：98    神识：1万", "行动：引灵使  状态：정상", "好感：0    关系：相识    性格：正道", "身份：驻地 도우  标签：修士" };
    void Output(string label, string value)
    {
        Console.WriteLine(label + ": " + value);
        if (Chinese(value) || !value.Any(c => c >= '가' && c <= '힣'))
            throw new InvalidDataException(label + " unresolved: " + value);
    }
    string Panel(string value) => (string)Pure("DynamicTextTranslator", "Format", "panel", value, resolve);
    string Choice(string value) => (string)Pure("DynamicTextTranslator", "Format", "story.choice", value, resolve);
    string Vertical(string value) => string.Join("\n", value.ToCharArray());
    var missing = new SortedSet<string>();
    void Audit(string source, string target, string expected = null)
    {
        if (string.IsNullOrWhiteSpace(target) || Chinese(target) || (expected != null && target != expected))
            missing.Add(source + " => " + target);
    }
    foreach (var entry in required)
    {
        string renderedEntry = Lookup(entry.Key.Item1, entry.Value);
        // ImmortalAddress.Speech substitutes the protected title after catalog lookup.
        if (entry.Value.Contains("{玩家称呼}"))
        {
            if (!renderedEntry.Contains("{玩家称呼}")) throw new InvalidDataException("Lost title");
            renderedEntry = renderedEntry.Replace("{玩家称呼}", "도우");
        }
        Audit(entry.Value, renderedEntry);
    }
    using var worldData = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "raw_mod/config/XianTi.ImmortalWorld.json")));
    int nodeCount = 0;
    foreach (var node in worldData.RootElement.GetProperty("nodes").EnumerateArray())
    {
        string name = node.GetProperty("name").GetString();
        Audit(name, Panel(Vertical(name)), Vertical(Lookup("ImmortalWorld.name", name)));
        nodeCount++;
    }
    using var campaignData = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "raw_mod/StoryPacks/ImmortalMainline/mainline.json")));
    string campaign = campaignData.RootElement.GetProperty("introduction").GetString() +
        "\n\n当前目标：接下名册调查\n地点：太初仙域 → 接引台 → 仙籍殿\n所需境界：真仙初期";
    var checks = campaignData.RootElement.GetProperty("chapters")[0].GetProperty("steps")[0].GetProperty("investigations");
    foreach (string questReport in new[] { campaign,
        campaign + "\n查证进度 0/2\n· 问清失名者与经手人\n· 核验原卷封存",
        campaign + "\n查证进度 1/2\n✓ 问清失名者与经手人：" + checks[0].GetProperty("finding").GetString() + "\n· 核验原卷封存" })
        Audit(questReport, (string)Pure("TemplateFormatter", "Information", "仙路长明", "story.info", questReport, resolve));
    Audit("接下「仙路长明」的差事？", (string)Pure("WorldUiHooks", "TranslateMessage", "接下「仙路长明」的差事？", resolve));
    Audit("만象图鉴", Panel("만象图鉴"), "만상도감");
    var uiFix = File.ReadAllBytes(Path.Combine(data, "raw_koreapatch/plugins/KoreanUIFixes.dll"));
    if (Convert.ToHexString(SHA256.HashData(uiFix)).ToLowerInvariant() !=
        "2137697b3429844c711b8e33552d049e9bc257b6e3fb131d02ed71b07a8df802")
        throw new InvalidDataException("Recheck base combat formatter");
    var fixes = Assembly.Load(uiFix);
    var rewrite = fixes.GetType("KoreanUIFixes.SiXuEffect", true).GetMethod("Rewrite", stat)
        .CreateDelegate<Func<string,string>>();
    var etc = File.ReadLines(Path.Combine(data, "raw_koreapatch/plugins/Translations/etc.txt"))
        .Select(x => x.Split('¤')).Where(x => x.Length == 2).ToLookup(x => x[0], x => x[1]);
    using var baseGame = AssemblyDefinition.ReadAssembly(GameFile());
    string[] Literals(string type, string method) => baseGame.MainModule.GetType(type).Methods
        .Single(m => m.Name == method).Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr)
        .Select(i => (string)i.Operand).ToArray();
    var init = Literals("SiXuData", "Init");
    var detail = Literals("LingGuangMag", "ClickLingGuangCell");
    string Literal(string[] il, string token) => il.Single(x => x == token);
    string thoughtPrefix = Literal(detail, "<color=#DE5900>思绪：</color>");
    string typePrefix = Literal(detail, "<color=#DE5900>说明：</color>对");
    string effectStart = Literal(init, "对");
    string effectMid = Literal(init, "之道的感悟提升<color=#");
    string effectEnd = Literal(init, "</color>点");
    if (!detail.Contains(effectMid) || !detail.Contains(effectEnd) || etc[effectMid].Distinct().Count() != 2)
        throw new InvalidDataException("Recheck discussion IL and etc.txt");
    string Thought(string s) => (string)Pure("DisplayPatterns", "Insight", s, resolve);
    string gameTables = Path.Combine(data, "../michangsheng-data/Res/Effect/json");
    var topics = wuDaoTypes;
    using var rates = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(gameTables, "d_LunDao.py.LunDaoLingGuangXiaoLv.json")));
    int cases = 0;
    // DaoDiscussionSafety.IsTopic -> UpperDao.IsType (not base-only 21/22).
    foreach (int id in Enumerable.Range(1, 10).Concat(Enumerable.Range(201, 3)))
    {
        string Field(string field) => id < 201
            ? topics.RootElement.GetProperty(id.ToString()).GetProperty(field).GetString()
            : Table(Table(Table(dao, "types"), id.ToString()), field).ToString();
        string name = Field("name1");
        string localized = id < 201 ? map[name] : Lookup("UpperDao.name1", name);
        Audit(name, Thought(name), localized);
        string title = $"<color=#cfcea8>对{name}的感悟</color>";
        Audit(title, Thought(title), $"<color=#cfcea8>{localized}에 관한 깨달음</color>");
        string desc = $"在217年11月12日你与林沐心论道时，对{name}产生了感悟";
        Audit(desc, Thought(desc));
        foreach (string notePrefix in new[] { thoughtPrefix, etc[thoughtPrefix].First() })
            Audit("thought detail", Thought(notePrefix + desc), etc[thoughtPrefix].First() + Thought(desc));
        if (!Thought(desc).Contains(localized)) throw new InvalidDataException(desc);
        foreach (var rate in rates.RootElement.EnumerateObject())
        {
            int grade = rate.Value.GetProperty("PinJie").GetInt32();
            int days = 360 / rate.Value.GetProperty("SiXvXiaoLv").GetInt32();
            string shortName = Field("name");
            string effect = $"对{shortName}之道的感悟提升<color=#79796E>{days}</color>点";
            string amount = $"<color=#79796E>{days}</color>";
            string expectedEffect = $"{localized} 감오 +{amount}";
            Audit(effect, Thought(effect), expectedEffect);
            // EngTranslatorMod substitutes whole ldstr operands, not substrings.
            // Replay both duplicates in etc.txt, then the actual Init postfix.
            foreach (string stem in (id >= 201 ? new[] { shortName, Lookup("UpperDao.name", shortName) } : new[] { shortName }))
            foreach (string middle in etc[effectMid].Distinct())
            {
                string tail = stem + middle + "097689>" + days + etc[effectEnd].First();
                string before = etc[effectStart].First() + tail;
                string expected = expectedEffect.Replace("79796E", "097689");
                Audit(before, Thought(before), expected);
                Audit("SiXuEffect", Thought(rewrite(before)), expected);
                Audit("detail effect", Thought(etc[typePrefix].First() + tail), "<color=#DE5900>설명:</color> " + expected);
            }
            Audit("mixed title", Thought(etc[effectStart].First() + localized + "的感悟"), $"{localized}에 관한 깨달음");
            Audit("quality", Thought($"{grade}品"), $"{grade}품");
            cases++;
        }
    }
    if (cases != 91) throw new InvalidDataException("Discussion table drift");
    string Ability(string row) => (string)Pure("PanelHooks", "AbilityRow", row, resolve);
    const string npcPrefix = "1024　홍길동 · 도우　";
    foreach (var (kind, place) in new[] { ("大地图", "大地图节点12"), ("大地图", "宁州"),
        ("场景", "宁州"), ("副本", "宁州 · 节点12") })
    {
        string source = npcPrefix + "[" + kind + "] " + place;
        string rowText = Ability(source);
        Audit(source, rowText);
        if (!rowText.StartsWith(npcPrefix + "[" + Lookup("panel", kind) + "] ") ||
            Ability(rowText) != rowText || (place.EndsWith("12") && !rowText.EndsWith("12")))
            throw new InvalidDataException(source);
    }
    string npcCustom = "1024　金之道 · 时间　[场景] 宁州";
    if (!Ability(npcCustom).StartsWith("1024　金之道 · 时间　[") || Ability("1024　[副本] 宁州") != "1024　[副本] 宁州")
        throw new InvalidDataException("NPC prefix guard");
    foreach (string source in new[] { "临阵退却视为败北，取消备战不耗灵蕴。", "太虚兽渊挑战不可跳过",
        "游历遭遇迎战，可撤离战前界面后选择通报或避让" })
        Audit(source, (string)Pure("WorldUiHooks", "BattleTip", source, resolve), Lookup("dll.literal", source));
    if ((string)Pure("WorldUiHooks", "BattleTip", "大地图", resolve) != "大地图")
        throw new InvalidDataException("Unrelated fight tips");
    Audit("base patch mixed date", Thought("在0001년 1월 1일你与울지만균论道时，对검도产生了感悟"),
        "0001년 1월 1일, 울지만균 도우와 논도하다가 검도에 대한 깨달음을 얻었다.");
    Audit("mixed remaining rounds", Thought("(剩余四회합)"), "(4회합 남음)");
    Audit("zero remaining rounds", Thought("(剩余零回合)"), "(0회합 남음)");
    Audit("points", Thought("悟道点+2(12/30)"), "오도점+2(12/30)");
    Audit("limit", Thought("(325/极限)"), "(325/최대)");
    Audit("duration", Thought("1年2月3日"), "1년 2개월 3일");
    Console.WriteLine($"Discussion PASS: {cases} name × quality/efficiency fixtures.");
    string Finished(string s) => (string)Pure("DisplayPatterns", "Render", s, resolve);
    string Popup(string s) => (string)Pure("DynamicTextTranslator", "Format", "journal.reward", s, resolve);
    string Tip(string s) => (string)Pure("WorldUiHooks", "TranslateMessage", s, resolve);
    Audit("salary currency", Tip("领得俸禄 12000灵石。"), "봉록 영석 12000개 수령.");
    Audit("purchase currency", Tip("消耗36000灵石，购买青霄蕴元丹 ×1。以灵石结算。"));
    Audit("roster", Panel("청운문门人名册（共12人）"), "청운문 문인 명부(총 12명)");
    if (Tip("青云门十年开山，已有10名炼气、筑基弟子入门（22/50）。") !=
        "青云门 " + Tip("十年开山，已有10名炼气、筑基弟子入门（22/50）。"))
        throw new InvalidDataException("Player sect name changed");
    Audit("pill", Tip("服用青霄蕴元丹：修为 +1亿；需自行突破，不增加丹毒。"),
        "청소온원단 복용: 수위 +1억. 직접 돌파해야 하며 단독은 늘지 않습니다.");
    Audit("grade", Panel("灵阶  →  仙阶"), "영품  →  선품");
    Audit("inn", Panel("客房每月300灵石；余下5日。"), "객실은 매달 영석 300개. 남은 기간: 5일.");
    if ((string)Pure("SaveDisplayHooks", "LocalizeJournal", "217年11月   青岚城离开太玄剑宗。", resolve) !=
        "217년 11월   青岚城, 태현검종에서 떠나다.") throw new InvalidDataException("Journal actor overwritten");
    Audit("advance", Tip("锈渍铁剑 ×1 已提升至灵阶。"), "녹슨 철검 ×1 승급 완료: 영품.");
    foreach (var (word, consonant, vowel, expected) in new[] {
        ("화진교", "이", "가", "화진교가"), ("능소검종", "이", "가", "능소검종이"),
        ("금홍검파", "을", "를", "금홍검파를"), ("청련선종", "을", "를", "청련선종을") })
        if ((string)Pure("KoreanParticles", "With", word, consonant, vowel) != expected)
            throw new InvalidDataException("Particle helper failed: " + expected);
    Audit("war attack no-batchim", Finished("金虹剑派进攻竹山宗，攻占山门。"),
        "금홍검파가 죽산종을 공격, 산문을 점령했습니다.");
    Audit("war attack batchim", Finished("凌霄剑宗进攻青莲仙宗，遭守军击退。"),
        "능소검종이 청련선종을 공격, 수비군에 격퇴됐습니다.");
    Audit("war attack mixed", Finished("化尘教进攻凌霄剑宗，未能迫降。"),
        "화진교가 능소검종을 공격, 복속에 실패했습니다.");
    Audit("war attack object-vowel", Finished("青莲仙宗进攻金虹剑派，遭守军击退。"),
        "청련선종이 금홍검파를 공격, 수비군에 격퇴됐습니다.");
    Audit("page", Panel("2 / 2 页 · 13组"), "2 / 2쪽 · 13묶음");
    Audit("skill", Panel("天刃诀 · 第5层"), "천인결 · 제5층");
    Audit("golden selection", Panel("金源金丹（九品）\n气血上限 +270　修炼速度 +18%\n战斗开始时，额外吸收两点金系灵气。"));
    Audit("loot", Tip("获得：天元神丹 ×2、定神珠 ×1、银月花 ×2。"), "획득: 천원신단 ×2, 정신주 ×1, 은월화 ×2.");
    Audit("quest option", Choice("初入仙域（交付）"), "선역 첫걸음(완료 보고)");
    Audit("promotion is not a member name", Choice("登记晋升 · 长老"));
    Audit("decree without stage", Tip("道祖敕命已生效：NPC 20001 的境界、寿元、战斗属性与悟道已更新。"));
    Audit("multiple NPCs", Tip("找到多个匹配 NPC，请输入数字 ID：20001 도우；20002 도인"));
    Audit("survey", Choice("细查潮门夹壁 · 1日"), "조문 협벽 세밀히 살피기 · 1일");
    Audit("discovery", Tip("启封取药\n耗时 3 日\n收获：天蝉灵叶 ×2\n完成后此处的其他处置将关闭。"));
    Audit("vein", Tip("听岚别院\n下品灵脉 · 1级（人界同等设施的10倍）\n升至下品灵脉 · 2级（人界同等设施的12倍）\n消耗100000灵石，是否继续？"));
    const string interrupted = "未知条目\n奖励：35千灵石";
    if (Tip(interrupted) != "未知条目\n보상: 천영석 35개" || Panel(interrupted) != Tip(interrupted) ||
        Choice(interrupted) != Tip(interrupted)) throw new InvalidDataException("Independent row lost");
    Func<string,string,string> interruptedLookup = (_, _) => throw new System.Text.RegularExpressions.RegexMatchTimeoutException();
    const string use = "服用青霄蕴元丹：修为 +1亿；需自行突破，不增加丹毒。";
    if ((string)Pure("DisplayPatterns", "Render", use, interruptedLookup) != use ||
        (string)Pure("WorldUiHooks", "TranslateMessage", use, interruptedLookup) != use)
        throw new InvalidDataException("Timeout escaped display boundary");
    const string patrol = "巡守接过消息，路人已被带往安全处。";
    Audit("report", Tip(patrol), "순찰대가 소식을 전달받아 행인을 안전한 곳으로 대피시켰습니다.");
    Audit("report reward", Tip(patrol + " 获得千灵石12。"),
        "순찰대가 소식을 전달받아 행인을 안전한 곳으로 대피시켰습니다. 천영석 12개를 획득했습니다.");
    Audit("suppression", Tip("你的威压罩住阵脚，来犯者弃阵而逃。 获得千灵石99。"));
    Audit("avoid", Tip("你绕过纷争，继续游历。"));
    Audit("newspaper count", Tip("群仙录送达 3 期，已收入旧卷。"), "군선록 3권이 도착하여 지난 호에 보관했습니다.");
    Audit("backpack", Popup("初始化怪物背包出现问题，检查怪物ID:9842"), "요수의 가방을 초기화하지 못했습니다. 요수 ID를 확인하세요: 9842");
    Audit("boosted", Finished("灵气供给 <color=#99d0d1>75(50+25)</color>/月"), "영기 공급 <color=#99d0d1>75(50+25)</color>/월");
    Audit("normal", Finished("灵气供给 <color=#99d0d1>50</color>/月"), "영기 공급 <color=#99d0d1>50</color>/월");
    Audit("golden core", Finished("气血+25、修炼速度+30%、화灵根权重+3、금灵根权重+5"),
        "기혈 +25, 수련 속도 +30%, 화 영근 가중치 +3, 금 영근 가중치 +5");
    Audit("golden core 143", Finished("气血+250、修炼速度+16%\n战斗初始灵气数+1"),
        "기혈 +250, 수련 속도 +16%\n전투 시작 영기+1");
    Audit("golden core 144", Finished("气血+270、修炼速度+18%\n战斗初始灵气数+2"),
        "기혈 +270, 수련 속도 +18%\n전투 시작 영기+2");
    const string fallbackItem = "显示物品时出现异常，请检查是否有Mod错误等。按住Ctrl+E将删除出现异常的物品。";
    string ItemError(string s) => (string)Pure("DisplayPatterns", "ItemError", s, resolve);
    foreach (var (label, errorKind) in new[] { ("技能", "기술"), ("物品", "물품"), ("秘术", "비술") })
    {
        string suffix = $"错误的{label}ID:17291";
        string error = $"잘못된 {errorKind} ID: 17291";
        Audit(label, ItemError(suffix), error);
        foreach (string desc in new[] { fallbackItem, map[fallbackItem] })
            Audit(label + " description", ItemError(desc + suffix), map[fallbackItem] + " " + error);
        foreach (string incomplete in new[] { "未登记描述" + suffix, fallbackItem + suffix + "后缀",
                     "气血+250、修炼速度+16%\n未登记描述" })
            if (ItemError(incomplete) != incomplete || Finished(incomplete) != incomplete) throw new InvalidDataException(incomplete);
    }
    Audit("save", Finished("[cab25b]境界：[-][fff0a4]진선 초기\n[cab25b]时长：[-][fff0a4]212年4月23日"),
        "[cab25b]경지: [-][fff0a4]진선 초기\n[cab25b]기간: [-][fff0a4]212년 4월 23일");
    // Exercise the base patch's actual pure AddTextPrefix. The addon must neither
    // look up personal names as panel text nor apply a second combat formatter.
    var combat = fixes.GetType("KoreanUIFixes.CombatLog", true).GetMethod("AddTextPrefix", stat);
    const string custom = "青岚城";
    if (Lookup("panel", custom) == custom) throw new InvalidDataException("Need a name collision");
    foreach (int id in new[] { 850000, 850031, 860000, 860031, 8500312, 8600315, -1 })
    {
        string name = (string)Invoke("CombatName", id, custom);
        if (name != custom) throw new InvalidDataException("Personal name replaced");
        foreach (bool heal in new[] { true, false })
        {
            string line = "<color=#aeee7f>도우</color>对<color=#f27a2b>요수</color>释放了<color=#f6c73c>" + name +
                "</color>" + (heal ? ",回复<color=#ffec96>-375</color>点生命" : ",造成<color=#ffec96>375</color>点伤害");
            if (Finished(line) != line) throw new InvalidDataException("Combat passed through panel lookup");
            object[] argsAtLog = { line };
            combat.Invoke(null, argsAtLog);
            string expected = "<color=#aeee7f>도우</color>의 <color=#f6c73c>青岚城</color> → <color=#f27a2b>요수</color>" +
                (heal ? ", 생명 <color=#ffec96>375</color> 회복" : ", 피해 <color=#ffec96>375</color>");
            if ((string)argsAtLog[0] != expected) throw new InvalidDataException("Combat output " + argsAtLog[0]);
        }
    }
    Console.WriteLine("Composition PASS: item 10000, cores 143/144, custom combat names and positive recovery.");
    Audit("farm year", Finished("剩3年4月"), "3년 4개월 남음");
    Audit("farm month", Finished("剩7月"), "7개월 남음");
    Audit("map", Finished("探索度 87%"), "탐색도 87%");
    Audit("favor", Finished("100 (满)"), "100 (최대)");
    Audit("sect", Popup("你在청람검종的声望提升了17"), "청람검종에서의 명성이 17 상승했습니다.");
    Audit("alchemy", Finished("在炼制丹药时由于药引错误，药性未能中和，仅炼制成3颗회춘단。"),
        "연단 중 약인을 잘못 써서 약성이 중화되지 못해 회춘단 3알만 만들었다.");
    foreach (var invalid in new[] { "未知内容。 获得千灵石3。", patrol + " 获得千灵石2。附加",
        "灵气供给 <color=#99d0d1>75(50+25)</color>/月附加", "初始化怪物背包出现问题，检查怪物ID:未知" })
        if (Finished(invalid) != invalid) throw new InvalidDataException(invalid);
    Audit("farm supply", Panel("灵气供给 <color=#99d0d1>{0}({1}+{2})</color>/月"),
        "영기 공급 <color=#99d0d1>{0}({1}+{2})</color>/월");
    Audit("reputation", Panel("你在{0}的声望提升了{1}"), "{0}에서의 명성이 {1} 상승했습니다.");
    Audit("alchemy event", Panel("在炼制丹药时由于药引错误，药性未能中和，仅炼制成{Num}颗{danyao}。"),
        "연단 중 약인을 잘못 써서 약성이 중화되지 못해 {danyao} {Num}알만 만들었다.");
    Audit("선로장명 2/2", Panel("선로장명（2/2）\n所需境界：真仙初期\n查证进度 0/2\n· 问清失名者与经手人"));
    Audit("travel", Panel("是否花费347灵石传送至青岚城？"), "영석 347개를 써서 청람성 방면으로 전송하시겠습니까?");
    Audit("day", Panel("休息结束，已调养53日。"), "휴식 완료. 53일 동안 몸을 돌봤습니다.");
    const string opaque = "已加入青岚城，列为弟子。";
    if ((string)Pure("DisplayPatterns", "Render", opaque, resolve) != opaque ||
        Panel("此地需达到未录地名。") != "此地需达到未录地名。" ||
        Panel("此地需达到真仙初期。附加") != "此地需达到真仙初期。附加")
        throw new InvalidDataException("Partial substitution in opaque/unknown/trailing text");
    const string trail = "青岚城  ›  柳市长街  ›  百草堂  （离开：返回上层）";
    Audit(trail, Panel(trail), "청람성  ›  유시장가  ›  백초당  (나가기: 상위 지역으로)");
    const string journal = "현재 목표: 逆雨\n장소: 青岚灵域 → 引灵台\n在引灵台与沈青禾交谈。";
    Audit(journal, (string)Pure("TemplateFormatter", "Information", "灵界风云", "story.info", journal, resolve),
        "현재 목표: 거꾸로 내리는 비\n장소: 청람영역 → 인령대\n인령대에서 심청화와 이야기한다.");
    if ((string)Invoke("ItemName", 8765013, "群仙录", false) != "군선록" ||
        (string)Invoke("ItemName", 8765013, "群仙录", true) != "群仙录" ||
        (string)Pure("DynamicTextTranslator", "Format", "journal.rank", "조낙릉 · 第1名", resolve) != "조낙릉 · 1위" ||
        (string)Pure("DynamicTextTranslator", "Format", "journal.reward", "群仙录 x 1 획득", resolve) != "군선록 x 1 획득" ||
        Panel(trail.Replace("百草堂", "未录地名")) != trail.Replace("百草堂", "未录地名"))
        throw new InvalidDataException("Runtime journal, item or trail regression");
    string renewal = "道友的名帖还在册上。下回送报是217年11月，便是闭关百年，也少不了一卷。";
    Audit(renewal, Panel(renewal));
    foreach (var (label, expectedLabel) in new[] {
        ("217年11月刊    ·    两界纪事", "217년 11월호    ·    양계 기사"),
        ("藏报  15  卷", "보관 중인 소식지 15권"),
        ("下期送达  222年11月", "다음 호 배달: 222년 11월") })
        Audit(label, Panel(label), expectedLabel);
    if (!Panel(renewal).Contains("217년 11월")) throw new InvalidDataException("Press renewal date");
    if (nodeCount != 89) throw new InvalidDataException("Node inventory drift");
    foreach (var (name, expected) in new[] { ("玉骨寒潭","옥골한담"), ("玄荒天城","현황천성"),
        ("万兽林","만수림"), ("洗髓潭","세수담") })
        Audit(name, Panel(Vertical(name)), Vertical(expected));
    foreach (var (zh, ko) in new[] {
        ("迎战攻城魔兽（炼虚初期） · 胜得千灵石60", "공성 마수 상대하기(연허 초기) · 승리 시 천영석 60개"),
        ("迎战攻城魇兽（炼虚初期） · 胜得千灵石60", "공성 염수 상대하기(연허 초기) · 승리 시 천영석 60개"),
        ("通报巡守并护送路人 · 1日 · 千灵石12", "순찰대에 알리고 행인 호송 · 1일 · 천영석 12개"),
        ("协助修补护城禁制 · 1日 · 万灵石2 → 千灵石30", "호성 금제 보수 돕기 · 1일 · 만영석 2개 → 천영석 30개"),
        ("避让离开（无损失）", "회피 후 이탈(손실 없음)"),
        ("来一份新报（30灵石）", "새 호 한 부 구매(30 영석)"),
        ("长订，五年一期（共500灵石）", "정기 구독, 오 년마다 한 호(총 500 영석)"),
        ("翻阅旧报", "지난 호 열람"), ("告辞", "작별하기") })
        Audit(zh, Choice(zh), ko);
    using var localData = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "raw_mod/config/XianTi.ImmortalLocalMaps.json")));
    foreach (var encounter in localData.RootElement.GetProperty("encounters").EnumerateArray())
    {
        string intro = "玄荒天城 · " + encounter.GetProperty("name").GetString() + "\n" + encounter.GetProperty("opening").GetString();
        Audit(intro, (string)Pure("TemplateFormatter", "Information", null, "story.dialogue", intro, resolve));
        foreach (string field in new[] { "outcome", "helpOutcome" })
            if (encounter.TryGetProperty(field, out var outcome))
                Audit(field, Tip(outcome.GetString() + " 获得千灵石31。"));
        string enemy = encounter.GetProperty("enemy").GetString();
        string job = encounter.GetProperty("aid").GetString() + " · 7日 · 万灵石2 → 千灵石103";
        Audit(job, Choice(job));
        string extra = enemy == "" ? encounter.GetProperty("help").GetString() + " · 2日 · 千灵石15" :
            "迎战" + enemy + "（炼虚初期） · 胜得千灵石61";
        Audit(extra, Choice(extra));
    }
    foreach (string unknown in new[] { "玉\n骨\n未\n译", "境界：未译新词", "万灵石 · 未译", "1日 · 未译" })
        if (Panel(unknown) != unknown) throw new InvalidDataException("Partial replacement " + unknown);
    File.WriteAllLines(Path.Combine(scratch, "missing.txt"), missing);
    Console.WriteLine($"Display corpus: {required.Count} catalog entries, {nodeCount} vertical names; missing={missing.Count}");
    if (missing.Count != 0) throw new InvalidDataException(string.Join("\n", missing.Take(8)));
    Output("NPC", Format("温行舟"));
    var copy = card.ToArray();
    var rows = (string[])Pure("WorldUiHooks", "Rows", card, resolve);
    foreach (string line in rows) Output("Card", line);
    if (rows.Length != 8 || !card.SequenceEqual(copy) || ReferenceEquals(rows, card) || rows.Any(Chinese) || !rows[7].Contains("도우") ||
        !rows[1].Contains("1.2억년") || rows.Any(s => Format(s) != s))
        throw new InvalidDataException("NPC card: " + string.Join(" / ", rows));
    if (Chinese(Format("种族：人    性别：女")) || Chinese(Format("灵根：金5  木4  水3  火2  土1")) ||
        Format("1234") != "1234" || Format("이미 한국어") != "이미 한국어" || Format("npc_key") != "npc_key")
        throw new InvalidDataException("Combat card or identity guard");
    foreach (var (sex, expectedSex) in new[] { ("公", "수컷"), ("母", "암컷") })
    {
        string[] beast = { "境界：炼虚", sex == "公" ? "气血：800" : "灵体：900", "遁速：98    神识：1万",
            "种族：妖族    性别：" + sex, "灵根：金5  木4  水3  火2  土1" };
        var before = beast.ToArray();
        var translatedRows = (string[])Pure("WorldUiHooks", "Rows", beast, resolve);
        if (ReferenceEquals(beast, translatedRows) || !before.SequenceEqual(beast) || translatedRows.Length != 5 ||
            translatedRows.Any(Chinese) || !translatedRows[3].EndsWith(expectedSex))
            throw new InvalidDataException("Beast: " + string.Join(" / ", translatedRows));
    }
    Console.WriteLine("P2-3 PASS: cloned 5-row beast cards, 수컷/암컷; no Han.");
    const string sect = "青岚宗";
    Func<string,string,string> guarded = (ctx, value) => value.Contains(sect)
        ? throw new InvalidDataException("User name entered dictionary") : Lookup(ctx, value);
    if (Lookup("story.info", sect) != "청람종") throw new InvalidDataException("Sect collision fixture");
    foreach (var (home, expectedHome) in new[] { ("青岚城", "청람성"),
        ("太初仙域 → 栖霞洞天", "태초선역 → 서하동천"), ("太初仙域 → 莲华天池", "태초선역 → 연화천지"),
        ("北寒仙域 → 暖玉谷", "북한선역 → 난옥곡") })
    {
        string info = sect + "\n驻地：" + home + " → " + sect + "\n宗主：도인　门人：2 / 50\n议事堂 1级　传法阁 1级　灵田 1级";
        string report = (string)Pure("TemplateFormatter", "Information", "宗门事务", "story.info", info, guarded);
        if (!report.StartsWith(sect + "\n주둔지：" + expectedHome + " → " + sect + "\n", StringComparison.Ordinal))
            throw new InvalidDataException("Sect collision: " + report);
    }
    Console.WriteLine("P2-A PASS: single node and 3 real residence paths; both custom sect slots protected.");

    using var batch = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(project, "localization/workbatches/09_v020_missing_ui.json")));
    var features = batch.RootElement.EnumerateArray().Where(r =>
        r.GetProperty("key").GetString() is "HeTi.us_1081a.09a312559218" or
            "HeTi.us_108bf.6a81f07ba7f5" or "HeTi.us_1096a.fb8b06d8e63e").ToArray();
    if (features.Length != 3) throw new InvalidDataException("Default feature inventory");
    foreach (var feature in features)
    {
        string zh = feature.GetProperty("zh").GetString(), ko = feature.GetProperty("ko").GetString();
        string localized = (string)Pure("SaveDisplayHooks", "LocalizeJournal", zh + "\n本期暂无确讯。\n", resolve);
        if (Chinese(localized) || localized != ko + "\n" + Lookup("journal.body", "本期暂无确讯。") + "\n")
            throw new InvalidDataException("Default feature: " + localized);
    }
    Console.WriteLine("P2-B PASS: 3 multiline default features with following item; no Han.");
    var articles = batch.RootElement.EnumerateArray().Where(r => r.GetProperty("zh").GetString().Contains('｜')).ToArray();
    if (articles.Length != 19) throw new InvalidDataException("Report inventory");
    for (int j = 0; j < articles.Length; j++)
    {
        string zh = articles[j].GetProperty("zh").GetString(), ko = articles[j].GetProperty("ko").GetString();
        string prefixZh = j < 9 ? "灵界来书 · " : "仙界来书 · ";
        string prefixKo = j < 9 ? "영계 서신 · " : "선계 서신 · ";
        string source = prefixZh + zh.Replace("｜", "\n　　");
        string expectedArticle = prefixKo + ko.Replace("｜", "\n　　");
        string printed = "卷首特稿　" + source + "\n12年3月   " + source;
        string localized = (string)Pure("SaveDisplayHooks", "LocalizeJournal", printed, resolve);
        if (Chinese(localized) || localized != "권두 특집　" + expectedArticle + "\n12년 3월   " + expectedArticle)
            throw new InvalidDataException("Journal: " + localized);
    }
    Console.WriteLine("P2-5 PASS: all 19 reports, feature and dated entries after native split.");
    string tracker = @"主线·静修处\n地点：返回宁州 → 界环阵槽\n目标：静修处";
    string Display(string value, bool owned) => (string)Pure("TaskHooks", "Render", value, owned, resolve);
    string side = "支线·仙路长明·第二章·雾海来客";
    if (Chinese(Display(side, true)) || Display(side, false) != side)
        throw new InvalidDataException("Side campaign chapter ownership");
    string[] mission = { "主线 · 第一章 · 初入灵界", "不限时", "借声", "地点：青岚灵域 → 青岚城 → 柳市长街",
        "到柳市长街与沈青禾会合。", "钟下", "青岚灵域 → 青岚城 → 听岚客栈", "进客栈大堂找掌柜投宿。",
        "进场自动触发，取消后重进或点告示续办。", "引灵台雨水逆流，水下有人以宁州故友的暗号向你报平安。" };
    foreach (var (zh, ko) in new[] { ("主线·第一章·初入灵界", "제일장 · 영계에 첫발을 딛다"),
        ("主线·灵界·第5章·白峰断路", "영계 · 제5장 · 백봉의 단절"), ("主线 · 灵界 · 第五章 · 白峰断路", "영계 · 제오장 · 백봉의 단절") })
    {
        string shown = Display(zh, true);
        if (Chinese(shown) || !shown.EndsWith(ko) || Display(zh, false) != zh)
            throw new InvalidDataException("Chapter: " + shown);
    }
    Console.WriteLine("P2-1 PASS: compact/spaced chapter titles, optional domain, Han and Arabic numbers.");
    foreach (string line in mission) Output("Mission", Display(line, true));
    string[] objectives = { mission[2], mission[3].Substring(3), mission[4], mission[8] };
    string restored = Display(string.Join(@"\n", objectives), true);
    Output("Tracker", restored);
    if (!restored.Split('\n').SequenceEqual(objectives.Select(x => Display(x, true))) || restored.Contains(@"\n"))
        throw new InvalidDataException("Tracker lines");
    string tracked = Display(tracker, true);
    if (tracked.Count(c => c == '\n') != 2 || Chinese(tracked) || Display(tracker, false) != tracker ||
        Display("不限时", true) == "不限时" || Display("不限时", false) != "不限时")
        throw new InvalidDataException("Task scope: " + tracked);
    foreach (string sign in new[] { "静修处", "返回宁州", "界环阵槽" })
    {
        string vertical = string.Join("\n", Format(sign).ToCharArray());
        Output("Sign", vertical);
        if (Chinese(vertical) || !vertical.Contains('\n')) throw new InvalidDataException("Sign " + sign);
    }
    string rich = Format("<color=#cc00ff><b>境界</b></color>：炼虚");
    if (Chinese(rich) || !rich.StartsWith("<color=#cc00ff><b>") || !rich.Contains("</b></color>"))
        throw new InvalidDataException("Rich text");
    Console.WriteLine("World PASS: cloned 8-row mixed NPC card, combat labels, rich text, tracker escapes, 3 vertical signs.");
    void CheckMaps()
    {
        string maps = Path.Combine(folder, "assets/local-maps");
        // Unity native calls cannot run on this host. Check PNG dimensions and inflate every
        // scanline independently; a decoder that fails/throws must hand control to Load.
        object Decode(byte[] bytes)
        {
            int Number(int pos) => System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(pos, 4));
            if (Number(16) != 1280 || Number(20) != 720 || bytes[24] != 8 || bytes[25] != 2 || bytes[28] != 0) return null;
            using var payload = new MemoryStream();
            for (int i = 8; i + 12 <= bytes.Length; )
            {
                int length = Number(i);
                if (length < 0 || length > bytes.Length - i - 12) return null;
                if (Number(i + 4) == 0x49444154) payload.Write(bytes, i + 8, length);
                i += length + 12;
            }
            payload.Position = 0;
            using var stream = new System.IO.Compression.ZLibStream(payload, System.IO.Compression.CompressionMode.Decompress);
            var scanline = new byte[1280 * 3 + 1];
            for (int row = 0; row < 720; row++)
            {
                stream.ReadExactly(scanline);
                if (scanline[0] > 4) return null;
            }
            return stream.ReadByte() == -1 ? bytes : null;
        }
        object Read(string dir, string name, Func<byte[],object> decoder) => Pure("AssetHooks", "Read", dir, name, decoder);
        foreach (string name in new[] { "frost-trading-hall-v1.png", "spirit-artisan-bazaar-v1.png", "immortal-moon-market-v1.png" })
        {
            if (Read(maps, name, Decode) == null || Read(maps, name, _ => null) != null ||
                Read(maps, name, _ => throw new IOException()) != null || Read(scratch, name, Decode) != null)
                throw new InvalidDataException("Map load: " + name);
            var damaged = File.ReadAllBytes(Path.Combine(maps, name));
            damaged[0] = 0;
            File.WriteAllBytes(Path.Combine(scratch, name), damaged);
            if (Read(scratch, name, b => b) != null || Read(maps, "../local-maps/" + name, Decode) != null)
                throw new InvalidDataException("Map guard: " + name);
            Console.WriteLine("Map PASS: " + name + " decoded; corrupt fallback.");
        }
        Console.WriteLine("Maps PASS: 3 PNG streams, allowlist, missing, damaged, decode failure and exception; Unity LoadImage NOT_RUN.");
    }
    CheckMaps();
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

    // v0.2.3 display regressions: the three screens that kept Han on 5090.
    // Use the plugin's own Show() path so the panel rows and catalog rows are the real ones.
    plugin.GetType("XianJie.Korean.Plugin", true).GetField("Catalog", BindingFlags.NonPublic | BindingFlags.Static)
        .SetValue(null, catalog);
    string Topic(int id, string value) => (string)Pure("DiscussionHooks", "TopicName", id, value);
    const string hintKorean = "선택이 많을수록 난이도가 높아지니, 도우는 신중하게 선택하십시오.";
    foreach (var (id, zh, ko) in new[] { (201, "时间之道", "시간의 도"), (202, "空间之道", "공간의 도"),
        (203, "轮回之道", "윤회의 도") })
        if (Topic(id, zh) != ko || Chinese(Topic(id, zh)) || Topic(id, ko) != ko)
            throw new InvalidDataException("Upper topic " + id + ": " + Topic(id, zh));
    // Base topics 1-10 stay as the game set them. Their names come from the shipped
    // d_WuDao.py.wudaoType.json rows (神之道, 体道, 气道, ...), never from a hand-written list, so
    // a data change cannot make this check pass on a stale name. The guard is the id range, so a
    // source outside 201-203 is returned unchanged whatever its name.
    foreach (int id in Enumerable.Range(1, 10))
    {
        string zh = WuDaoName(id);
        if (Topic(id, zh) != zh) throw new InvalidDataException("Base topic touched " + id + ": " + Topic(id, zh));
    }
    foreach (var (id, zh) in new[] { (200, "时间之道"), (204, "时间之道"), (200, "未知道") })
        if (Topic(id, zh) != zh) throw new InvalidDataException("Base topic touched " + id + ": " + Topic(id, zh));
    if (Hint("选择越多难度越高,道友谨慎选择") != hintKorean)
        throw new InvalidDataException("Hint: " + Hint("选择越多难度越高,道友谨慎选择"));
    // XUnity may hand a label a partially replaced string. The hook boundary reads the game's
    // original through UiTreeLocalizer.Source first, so Hint only accepts the reviewed sentence and
    // leaves a stale mixed form alone instead of translating half of it.
    // The pre-fix build still translates the mixed form; the negative run against it skips this.
    if (Environment.GetEnvironmentVariable("XJ_SCAN_NEGATIVE") != "1" &&
        Hint("选择越多难度越高, 도우谨慎选择") != "选择越多难度越高, 도우谨慎选择")
        throw new InvalidDataException("Hint scope: mixed XUnity form");
    foreach (string near in new[] { "选择越多难度越高,道友谨慎抉择", "选择越少难度越高,道友谨慎选择",
        "选择越多难度越高, 道友谨慎选择", "道友谨慎选择", hintKorean })
        if (Hint(near) != near) throw new InvalidDataException("Hint scope: " + near);
    bool Request(int type, bool chuanWen) => (bool)Pure("TaskHooks", "RequestSpace", type, chuanWen);
    if (!Request(2, false) || !Request(0, true) || Request(1, false) || Request(0, false))
        throw new InvalidDataException("Task ID space");
    string Task(string value, bool owned) => (string)Pure("TaskHooks", "Render", value, owned, resolve);
    if (Task("主线·第一章·初入灵界", true) == "主线·第一章·初入灵界" ||
        Chinese(Task("主线·第一章·初入灵界", true)))
        throw new InvalidDataException("Task list owned title");
    foreach (string baseLine in new[] { "主线·第一章·初入灵界", "支线·雪岭旧事", "不限时" })
        if (Task(baseLine, false) != baseLine) throw new InvalidDataException("Base task changed: " + baseLine);

    // v0.2.3 badge fix: every caption the mod publishes breaks after its section head so the first
    // line stays clear of the unread badge, while the detail and tracker captions keep the whole
    // title. The list cell, the detail window and the story window must name the same chapter the
    // same way: the KOPATCH rows and the catalog rows used to disagree on the chapter title.
    string ListTitle(string value) => (string)Pure("TaskHooks", "ListTitle", value);
    foreach (string empty in new[] { "", null })
        if (ListTitle(empty) != empty) throw new InvalidDataException("Empty caption: " + empty);
    var sep = new System.Text.RegularExpressions.Regex(@"\s*·\s*");
    string[] Pieces(string caption) => sep.Split(caption);
    string Title(string caption) => Pieces(caption).Last();
    bool Marker(string piece) => System.Text.RegularExpressions.Regex.IsMatch(piece, "^제[0-9일이삼사오육칠팔구십백천]+장$");
    // The realm words the catalog publishes for 灵界 / 仙界 / 支线. A caption whose head piece is not
    // one of them (or one of the two campaign tags) keeps its old shape, so these are a spec.
    string[] realmWords = { "영계", "선계", "지선" };
    // The expected head is computed from the source, never from the translation. The source caption
    // names the section (灵界 / 仙界 / 支线) and the chapter (第一章 / 第5章), and the source spelling
    // picks the Korean marker: a Chinese numeral reads 제육장, a digit reads 제6장. Reading them off
    // the translation made a wrong number agree with itself (v0.2.3 shipped «지선 · 제6장» for 第六章).
    string[] realmSources = { "灵界", "仙界", "支线" };
    var chapterSource = new System.Text.RegularExpressions.Regex(@"^第[0-9一二三四五六七八九十百]+章$");
    string KoreanChapter(string marker)
    {
        string number = marker.Substring(1, marker.Length - 2);
        const string numerals = "一二三四五六七八九十";
        string[] readings = { "일", "이", "삼", "사", "오", "육", "칠", "팔", "구", "십" };
        if (number.Length == 1 && numerals.IndexOf(number[0]) >= 0) number = readings[numerals.IndexOf(number[0])];
        return "제" + number + "장";
    }
    string SourceChapter(string zh) => Array.Find(Pieces(zh), p => chapterSource.IsMatch(p));
    // The story-window title of every chapter, from the reviewed workbatches the package ships.
    if (project == null) throw new InvalidDataException("PROJECT_ROOT is required for the story caption check");
    var story = new Dictionary<string, string>();
    foreach (string name in new[] { "05_mainline_spirit.json", "06_mainline_immortal.json", "07_sideline_storypacks.json" })
    {
        using var batchFile = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(project, "localization/workbatches", name)));
        foreach (var row in batchFile.RootElement.EnumerateArray())
        {
            string zh = row.GetProperty("zh").GetString(), ko = row.GetProperty("ko").GetString();
            // A chapter title row wins over a step row that reuses the same source string.
            if (row.GetProperty("key").GetString().EndsWith(".title", StringComparison.Ordinal) || !story.ContainsKey(zh))
                story[zh] = ko;
        }
    }
    int captions = 0;
    void Caption(string zh, string storyZh)
    {
        string full = Task(zh, true), list = ListTitle(zh);
        string[] pieces = Pieces(full), lines = list.Split('\n');
        string sourceRealm = Array.Find(Pieces(zh), p => Array.IndexOf(realmSources, p) >= 0);
        string realm = sourceRealm == null ? null : realmWords[Array.IndexOf(realmSources, sourceRealm)];
        string sourceChapter = SourceChapter(zh);
        string marker = sourceChapter == null ? null : KoreanChapter(sourceChapter);
        string head;
        if (marker == null) head = pieces[0];
        else if (Array.Find(pieces, Marker) != marker || pieces.Count(Marker) != 1 ||
            (realm != null && Array.IndexOf(pieces, realm) < 0))
            throw new InvalidDataException("Chapter head: " + zh + " -> " + list);
        else head = realm == null ? marker : realm + " " + marker;
        string expected = storyZh == null ? Title(full)
            : story.TryGetValue(storyZh, out var ko) ? Title(ko) : throw new InvalidDataException("Story title: " + storyZh);
        if (lines.Length != 2 || lines[0] != head || head.Length > 8 || lines[1] != expected ||
            Title(full) != lines[1] || Chinese(list) || Chinese(full) || full.Contains('\n') ||
            ListTitle(list) != list || ListTitle(full) != list || ListTitle(full.Replace(" · ", "·")) != list)
            throw new InvalidDataException("List caption: " + zh + " -> " + list);
        captions++;
    }
    // Every title the mod publishes: the story pack chapters, the side campaign, the world quests
    // and the sect duties. The chapter rows also prove the list cell, the detail window and the
    // story window name the same chapter the same way.
    using var mainline = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/StoryPacks/SpiritMainline/mainline.json")));
    using var continuation = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/StoryPacks/SpiritMainline/continuation.draft.json")));
    using var immortalPack = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/StoryPacks/ImmortalMainlineNew/mainline.draft.json")));
    using var sidePack = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/StoryPacks/ImmortalMainline/mainline.json")));
    using var world = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/config/XianTi.ImmortalWorld.json")));
    using var maps = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/config/XianTi.ImmortalLocalMaps.json")));
    int chapters = 0;
    void Chapters(JsonDocument pack, Func<JsonElement, string> source)
    {
        foreach (var c in pack.RootElement.GetProperty("chapters").EnumerateArray())
        {
            Caption(source(c), c.GetProperty("title").GetString());
            chapters++;
        }
    }
    Chapters(mainline, c => "主线·" + c.GetProperty("title").GetString());
    Chapters(continuation, c => "主线·灵界·第" + c.GetProperty("number").GetInt32() + "章·" + c.GetProperty("title").GetString());
    Chapters(immortalPack, c => "主线·仙界·第" + c.GetProperty("number").GetInt32() + "章·" + c.GetProperty("title").GetString());
    if (chapters != 19) throw new InvalidDataException("Campaign chapter inventory: " + chapters);
    Chapters(sidePack, c => "支线·仙路长明·" + c.GetProperty("title").GetString());
    foreach (var quest in world.RootElement.GetProperty("quests").EnumerateArray())
        Caption("仙界委托·" + quest.GetProperty("name").GetString(), null);
    // The NPC quests register under the same 仙界委托 head: Sync() joins ImmortalWorldConfig.Current
    // with ImmortalNpcConfig.Current before the single quest loop (XianTi.HeTi.decompiled.cs:17737,
    // :17873). The pack ships 7 of them next to the 11 world quests.
    using var npcQuests = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/config/XianTi.ImmortalNpcs.json")));
    foreach (var quest in npcQuests.RootElement.GetProperty("quests").EnumerateArray())
        Caption("仙界委托·" + quest.GetProperty("name").GetString(), null);
    var placeNames = world.RootElement.GetProperty("nodes").EnumerateArray()
        .ToDictionary(n => n.GetProperty("id").GetString(), n => n.GetProperty("name").GetString());
    foreach (var duty in maps.RootElement.GetProperty("sects").EnumerateArray())
        Caption("宗门事务·" + placeNames[duty.GetProperty("node").GetString()], null);
    if (captions != 59) throw new InvalidDataException("Task caption inventory: " + captions);
    // The three base tasks the game adds are not ours, and a caption whose head is no known section
    // head keeps its old single line even when it is short enough.
    foreach (string baseTitle in new[] { "비승 신화", "수련의 길", "천지 감오" })
    {
        string shown = ListTitle(baseTitle);
        if (shown != Task(baseTitle, true) || Chinese(shown) || shown.Contains('\n'))
            throw new InvalidDataException("Base task caption: " + shown);
    }
    foreach (string plain in new[] { "支线·雪岭旧事" })
        if (ListTitle(plain) != Task(plain, true) || ListTitle(plain).Contains('\n') || ListTitle(Task(plain, true)) != Task(plain, true))
            throw new InvalidDataException("Caption reshaped outside the rule: " + plain);

    // The KOPATCH chapter rows repeat the same chapters under the other prefixes the game composes:
    // «支线·» + chapter title for the choice panel (XianTi.HeTi.decompiled.cs:9094) and
    // «灵界|仙界·第<n>章·<title>» for the story list (:29877). The same source rule pins their numbers
    // too, so 第六章 can only read 제육장 and 第6章 only 제6장. The reviewed rows are the
    // CHAPTER_CAPTIONS table of tools/audit-han/apply_kopatch.py, the generator that writes them, and
    // the two Contexts rows must repeat the same text.
    var labels = plugin.GetType("XianJie.Korean.KopatchLabels", true);
    var labelRows = (Dictionary<string, string>)labels.GetField("Korean", BindingFlags.Static | BindingFlags.NonPublic)
        .GetValue(null);
    var labelContexts = (Dictionary<string, string>)labels.GetField("Contexts", BindingFlags.Static | BindingFlags.NonPublic)
        .GetValue(null);
    var generator = File.ReadAllText(Path.Combine(project, "tools/audit-han/apply_kopatch.py"));
    var chapterTable = System.Text.RegularExpressions.Regex.Match(generator,
        @"CHAPTER_CAPTIONS = \{(?<body>.*?)\n\}", System.Text.RegularExpressions.RegexOptions.Singleline);
    if (!chapterTable.Success) throw new InvalidDataException("CHAPTER_CAPTIONS table missing");
    int chapterRows = 0;
    foreach (System.Text.RegularExpressions.Match row in System.Text.RegularExpressions.Regex.Matches(
        chapterTable.Groups["body"].Value, "^\\s+\"(?<zh>[^\"]+)\": \"(?<ko>[^\"]+)\",\\r?$", System.Text.RegularExpressions.RegexOptions.Multiline))
    {
        string zh = row.Groups["zh"].Value, ko = row.Groups["ko"].Value, hash = Hash(zh);
        if (!labelRows.TryGetValue(hash, out string shown))
            throw new InvalidDataException("Reviewed chapter row missing: " + zh);
        string sourceChapter = SourceChapter(zh) ?? throw new InvalidDataException("Chapter source: " + zh);
        string marker = KoreanChapter(sourceChapter);
        if (shown != ko) throw new InvalidDataException("Chapter caption drift: " + zh + " -> " + shown);
        if (Array.Find(Pieces(shown), Marker) != marker || Pieces(shown).Count(Marker) != 1)
            throw new InvalidDataException("Chapter number: " + zh + " -> " + shown);
        chapterRows++;
        foreach (var context in labelContexts)
            if (context.Key.EndsWith(":" + hash, StringComparison.Ordinal))
            {
                if (context.Value != shown) throw new InvalidDataException("Chapter context row: " + context.Key);
                chapterRows++;
            }
    }
    if (chapterRows != 14) throw new InvalidDataException("Chapter rows: " + chapterRows);

    // Ownership goes through the real TaskHooks.Owned: inject only the row shape it reads, then
    // prove a marked XianTi task is owned, request space is a separate ID space, and a base task is
    // not. Render(text, owned) alone cannot catch a broken ownership check.
    var taskType = plugin.GetType("XianJie.Korean.TaskHooks", true);
    var owned = taskType.GetMethod("Owned", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidDataException("TaskHooks.Owned missing");
    taskType.GetField("database", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, ProbeRows.Instance);
    bool Owned(object task, bool request)
    {
        var argv = new object[] { task, request, 0 };
        if (!(bool)owned.Invoke(null, argv)) return false;
        if ((int)argv[2] != ((ProbeId)((ProbeTask)task).id).I) throw new InvalidDataException("Owned returned a wrong id");
        return true;
    }
    var marked = new ProbeTask { id = new ProbeId { I = 42 } };
    ProbeRows.Data["TaskJsonData"] = new ProbeTable { ["42"] = new ProbeRow { XianTiImmortalTask = new ProbeFlag { b = true } } };
    ProbeRows.Data["NTaskAllType"] = new ProbeTable { ["42"] = new ProbeRow() };
    if (!Owned(marked, false)) throw new InvalidDataException("Ownership lost for a marked XianTi task");
    if (Owned(marked, true)) throw new InvalidDataException("Request and mainline ID spaces were merged");
    if (Owned(new ProbeTask { id = new ProbeId { I = 7 } }, false)) throw new InvalidDataException("Ownership granted without a row");
    Console.WriteLine($"v0.2.3 display PASS: 3 upper topics, both hint forms, {captions} two-line list captions " +
        $"({chapters} chapters and {captions - chapters} quest/sect groups), story-window titles match, " +
        "base topics and base task list unchanged.");

    // ---- exhaustive scan: every field the mod registers as a task, plus the label hooks ----
    // The input is rebuilt from the shipped pack/config JSON the way XianTi.HeTi composes it:
    // ImmortalTaskLocations.Objective (:28014), ImmortalTaskLocations.Scene (:27986),
    // ImmortalInvestigations.Progress (:14262) and ImmortalRealmSects.DutyDescription (:24895), fed by
    // the three Register() call sites (:17808 story chapters, :17873 quests, :17884 sect duties).
    // When the 5090 recorder leaves a dump in XJ_DUMP_DIR its registered originals are scanned too.
    string scanOut = Environment.GetEnvironmentVariable("XJ_SCAN_OUT");
    string dumpFolder = Environment.GetEnvironmentVariable("XJ_DUMP_DIR");
    var scanRows = new List<string>();
    var scanBad = new List<string>();
    // The write-guard count: pairs of the original text and the label function's output. The
    // replay tool replays XUnity over the original and counts rows whose output has Han while the
    // XUnity result has none, i.e. rows the new condition now keeps from being written.
    var guardRows = new List<string>();
    void Guard(string site, string context, string source, string ko) =>
        guardRows.Add(string.Join("\t", site, context, source.Replace("\n", "\\n"), (ko ?? "").Replace("\n", "\\n")));
    void Scan(string site, string context, Func<string, string> show, string source)
    {
        if (string.IsNullOrEmpty(source)) return;
        string once = show(source), again = show(once);
        scanRows.Add(string.Join("\t", site, context, source.Replace("\n", "\\n"), (once ?? "").Replace("\n", "\\n")));
        Guard(site, context, source, once);
        if (string.IsNullOrEmpty(once) || Chinese(once)) scanBad.Add("Han|" + site + "|" + context + "|" + source);
        else if (again != once) scanBad.Add("repeat|" + site + "|" + context + "|" + source);
    }


    // Stage display names: PostHuaShenRealmApi.StageNames, read from the static constructor IL.
    using var coreAssembly = AssemblyDefinition.ReadAssembly(Path.Combine(data, "raw_mod/plugins/XianTi.dll"));
    var stageTable = coreAssembly.MainModule.GetType("XianTiMod.PostHuaShenRealmApi")
        .Methods.Single(m => m.IsConstructor && m.IsStatic).Body.Instructions.ToList();
    string[] stages = stageTable.Skip(stageTable.FindIndex(i => i.OpCode == OpCodes.Newarr))
        .Where(i => i.OpCode == OpCodes.Ldstr).Take(28).Select(i => (string)i.Operand).ToArray();
    if (stages.Length != 28 || stages[16] != "太乙初期" || stages[19] != "大罗初期")
        throw new InvalidDataException("Stage name table drift: " + string.Join("/", stages.Take(4)));

    string Text(JsonElement e, string field) =>
        e.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    int Count(JsonElement e, string field) =>
        e.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;
    JsonElement[] Items(JsonElement e, string field) =>
        e.TryGetProperty(field, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().ToArray() : Array.Empty<JsonElement>();
    var worldNodes = world.RootElement.GetProperty("nodes").EnumerateArray().ToDictionary(n => n.GetProperty("id").GetString(), n => n);
    var domainNames = world.RootElement.GetProperty("domains").EnumerateArray()
        .ToDictionary(d => d.GetProperty("id").GetString(), d => d.GetProperty("name").GetString());
    var localMaps = new Dictionary<string, JsonElement>();
    foreach (var m in maps.RootElement.GetProperty("maps").EnumerateArray())
        localMaps[Text(m, "id") ?? m.GetProperty("node").GetString()] = m;
    string PlaceNode(string id)
    {
        string name = worldNodes[id].GetProperty("name").GetString();
        string domain = Text(worldNodes[id], "domain");
        return string.IsNullOrEmpty(domain) || !domainNames.ContainsKey(domain) ? name : domainNames[domain] + " → " + name;
    }
    int Depth(string scene)
    {
        int depth = 0;
        string key = scene;
        while (Text(localMaps[key], "parent") is string parent && parent.Length > 0) { depth++; key = parent; }
        return depth;
    }
    string Scene(string scene)
    {
        var chain = new List<string>();
        string key = scene;
        while (Text(localMaps[key], "parent") is string parent && parent.Length > 0)
        {
            string entrance = Items(localMaps[parent], "sites")
                .Where(s => Text(s, "kind") is "enter" or "inn" && Text(s, "destination") == key)
                .Select(s => Text(s, "name")).FirstOrDefault();
            if (entrance == null) throw new InvalidDataException("No entrance site into " + key);
            chain.Add(entrance);
            key = parent;
        }
        chain.Reverse();
        return PlaceNode(Text(localMaps[scene], "node")) + (chain.Count == 0 ? "" : " → " + string.Join(" → ", chain));
    }
    var npcNames = npcQuests.RootElement.GetProperty("npcs").EnumerateArray()
        .ToDictionary(n => n.GetProperty("id").GetString(), n => n.GetProperty("name").GetString());
    string Target(JsonElement step)
    {
        string target = Text(step, "target");
        if (string.IsNullOrEmpty(target)) return null;
        var map = localMaps[Text(step, "scene")];
        if (Text(step, "kind") == "talk") return npcNames.TryGetValue(target, out var name) ? name : null;
        if (Text(step, "kind") == "inspect")
            return Items(map, "sites").Where(s => Text(s, "id") == target).Select(s => Text(s, "name")).FirstOrDefault();
        var grid = Items(map, "grid");
        return grid.Length == 0 ? null : Items(grid[0], "events")
            .Where(e => Text(e, "id") == target).Select(e => Text(e, "name")).FirstOrDefault();
    }
    string Objective(JsonElement step)
    {
        string goal = Target(step);
        int cost = Count(step, "costHerbs");
        return Text(step, "title") + "\n" + Scene(Text(step, "scene")) +
            (string.IsNullOrEmpty(goal) ? "" : "\n目标：" + goal) +
            "\n境界：" + stages[Math.Clamp(Count(step, "minimumStage"), 0, 27)] +
            (cost > 0 ? "；交付万灵石 " + cost : "");
    }
    string Progress(JsonElement step, int done)
    {
        var evidence = Items(step, "investigations");
        if (evidence.Length == 0) return "";
        var lines = new List<string>();
        for (int i = 0; i < evidence.Length; i++)
            lines.Add(i < done
                ? "✓ " + Text(evidence[i], "label") + "：" + Text(evidence[i], "finding")
                : "· " + Text(evidence[i], "label"));
        return "\n查证进度 " + done + "/" + evidence.Length + "\n" + string.Join("\n", lines);
    }

    string Message(string value) => (string)Pure("WorldUiHooks", "TranslateMessage", value, resolve);

    // Negative control: run against the pre-fix DLL and the scan must still flag the phrases the
    // v023e screen showed with Han. Only the display functions that DLL already has are used.
    if (Environment.GetEnvironmentVariable("XJ_SCAN_NEGATIVE") == "1")
    {
        var target = sidePack.RootElement.GetProperty("chapters")[0].GetProperty("steps")
            .EnumerateArray().First(x => Items(x, "investigations").Length > 0);
        var phrases = new (string Site, string Source, Func<string, string> Show)[]
        {
            ("목록", "仙界委托·万象归炉", ListTitle),
            ("목록", "仙界委托·万法立道", ListTitle),
            ("목록", "宗门事务·万松门", ListTitle),
            ("목록", "宗门事务·万象仙宗", ListTitle),
            ("상세", "境界：" + stages[16], zh => Task(zh, true)),
            ("상세", "境界：" + stages[19], zh => Task(zh, true)),
            ("상세", "地点：太初仙域 → 万道祖庭 → 祖庭道殿", zh => Task(zh, true)),
            ("경계", "请输入有效的年月日整数。", value => (string)Pure("WorldUiHooks", "TranslateMessage", value, resolve)),
            ("추적", Objective(target) + Progress(target, 0).Replace("\n", "\\n"), zh => Task(zh, true)),
        };
        int left = 0;
        foreach (var phrase in phrases)
        {
            string shown = phrase.Show(phrase.Source);
            if (Chinese(shown)) left++;
            Console.WriteLine("NEGATIVE " + phrase.Site + ": " + shown.Replace("\n", "\\n"));
        }
        Console.WriteLine($"NEGATIVE RESULT: {left} of {phrases.Length} isolated phrases still carry Han.");
        // The recorded screen texts of the pre-fix build: without the Source step these stay mixed.
        int screen = 0;
        string labelsFile = Path.Combine(dumpFolder ?? "", "labels.tsv");
        if (File.Exists(labelsFile))
            foreach (string line in File.ReadLines(labelsFile).Skip(1))
            {
                string[] cells = line.Split('\t');
                if (cells.Length < 4) continue;
                string current = cells[3].Replace("\\n", "\n");
                if (!Chinese(current)) continue;
                string site = cells[1] switch { "tracker" => "tracker", "list" => "list", "status" => "경계", _ => "detail" };
                string shown = site == "경계" ? Message(current) : Task(current, true);
                if (Chinese(shown)) screen++;
            }
        Console.WriteLine($"NEGATIVE RESULT: {screen} recorded screen labels still carry Han.");
        // The scan must see the defect on the pre-fix build; if it cannot, the check is blind.
        if (left < 1 || screen < 10) throw new InvalidDataException("Scan no longer detects the v0.2.3 defect");
        return;
    }

    // XUnity 5.1.0 keeps the string the game assigned in TextTranslationInfo.OriginalText and its
    // replacement in TranslatedText. Drive the real API, so the reader is tested against it.
    var xunityCommon = Assembly.LoadFrom(Path.Combine(data, "raw_xunity_en/core/XUnity.Common.dll"));
    var xunityCore = Assembly.LoadFrom(Path.Combine(data, "raw_xunity_en/plugins/XUnity.AutoTranslator/XUnity.AutoTranslator.Plugin.Core.dll"));
    string Source(object label, string shown) => (string)Pure("UiTreeLocalizer", "Source", label, shown);
    var infoType = xunityCore.GetType("XUnity.AutoTranslator.Plugin.Core.TextTranslationInfo", true);
    const BindingFlags shim = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    var setTranslated = infoType.GetMethod("SetTranslatedText", shim);
    var resetInfo = infoType.GetMethod("Reset", shim);
    var createInfo = xunityCommon.GetType("XUnity.Common.Utilities.ExtensionDataHelper", true)
        .GetMethods(BindingFlags.Public | BindingFlags.Static)
        .Single(m => m.Name == "GetOrCreateExtensionData" && m.GetParameters().Length == 1 &&
            m.GetParameters()[0].ParameterType == typeof(object)).MakeGenericMethod(infoType);
    object TranslatedLabel(string original, string translated)
    {
        object label = new object();
        object info = createInfo.Invoke(null, new[] { label });
        resetInfo.Invoke(info, new object[] { original });
        setTranslated.Invoke(info, new object[] { translated });
        return label;
    }
    const string trackerLine = "境界：太乙初期";
    if (Source(new object(), trackerLine) != trackerLine)
        throw new InvalidDataException("Source invented text without XUnity state");
    if (Source(TranslatedLabel(trackerLine, "境界: 태을 초기"), "境界: 태을 초기") != trackerLine)
        throw new InvalidDataException("Source lost the original assigned by the game");
    if (Source(TranslatedLabel(trackerLine, "境界: 태을 초기"), "경지: 태을 초기") != "경지: 태을 초기")
        throw new InvalidDataException("Source kept a stale original");
    Console.WriteLine("Source PASS: 3 XUnity states (no info, translated match, translated mismatch).");

    // The write condition: the label function must not put a partly translated caption over a
    // label the base patch already shows in Korean, but a shown text that itself carries Han
    // (player or sect names) is still written.
    bool Write(string raw, string shown, string ko) => (bool)Pure("UiTreeLocalizer", "Write", raw, shown, ko);
    if (Write(trackerLine, "경지: 태을 초기", "경지: 太乙 초기"))
        throw new InvalidDataException("Write overwrote Korean with a mixed caption");
    if (!Write(trackerLine, "境界: 태을 초기", "境界：太乙 초기"))
        throw new InvalidDataException("Write dropped a caption whose shown text had Han");
    if (!Write(trackerLine, "境界：太乙初期", "경지：태을 초기"))
        throw new InvalidDataException("Write refused a full translation over the Chinese original");
    Console.WriteLine("Write PASS: Korean shown kept over mixed output, Han shown still written, full translation written.");

    // 支线·仙路长明·<chapter>: the name, the summary, and every step with the progress block of
    // every evidence count its investigations can have.
    string TrackerTitle(string value) => (string)Pure("TaskHooks", "TrackerTitle", value);
    var trackerTitles = new List<string>();
    int storySteps = 0, tasks = 0;
    foreach (var chapter in sidePack.RootElement.GetProperty("chapters").EnumerateArray())
    {
        string name = "支线·仙路长明·" + chapter.GetProperty("title").GetString();
        Scan("목록", "task", ListTitle, name);
        Scan("추적", "task.title", TrackerTitle, name);
        Scan("상세", "task", zh => Task(zh, true), name);
        Scan("상세", "task", zh => Task(zh, true), chapter.GetProperty("summary").GetString());
        trackerTitles.Add(name);
        foreach (var step in Items(chapter, "steps"))
        {
            var evidence = Items(step, "investigations");
            for (int done = 0; done <= evidence.Length; done++)
            {
                string text = Objective(step) + Progress(step, done);
                Scan("상세", "task.step", zh => Task(zh, true), text);
                Scan("추적", "task.track", zh => Task(zh, true), text.Replace("\n", "\\n"));
            }
            storySteps++;
        }
        tasks++;
    }
    // 主线·<chapter> in both stages: the summary is the only field the fix touches; the step line is
    // state dependent (SpiritMainline.Directions :35358) and the P2 sections already cover it.
    void Mainline(JsonDocument pack, Func<JsonElement, string> source)
    {
        foreach (var chapter in pack.RootElement.GetProperty("chapters").EnumerateArray())
        {
            Scan("상세", "task", zh => Task(zh, true), chapter.GetProperty("summary").GetString());
            trackerTitles.Add(source(chapter));
        }
    }
    Mainline(mainline, c => "主线·" + c.GetProperty("title").GetString());
    Mainline(continuation, c => "主线·灵界·第" + c.GetProperty("number").GetInt32() + "章·" + c.GetProperty("title").GetString());
    Mainline(immortalPack, c => "主线·仙界·第" + c.GetProperty("number").GetInt32() + "章·" + c.GetProperty("title").GetString());
    // 仙界委托·<name>: the one step is the visit/defeat/delivery line list of the quest.
    using var beasts = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/config/XianTi.HighRealmBeasts.json")));
    using var itemsData = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(data, "raw_mod/config/XianTi.ImmortalItems.json")));
    var beastNames = beasts.RootElement.GetProperty("beasts").EnumerateArray()
        .ToDictionary(b => b.GetProperty("id").GetString(), b => b.GetProperty("name").GetString());
    var itemNames = itemsData.RootElement.GetProperty("items").EnumerateArray()
        .ToDictionary(i => i.GetProperty("id").GetInt32(), i => i.GetProperty("name").GetString());
    var npcs = npcQuests.RootElement.GetProperty("npcs").EnumerateArray().ToArray();
    string Delivery(JsonElement quest)
    {
        string id = Text(quest, "id"), giver = Text(quest, "giver");
        var courier = (from n in npcs
                       where Items(n, "questIds").Any(q => q.ValueKind == JsonValueKind.String && q.GetString() == id)
                       from m in maps.RootElement.GetProperty("maps").EnumerateArray()
                       where Text(m, "node") == Text(n, "homeNode") &&
                             Items(m, "npcIds").Any(x => x.ValueKind == JsonValueKind.String && x.GetString() == Text(n, "id"))
                       let key = Text(m, "id") ?? Text(m, "node")
                       orderby (Text(n, "homeNode") == giver ? 0 : 1), Depth(key), key, Text(n, "id")
                       select new { Npc = n, Key = key }).FirstOrDefault();
        if (courier != null) return Scene(courier.Key) + " → " + Text(courier.Npc, "name") + " → 询问委托";
        var desk = (from m in maps.RootElement.GetProperty("maps").EnumerateArray()
                    where Text(m, "node") == giver
                    from s in Items(m, "sites")
                    where Text(s, "kind") == "quests"
                    let key = Text(m, "id") ?? Text(m, "node")
                    orderby Depth(key), key
                    select new { Key = key, Site = s }).FirstOrDefault();
        if (desk != null) return Scene(desk.Key) + " → " + Text(desk.Site, "name");
        if (npcs.Any(n => Text(n, "homeNode") == giver))
            throw new InvalidDataException("Quest has a giver but no delivery site: " + id);
        return PlaceNode(giver) + " → 告示 → 拜访道友·委托";
    }
    foreach (var quest in world.RootElement.GetProperty("quests").EnumerateArray()
        .Concat(npcQuests.RootElement.GetProperty("quests").EnumerateArray()))
    {
        string name = "仙界委托·" + Text(quest, "name");
        Scan("목록", "task", ListTitle, name);
        Scan("추적", "task.title", TrackerTitle, name);
        Scan("상세", "task", zh => Task(zh, true), name);
        Scan("상세", "task", zh => Task(zh, true), Text(quest, "description"));
        var lines = new List<string>();
        foreach (var visit in Items(quest, "visit")) lines.Add("前往：" + PlaceNode(visit.GetString()));
        foreach (var beast in Items(quest, "defeat"))
            lines.Add("击败：" + (beastNames.TryGetValue(beast.GetString(), out var b) ? b : beast.GetString()));
        if (Count(quest, "requiredHerbs") > 0) lines.Add("万灵石：0 / " + Count(quest, "requiredHerbs"));
        if (Count(quest, "requiredItemId") > 0)
            lines.Add("交付丹药：" + (itemNames.TryGetValue(Count(quest, "requiredItemId"), out var i) ? i : "?") +
                " 0 / " + Count(quest, "requiredItemCount"));
        lines.Add("交付：" + Delivery(quest));
        string block = string.Join("\n", lines);
        Scan("상세", "task.step", zh => Task(zh, true), block);
        Scan("추적", "task.track", zh => Task(zh, true), block.Replace("\n", "\\n"));
        trackerTitles.Add(name);
        tasks++;
    }
    // 宗门事务·<node>: doctrine, the idle line, the four duty shapes and both hedges.
    const string idleDuty = "每月可从采办、除患、巡守中领取一项。任务不限时，完成后回本宗执事处交付；旧胜绩和接取前的到访不计入。";
    foreach (var duty in maps.RootElement.GetProperty("sects").EnumerateArray())
    {
        // Register uses current.Find(node).Name, the bare node name, not the domain path.
        string name = "宗门事务·" + worldNodes[Text(duty, "node")].GetProperty("name").GetString();
        string hand = "\n交付：" + PlaceNode(Text(duty, "node")) + " → 宗门执事 → 宗门任务";
        Scan("목록", "task", ListTitle, name);
        Scan("추적", "task.title", TrackerTitle, name);
        Scan("상세", "task", zh => Task(zh, true), name);
        Scan("상세", "task", zh => Task(zh, true), Text(duty, "doctrine"));
        Scan("상세", "task.step", zh => Task(zh, true), "本宗事务已结束或放弃。");
        Scan("상세", "task.step", zh => Task(zh, true), idleDuty + hand);
        Scan("상세", "task.step", zh => Task(zh, true), "本次宗务已交付。下个月可另领一项。" + hand);
        int material = Count(duty, "material");
        Scan("상세", "task.step", zh => Task(zh, true),
            "交付 " + (itemNames.TryGetValue(material, out var m) ? m : material.ToString()) +
            " ×3，所得120贡献、120千灵石与12万灵石。" + hand);
        string hunted = beasts.RootElement.GetProperty("beasts")[0].GetProperty("name").GetString();
        Scan("상세", "task.step", zh => Task(zh, true), "击败：" + hunted + "，所得180贡献、180千灵石与18万灵石。" + hand);
        var patrolNodes = Items(duty, "patrol").Select(n => n.GetString()).ToArray();
        for (int visited = 0; visited <= patrolNodes.Length; visited++)
            Scan("상세", "task.step", zh => Task(zh, true), "领取后到访：\n" +
                string.Join("\n", patrolNodes.Select((n, k) => (k < visited ? "✓ " : "· ") + PlaceNode(n))) +
                "\n所得150贡献、150千灵石与15万灵石。" + hand);
        trackerTitles.Add(name);
        tasks++;
    }

    // The label hooks that show our output outside the task windows: the boundary status line and
    // the discussion notice go through their own display functions.
    string Hint(string value) => (string)Pure("DiscussionHooks", "Hint", value);
    // The boundary window fills its status line from RealmWorldAbilityController literals; take
    // every reviewed row of that callsite instead of a hand-picked list.
    using var statusRows = JsonDocument.Parse(File.ReadAllBytes(
        Path.Combine(project, "localization/workbatches/08_dll_ui_misc.json")));
    int statuses = 0;
    foreach (var row in statusRows.RootElement.EnumerateArray())
    {
        if ((Text(row, "callsite") ?? "").Contains("RealmWorldAbilityController") == false) continue;
        Scan("경계", "message", Message, row.GetProperty("zh").GetString());
        statuses++;
    }
    // The discussion notice the base patch already translates (UIText.txt:61).
    const string discussionNotice = "选择越多难度越高,道友谨慎选择";
    Scan("논도", "hint", Hint, discussionNotice);

    // The tracker title cell: 59 captions at 21 point in a 300 wide rect whose right 65 is hidden
    // under the quest scroll icon, so 235 is the visible width.
    if (trackerTitles.Count != 59) throw new InvalidDataException("Tracker title inventory: " + trackerTitles.Count);
    double Wide(string caption) => caption.Sum(c => c == ' ' ? 10.5 : c >= '0' && c <= '9' ? 12.0 : 21.0);
    int wideTitles = 0;
    foreach (string caption in trackerTitles)
    {
        string title = TrackerTitle(caption);
        Scan("추적", "task.title", TrackerTitle, caption);
        if (string.IsNullOrEmpty(title) || Wide(title) > 235)
            scanBad.Add("width|" + caption + "|" + Wide(title));
        if (TrackerTitle(title) != title) scanBad.Add("title repeat|" + caption);
        wideTitles++;
    }

    // The live dump, when the 5090 recorder left one: published.tsv lists every registered field
    // (0 = name, 1 = description, 2+ = steps) and labels.tsv every label with the XUnity state that
    // was in effect (OriginalText, TranslatedText, IsTranslated).
    int dumped = 0, liveRows = 0, labelHan = 0, mixedLeft = 0, mangled = 0;
    var mangledRows = new List<string>();
    var infoRows = new List<string>();
    string DisplayOf(string site, string value) =>
        site == "tracker.title" ? TrackerTitle(value) : site == "list" ? ListTitle(value)
        : site == "경계" ? Message(value) : site == "논도" ? Hint(value) : Task(value, true);
    var names = new Dictionary<string, string>();
    var dumpFolders = (dumpFolder ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
        .Where(f => Directory.Exists(f)).ToList();
    foreach (string dump in dumpFolders)
    {
        string publishedFile = Path.Combine(dump, "published.tsv");
        if (File.Exists(publishedFile))
            foreach (string line in File.ReadLines(publishedFile).Skip(1))
            {
                string[] cells = line.Split('\t');
                if (cells.Length < 3 || cells[2].Length == 0) continue;
                string source = cells[2].Replace("\\n", "\n");
                int field = int.TryParse(cells[1], out var number) ? number : 9;
                if (field == 0) names[cells[0]] = source;
                if (field == 0)
                {
                    Scan("dump", "list", ListTitle, source);
                    Scan("dump", "detail", zh => Task(zh, true), source);
                    Scan("dump", "tracker.title", TrackerTitle, source);
                }
                else
                {
                    Scan("dump", field == 1 ? "detail" : "detail.step", zh => Task(zh, true), source);
                    if (field > 1) Scan("dump", "tracker", zh => Task(zh, true), cells[2]);
                }
                dumped++;
            }
        string labelsFile = Path.Combine(dump, "labels.tsv");
        if (File.Exists(labelsFile))
            foreach (string line in File.ReadLines(labelsFile).Skip(1))
            {
                string[] cells = line.Split('\t');
                if (cells.Length < 7) continue;
                string current = cells[3].Replace("\\n", "\n"), xunityOriginal = cells[4].Replace("\\n", "\n");
                string xunityTranslated = cells[5].Replace("\\n", "\n");
                bool was = cells[6] == "True";
                string site = cells[1] switch {
                    "tracker" => cells[2].Contains("Title") ? "tracker.title" : "tracker",
                    "list" => "list",
                    "detail" => "detail",
                    "status" => "경계",
                    "discussion" => "논도",
                    _ => "detail" };
                // Rebuild the recorded XUnity state on the real types, then follow the fixed path:
                // the hook reads the original through Source before it translates.
                object label = new object();
                object info = createInfo.Invoke(null, new[] { label });
                if (!string.IsNullOrEmpty(xunityOriginal)) resetInfo.Invoke(info, new object[] { xunityOriginal });
                if (was && !string.IsNullOrEmpty(xunityTranslated)) setTranslated.Invoke(info, new object[] { xunityTranslated });
                string recovered = Source(label, current);
                // A tracker title the previous build already shortened keeps no Chinese original on
                // the label (IsTranslated=false, OriginalText=current). The game's own name for that
                // id is the published field 0 of the same dump; without it the cell keeps the old
                // width and the check would judge our own pre-fix text.
                if (site == "tracker.title" && recovered == current && names.TryGetValue(cells[0], out string name))
                    recovered = name;
                string ko = DisplayOf(site, recovered);
                Guard("label", site, recovered, ko);
                // The hook writes ko only when Write accepts it; otherwise the label keeps what
                // the screen already showed.
                string shown = Write(recovered, current, ko) ? ko : current;
                if (site == "tracker.title" && !string.IsNullOrEmpty(shown) && Wide(shown) > 235)
                    scanBad.Add("title width|" + current + "|" + shown);
                // A text XUnity never translated is this build's own pre-fix output; keep it out of
                // the asserted table so the replay check only judges the promised path.
                var table = was || !Chinese(current) ? scanRows : infoRows;
                table.Add(string.Join("\t", "label", site, current.Replace("\n", "\\n"), shown.Replace("\n", "\\n")));
                liveRows++;
                if (string.IsNullOrEmpty(shown) || Chinese(shown))
                {
                    // A mixed text that XUnity never translated is this build's own pre-fix output
                    // (IsTranslated=false, OriginalText=current); it is reported, not asserted.
                    if (was || !Chinese(current)) scanBad.Add("label|" + site + "|" + current);
                    else mixedLeft++;
                    labelHan++;
                }
                // Informational: the XUnity-mixed text alone, without the Source step.
                if (Chinese(current))
                {
                    mangledRows.Add(string.Join("\t", site, current.Replace("\n", "\\n"),
                        DisplayOf(site, current).Replace("\n", "\\n")));
                    mangled++;
                }
            }
    }

    // The catalog originals the label hooks (Panels, discussion, conditions, task labels, world
    // messages) can receive with more than one line, through the same Format path.
    int catalogPairs = 0;
    foreach (string file in Directory.GetFiles(Path.Combine(project, "localization/workbatches"), "*.json"))
        using (var doc = JsonDocument.Parse(File.ReadAllBytes(file)))
            foreach (var row in doc.RootElement.EnumerateArray())
            {
                string zh = Text(row, "zh");
                if (zh == null || zh.IndexOf('\n') < 0) continue;
                Guard("catalog", "task", zh, Task(zh, true));
                Guard("catalog", "panel", zh, Panel(zh));
                catalogPairs++;
            }

    if (!string.IsNullOrEmpty(scanOut))
    {
        File.WriteAllLines(scanOut, new[] { "site\tcontext\tsource\toutput" }.Concat(scanRows));
        File.WriteAllLines(scanOut + ".mangled.tsv", new[] { "site\tlabel\toutput" }.Concat(mangledRows));
        File.WriteAllLines(scanOut + ".info.tsv", new[] { "site\tcontext\tsource\toutput" }.Concat(infoRows));
        File.WriteAllLines(scanOut + ".guard.tsv", new[] { "site\tcontext\tsource\tko" }.Concat(guardRows));
    }
    Console.WriteLine($"Scan PASS: {tasks} registered tasks ({storySteps} story steps), {trackerTitles.Count} tracker titles " +
        $"<= 235, {statuses} boundary rows, {dumped} dumped fields, {liveRows} live labels " +
        $"({labelHan} with Han, {mixedLeft} pre-fix mixes, {mangled} XUnity-mixed inputs), " +
        $"{guardRows.Count} guard pairs ({catalogPairs} multi-line catalog originals), missing={scanBad.Count}.");
    if (scanBad.Count != 0)
        throw new InvalidDataException("Scan: " + string.Join(" | ", scanBad.Take(6)));
}

sealed class ProbeId { public int I { get; set; } }

sealed class ProbeTask { public object id; }

sealed class ProbeRow { public object XianTiImmortalTask; }

sealed class ProbeFlag { public bool b; }

sealed class ProbeTable : System.Collections.Generic.Dictionary<string, object> { }

sealed class ProbeRows : System.Collections.Generic.Dictionary<string, object>
{
    public static readonly ProbeRows Data = new ProbeRows();
    public static readonly System.Reflection.FieldInfo Instance =
        typeof(ProbeRows).GetField(nameof(Data), BindingFlags.Public | BindingFlags.Static);
}

static class OrderFixture
{
    public static object Slot(int avatarIndex, int slot) => null;
    public static void Core(object __result) { }
}
