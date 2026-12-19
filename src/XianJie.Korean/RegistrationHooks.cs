using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using HarmonyLib;

namespace XianJie.Korean
{
    internal static class RegistrationHooks
    {
        private static RegisteredText display;
        private static readonly Dictionary<Type, Action<bool>> observers = new Dictionary<Type, Action<bool>>();
        private static readonly Dictionary<MethodBase, string[]> reads = new Dictionary<MethodBase, string[]>();
        private static FieldInfo itemId, itemSeid, skillId, rowId, combatId;
        private static MethodInfo hasField;

        // Ordered UI reads, not arbitrary string literals. The offline probe checks this same
        // inventory against the pinned modules. A second BaseItem.GetName is a comparison.
        internal static readonly string[] Routes =
        {
            "Tab.TabWuDaoToggle|Void .ctor(GameObject,Int32,Sprite)|WuDaoAllTypeJson.name WuDaoAllTypeJson.name",
            // Only Title, Desc, Info. Do not translate the level, UnlockKey or UnlockDesc checks.
            "MainUITianFuCell|Void Init(JSONObject)|JSONObject.get_Str JSONObject.get_Str JSONObject.get_Str !JSONObject.get_Str !JSONObject.get_Str !JSONObject.get_Str !JSONObject.get_Str !JSONObject.get_Str",
            "MainUISelectTianFu|Void UpdateDesc()|JSONObject.get_Str",
            "MainUISelectTianFu|Void ShowFinallyPage()|JSONObject.get_Str",
            "XianTiMod.XianTiUi|String BuildText(Avatar)|RealmLife.Name",
            "XianTiMod.XianTiUi|Void SetRealmProgress(Text,Avatar)|PostHuaShenRealmApi.GetProgressText",
            "XianTiMod.XianTiHeadRightExtensionKeeper|Single LabelExtra(Avatar)|RealmLife.Name",
            "XianTiMod.XianTiAttributeVitalsUi|Void Apply(Text,Avatar)|RealmLife.Name",
            "XianTiMod.RealmAttributeLayout|Void Apply(TabShuXingPanel,Avatar,Int32)|PostHuaShenRealmApi.GetDisplayName RealmUiNumbers.ValueText",
            "XianTiMod.RealmTooltipUi|Void Refresh(TabShuXingPanel)|PostHuaShenRealmApi.GetDisplayName",
            "XianTiHeTiMod.HighRealmBeastDungeonController|Void Refresh()|HighRealmBeastConfig.get_DungeonName HighRealmBeastConfig.get_PointsName HighRealmBeastConfig.get_DungeonDescription",
            "XianTiHeTiMod.HighRealmBeastDungeonController|Void CreateBeastCard(Transform,HighRealmBeastDefinition,Vector2)|HighRealmBeastConfig.get_PointsName RealmLife.Name",
            "XianTiHeTiMod.HighRealmBeastDungeonController|Void RebuildShop()|HighRealmBeastConfig.get_PointsName",
            "XianTiHeTiMod.HighRealmBeastDungeonController|Void CloseShop()|HighRealmBeastConfig.get_PointsName",
            "XianTiHeTiMod.HighRealmBeastDungeonController|Void CreateShopCard(Transform,HighRealmBeastShopItem,Vector2)|HighRealmBeastShopItem.Category",
            "XianTiHeTiMod.CultivationConcealmentController|Void Refresh()|EpochCultivationConcealmentSystem.GetSelectedDisplayName PostHuaShenRealmApi.GetDisplayName",
            "XianTiHeTiMod.RealmMainUiEntrySystem|Void UpdatePanel()|EpochCultivationConcealmentSystem.GetSelectedDisplayName",
            "ToolTipsMag|Void Show(BaseItem)|BaseItem.GetName BaseItem.GetDesc1 BaseItem.GetDesc2 !BaseItem.GetName",
            "ToolTipsMag|Void Show(BaseItem,Vector2)|BaseItem.GetName BaseItem.GetDesc1 BaseItem.GetDesc2",
            "ToolTipsMag|Void Show(BaseSkill)|BaseSkill.Name BaseSkill.GetDesc1 BaseSkill.GetDesc2",
            "Bag.SlotBase|Void UpdateItemUI()|BaseItem.GetName",
            "Bag.SlotBase|Void UpdateSkillUI()|BaseSkill.Name",
            "YSGame.Fight.UIFightSkillTip|Void SetSkill(Skill)|_skillJsonData.name _skillJsonData.descr",
            "GUIPackage.Skill_UI|Void Show_Tooltip(Skill)|Skill.skill_Desc",
            "GUIPackage.Skill_UIST|Void Show_Tooltip(Skill,Int32)|Skill.skill_Desc",
            "UTooltipSkillTrigger|Void OnPointerEnter(PointerEventData)|Skill.skill_Desc",
            "UIBiGuanTuPoPanel|Void SetTuPo(UIIconShow,String)|Skill.skill_Name Skill.skill_Desc",
            "XianTiMod.NativeTechniquePreviewPatch|Void Postfix(UIBiGuanTuPoPanel,UIIconShow)|Skill.skill_Name Skill.skill_Desc",
            "UTooltipBuffTrigger|String GetDesc()|_BuffJsonData.descr _BuffJsonData.name _BuffJsonData.descr",
            "UTooltipBuffTrigger|String GetWuDaoText()|Skill.skill_Name Skill.skill_Desc WuDaoJson.name WuDaoJson.xiaoguo",
            "UI_Buff|Void OnPointerEnter(PointerEventData)|_BuffJsonData.name _BuffJsonData.descr",
            "UI_Buff|String getWuDaoText()|WuDaoJson.name WuDaoJson.xiaoguo",
            "Tab.WuDaoTooltip|Void Show(Sprite,Int32,UnityAction)|WuDaoJson.name WuDaoJson.xiaoguo WuDaoAllTypeJson.name WuDaoJson.desc",
            "ToolTipsMag|Void AddLingWuMessage(Int32)|WuDaoAllTypeJson.name WuDaoAllTypeJson.name1",
            "XianTiMod.UpperDaoDiscussionUi|String Description(Int32,Int32)|JToken.op_Explicit",
            "YSGame.TuJian.ShenTongInfoPanel|Void RefreshPanelData()|ShenTongMiShuNameData ShenTongMiShuDesc1Data ListString",
            "YSGame.TuJian.GongFaInfoPanel|Void RefreshPanelData()|GongFaNameData GongFaDesc1Data ListString",
            "YSGame.TuJian.MiShuInfoPanel|Void RefreshPanelData()|ShenTongMiShuNameData MiShuDesc2Data ShenTongMiShuDesc1Data"
        };

