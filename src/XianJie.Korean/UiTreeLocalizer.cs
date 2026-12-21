using System;
using UnityEngine;

namespace XianJie.Korean
{
    internal static class UiTreeLocalizer
    {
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
                string raw = (string)text.GetValue(component);
                if (string.IsNullOrEmpty(raw)) return;
                string ko = translate(raw);
                if (ko != raw && !string.IsNullOrEmpty(ko)) text.SetValue(component, ko);
            }
            catch (Exception) { /* Unity can destroy the panel during a refresh. */ }
        }
    }
}
