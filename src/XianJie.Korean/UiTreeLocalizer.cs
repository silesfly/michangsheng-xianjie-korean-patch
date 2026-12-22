using System;
using System.Reflection;
using UnityEngine;

namespace XianJie.Korean
{
    internal static class UiTreeLocalizer
    {
        // XUnity AutoTranslator keeps the game's own string in TextTranslationInfo.OriginalText
        // while it shows its translation (AutoTranslationPlugin.cs:874, :1387), so a label the base
        // patch has already rewritten no longer carries the source the catalog keys use. Read it
        // back through the public ExtensionDataHelper API; the info type itself is internal.
        private static MethodInfo extensionData;
        private static PropertyInfo originalText, translatedText, isTranslated;
        private static bool resolved;

        // Call only with a controller's own private root. Never search by name across scenes.
        internal static void Scan(GameObject root, string expected)
        {
            try
            {
                if (!root || root.name != expected) return;
                foreach (var widget in root.GetComponentsInChildren<Component>(false))
                    Label(widget, s => DynamicTextTranslator.Show("panel", s));
            }
            catch (Exception) { Plugin.Log.LogWarning("Owned panel unavailable: " + expected); }
        }

        internal static void Label(object label, Func<string,string> translate, bool allowLegacy = false)
        {
            try
            {
                if (!(label is Component component) || !component) return;
                var type = component.GetType();
                if (type.FullName != "UnityEngine.UI.Text" && type.FullName != "TMPro.TextMeshProUGUI" &&
                    !(allowLegacy && type.FullName == "UILabel")) return;
                for (Transform parent = component.transform; parent; parent = parent.parent)
                    if (parent.GetComponent("InputField") || parent.GetComponent("TMP_InputField")) return;
                var text = type.GetProperty("text");
                string shown = (string)text.GetValue(component);
                if (string.IsNullOrEmpty(shown)) return;
                string raw = Source(component, shown);
                string ko = translate(raw);
                if (Write(raw, shown, ko)) text.SetValue(component, ko);
            }
            catch (Exception) { /* Unity can destroy the panel during a refresh. */ }
        }

        // When the catalog has no row we keep the shown Korean that XUnity supplied (writing the
        // Chinese original over it would undo the base patch), and a caption we already wrote is
        // left alone. Reading the original no longer means the screen is Chinese, so a partly
        // translated caption must not overwrite a label the base patch already shows in Korean;
        // a shown text that carries Han is still written (player and sect names keep Chinese).
        internal static bool Write(string raw, string shown, string ko) =>
            ko != raw && ko != shown && !string.IsNullOrEmpty(ko) &&
            !(DynamicTextTranslator.HasHan(ko) && !DynamicTextTranslator.HasHan(shown));

        // The game's own text behind the label, or the shown text when XUnity is absent, has not
        // translated it yet, or no longer shows exactly its last translation (cell reuse).
        internal static string Source(object label, string shown)
        {
            if (label == null || shown == null) return shown;
            if (!resolved)
            {
                resolved = true;
                Resolve();
            }
            if (extensionData == null) return shown;
            try
            {
                object info = extensionData.Invoke(null, new[] { label });
                if (info == null || !(bool)isTranslated.GetValue(info)) return shown;
                if ((string)translatedText.GetValue(info) != shown) return shown;
                return (string)originalText.GetValue(info) ?? shown;
            }
            catch (Exception) { return shown; }
        }

        private static void Resolve()
        {
            try
            {
                Type info = null, helper = null;
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    info = info ?? assembly.GetType("XUnity.AutoTranslator.Plugin.Core.TextTranslationInfo");
                    helper = helper ?? assembly.GetType("XUnity.Common.Utilities.ExtensionDataHelper");
                }
                if (info == null || helper == null) { LogMissing(); return; }
                foreach (MethodInfo method in helper.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (method.Name != "GetExtensionData" || !method.IsGenericMethodDefinition) continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length != 1 || parameters[0].ParameterType != typeof(object)) continue;
                    extensionData = method.MakeGenericMethod(info);
                    break;
                }
                originalText = info.GetProperty("OriginalText");
                translatedText = info.GetProperty("TranslatedText");
                isTranslated = info.GetProperty("IsTranslated");
                if (extensionData != null && originalText != null && translatedText != null && isTranslated != null)
                    return;
                extensionData = null;
                LogMissing();
            }
            catch (Exception) { extensionData = null; LogMissing(); }
        }

        private static void LogMissing() =>
            Plugin.Log?.LogWarning("XUnity translation state unavailable; labels keep the shown text.");
    }
}
