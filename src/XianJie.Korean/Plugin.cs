using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace XianJie.Korean
{
    [BepInPlugin(GUID, "XianJie Korean", "0.2.0")]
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

        private void Awake()
        {
            Log = Logger;
            try
            {
                var folder = Path.Combine(Path.GetDirectoryName(Info.Location), "XianJie.Korean");
                var runtime = new Compatibility(folder);
                runtime.CheckBase();
                Catalog = new TranslationCatalog(folder, runtime.Lookup);
                var hooks = new PresentationHooks(harmony, runtime);
                hooks.Install();
                StoryHooks.Install(hooks);
                SaveDisplayHooks.Install(hooks);
                RegistrationHooks.Install(hooks);
                TaskHooks.Install(hooks);
                WorldUiHooks.Install(hooks);
                AssetHooks.Install(hooks, folder);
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
