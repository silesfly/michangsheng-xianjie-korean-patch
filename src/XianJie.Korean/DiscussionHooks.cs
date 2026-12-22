using System;
using System.Collections.Generic;
using UnityEngine;

namespace XianJie.Korean
{
    // SelectLunTi.Init builds every topic cell from lunTiDictionary and shows the panel once.
    // LunTiCell.InitLunTiCell only assigns five fields (LunTiCell.cs:29) and is exactly the
    // kind of small callee an outer transpiler can pre-empt, so the postfix reads the
    // finished cells instead of hooking that setter.
    internal static class DiscussionHooks
    {
        // UpperDao.types 201..203 are the upper-realm discussion topics the XianTi module
        // injects into SelectLunTi (XianTi.decompiled.cs:25996). Base topics 1..10 stay as they are.
        private const int FirstUpperTopic = 201;
        private const int LastUpperTopic = 203;

        internal static void Install(PresentationHooks hooks)
        {
            var self = typeof(DiscussionHooks);
            Type Game(string name) => hooks.Runtime.Game.GetType(name, true);
            hooks.Patch(Game("SelectLunTi"), "Void Init()", self, postfix: nameof(Init));
        }

        private static void Init(object __instance)
        {
            if (!(__instance is Component selector) || !selector) return;
            try
            {
                // The hint label is a static prefab label of the discussion panel, next to the
                // cells rather than parented by the selector. Read both roots once; Hint accepts
                // only the two reviewed sources, so nothing else in the panel is touched.
                var roots = new List<GameObject> { selector.gameObject };
                var parent = selector.transform.parent;
                if (parent) roots.Add(parent.gameObject);
                foreach (GameObject root in roots)
                    foreach (Component widget in root.GetComponentsInChildren<Component>(true))
                        if (widget.GetType().Name == "LunTiCell") Topic(widget);
                        else UiTreeLocalizer.Label(widget, Hint);
            }
            catch (Exception) { /* The panel can close while the grid rebuilds. */ }
        }

        private static void Topic(object cell)
        {
            if (!(RegisteredText.Member(cell, "lunTiId") is int id)) return;
            UiTreeLocalizer.Label(RegisteredText.Member(cell, "lunTiName"), text => TopicName(id, text));
        }

        // Only the three upper topics may consult the reviewed UpperDao.name1 rows.
        internal static string TopicName(int id, string source) =>
            id >= FirstUpperTopic && id <= LastUpperTopic ? Plugin.Show("UpperDao.name1", source) : source;

        // The base patch already translates the original sentence (UIText.txt:61). The base
        // auto-translator's 道友 rule (extra.txt:181) can rewrite it first, so the pre-empted
        // half form is accepted as well. Any other text is returned unchanged.
        internal static string Hint(string source)
        {
            if (string.IsNullOrEmpty(source) || Plugin.Catalog == null) return source;
            string hash = Plugin.Catalog.Hash(source);
            if (hash != PanelLabels.DiscussionHint && hash != PanelLabels.DiscussionHintPreempted) return source;
            return Plugin.Show("panel", source);
        }
    }
}
