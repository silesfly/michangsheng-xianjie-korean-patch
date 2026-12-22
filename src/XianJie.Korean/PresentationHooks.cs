using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace XianJie.Korean
{
    internal sealed class PresentationHooks
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        private readonly Harmony harmony;
        internal readonly Compatibility Runtime;
        private static PresentationHooks active;
        private readonly Dictionary<Type, Action<object>> publishers = new Dictionary<Type, Action<object>>();
        private static readonly Dictionary<string,int> hits = new Dictionary<string,int>(StringComparer.Ordinal);
        // Key strings are built once at registration; a hit is a dictionary lookup and an increment.
        private static readonly Dictionary<MethodBase,string> hitKeys = new Dictionary<MethodBase,string>();
        private static readonly HashSet<MethodBase> counted = new HashSet<MethodBase>();
        private static bool counting;
        private static int reportedFired, reported;
        private readonly Dictionary<string, Dictionary<string, string>> index =
            new Dictionary<string, Dictionary<string, string>>();

        internal PresentationHooks(Harmony instance, Compatibility runtime)
        {
            active = this;
            Runtime = runtime;
            harmony = instance;
        }

        internal Type Core(string name) => Runtime.Core.GetType("XianTiMod." + name, true);
        internal Type World(string name) => Runtime.World.GetType("XianTiHeTiMod." + name, true);

        // The module is pinned by SHA + MVID before any registration. Reject overload drift as well.
        internal static MethodBase Target(Type target, string signature)
        {
            IEnumerable<MethodBase> candidates = signature.StartsWith("Void .ctor(", StringComparison.Ordinal)
                ? (IEnumerable<MethodBase>)target.GetConstructors(Members) : target.GetMethods(Members);
            var original = candidates.SingleOrDefault(m =>
                (m is MethodInfo method ? method.ReturnType.Name : "Void") + " " + m.Name + "(" +
                string.Join(",", m.GetParameters().Select(p => p.ParameterType.Name)) + ")" == signature);
            return original ?? throw new MissingMethodException(target.FullName, signature);
        }

        internal void Patch(Type target, string signature, Type handler, string prefix = null,
                            string postfix = null, string transpiler = null, string after = null)
        {
            var original = Target(target, signature);
            HarmonyMethod Hook(string name)
            {
                if (name == null) return null;
                var method = new HarmonyMethod(handler.GetMethod(name, Members)
                    ?? throw new MissingMethodException(handler.FullName, name));
                if (after != null) method.after = new[] { after };
                return method;
            }
            harmony.Patch(original, Hook(prefix), Hook(postfix), Hook(transpiler));
            Count(original);
            var installed = Harmony.GetPatchInfo(original);
            if (installed == null || !installed.Owners.Contains(Plugin.GUID))
                throw new InvalidOperationException("Patch missing: " + signature);
            if (after != null)
            {
                var patches = installed.Postfixes.ToArray();
                var predecessor = after == Compatibility.WorldId
                    ? World("HighRealmBeastPreparePanelPatch") : Core("SaveSlotRealmNamePatch");
                var prior = patches.Single(p => p.owner == after && p.PatchMethod.DeclaringType == predecessor
                                              && p.PatchMethod.Name == "Postfix");
                var ours = patches.Single(p => p.owner == Plugin.GUID && p.PatchMethod == handler.GetMethod(postfix, Members));
                var order = PatchProcessor.GetSortedPatchMethods(original, patches);
                if (order.IndexOf(prior.PatchMethod) < 0 || order.IndexOf(ours.PatchMethod) <= order.IndexOf(prior.PatchMethod))
                    throw new InvalidOperationException("Postfix order not verified: " + signature);
            }
        }

        internal void PatchDisplay(MethodBase method)
        {
            harmony.Patch(method, transpiler: new HarmonyMethod(typeof(WorldUiHooks), nameof(WorldUiHooks.Sinks)));
            Count(method);
            if (!Harmony.GetPatchInfo(method).Owners.Contains(Plugin.GUID))
                throw new InvalidOperationException("Missing display boundary: " + method.Name);
        }

        // Opt-in diagnostics (Diagnostics/HookHits). Off by default: no extra Harmony patch, no
        // prefix on a per-frame Update and no dictionary work on a player's machine.
        internal static bool CountEnabled => counting;

        internal static void EnableCounting(bool enabled) => counting = enabled;

        // Count target invocations so a live log can name hooks that never fired. The counting
        // prefix runs first and only increments a counter; it never changes arguments or skips.
        private static string Key(MethodBase method) => method.DeclaringType?.Name + "." + method.Name + "(" +
            string.Join(",", method.GetParameters().Select(p => p.ParameterType.Name)) + ")";

        private void Count(MethodBase method)
        {
            if (!counting) return;
            lock (counted) if (!counted.Add(method)) return;
            try
            {
                harmony.Patch(method, prefix: new HarmonyMethod(typeof(PresentationHooks), nameof(Counted))
                {
                    priority = Priority.First
                });
                // Register only after the patch is in place: a counter that failed to install must
                // not stay in the zero list, and a hook that runs before registration is ignored
                // by Counted instead of throwing.
                string key = Key(method);
                lock (hitKeys) hitKeys[method] = key;
                lock (hits) if (!hits.ContainsKey(key)) hits.Add(key, 0);
            }
            catch (Exception ex)
            {
                // Diagnostics must never take the translation hooks down with them.
                Plugin.Log.LogWarning("Hook hit counter skipped: " + method.Name + " " + ex.GetType().Name);
            }
        }

        private static void Counted(MethodBase __originalMethod)
        {
            if (!counting || !hitKeys.TryGetValue(__originalMethod, out string key)) return;
            lock (hits) hits[key] = (hits.TryGetValue(key, out int count) ? count : 0) + 1;
        }

        // One line after the warm-up frames, then only when another hook fires for the first
        // time. Frequent hooks therefore cannot flood the log; a hook that never fires stays
        // in the zero list of the next report.
        internal static void ReportHits()
        {
            if (!counting) return;
            int count, fired = 0;
            var zero = new List<string>();
            lock (hits)
            {
                count = hits.Count;
                foreach (var pair in hits)
                    if (pair.Value == 0) zero.Add(pair.Key);
                    else fired++;
            }
            if (count == 0 || (reported != 0 && fired == reportedFired)) return;
            reported++;
            reportedFired = fired;
            Plugin.Log.LogInfo("Hook hits " + fired + "/" + count + " fired; zero (" + zero.Count + "):");
            // One long line is hard to read in a log pane; list every zero-hit hook, a few per line.
            const int perLine = 8;
            for (int start = 0; start < zero.Count; start += perLine)
                Plugin.Log.LogInfo("  zero: " + string.Join(", ", zero.GetRange(start, Math.Min(perLine, zero.Count - start))));
        }

        internal void Install()
        {
            var self = typeof(PresentationHooks);
            Patch(Runtime.Main, "Void Awake()", self, postfix: nameof(BaseReady));
            Patch(Runtime.Main, "Void Populate()", self, postfix: nameof(BaseReady));
            var story = Core("RealmStoryController");
            Patch(story, "Void ApplyPopupTitle(TuPoUIMag,String)", self, prefix: nameof(PopupTitle));
            Patch(story, "Boolean TryShowBreakthroughPopup(Avatar,Int32,RealmStoryDefinition)", self,
                  transpiler: nameof(Breakthrough));
            Patch(story, "Void TryStartStory(Avatar,Int32,RealmStoryKind)", self, transpiler: nameof(Breakthrough));
            var puzzle = Core("RealmBreakthroughMiniGame");
            Patch(puzzle, "Text Label(Transform,String,String,Vector2,Vector2,Int32)", self, prefix: nameof(PuzzleLabel));
            // Button passes the same text into Rect (GameObject.name) and Label. Only Label's text is UI.

            // Observe the successful underlying loader, not the polling wrapper which also returns on failure.
            foreach (var name in new[] { "RealmBonus", "RealmAbility", "RealmTechnique", "RealmStory" })
            {
                var type = Core(name + "Table");
                Observe(type, "Void LoadFromJson(String)", type, name == "RealmBonus" ? "Bonuses" : "Definitions",
                        name == "RealmAbility" ? "RealmAbilities" : name == "RealmStory" ? "RealmStories" :
                        name == "RealmBonus" ? "RealmBonuses" : "RealmTechniques");
            }
            foreach (var name in new[] { "ImmortalItem", "ImmortalCrafting", "ImmortalLegacy" })
            {
                var type = Core(name + "Api");
                Observe(type, "Void Load(String)", type, "Data", name == "ImmortalItem" ? name + "s" : name);
            }
            var beasts = World("HighRealmBeastConfig");
            Observe(beasts, "Boolean Load()", beasts, "BeastsInternal", "HighRealmBeasts");
            var settlers = World("ImmortalSettlers");
            Observe(settlers, "Void Awake()", settlers, "Data", "ImmortalResidents");
            var world = World("ImmortalWorldConfig");
            Observe(world, "Void Reload()", world, "Current", "ImmortalWorld");
            Observe(World("ImmortalNpcCatalog"), "ImmortalNpcCatalog Parse(String,ImmortalWorldDefinition)",
                    World("ImmortalNpcConfig"), "Current", "ImmortalNpcs");
            Observe(World("ImmortalLocalCatalog"), "ImmortalLocalCatalog Parse(String,ImmortalWorldDefinition,ImmortalNpcCatalog)",
                    World("ImmortalLocalConfig"), "Current", "ImmortalLocalMaps");
            Observe(World("ImmortalResidenceCatalog"), "ImmortalResidenceCatalog Parse(String,ImmortalWorldDefinition,ImmortalLocalCatalog)",
                    World("ImmortalResidences"), "Current", "ImmortalResidences");
            Observe(World("ImmortalProductionData"), "ImmortalProductionData Parse(String)",
                    World("ImmortalProduction"), "Data", "ImmortalProduction");
        }

        private static void BaseReady() => active.Runtime.CheckBase();
        private static void PopupTitle(ref string __1) => __1 = Plugin.Show("RealmStories.Title", __1);
        private static void PuzzleLabel(ref string __2) => __2 = Plugin.Show("realm.label", __2);
        private static string StoryText(string text) => Plugin.Show("RealmStories.StoryText", text);
        private static string Description(string text) => Plugin.Show("RealmStories.Description", text);

        private static IEnumerable<CodeInstruction> Breakthrough(IEnumerable<CodeInstruction> instructions)
        {
            int edits = 0;
            foreach (var code in instructions)
            {
                if (code.operand is MethodInfo call && (call.Name == "ShowTuPo" || call.Name == "SetStandardText")
                    && call.GetParameters().Last().ParameterType == typeof(string))
                {
                    var helper = CodeInstruction.Call(typeof(PresentationHooks),
                        call.Name == "ShowTuPo" ? nameof(Description) : nameof(StoryText));
                    helper.labels.AddRange(code.labels);
                    code.labels.Clear();
                    yield return helper;
                    edits++;
                }
                yield return code;
            }
            if (edits != 1) throw new InvalidOperationException("Breakthrough callsite drift");
        }

        // Only already-loaded publisher objects are read. Never call Ensure/Register/Reload ourselves.
        private void Observe(Type loader, string signature, Type owner, string member, string domain)
        {
            object last = null;
            void Refresh(object parsed)
            {
                try
                {
                    object value = parsed ?? owner.GetField(member, Members)?.GetValue(null)
                                          ?? owner.GetProperty(member, Members)?.GetValue(null);
                    if (value == null || (loader.Name == "ImmortalWorldConfig" && ReferenceEquals(last, value))) return;
                    var next = new Dictionary<string, string>(StringComparer.Ordinal);
                    void Visit(object row, int depth)
                    {
                        if (row == null || depth > 6 || row is string) return;
                        if (row is IDictionary dict) row = dict.Values;
                        if (row is IEnumerable list)
                        {
                            foreach (object entry in list) Visit(entry, depth + 1);
                            return;
                        }
                        foreach (var f in row.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                        {
                            switch (f.Name)
                            {
                                case "Name": case "Title": case "Description": case "Label": case "Dialogue":
                                case "SiteName": case "Summary": case "Objective": case "Prompt":
                                case "Stage": case "Desc": case "ShortDesc": case "ActionLabel":
                                case "TechniqueDescription": case "AbilityDescription": case "Text":
                                case "Biography": case "RealmName": case "TechniqueName": case "AbilityName":
                                    if (f.GetValue(row) is string text && text.Length > 0)
                                        next[text] = domain + "." + char.ToLowerInvariant(f.Name[0]) + f.Name.Substring(1);
                                    break;
                                case "Npcs": case "Maps": case "Nodes": case "Domains": case "Items": case "Quests":
                                case "Caves": case "Inns": case "Sources": case "Recipes": case "Furnaces":
                                case "Sites": case "Actions": case "Topics": case "FixedAscenders": case "Shops":
                                    Visit(f.GetValue(row), depth + 1);
                                    break;
                            }
                        }
                    }
                    Visit(value, 0);
                    lock (index) index[domain] = next;
                    last = value;
                }
                catch (Exception) { Plugin.Log.LogWarning("Keeping previous display index: " + domain); }
            }
            publishers.Add(loader, Refresh);
            Refresh(null);
            Patch(loader, signature, typeof(PresentationHooks),
                  postfix: signature.StartsWith("Void ", StringComparison.Ordinal) ? nameof(Loaded) :
                           signature.StartsWith("Boolean ", StringComparison.Ordinal) ? nameof(Validated) : nameof(Parsed));
        }

        private static void Loaded(MethodBase __originalMethod) => active.publishers[__originalMethod.DeclaringType](null);
        private static void Validated(MethodBase __originalMethod, bool __result)
        {
            if (__result) Loaded(__originalMethod);
        }
        private static void Parsed(MethodBase __originalMethod, object __result)
        {
            if (__result != null) active.publishers[__originalMethod.DeclaringType](__result);
        }

        internal static string Context(string source, string fallback)
        {
            if (string.IsNullOrEmpty(source)) return fallback;
            string found = null;
            lock (active.index)
                foreach (var map in active.index.Values)
                    if (map.TryGetValue(source, out var context))
                    {
                        if (found != null && found != context) return fallback;
                        found = context;
                    }
            return found ?? fallback;
        }
    }
}