        internal static void Install(PresentationHooks hooks)
        {
            display = new RegisteredText(Plugin.Catalog);
            observers.Clear();
            reads.Clear();
            var self = typeof(RegistrationHooks);
            Type Game(string type) => hooks.Runtime.Game.GetType(type, true);
            itemId = Game("Bag.BaseItem").GetField("Id");
            itemSeid = Game("Bag.BaseItem").GetField("Seid");
            hasField = Game("JSONObject").GetMethod("HasField", new[] { typeof(string) });
            skillId = Game("Bag.BaseSkill").GetField("Id");
            rowId = Game("GUIPackage.Skill").GetField("skill_ID");
            combatId = Game("JSONClass._skillJsonData").GetField("id");
            if (itemId == null || itemSeid == null || hasField == null || skillId == null || rowId == null || combatId == null)
                throw new MissingFieldException("Registered display schema");

            void Watch(string name, string marker, string[] tables, params string[] signatures)
            {
                Type owner = hooks.Core(name);
                var stamp = AccessTools.Field(owner, marker) ?? throw new MissingFieldException(name, marker);
                var data = AccessTools.Field(owner, "Data") ?? throw new MissingFieldException(name, "Data");
                var raw = name.StartsWith("Immortal", StringComparison.Ordinal)
                    ? AccessTools.Field(owner, name == "ImmortalItemApi" ? "_rawDatabase" : "_raw") : null;
                object last = null;
                void Refresh(bool published)
                {
                    if (!published && stamp.GetValue(null) == null && raw?.GetValue(null) == null) return;
                    object value = data.GetValue(null);
                    if (value == null || ReferenceEquals(last, value)) return;
                    object root = name == "ImmortalLegacyApi" ? RegisteredText.Member(value, "Tables") : value;
                    foreach (string table in tables)
                    {
                        string key = name == "ImmortalCraftingApi" ? "Items" : table;
                        display.Publish(table, RegisteredText.Member(root, key));
                    }
                    last = value;
                }
                observers.Add(owner, Refresh);
                // The dependency's Awake may have run first. Read only completed registrations.
                Refresh(false);
                foreach (string signature in signatures)
                    hooks.Patch(owner, signature, self, postfix: nameof(Published));
            }
            Watch("ImmortalItemApi", "_typedDatabase", new[] { "Items" }, "Void RegisterRaw()", "Void EnsureRegistered()");
            Watch("ImmortalCraftingApi", "_typed", new[] { "items" }, "Void RegisterRaw()", "Void EnsureRegistered()");
            Watch("ImmortalLegacyApi", "_typed", new[] { "item", "skill", "static" }, "Void RegisterRaw()", "Void EnsureRegistered()");
            Watch("NativeSkillGrowth", "_registered", new[] { "rows", "buffs" }, "Void Ensure()");
            Watch("NativeTechniqueGrowth", "_registered", new[] { "descriptions", "buffs" }, "Void RegisterBuffs()");
            hooks.Patch(hooks.Core("NativeTechniqueGrowth"), "String Description(Int32,String)", self,
                        postfix: nameof(Technique));
            Watch("UpperDao", "_registered", new[] { "types", "nodes", "buffs", "discussion" }, "Void Register(jsonData)");
            hooks.Patch(Game("PlayerController"), "Void PlayerSayWord(String)", self, prefix: nameof(Discussion));
            hooks.Patch(Game("NpcController"), "Void NpcSayWord(String)", self, prefix: nameof(Discussion));
            hooks.Patch(hooks.Core("ChaosBodyTalentRegistry"),
                        "Void EnsureRegistered(Int32,String,Int32,String,String,Int32)", self, postfix: nameof(TalentPublished));
            hooks.Patch(Game("MainUITianFuCell"), "Void Init(JSONObject)", self, postfix: nameof(TalentHeaders));
            var tooltip = Game("Tab.WuDaoTooltip");
            var field = AccessTools.Field(tooltip, "_tiaoJian") ?? throw new MissingFieldException("Dao condition");
            conditionText = field.FieldType.GetProperty("text") ?? throw new MissingMemberException("Dao condition text");
            resize = PresentationHooks.Target(tooltip, "Void UpdateSize()");
            hooks.Patch(tooltip, "Void Show(Sprite,Int32,UnityAction,WuDaoTooltipType)", self, postfix: nameof(Condition));
            PanelHooks.Install(hooks);
            foreach (string route in Routes)
            {
                var spec = route.Split('|');
                var type = spec[0].StartsWith("XianTiMod.", StringComparison.Ordinal)
                    ? hooks.Runtime.Core.GetType(spec[0], true) :
                    spec[0].StartsWith("XianTiHeTiMod.", StringComparison.Ordinal)
                    ? hooks.Runtime.World.GetType(spec[0], true) : Game(spec[0]);
                reads.Add(PresentationHooks.Target(type, spec[1]), spec[2].Split(' '));
                hooks.Patch(type, spec[1], self, transpiler: nameof(DisplayReads));
            }
        }

