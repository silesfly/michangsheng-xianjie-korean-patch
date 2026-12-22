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
            "ToolTipsMag|Void Show(BaseItem)|BaseItem.GetName BaseItem.GetQualityName BaseItem.GetDesc1 BaseItem.GetDesc2 !BaseItem.GetName",
            "ToolTipsMag|Void Show(BaseItem,Vector2)|BaseItem.GetName BaseItem.GetQualityName BaseItem.GetDesc1 BaseItem.GetDesc2",
            "ToolTipsMag|Void Show(BaseSkill)|BaseSkill.Name BaseSkill.GetQualityName BaseSkill.GetDesc1 BaseSkill.GetDesc2",
            "GUIPackage.StoreCell|Void Update()|item.itemNameCN",
            "GUIPackage.Inventory2|Void Show_Tooltip(item,Int32,Int32)|Inventory2.GetItemName",
            "GUIPackage.ItemCell|Void ShowName()|Inventory2.GetItemName",
            "GUIPackage.itemCellShop|Void Update()|item.itemNameCN",
            "GUIPackage.itemcellShopEx|Void Update()|item.itemNameCN",
            "PaiMai.PaiMaiUiMag|Void <StartPaiMai>b__30_0()|PaiMaiShop.ShopName",
            "PaiMai.PaiMaiUiMag|Void EndCurShop()|PaiMaiShop.ShopName",
            "PaiMai.PaiMaiUiMag|Void NextShop()|PaiMaiShop.ShopName PaiMaiShop.ShopName",
            "PaiMai.PaiMaiUiMag|Void EndPaiMai()|PaiMaiShop.ShopName PaiMaiShop.ShopName",
            "XianTiMod.ImmortalTooltipColorPatch|Void Postfix(ToolTipsMag,Object)|BaseSkill.Name BaseItem.GetName BaseSkill.GetQualityName BaseItem.GetQualityName",
            // Translate only the two verified reads. KoreanUIFixes owns AddText and recovery signs.
            "GUIPackage.Skill|Void ShowScroll(Entity,Entity,Int32)|Skill.skill_Name Skill.skill_Name",
            "GUIPackage.SkillCell|Void UpdateRefresh()|Skill.skill_Name",
            "GUIPackage.SkillStaticCell|Void UpdateRefresh()|Skill.skill_Name",
            "UIIconShow|Void SetSkill(Skill)|Skill.skill_Name",
            "UIIconShow|Void SetStaticSkill(Skill)|Skill.skill_Name !Skill.skill_Name",
            "UIHuaShenRuDaoSelect|Void OnDaDaoClick(Int32)|Skill.skill_Desc",
            "script.ExchangeMeeting.UI.UI.PlayerExchangeDataUI|Void InitGiveItem()|BaseItem.GetName",
            "script.ExchangeMeeting.UI.UI.SysExchangeDataUI|Void InitNeedItem()|BaseItem.GetName",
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
            "YSGame.TuJian.ShenTongInfoPanel|Void RefreshPanelData()|ShenTongMiShuNameData ShenTongMiShuPinJiData ShenTongMiShuDesc1Data ListString",
            "YSGame.TuJian.GongFaInfoPanel|Void RefreshPanelData()|GongFaNameData GongFaPinJiData GongFaDesc1Data ListString",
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
            ObserveRealm(hooks);
            hooks.Patch(Game("ToolTipsMag"), "Void CreateShuXing(BaseSkill)", self, postfix: nameof(SkillProgress));
            hooks.Patch(Game("SSVItem"), "Void set_ShowText(String)", self, prefix: nameof(CodexList));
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

        private static Action<bool> refreshRealm;

        private static void ObserveRealm(PresentationHooks hooks)
        {
            var owner = hooks.Core("RealmTechniqueTable");
            var pill = hooks.Core("CultivationPillApi");
            var db = hooks.Runtime.Game.GetType("jsonData", true).GetField("instance");
            var definitions = AccessTools.Field(owner, "Definitions");
            var personal = AccessTools.Field(owner, "Personal");
            var published = AccessTools.Field(owner, "_registeredRawDatabase");
            var stamp = AccessTools.Field(owner, "_registeredRevision");
            var success = AccessTools.Property(pill, "IsRegistered");
            object previous = null;
            int revision = -1;
            refreshRealm = onlyPill =>
            {
                var root = db.GetValue(null);
                if (root == null) return;
                object Row(string table, int id) => RegisteredText.Member(RegisteredText.Member(root, table), id.ToString());
                // EngTranslatorMod patches JSONObject.Str and can write back to str. Read the field directly.
                string Read(object row, string field) => RegisteredText.Raw(row, field);
                void Item(int id, string expected, bool book)
                {
                    object row = Row("_ItemJsonData", id);
                    if (row == null || Read(row, "name") != expected) return;
                    if (book && !(RegisteredText.Member(row, "XianTiRealmBook") is object marker &&
                                  true.Equals(RegisteredText.Member(marker, "b")))) return;
                    display.RealmRow("item", id, expected, Read(row, "desc"), Read(row, "desc2"));
                }
                if (onlyPill)
                {
                    if (true.Equals(success.GetValue(null))) Item(9901001, "鸿蒙仙元丹", false);
                    return;
                }
                int current = (int)stamp.GetValue(null);
                if (current < 0 || !ReferenceEquals(root, published.GetValue(null)) ||
                    (ReferenceEquals(previous, root) && current == revision)) return;
                display.PersonalRows((System.Collections.IEnumerable)personal.GetValue(null), Row);
                foreach (object definition in (System.Collections.IEnumerable)definitions.GetValue(null))
                foreach (string kind in new[] { "Technique", "Ability" })
                {
                    if (!true.Equals(RegisteredText.Member(definition, kind + "Enabled"))) continue;
                    int id = (int)RegisteredText.Member(definition, kind + "Id");
                    string name = (string)RegisteredText.Member(definition, kind + "Name");
                    string table = kind == "Ability" ? "_skillJsonData" : "StaticSkillJsonData";
                    for (int level = 1; level <= 5; level++)
                    {
                        int key = level == 1 ? id : checked(id * 10 + level);
                        object row = Row(table, key);
                        if (row != null && Read(row, "name") == name)
                            display.RealmRow(table, key, name, Read(row, "descr"), Read(row, "TuJiandescr"));
                    }
                    Item(20000000 + id, name, true);
                    display.RealmCodex(id, RegisteredText.Member(definition, kind + "Description") as string);
                }
                previous = root;
                revision = current;
            };
            hooks.Patch(owner, "Void EnsureRegistered()", typeof(RegistrationHooks), postfix: nameof(RealmPublished));
            hooks.Patch(pill, "Void RegisterRawItem()", typeof(RegistrationHooks), postfix: nameof(PillPublished));
            RealmPublished();
            PillPublished();
        }

        private static void RealmPublished()
        {
            try { refreshRealm(false); }
            catch (Exception) { Plugin.Log.LogWarning("Realm display index unavailable."); }
        }

        private static void PillPublished()
        {
            try { refreshRealm(true); }
            catch (Exception) { Plugin.Log.LogWarning("Pill display index unavailable."); }
        }

        private static PropertyInfo conditionText;
        private static MethodBase resize;

        private static void Condition(object __instance, int __1, object ____tiaoJian)
        {
            try
            {
                string source = UiTreeLocalizer.Source(____tiaoJian, (string)conditionText.GetValue(____tiaoJian));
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

        // Only the existing tooltip read sites may translate an assembled item error.
        private static string Quality(string source)
        {
            try { return DisplayPatterns.ItemDisplay(source, Plugin.Show); }
            catch (Exception) { return source; }
        }

        private static string ItemDescription(string source)
        {
            try
            {
                if (!string.IsNullOrEmpty(source) && source.Contains("错误的"))
                    return DisplayPatterns.ItemError(source, Plugin.Show);
                string known = View(source);
                if (known != source || string.IsNullOrEmpty(source)) return known;
                return source.Contains("本品进阶：") || source.Contains("仙界淬炼至") ||
                    source.StartsWith("从上界妖兽身上取得的", StringComparison.Ordinal) ? Quality(source) : source;
            }
            catch (Exception) { return source; }
        }

        private static string ItemName(object item, string source)
        {
            try
            {
                bool bag = itemId.DeclaringType.IsInstanceOfType(item);
                object seid = bag ? itemSeid.GetValue(item) : RegisteredText.Member(item, "Seid");
                bool custom = seid != null && (bool)hasField.Invoke(seid, new object[] { "Name" });
                int id = bag ? (int)itemId.GetValue(item) :
                    (int)RegisteredText.Member(item, item.GetType().Name == "PaiMaiShop" ? "ShopId" : "itemID");
                return display.ItemName(id, source, custom);
            }
            catch (Exception) { return source; }
        }

        private static string CombatName(object skill, string source)
        {
            try { return display.CombatName((int)rowId.GetValue(skill), source); }
            catch (Exception) { return source; }
        }

        private static void SkillProgress(object __instance, object __0)
        {
            UiTreeLocalizer.Label(RegisteredText.Member(__instance, "ShuXingText"),
                s => display.SkillProgress((int)skillId.GetValue(__0), s));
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

        private static string CodexQuality(string source, int id) => display.CodexQuality(id, source);
        private static string CodexField(string source, int id) => display.Codex(id, source);

        private static void CodexList(object __instance, List<Dictionary<int, string>> ___DataList,
            int ____DataIndex, ref string __0)
        {
            if (__instance.GetType().FullName != "YSGame.TuJian.TuJianSSVItem" || ___DataList == null ||
                ____DataIndex < 0 || ____DataIndex >= ___DataList.Count) return;
            var row = ___DataList[____DataIndex];
            if (row == null || row.Count != 1) return;
            var entry = row.First();
            if (__0 == entry.Value) __0 = display.Codex(entry.Key, __0);
        }

        private static string Dao(string source)
        {
            try { return display.DaoEffect(source); }
            catch (Exception) { return source; }
        }

        // Only a string returned to this specific display method is consumed. No stfld,
        // dictionary write, global getter patch, or interception of Unity Text.text.
        private static IEnumerable<CodeInstruction> DisplayReads(IEnumerable<CodeInstruction> instructions,
                                                                  MethodBase original, ILGenerator generator)
        {
            var codex = original.DeclaringType.Namespace == "YSGame.TuJian"
                ? generator.DeclareLocal(typeof(int)) : null;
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

                if (key == "Inventory2.GetItemName")
                {
                    // Static GetItemName(item, string) honors Seid.Name. Keep its receiver
                    // below the call result without changing either of the original arguments.
                    var argument = generator.DeclareLocal(typeof(string));
                    var save = new CodeInstruction(OpCodes.Stloc, argument);
                    save.labels.AddRange(code.labels);
                    code.labels.Clear();
                    yield return save;
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Ldloc, argument);
                    yield return code;
                    yield return CodeInstruction.Call(typeof(RegistrationHooks), nameof(ItemName));
                    continue;
                }
                string helper = key == "BaseItem.GetName" || key == "item.itemNameCN" || key == "PaiMaiShop.ShopName" ? nameof(ItemName) :
                    key.EndsWith(".GetQualityName", StringComparison.Ordinal) ? nameof(Quality) :
                    key == "BaseItem.GetDesc1" ? nameof(ItemDescription) :
                    key == "Skill.skill_Name" && original.Name == "ShowScroll" ? nameof(CombatName) :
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
                if (codex != null)
                {
                    // Capture the selected dictionary key, not the List<string> level index.
                    if (key != "ListString")
                    {
                        var duplicate = new CodeInstruction(OpCodes.Dup);
                        duplicate.labels.AddRange(code.labels);
                        code.labels.Clear();
                        yield return duplicate;
                        yield return new CodeInstruction(OpCodes.Stloc, codex);
                    }
                    yield return code;
                    yield return new CodeInstruction(OpCodes.Ldloc, codex);
                    yield return CodeInstruction.Call(typeof(RegistrationHooks),
                        key.EndsWith("PinJiData", StringComparison.Ordinal) ? nameof(CodexQuality) : nameof(CodexField));
                    continue;
                }
                if (helper == nameof(ItemName) || helper == nameof(SkillText) || helper == nameof(CombatName))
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
