using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace XianJie.Korean
{
    internal static class PanelHooks
    {
        // Only display fragments in the pinned methods below. HookProbe verifies each
        // changed load's MVID, declaring type, signature, offset and SHA against the audit.
        internal static readonly string[] Fragments =
        {
            "XianTiMod.XianTiUi|String BuildAttributeLines(String,Int32,Int32)|2",
            "XianTiHeTiMod.ChaosDaoZuLegacyChoiceController|Void OpenGoldenCoreSelection()|4",
            "XianTiHeTiMod.ChaosDaoZuLegacyChoiceController|Void OpenDomainSelection()|4",
            "XianTiHeTiMod.ChaosDaoZuLegacyChoiceController|Void SelectGoldenCore(Int32)|3",
            "XianTiHeTiMod.ChaosDaoZuLegacyChoiceController|Void SelectDomain(Int32)|2",
            "XianTiHeTiMod.ChaosDaoZuLegacyChoiceController|Void Complete()|1",
            "XianTiHeTiMod.HighRealmBeastDungeonController|Void Refresh()|1",
            "XianTiHeTiMod.HighRealmBeastDungeonController|Void RebuildShop()|2",
            "XianTiHeTiMod.HighRealmBeastDungeonController|Void CreateShopCard(Transform,HighRealmBeastShopItem,Vector2)|3",
            "XianTiHeTiMod.CultivationConcealmentController|Void Refresh()|3",
            "XianTiHeTiMod.RealmMainUiEntrySystem|Void UpdatePanel()|1",
            "XianTiHeTiMod.RealmWorldAbilityController|Void OpenLaw()|1",
            "XianTiHeTiMod.RealmWorldAbilityController|Void OpenFate()|1",
            "XianTiHeTiMod.RealmWorldAbilityController|Void RefreshTimeFields()|8"
        };
        private static readonly Dictionary<MethodBase, int> counts = new Dictionary<MethodBase, int>();

        internal static void Install(PresentationHooks hooks)
        {
            var self = typeof(PanelHooks);
            counts.Clear();
            foreach (string route in Fragments)
            {
                string[] spec = route.Split('|');
                Type type = (spec[0].StartsWith("XianTiMod.", StringComparison.Ordinal)
                    ? hooks.Runtime.Core : hooks.Runtime.World).GetType(spec[0], true);
                counts.Add(PresentationHooks.Target(type, spec[1]), int.Parse(spec[2]));
                hooks.Patch(type, spec[1], self, transpiler: nameof(DisplayFragments));
            }

            // Only the text argument. Filter IDs, game objects, search strings and callbacks
            // retain the originals, even when the label doubles as part of a control name.
            const string factory = "Text CreateText(Transform,String,String,Int32,FontStyle,Vector2,Vector2,Color,TextAnchor)";
            hooks.Patch(hooks.World("ChaosDaoZuLegacyChoiceController"), factory, self, prefix: nameof(Label));
            hooks.Patch(hooks.World("ChaosDaoZuLegacyChoiceController"), "Void Show()", self, postfix: nameof(ChoiceTree));
            hooks.Patch(hooks.World("CultivationConcealmentController"), "Void Refresh()", self, postfix: nameof(RealmTree));
            var dungeon = hooks.World("HighRealmBeastDungeonController");
            hooks.Patch(dungeon, "Void Refresh()", self, postfix: nameof(DungeonTree));
            hooks.Patch(dungeon, factory, self, prefix: nameof(BeastLabel));
            hooks.Patch(dungeon, "Void EnsureUi()", self, postfix: nameof(BeastViewport));
            hooks.Patch(dungeon, "Void CreateBeastCard(Transform,HighRealmBeastDefinition,Vector2)",
                self, postfix: nameof(BeastExtent));
            hooks.Patch(hooks.World("CultivationConcealmentController"),
                "Text CreateText(Transform,String,String,Int32,FontStyle,Vector2,Vector2,Color)", self, prefix: nameof(Label));
            hooks.Patch(hooks.World("RealmAbilityUiFactory"),
                "Text CreateText(Transform,String,String,Font,Int32,FontStyle,Vector2,Vector2,Color)", self, prefix: nameof(Label));
            hooks.Patch(hooks.World("RealmAbilityUiButton"),
                "Void SetState(String,Boolean,Color,Boolean)", self, prefix: nameof(EntryState));
            var abilities = hooks.World("RealmWorldAbilityController");
            hooks.Patch(abilities, factory, self, prefix: nameof(AbilityLabel));
            hooks.Patch(abilities, "Button CreateButton(Transform,String,String,Vector2,Vector2,Int32,UnityAction,Color)",
                self, prefix: nameof(AbilityButton));

            var press = hooks.World("QunXianLu.Press");
            hooks.Patch(press, "Void AddSeller(UINPCLeftList)", self, postfix: nameof(Seller));
            hooks.Patch(press, "Void Talk()", self, postfix: nameof(PressTalk));
            hooks.Patch(press, "Void EndTalk()", self, prefix: nameof(PressEnd));

            panelRoot = PresentationHooks.Target(hooks.Runtime.Game.GetType("UIBase", true), "Transform GetTransform()");
            buttonType = hooks.Runtime.Game.GetType("FpBtn", true);
            hooks.Patch(hooks.Runtime.Game.GetType("Tab.TabSystemPanel", true), "Void Show()", self,
                postfix: nameof(ReturnTitle));
        }

        private static void Label(ref string __2) => __2 = DynamicTextTranslator.Show("panel", __2);
        private static void EntryState(ref string __0) => __0 = Plugin.Show("panel", __0);

        private static void ChoiceTree(GameObject ____uiRoot) =>
            UiTreeLocalizer.Scan(____uiRoot, "XianTi_ChaosDaoZuLegacyChoiceCanvas");
        private static void RealmTree(GameObject ____root) =>
            UiTreeLocalizer.Scan(____root, "XianTi_CultivationConcealmentCanvas");
        private static void DungeonTree(GameObject ____root) =>
            UiTreeLocalizer.Scan(____root, "XianTi_HighRealmBeastDungeonCanvas");

        private static void BeastLabel(string __1, ref string __2, ref int __3, ref UnityEngine.Vector2 __5)
        {
            if (__1 == "Placeholder") return;
            // Only the empty header placeholder, not cards (15pt) or the shop search input.
            // The stock card grid obscures the lower half of this 58-unit label at y=286.
            if (__1 == "Description" && string.IsNullOrEmpty(__2) && __3 == 19 && __5.y == 286f)
            {
                __3 = 14;
                __5.y = 302f;
            }
            Label(ref __2);
        }

        // HeTi 2.58.2 creates BeastCards with no components: it is a plain Transform,
        // so CreateRect's requested bounds (1110 x 600, y=-36) were never applied.
        // Wrap it once, leaving the controller's own reference and shop toggle intact.
        private const string BeastContent = "XianJie.Korean.BeastContent";
        private const float RowPitch = 145f, FirstY = 224f, ViewHeight = 600f;

        private static void BeastViewport(Transform ____cardsRoot, Component ____description)
        {
            var cards = ____cardsRoot;
            if (!cards || cards.name != "BeastCards" || cards is RectTransform || !cards.parent ||
                cards.parent.name != "DungeonPanel" || !cards.parent.parent ||
                cards.parent.parent.name != "XianTi_HighRealmBeastDungeonCanvas") return;
            GameObject window = null;
            var parent = cards.parent;
            var origin = cards.localPosition;
            try
            {
                // Use the loaded game's uGUI assembly, not a second copy or a custom input loop.
                var ui = ____description.GetType().Assembly;
                Type Widget(string name) => ui.GetType("UnityEngine.UI." + name, true);
                var scrollType = Widget("ScrollRect");
                var image = Widget("Image");
                window = new GameObject("XianJie.Korean.BeastViewport", typeof(RectTransform),
                    image, Widget("RectMask2D"), scrollType);
                var view = (RectTransform)window.transform;
                view.SetParent(parent, false);
                view.SetSiblingIndex(cards.GetSiblingIndex());
                view.anchoredPosition = new Vector2(0f, -36f);
                view.sizeDelta = new Vector2(1110f, ViewHeight);
                // Keep wheel/drag hit tests active between cards as well.
                image.GetProperty("color").SetValue(window.GetComponent(image), Color.clear);
                var content = (RectTransform)new GameObject(BeastContent, typeof(RectTransform)).transform;
                content.SetParent(view, false);
                content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f);
                content.sizeDelta = view.sizeDelta;
                content.anchoredPosition = Vector2.zero;
                var scroll = window.GetComponent(scrollType);
                void Set(string key, object value) => scrollType.GetProperty(key).SetValue(scroll, value);
                Set("viewport", view);
                Set("content", content);
                Set("horizontal", false);
                Set("vertical", true);
                Set("movementType", Enum.Parse(Widget("ScrollRect+MovementType"), "Clamped"));
                Set("inertia", false);
                Set("scrollSensitivity", RowPitch);
                // Four 126-high rows plus 3 gaps of 19 leave 19.5 units on each side.
                cards.SetParent(content, false);
                cards.localPosition = new Vector3(0f, -(FirstY + (ViewHeight - 3 * RowPitch) / 2), 0f);
            }
            catch (Exception)
            {
                cards.SetParent(parent, false);
                cards.localPosition = origin;
                if (window) UnityEngine.Object.Destroy(window);
                Plugin.Log.LogWarning("Beast viewport unavailable; using original layout.");
            }
        }

        // Refresh destroys old rows at frame end. Size from the last freshly-created
        // row's position, not childCount (which still includes stale cards).
        private static float BeastHeight(float y) => Math.Max(ViewHeight, ViewHeight - 3 * RowPitch + FirstY - y);

        private static void BeastExtent(Transform __0, Vector2 __2)
        {
            if (!__0 || __0.name != "BeastCards" || !(__0.parent is RectTransform content) ||
                content.name != BeastContent) return;
            if (__2.y == FirstY) content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(content.sizeDelta.x, BeastHeight(__2.y));
        }

        private const string ReturnButton = "Select/返回标题/UnSelect";
        private static MethodBase panelRoot;
        private static Type buttonType;

        // These three one-line labels exceed their actual rectangles even after
        // EnModSpeed. Preserve the shared SayDialog's settings outside Press.Talk.
        private static readonly Dictionary<object, Action> RestoreLabels = new Dictionary<object, Action>();

        private static void Seller(object __instance)
        {
            var vendor = RegisteredText.Member(__instance, "vendor");
            var favor = RegisteredText.Member(vendor, "NPCFavor");
            if (RegisteredText.Member(favor, "FavorText") is MonoBehaviour label && label && label.isActiveAndEnabled)
                label.StartCoroutine(FitLine(label, false));
        }

        private static void PressTalk(object __instance)
        {
            if (!(RegisteredText.Member(__instance, "talking") is true) ||
                !(RegisteredText.Member(__instance, "say") is MonoBehaviour say) || !say || !say.isActiveAndEnabled) return;
            foreach (string path in new[] { "Panel/TiaoGuo", "Panel/NameText" })
            {
                var node = say.transform.Find(path);
                var label = node ? node.GetComponent("Text") : null;
                if (label) say.StartCoroutine(FitLine(label, true));
            }
        }

        private static void PressEnd()
        {
            foreach (var restore in RestoreLabels.Values)
                try { restore(); } catch (Exception) { Plugin.Log.LogWarning("Press label restoration unavailable."); }
            RestoreLabels.Clear();
        }

        private static IEnumerator FitLine(Component label, bool shared)
        {
            yield return null;
            if (!label || !label.gameObject.activeInHierarchy || !(label.transform is RectTransform rect)) yield break;
            try
            {
                var type = label.GetType();
                if (type.FullName != "UnityEngine.UI.Text") yield break;
                object Read(string key) => type.GetProperty(key).GetValue(label);
                void Set(string key, object value) => type.GetProperty(key).SetValue(label, value);
                if ((bool)Read("resizeTextForBestFit") || (float)Read("preferredWidth") <= rect.rect.width &&
                    (float)Read("preferredHeight") <= rect.rect.height) yield break;
                int size = (int)Read("fontSize");
                if (size < 12) yield break;
                if (shared)
                {
                    var min = Read("resizeTextMinSize");
                    var max = Read("resizeTextMaxSize");
                    RestoreLabels[label] = () => {
                        if (!label) return;
                        Set("resizeTextForBestFit", false);
                        Set("resizeTextMinSize", min);
                        Set("resizeTextMaxSize", max);
                    };
                }
                Set("resizeTextMinSize", 10);
                Set("resizeTextMaxSize", size);
                Set("resizeTextForBestFit", true);
            }
            catch (Exception) { Plugin.Log.LogWarning("Press label sizing unavailable."); }
        }

        private static void ReturnTitle(object __instance)
        {
            try
            {
                var root = (Transform)panelRoot.Invoke(__instance, null);
                var button = root ? root.Find(ReturnButton) as RectTransform : null;
                if (button && button.GetComponent(buttonType) is MonoBehaviour host && host.isActiveAndEnabled)
                    host.StartCoroutine(FitTitle(button));
            }
            catch (Exception) { Plugin.Log.LogWarning("Return title button unavailable."); }
        }

        // Keep the first local scale per label, without retaining destroyed panels.
        private static readonly ConditionalWeakTable<object, Tuple<float, float>> TitleBases =
            new ConditionalWeakTable<object, Tuple<float, float>>();

        private static Tuple<float, float> TitleScale(string text, float width, float line, float size,
                                                       object label, float x, float y)
        {
            if (text?.Trim() != "제목으로 돌아가기" || !(width > 0f && line > 0f && size > 12f)) return null;
            var basis = TitleBases.GetValue(label, _ => Tuple.Create(x, y));
            // Reserve the decorative end caps. Both the measured width and the
            // minimum apply to the original scale, never to the last fitted one.
            float originalLine = line * Math.Abs(basis.Item1);
            float fit = Math.Min(1f, Math.Max(12f / size, width * 0.70f / originalLine));
            return Tuple.Create(basis.Item1 * fit, basis.Item2 * fit);
        }

        private static IEnumerator FitTitle(RectTransform button)
        {
            // EnModSpeed processes newly active Text in LateUpdate, including its
            // original font-size reduction. Do not size the Chinese placeholder.
            yield return null;
            if (!button || !button.gameObject.activeInHierarchy || !button.parent) yield break;
            try
            {
                foreach (var widget in button.parent.GetComponentsInChildren<Component>(false))
                {
                    if (!widget) continue;
                    var type = widget.GetType();
                    bool tmp = type.FullName == "TMPro.TextMeshProUGUI";
                    if (!tmp && type.FullName != "UnityEngine.UI.Text") continue;
                    var label = widget.transform;
                    if (label == button || label.childCount != 0) continue;
                    var caption = (string)type.GetProperty("text").GetValue(widget);
                    float size = Convert.ToSingle(type.GetProperty("fontSize").GetValue(widget));
                    float line = (float)type.GetProperty("preferredWidth").GetValue(widget);
                    // Project one unscaled label unit; TransformVector on the label
                    // itself would include the shrink from the previous opening.
                    var unit = label.parent.TransformVector(label.localRotation * Vector3.right);
                    float scale = Math.Abs(button.InverseTransformVector(unit).x);
                    var current = label.localScale;
                    var target = TitleScale(caption, button.rect.width, line * scale, size, label, current.x, current.y);
                    if (target == null || (current.x == target.Item1 && current.y == target.Item2)) continue;
                    void Set(string key, object value) => type.GetProperty(key).SetValue(widget, value);
                    if (tmp)
                    {
                        Set("fontSizeMax", size);
                        Set("fontSizeMin", 12f);
                        Set("enableWordWrapping", false);
                        Set("enableAutoSizing", true);
                    }
                    else
                    {
                        Set("resizeTextMaxSize", (int)size);
                        Set("resizeTextMinSize", 12);
                        Set("resizeTextForBestFit", true);
                        Set("horizontalOverflow", Enum.Parse(type.GetProperty("horizontalOverflow").PropertyType, "Overflow"));
                    }
                    // Overflow disables width-based wrapping. Fit the label only;
                    // leave the frame, hitbox, alignment, callbacks and text untouched.
                    label.localScale = new Vector3(target.Item1, target.Item2, current.z);
                }
            }
            catch (Exception) { Plugin.Log.LogWarning("Could not fit the return title label."); }
        }

        private static void AbilityLabel(string __1, ref string __2)
        {
            // CreateListLabel uses Empty for both no-results and the dynamic truncation notice.
            if (__1 == "Empty" && __2 != null && __2.StartsWith("共找到 ", StringComparison.Ordinal)) Label(ref __2);
            else if (__1 != "Placeholder" && __1 != "Label" && __1 != "Text" && __1 != "Empty") Label(ref __2);
        }

        private static void AbilityButton(string __1, ref string __2)
        {
            if (__1 != "Row") Label(ref __2);
            else __2 = AbilityRow(__2, Plugin.Show);
        }

        // H:33856,33917,34021 share the Row factory. Only destination names
        // and fixed suffixes are labels; NPC names and titles are opaque.
        internal static string AbilityRow(string row, Func<string, string, string> lookup)
        {
            if (string.IsNullOrEmpty(row)) return row;
            if (row == "无尽海域（近海）") return lookup("panel", row);
            int split = row.IndexOf('　');
            if (split < 1 || !int.TryParse(row.Substring(0, split), out _)) return row;
            string Format(string value) => DynamicTextTranslator.Format("panel", value, lookup);
            if (row.EndsWith("　[完整快照]", StringComparison.Ordinal) ||
                row.EndsWith("　[旧记录]", StringComparison.Ordinal))
            {
                int suffix = row.LastIndexOf("　[", StringComparison.Ordinal);
                int binding = row.LastIndexOf("　绑定 ", StringComparison.Ordinal);
                string marker = lookup("panel", row.Substring(suffix));
                if (binding > split && binding + 4 < suffix &&
                    int.TryParse(row.Substring(binding + 4, suffix - binding - 4), out int id) && id > 0)
                {
                    marker = Format(row.Substring(binding, suffix - binding)) + marker;
                    suffix = binding;
                }
                return DynamicTextTranslator.HasHan(marker) ? row : row.Substring(0, suffix) + marker;
            }
            int pos = row.LastIndexOf("　[", StringComparison.Ordinal);
            if (pos < 0)
            {
                if (row.LastIndexOf('　') != split) return row;
                string place = row.Substring(split + 1);
                int dot = place.IndexOf('·');
                return row.Substring(0, split + 1) + (dot < 1 ? lookup("panel", place) :
                    lookup("panel", place.Substring(0, dot)) + "·" + lookup("panel", place.Substring(dot + 1)));
            }
            int end = row.IndexOf("] ", pos, StringComparison.Ordinal);
            if (pos <= split || end <= pos + 2 || end + 2 >= row.Length) return row;
            string kind = row.Substring(pos + 2, end - pos - 2);
            if (kind != "大地图" && kind != "场景" && kind != "副本") return row;
            string location = row.Substring(end + 2);
            string tail = "";
            if (kind == "副本")
            {
                const string token = " · 节点";
                int node = location.LastIndexOf(token, StringComparison.Ordinal);
                if (node <= 0 || !int.TryParse(location.Substring(node + token.Length), out _)) return row;
                tail = " · 지점 " + location.Substring(node + token.Length);
                location = location.Substring(0, node);
            }
            return row.Substring(0, pos) + "　[" + lookup("panel", kind) + "] " + Format(location) + tail;
        }

        private static IEnumerable<CodeInstruction> DisplayFragments(IEnumerable<CodeInstruction> instructions,
                                                                      MethodBase original)
        {
            int applied = 0;
            foreach (var code in instructions)
            {
                if (code.opcode == OpCodes.Ldstr && code.operand is string source)
                {
                    string ko = Plugin.Catalog.Literal(source);
                    if (ko != source)
                    {
                        code.operand = ko;
                        applied++;
                    }
                }
                yield return code;
            }
            if (applied != counts[original])
                throw new InvalidOperationException("Panel fragment drift: " + original);
        }
    }
}