        private static PropertyInfo conditionText;
        private static MethodBase resize;

        private static void Condition(object __instance, int __1, object ____tiaoJian)
        {
            try
            {
                string source = (string)conditionText.GetValue(____tiaoJian);
                string text = display.Condition(__1, source);
                if (source == text) return;
                conditionText.SetValue(____tiaoJian, text);
                resize.Invoke(__instance, null);
            }
            catch (Exception) { Plugin.Log.LogWarning("Could not refresh upper Dao condition."); }
        }

        private static void TalentPublished(int __0, string __1, string __3, string __4) =>
            display.Talent(__0, __1, __3, __4);

        private static void TalentHeaders(int ___id, ref string ___desc)
        {
            if (___id == 9901 && ___desc != null)
                ___desc = ___desc.Replace(">效果：</color>", ">효과: </color>").Replace(">说明：</color>", ">설명: </color>");
        }

        private static string TalentText(string source)
        {
            try { return display.TalentText(source); }
            catch (Exception) { return source; }
        }

        private static string PanelText(string source) => Plugin.Show("panel", source);
        private static string DaoType(string source) => display.DaoType(source);

        // Only the seven numeric UI labels formatted by RealmAttributeLayout.Apply.
        // Preserve the decimal text and optional cultivation rate suffix verbatim.
        private static string StatUnits(string source)
        {
            if (string.IsNullOrEmpty(source) ||
                !Regex.IsMatch(source, @"\A-?[0-9]+(?:\.[0-9]{1,2})?[亿万](?:/[月월])?\z")) return source;
            return source.Replace('亿', '억').Replace('万', '만');
        }

        // A pinned progress label, never a player name or an arbitrary stat string.
        private static string Progress(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            int split = source.IndexOf(" · ", StringComparison.Ordinal);
            string pair = split < 0 ? source : source.Substring(0, split);
            if (!pair.Contains("/")) return PanelText(source);
            return pair.Replace('亿', '억').Replace('万', '만') + (split < 0 ? "" : PanelText(source.Substring(split)));
        }

