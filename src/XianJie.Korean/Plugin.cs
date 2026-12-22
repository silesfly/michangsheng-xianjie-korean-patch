using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace XianJie.Korean
{
    [BepInPlugin(GUID, "XianJie Korean", "0.2.3")]
    [BepInDependency("Cadenza.IWOL.EnMod")]
    [BepInDependency("a.mcs.korean.addon")]
    [BepInDependency(Compatibility.CoreId)]
    [BepInDependency(Compatibility.WorldId)]
    [BepInDependency("mcs.korean.uifixes", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mcs.korean.fontfallback", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string GUID = "silesfly.michangsheng.xianjie.korean";
        internal static ManualLogSource Log;
        internal static TranslationCatalog Catalog;
        private readonly Harmony harmony = new Harmony(GUID);

        private Type[] auditTypes;
        private readonly System.Collections.Generic.HashSet<string> reported = new System.Collections.Generic.HashSet<string>();
        private int nextAudit;
        private const int MaxAuditKeys = 1024;

        // LateUpdate runs every frame; the hook counters are flushed on a frame interval only.
        private int nextHookReport;

        // Audit active text components only. No overlay, no raw names, input fields or saved text in logs.
        private void LateUpdate()
        {
            if (PresentationHooks.CountEnabled && UnityEngine.Time.frameCount >= nextHookReport)
            {
                nextHookReport = UnityEngine.Time.frameCount + 900;
                PresentationHooks.ReportHits();
            }
            if (auditTypes == null || Catalog == null || UnityEngine.Time.frameCount < nextAudit) return;
            nextAudit = UnityEngine.Time.frameCount + 15;
            try
            {
                foreach (var type in auditTypes)
                {
                    if (type == null) continue;
                    var property = type.GetProperty("text");
                    foreach (UnityEngine.Component label in UnityEngine.Object.FindObjectsOfType(type))
                    {
                        if (!label || (label is UnityEngine.Behaviour b && !b.isActiveAndEnabled)) continue;
                        string value = (string)property.GetValue(label);
                        if (!DynamicTextTranslator.HasHan(value)) continue;
                        string key = type.Name + ":" + Catalog.Hash(value);
                        if (!reported.Add(key)) continue;
                        Logger.LogInfo("Han residue " + key);
                        if (reported.Count >= MaxAuditKeys)
                        {
                            auditTypes = null;
                            Logger.LogInfo("Han audit stopped at unique label limit.");
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("Han audit stopped: " + ex.GetType().Name);
                auditTypes = null;
            }
        }

        private void Awake()
        {
            Log = Logger;
            try
            {
                var folder = Path.Combine(Path.GetDirectoryName(Info.Location), "XianJie.Korean");
                var runtime = new Compatibility(folder);
                runtime.CheckBase();
                Catalog = new TranslationCatalog(folder, runtime.Lookup);
                PresentationHooks.EnableCounting(
                    Config.Bind("Diagnostics", "HookHits", false, "Count installed hook invocations and log hooks that never fired.").Value);
                var hooks = new PresentationHooks(harmony, runtime);
                hooks.Install();
                StoryHooks.Install(hooks);
                SaveDisplayHooks.Install(hooks);
                RegistrationHooks.Install(hooks);
                TaskHooks.Install(hooks);
                DiscussionHooks.Install(hooks);
                WorldUiHooks.Install(hooks);
                AssetHooks.Install(hooks, folder);
                if (Config.Bind("Diagnostics", "LogHan", false, "Log active Han label hashes for verification.").Value)
                {
                    auditTypes = new[] { AccessTools.TypeByName("UnityEngine.UI.Text"), AccessTools.TypeByName("UnityEngine.TextMesh"),
                        AccessTools.TypeByName("TMPro.TMP_Text") };
                    Logger.LogInfo("Han audit enabled");
                }
                Logger.LogInfo("Verified display hooks installed. No shared dictionary merge.");
            }
            catch (Exception ex)
            {
                harmony.UnpatchSelf();
                Catalog = null;
                Logger.LogWarning("Unsupported installation; leaving original UI active. " + ex.Message);
            }
        }

        private void OnDestroy()
        {
            harmony.UnpatchSelf();
            Catalog = null;
        }

        internal static string Show(string context, string source)
        {
            if (string.IsNullOrEmpty(source) || Catalog == null) return source;
            try { return Catalog.Translate(context, source); }
            catch (Exception) { return source; }
        }
    }
}