        private static void Published(MethodBase __originalMethod)
        {
            Type owner = __originalMethod.DeclaringType;
            // UpperDao.Ensure sets _registered just AFTER Register returns. Other polling
            // methods return early on failure, so require their success marker instead.
            try { observers[owner](owner.Name == "UpperDao"); }
            catch (Exception) { Plugin.Log.LogWarning("Display index unavailable: " + owner.Name); }
        }

        private static void Technique(int __0, string __1, string __result)
        {
            // BuildRow stores this result in the original DB. Observe it, never replace it.
            if (__result != __1) display.Technique(__0, __result);
        }

        private static void Discussion(ref string __0) => __0 = View(__0);

        private static string View(string source)
        {
            try { return display.View(source); }
            catch (Exception) { return source; }
        }

        private static string ItemName(object item, string source)
        {
            try
            {
                object seid = itemSeid.GetValue(item);
                bool custom = seid != null && (bool)hasField.Invoke(seid, new object[] { "Name" });
                return display.ItemName((int)itemId.GetValue(item), source, custom);
            }
            catch (Exception) { return source; }
        }

        private static string SkillText(object skill, string source)
        {
            try
            {
                FieldInfo id = skillId.DeclaringType.IsInstanceOfType(skill) ? skillId :
                    combatId.DeclaringType.IsInstanceOfType(skill) ? combatId : rowId;
                return display.Skill((int)id.GetValue(skill), source);
            }
            catch (Exception) { return source; }
        }

        private static string Dao(string source)
        {
            try { return display.DaoEffect(source); }
            catch (Exception) { return source; }
        }

        // Only a string returned to this specific display method is consumed. No stfld,
        // dictionary write, global getter patch, or interception of Unity Text.text.
        private static IEnumerable<CodeInstruction> DisplayReads(IEnumerable<CodeInstruction> instructions,
                                                                  MethodBase original)
        {
            var expected = reads[original];
            var names = new HashSet<string>(expected.Select(s => s.TrimStart('!')));
            int seen = 0;
            string table = null;
            foreach (var code in instructions)
            {
                var member = code.operand as MemberInfo;
                if (code.opcode == OpCodes.Ldsfld && member?.DeclaringType?.Name == "TuJianDB") table = member.Name;
                string key = null;
                if ((code.opcode == OpCodes.Ldfld && member is FieldInfo f && f.FieldType == typeof(string)) ||
                    ((code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt) &&
                     member is MethodInfo m && m.ReturnType == typeof(string)))
                {
                    key = member.DeclaringType.Name + "." + member.Name;
                    if (member.Name == "get_Item" && member.DeclaringType == typeof(List<string>)) key = "ListString";
                    if (member.Name == "get_Item" && member.DeclaringType == typeof(Dictionary<int, string>)) key = table;
                }
                if (!names.Contains(key)) { yield return code; continue; }
                if (seen >= expected.Length || expected[seen].TrimStart('!') != key)
                    throw new InvalidOperationException("Display read drift: " + original);
                if (expected[seen++][0] == '!') { yield return code; continue; }

                string helper = key == "BaseItem.GetName" ? nameof(ItemName) :
                    key.StartsWith("Skill.", StringComparison.Ordinal) || key.StartsWith("BaseSkill.", StringComparison.Ordinal) ||
                    key.StartsWith("_skillJsonData.", StringComparison.Ordinal) ? nameof(SkillText) :
                    key == "JToken.op_Explicit" ? nameof(Dao) :
                    key == "JSONObject.get_Str" ? nameof(TalentText) :
                    key == "WuDaoAllTypeJson.name" ? nameof(DaoType) :
                    key == "PostHuaShenRealmApi.GetProgressText" ? nameof(Progress) :
                    key == "RealmUiNumbers.ValueText" ? nameof(StatUnits) :
                    key == "RealmLife.Name" || key == "PostHuaShenRealmApi.GetDisplayName" ||
                    key.StartsWith("HighRealmBeast", StringComparison.Ordinal) ||
                    key == "EpochCultivationConcealmentSystem.GetSelectedDisplayName" ? nameof(PanelText) : nameof(View);
                if (helper == nameof(ItemName) || helper == nameof(SkillText))
                {
                    // Preserve the receiver to reject user-provided names and unrelated skills.
                    var dup = new CodeInstruction(OpCodes.Dup);
                    dup.labels.AddRange(code.labels);
                    code.labels.Clear();
                    yield return dup;
                }
                yield return code;
                yield return CodeInstruction.Call(typeof(RegistrationHooks), helper);
            }
            if (seen != expected.Length) throw new InvalidOperationException("Missing display read: " + original);
        }
    }
}
