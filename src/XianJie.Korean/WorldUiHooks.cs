using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace XianJie.Korean
{
    internal static class WorldUiHooks
    {
        // MethodDef tokens include compiler-generated callbacks. Compatibility verifies both the
        // SHA-256 and MVID before resolving any token; HookProbe checks every display operand.
        internal static readonly int[] CoreSites =
        {
            0x06000053, // CreatedArtPanel.Open
            0x060005a9, // CreatedArtPanel.<Library>b__2: keep the user title opaque
            0x0600008f, // CultivationPillApi.TryPop
            0x060000d4, // XianTiHeadRightExtensionKeeper.LabelExtra
            0x060000d5, // XianTiHeadRightExtensionKeeper.ApplyStaticLabel
            0x06000105, // DaoDiscussionPreparationPatch.Prefix
            0x06000136, // ImmortalCraftingApi.CanUse
            0x06000171, // ImmortalItemApi.CanUse
            0x06000172, // ImmortalItemApi.ApplyPill
            0x06000180, // ImmortalPillDirectUsePatch.Use
            0x06000181, // ImmortalPillDirectUsePatch.Use
            0x060001a0, // ImmortalLegacyApi.CanUse
            0x060001a4, // ImmortalLegacyApi.ApplyPill
            0x060001aa, // LegacyPillUsePatch.Use
            0x060001ab, // LegacyPillUsePatch.Use
            0x060001cc, // ItemAdvancementPanel.Render
            0x060001cf, // ItemAdvancementPanel.ShowMaterials
            0x06000694, // ItemAdvancementPanel.<Render>b__9
            0x06000695, // ItemAdvancementPanel.<Render>b__11
            0x060001f6, // PostHuaShenManualBreakthroughSceneButton.OnBreakthroughButtonClick
            0x060001f7, // PostHuaShenManualBreakthroughSceneButton.TryPop
            0x06000212, // NativeConfirmation.Show
            0x06000217, // NativeCultivationDisplayPatch.Postfix
            0x0600027f, // NativeTechniquePreviewPatch.Postfix (title and next-level text)
            0x06000281, // NativeTechniqueBreakthroughPatch.Prefix
            0x060002dd, // PostHuaShenRealmApi.NotifyBreakthrough
            0x060002f7, // LianXuDomainController.ShowTip
            0x0600035c, // RealmBreakthroughMiniGame.Begin
            0x0600035f, // RealmBreakthroughMiniGame.Label
            0x06000365, // RealmBreakthroughMiniGame.Refresh
            0x0600036f, // RealmBreakthroughSettingsPatch.Refresh
            0x060003d7, // RealmTechniqueBookUsePatch.Prefix
            0x06000465, // TechniqueRetreatNextLevelPatch.Prefix
            0x06000800, // TechniqueRetreatCompletionPatch.<Prefix>b__0
            0x06000478, // TribulationContinuation.TryPop
            0x06000481, // TribulationSkipOption.AddSkipButtonOverlayText
            0x06000484, // TribulationSkipOption.ApplySkipButtonText
            0x06000488, // TribulationSkipOption.ShowSkipConfirmation
            0x0600048a, // TribulationSkipOption.TryPop
            0x06000492, // XianTiUi.SetText
            0x06000493, // XianTiUi.SetHeadText
            0x06000494, // XianTiUi.SetRealmProgress
            0x06000495, // XianTiAttributeVitalsUi.Apply
            0x0600051d, // UpperDaoNpcIconsPatch.Postfix
            0x06000522, // UpperDaoDiscussionTitlePatch.Postfix
            0x06000523, // UpperDaoPlayerDescriptionPatch.Postfix
            0x06000543, // XianTiApi.EnsureRealmXianTi
        };
        internal static readonly int[] WorldSites =
        {
            0x0600001f, // AdvancedBattleAbilityController.ShowTip
            0x060006e8, // CaveVein.<AddOptions>b__0
            0x060006e9, // CaveVein.<AddOptions>b__1
            0x0600003f, // ChaosDaoZuLegacyChoiceController.OpenGoldenCoreSelection
            0x06000040, // ChaosDaoZuLegacyChoiceController.OpenDomainSelection
            0x06000043, // ChaosDaoZuLegacyChoiceController.SelectGoldenCore
            0x06000044, // ChaosDaoZuLegacyChoiceController.SelectDomain
            0x06000046, // ChaosDaoZuLegacyChoiceController.Complete
            0x06000051, // ChaosDaoZuLegacyChoiceController.CreateText
            0x0600006b, // CultivationConcealmentController.ApplyLevel
            0x0600006c, // CultivationConcealmentController.Refresh
            0x06000070, // CultivationConcealmentController.CreateText
            0x0600010a, // HeTiAbilityController.ShowTip
            0x06000135, // HeTiYuanYingSlotSystem.AddBadge
            0x0600016e, // HighRealmBeastDungeonController.Refresh
            0x06000172, // HighRealmBeastDungeonController.CloseShop
            0x06000173, // HighRealmBeastDungeonController.RebuildShop
            0x06000179, // HighRealmBeastDungeonController.Pop
            0x060001a3, // ImmortalAmbushController.Update
            0x060001d2, // ImmortalAuctionJoinGatePatch.Prefix
            0x060001d7, // ImmortalNativeAuctionConsignmentPatch.Prefix
            0x0600078a, // ImmortalAuctions.<Open>b__1
            0x0600078b, // ImmortalAuctions.<Open>b__2
            0x06000216, // ImmortalCampaign.Journal
            0x0600021a, // ImmortalCampaign.CommitAndShow
            0x0600021b, // ImmortalCampaign.Record
            0x0600023d, // ImmortalCurrency.Label
            0x06000242, // ImmortalCurrencyAuctionSettlementPatch.Prefix
            0x0600025a, // ImmortalCurrencyGoodsGatePatch.Prefix
            0x0600025d, // ImmortalCurrencyTradeSettlementPatch.Prefix
            0x0600026a, // ImmortalDwellingMarker.SetUnlocked
            0x0600027f, // ImmortalDwellingScenery.Label
            0x06000283, // ImmortalDwellingScenery.ShowDetail
            0x060002a9, // ImmortalEncounters.Tip
            0x060002c1, // ImmortalGridView.Step
            0x060002c6, // ImmortalGridView.Resolve
            0x060002c8, // ImmortalGridView.Label
            0x060002d1, // ImmortalHongmeng.Fill
            0x060002ec, // ImmortalWorldController.Tip
            0x0600088e, // ImmortalWorldController.<AddQuestChoices>b__1
            0x06000892, // ImmortalWorldController.<Arts>b__1
            0x06000311, // ImmortalLocalDiscoveries.Tip
            0x06000315, // ImmortalLocalDiscoveries.Confirm
            0x06000321, // ImmortalLocalMap.Enter
            0x06000323, // ImmortalLocalMap.CreateTrail
            0x06000335, // ImmortalLocalMap.<CreateButtons>b__26_1
            0x0600036e, // ImmortalMusicSettings.Label
            0x06000379, // ImmortalNativeAtlas.Build
            0x060003b4, // ImmortalNativeWorld.MakeLabel
            0x060003b7, // ImmortalNativeWorld.ClickNode
            0x060003b8, // ImmortalNativeWorld.TravelDomain
            0x060003ba, // ImmortalNativeWorld.Enter
            0x060003bb, // ImmortalNativeWorld.Leave
            0x060003c3, // ImmortalNativeClick.Update
            0x060003cd, // ImmortalNativeRegionNamePatch.Postfix
            0x0600040c, // ImmortalPlayerSect.ChooseHome
            0x0600040d, // ImmortalPlayerSect.Rename
            0x06000410, // ImmortalPlayerSect.Recruit
            0x06000413, // ImmortalPlayerSect.Cultivate
            0x06000417, // ImmortalPlayerSect.ProcessMonth
            0x0600041a, // ImmortalPlayerSect.TryInvite
            0x0600041b, // ImmortalPlayerSect.ConfirmInvite
            0x0600041d, // ImmortalPlayerSect.ConfirmAppointment
            0x06000990, // ImmortalPlayerSect.<ChooseHome>b__1
            0x06000992, // ImmortalPlayerSect.<Buildings>b__0
            0x060009a1, // ImmortalPlayerSect.<ConfirmAppointment>b__0
            0x06000443, // ImmortalProduction.Tip
            0x060009e4, // ImmortalProduction.<Catalogue>b__6
            0x060009ec, // ImmortalProduction.<Forge>b__0
            0x060009ef, // ImmortalProduction.<Forge>b__4
            0x0600048c, // ImmortalRealmSects.Tip
            0x0600049c, // ImmortalRealmSects.Retreat
            0x06000a27, // ImmortalRealmSects.<Open>b__0
            0x06000a30, // ImmortalRealmSects.<Open>b__8
            0x06000a40, // ImmortalRealmSects.<Duties>b__2
            0x0600049f, // ImmortalRealmSectShop.Open
            0x060004a1, // ImmortalRealmSectShop.Fill
            0x06000a55, // ImmortalRealmSectShop.<Fill>b__3
            0x06000a56, // ImmortalRealmSectShop.<Fill>b__4
            0x060004a5, // ImmortalRealmSectAttributePatch.Postfix
            0x060004bf, // ImmortalResidences.Tip
            0x060004ca, // ImmortalResidences.ConfirmAcquire
            0x060004cf, // ImmortalRentalConfirmPatch.Prefix
            0x060004ee, // ImmortalSectInviteButtonPatch.Postfix
            0x06000568, // MainlineContinuation.Reward
            0x06000b57, // SectWar.<Inspect>b__1
            0x06000b60, // SectWar.<NingInspect>b__0
            0x06000591, // RealmAbilityUiButton.SetState
            0x06000594, // RealmAbilityUiFactory.CreateText
            0x06000627, // SpiritMainline.RefreshGuide
            0x06000633, // SpiritMainline.Rescue
            0x06000634, // SpiritMainline.StartBattle
            0x06000637, // SpiritMainline.Victory
            0x06000638, // SpiritMainline.Complete
            0x0600063a, // SpiritMainline.ObserveLocalScene
            0x0600063c, // SpiritMainline.ApplyCurrencyRewards
            0x06000ba7, // SpiritMainline.<Journal>b__18_0
            0x06000690, // UpperRealmTeleportNodePatch.Prefix
            0x06000bf3, // UpperRealmTeleportNodePatch.<Prefix>b__0
            0x06000698, // UpperRealmTeleportSeaNodePatch.Prefix
            0x0600069d, // UpperVeinDisplay.Postfix
            0x060006a0, // WarBattle.Begin
            0x060006a3, // WarBattle.Notify
            0x060006a7, // WarHall.Add
            0x060006aa, // WeiWujiReunionTalk.Prefix
            0x060006b5, // Press.AddSeller
            0x060006b6, // Press.Talk
            0x060006d4, // Press.Update
            0x060006d5, // Press.Buy
        };

        private static FieldInfo db;
        private static PropertyInfo npcs, activeBeast;
        internal static void Install(PresentationHooks hooks)
        {
            var self = typeof(WorldUiHooks);
            db = hooks.Runtime.Game.GetType("jsonData", true).GetField("instance");
            npcs = AccessTools.Property(hooks.World("ImmortalNpcConfig"), "Current");
            activeBeast = AccessTools.Property(hooks.World("HighRealmBeastBattleRuntime"), "Active");
            hooks.Patch(hooks.Core("XianTiUi"), "String BodyText(Avatar)", self, postfix: nameof(BodyLoss));
            hooks.Patch(hooks.Runtime.Game.GetType("CyEmail", true), "String GetContent(String,EmailData)", self, postfix: nameof(Auction));
            hooks.Patch(hooks.Runtime.Game.GetType("FpUIMag", true), "Void Init()", self,
                postfix: nameof(BattleName), after: Compatibility.WorldId);
            hooks.Patch(hooks.World("ImmortalPlayerSect"), "String SiteName(ImmortalLocalSite,ImmortalSectState)",
                self, postfix: nameof(Site));
            hooks.Patch(hooks.World("ImmortalNpcInfoLayout"), "Void Show(Font,Color,String[])", self, prefix: nameof(Card));
            hooks.Patch(hooks.Runtime.Game.GetType("UINPCInfoPanel", true), "Void RefreshUI(UINPCData)", self, postfix: nameof(Npc));
            hooks.Patch(hooks.World("ImmortalNpcInformation"), "Void Render(UINPCInfoPanel)", self, postfix: nameof(Rendered));
            hooks.Patch(hooks.Runtime.Game.GetType("UINPCSVItem", true), "Void RefreshUI()", self, postfix: nameof(Resident));
            hooks.Patch(hooks.Runtime.Game.GetType("JiaoYi.JiaoYiUIMag", true), "Void InitNpcData()", self, postfix: nameof(Shop));
            hooks.Patch(hooks.Runtime.Game.GetType("UIPopTip", true), "UIPopTipItem CreateTipObject(PopTipData)", self, postfix: nameof(Reward));
            // Read only the completed label values. Never touch the DTO, save or item database.
            hooks.Patch(hooks.Runtime.Game.GetType("UILingTianPanel", true), "Void RefreshUI()", self, postfix: nameof(Farm));
            hooks.Patch(hooks.Runtime.Game.GetType("UIJuLingZhenPanel", true), "Void RefreshUI()", self, postfix: nameof(ArrayCost));
            hooks.Patch(hooks.Runtime.Game.GetType("UIMapSeaName", true), "Void SetTanSuoDuShow(Boolean)", self, postfix: nameof(Sea));
            hooks.Patch(hooks.Runtime.Game.GetType("UINPCInfoPanel", true), "Void SetNPCInfo()", self, postfix: nameof(Favor));
            hooks.Patch(hooks.Runtime.Game.GetType("TuPo.BigTuPoResultIMag", true), "Void ShowSuccess(Int32)", self, postfix: nameof(Breakthrough));
            hooks.Patch(hooks.Runtime.Game.GetType("UINPCEventSVItem", true), "Void SetEvent(String,String)", self, postfix: nameof(EventText));
            hooks.Patch(hooks.Runtime.Game.GetType("QiYu.QiYuOption", true), "Void Init(String,UnityAction)", self, prefix: nameof(LeaveOption));
            hooks.Patch(hooks.Runtime.Game.GetType("DongFuScene", true), "Void BuyArea(Int32,String,Int32)", self, transpiler: nameof(Sinks));
            hooks.Patch(hooks.Runtime.Game.GetType("AvatarInfoFile", true), "String getSaveFirstText(GameObject,Int32,Int32)", self, postfix: nameof(SaveCaption));
            // Only consume final Text values. In particular SetStatus also retains the
            // raw message, and the epoch coroutine tests its Chinese failure tokens.
            hooks.Patch(hooks.Runtime.Game.GetType("UIBiGuanTuPoPanel", true), "Void SetTuPo(UIIconShow,String)", self, postfix: nameof(RetreatTime));
            hooks.Patch(hooks.World("RealmWorldAbilityController"), "Void SetStatus(String)", self, postfix: nameof(LawStatus));
            hooks.Patch(hooks.Runtime.Game.GetType("SiXuTypeCell", true), "Void SetContent(String,Int32,String)", self, postfix: nameof(Thought));
            hooks.Patch(hooks.Runtime.Game.GetType("SiXuTypeCell", true), "Void setContent(String,String)", self, postfix: nameof(Thought));
            hooks.Patch(hooks.Runtime.Game.GetType("UISiXuItem", true), "Void SetData(SiXuData)", self, postfix: nameof(ThoughtRow));
            hooks.Patch(hooks.Runtime.Game.GetType("UIBiGuanGanWuPanel", true), "Void SetGanWu(SiXuData)", self, postfix: nameof(ThoughtDetail));
            hooks.Patch(hooks.Runtime.Game.GetType("LunDaoSuccess", true), "Void Init()", self, postfix: nameof(Discussion));
            hooks.Patch(hooks.Runtime.Game.GetType("LunDaoHuiHe", true), "Void upDateHuiHeText()", self, postfix: nameof(Rounds));
            // DOTween rewrites the limit after Init. The game MVID is pinned.
            hooks.Patch(hooks.Runtime.Game.GetType("LunDaoSuccess+<>c__DisplayClass10_0", true), "Void <MoreSlider>b__8()", self, postfix: nameof(DiscussionEnd));
            var insight = hooks.Runtime.Game.GetType("LingGuangMag", true);
            hooks.Patch(insight, "String getDesc(JSONObject)", self, postfix: nameof(Insight));
            hooks.Patch(insight, "Void ClickLingGuangCell(JSONObject)", self, postfix: nameof(InsightDetail));
            var codex = hooks.Runtime.Game.GetType("YSGame.TuJian.TuJianManager", true);
            hooks.Patch(codex, "Void CloseTuJian()", self, postfix: nameof(CodexTitle));
            hooks.Patch(codex, "Void OpenTuJian()", self, postfix: nameof(CodexTitle));
            const string label = "Text Label(Transform,String,String,Vector2,Vector2,Int32)";
            hooks.Patch(hooks.Core("CreatedArtPanel"), label, self, prefix: nameof(ArtLabel));
            hooks.Patch(hooks.Core("ItemAdvancementPanel"), label, self, prefix: nameof(ArtLabel));
            hooks.Patch(hooks.World("QunXianLu.Press"),
                "Void Label(String,Single,Single,Single,Single,Int32,Color,Action,Boolean)", self, prefix: nameof(PressLabel));
            foreach (var token in CoreSites) hooks.PatchDisplay(hooks.Runtime.Core.ManifestModule.ResolveMethod(token));
            foreach (var token in WorldSites) hooks.PatchDisplay(hooks.Runtime.World.ManifestModule.ResolveMethod(token));
        }

        // Both callers consume presentation strings. Never write into the avatar or mail DTO.
        private static void BodyLoss(ref string __result)
        {
            if (__result != null && __result.Contains("（损耗")) __result = Message(__result);
        }

        private static void Auction(ref string __result)
        {
            if (__result != null && __result.StartsWith("道友见字如晤。", StringComparison.Ordinal))
                __result = Message(__result);
        }

        private static void BattleName(object __instance)
        {
            var beast = activeBeast.GetValue(null);
            if (beast == null) return;
            UiTreeLocalizer.Label(RegisteredText.Member(__instance, "TipsText"), raw => BattleTip(raw, Plugin.Show));
            UiTreeLocalizer.Label(RegisteredText.Member(__instance, "npcName"), raw =>
            {
                string name = RegisteredText.Member(beast, "Name") as string;
                string realm = RegisteredText.Member(beast, "RealmName") as string;
                return string.IsNullOrEmpty(name) || raw != name + " · " + realm
                    ? raw : BattleCaption(raw, Plugin.Show);
            });
        }

        internal static string BattleCaption(string raw, Func<string, string, string> lookup)
        {
            int split = raw.LastIndexOf(" · ", StringComparison.Ordinal);
            return split < 1 ? raw : TranslateMessage(raw.Substring(0, split), lookup) + " · " +
                TranslateMessage(raw.Substring(split + 3), lookup);
        }

        internal static string BattleTip(string raw, Func<string, string, string> lookup) =>
            raw == "临阵退却视为败北，取消备战不耗灵蕴。" || raw == "太虚兽渊挑战不可跳过" ||
            raw == "游历遭遇迎战，可撤离战前界面后选择通报或避让" ? lookup("dll.literal", raw) : raw;

        private static void ArtLabel(string __1, ref string __2)
        {
            if (__1 == "Name" || __1 == "Placeholder" || string.IsNullOrEmpty(__2)) return;
            // The library includes personal titles; only its fixed prefix belongs to the mod.
            if (__2.StartsWith("功法 · ", StringComparison.Ordinal) || __2.StartsWith("神通 · ", StringComparison.Ordinal))
                __2 = Caption(__2.Substring(0, 2)) + __2.Substring(2);
            else if (__1 == "Preview" && __2.StartsWith("初成\n", StringComparison.Ordinal)) __2 = Message(__2);
            else if (__1 == "Status") __2 = Message(__2);
            else if (__1 != "Preview") __2 = Caption(__2);
        }

        private static void PressLabel(ref string __0, float __1, float __2, bool __8)
        {
            // DrawRankRow has a name column at x=365, y>=185. The page body contains
            // historical names and the lower left rank link begins with the player's name.
            if (__8 || (__1 == 365f && __2 >= 185f)) return;
            if (__1 == 62f && __2 == 651f && __0 != "上一期")
            {
                __0 = DynamicTextTranslator.Show("journal.rank", __0);
                return;
            }
            __0 = Caption(__0);
        }

        private static void Site(object __0, object __1, ref string __result)
        {
            // SiteName has exactly two consumers: CreateSite and RefreshSiteNames. Neither
            // may alter site.Name (also used by the scene object's identity).
            if (__result == null || __result == RegisteredText.Member(__1, "Name") as string ||
                __result != RegisteredText.Member(__0, "Name") as string) return;
            __result = DynamicTextTranslator.Show("ImmortalLocalMaps.name", __result);
        }

        internal static string[] Rows(string[] values, Func<string,string,string> lookup)
        {
            if (values == null || (values.Length != 5 && values.Length != 8)) return values;
            var copy = (string[])values.Clone();
            for (int i = 0; i < copy.Length; i++)
                copy[i] = DynamicTextTranslator.Format("npc.card", copy[i], lookup);
            return copy;
        }

        private static void Card(ref string[] __2)
        {
            try { __2 = Rows(__2, Plugin.Show); }
            catch (Exception) { }
        }

        private static void CodexTitle(object __instance)
        {
            var title = ((Component)__instance).transform.Find("Canvas/Panel/TopTabBtns/ItemTabBtn/Text");
            if (title) UiTreeLocalizer.Label(title.GetComponent("Text"),
                s => s == "万象图鉴" || s == "만象图鉴" ? "만상도감" : s);
        }

        private static void Resident(object __instance)
        {
            string row = ((Component)__instance).gameObject.name;
            if (row.StartsWith("XianTi_Resident_", StringComparison.Ordinal))
                Npc(__instance);
            // Returning from LunDao also rebuilds visitor rows via UINPCLeftList's
            // native prefab. Match only the mod's fixed title, never the NPC name.
            else if (row == "NPCLeftSVItem(Clone)" || row.StartsWith("XianTi_Visitor_", StringComparison.Ordinal))
                UiTreeLocalizer.Label(RegisteredText.Member(__instance, "NPCTitle"),
                    s => s == "游历散修" ? Plugin.Show("dll.literal", s) : s);
        }

        private static void Shop(object __instance) => DisplayNpc(__instance, true);

        private static void Fields(object panel, params string[] names)
        {
            foreach (var field in names)
                UiTreeLocalizer.Label(RegisteredText.Member(panel, field), s => DisplayPatterns.Render(s, Plugin.Show));
        }

        private static void LawStatus(object __instance) =>
            UiTreeLocalizer.Label(RegisteredText.Member(__instance, "_statusText"), Message);

        private static void InsightFields(object panel, params string[] names)
        {
            foreach (var field in names)
                UiTreeLocalizer.Label(RegisteredText.Member(panel, field), s => DisplayPatterns.Insight(s, Plugin.Show));
        }

        private static void RetreatTime(object __instance) => InsightFields(__instance, "TuPoXiaoHaoText");
        private static void Thought(object __instance) => InsightFields(__instance, "SiXuContent", "PingJie", "OutTime");
        private static void ThoughtRow(object __instance) => InsightFields(__instance, "PinJieText", "TypeText", "TimeText");
        private static void ThoughtDetail(object __instance) => InsightFields(__instance, "RightTitle",
            "RightWuDaoDengJiTitle", "XiaoGuoText", "TimeText", "XiaoHaoText", "ShuoMingText");
        private static void Discussion(object __instance) => InsightFields(__instance, "addWuDaoDian", "jinDu");
        private static void Rounds(object __instance) => InsightFields(__instance, "shengYuHuiHeText");
        private static void DiscussionEnd(object __instance) =>
            InsightFields(RegisteredText.Member(__instance, "<>4__this"), "jinDu");

        private static void Insight(ref string __result)
        {
            if (__result != null && __result.Contains("论道时，对")) __result = DisplayPatterns.Insight(__result, Plugin.Show);
        }

        private static void InsightDetail(object __instance)
        {
            UiTreeLocalizer.Label(RegisteredText.Member(__instance, "Name"), s => DisplayPatterns.Insight(s, Plugin.Show), true);
            UiTreeLocalizer.Label(RegisteredText.Member(__instance, "desc"), text => {
                const string prefix = "<color=#DE5900>思绪：</color>";
                if (!text.StartsWith(prefix, StringComparison.Ordinal)) return text;
                string raw = text.Substring(prefix.Length), result = raw;
                Insight(ref result);
                return result == raw ? text : "<color=#DE5900>생각:</color>" + result;
            });
        }

        private static void SaveCaption(ref string __result)
        {
            try { __result = DisplayPatterns.Render(__result, Plugin.Show); }
            catch (Exception) { /* Keep the original save caption. */ }
        }

        private static void Farm(object __instance) => Fields(__instance, "LingLiSpeedText", "LvPingShengYuTime");
        private static void ArrayCost(object __instance) => Fields(__instance, "ShengJiLeftDesc");
        private static void Sea(object __instance) => Fields(__instance, "TanSuoDuText");
        private static void Favor(object __instance) => Fields(__instance, "QingFen");
        private static void Breakthrough(object __instance) =>
            Fields(__instance, "ZhuJiDesc", "JinDanDesc", "HuaShenDesc1", "HuaShenDesc2");
        private static void EventText(object __instance) => Fields(__instance, "DescText");
        private static void LeaveOption(ref string __0)
        {
            if (__0 == "转身离开") __0 = Caption(__0);
        }

        private static void Reward(object __result) =>
            UiTreeLocalizer.Label(RegisteredText.Member(__result, "MsgText"),
                s => DynamicTextTranslator.Show("journal.reward", s));

        private static void Rendered(object __0) => Npc(__0);
        private static void Npc(object __instance) => DisplayNpc(__instance, false);

        private static void DisplayNpc(object __instance, bool shop)
        {
            try
            {
                var number = shop ? RegisteredText.Member(__instance, "NpcId") :
                    RegisteredText.Member(RegisteredText.Member(__instance, "npc"), "ID");
                if (!(number is int id) || id <= 0) return;
                var avatars = RegisteredText.Member(db.GetValue(null), "AvatarJsonData");
                string key = RegisteredText.Raw(RegisteredText.Member(avatars, id.ToString()), "XianTiImmortalResident");
                if (string.IsNullOrEmpty(key)) return;
                var catalog = RegisteredText.Member(npcs.GetValue(null), "Npcs") as IEnumerable;
                if (catalog == null) return;
                foreach (object row in catalog)
                {
                    if (key != RegisteredText.Member(row, "Id") as string) continue;
                    string Display(string value) =>
                        value == RegisteredText.Member(row, "Name") as string ||
                        value == RegisteredText.Member(row, "Title") as string ||
                        value == RegisteredText.Member(row, "Biography") as string
                           ? Plugin.Show("ImmortalNpcs.name", value) : value;
                    UiTreeLocalizer.Label(RegisteredText.Member(__instance, shop ? "NpcName" : "NPCName"), Display);
                    if (shop || __instance.GetType().Name == "UINPCSVItem")
                    {
                        UiTreeLocalizer.Label(RegisteredText.Member(__instance, shop ? "NpcTitle" : "NPCTitle"), Display);
                        return;
                    }
                    var title = ((Component)__instance).transform.Find("NPCShow/ChengHao/Text");
                    if (title) UiTreeLocalizer.Label(title.GetComponent("Text"), Display);
                    return;
                }
            }
            catch (Exception) { }
        }

        private static string Caption(string source) => DynamicTextTranslator.Show("panel", source);
        private static string LibraryPreview(string source)
        {
            const string separator = "》\n\n";
            int index = source?.LastIndexOf(separator, StringComparison.Ordinal) ?? -1;
            if (index < 0) return source;
            int start = index + separator.Length;
            return source.Substring(0, start) + Message(source.Substring(start));
        }
        private static string Message(string source) => TranslateMessage(source, Plugin.Show);

        internal static string TranslateMessage(string source, Func<string,string,string> lookup)
        {
            try
            {
                string result = DisplayPatterns.Render(source, lookup);
                if (result == source) result = lookup("panel", source);
                if (result == source && source != null && source.Contains("\n"))
                    return DisplayPatterns.Lines(source, lookup);
                return result;
            }
            catch (Exception) { return source; }
        }

        // Translate only the string argument at a reviewed mod call, not the global Unity setter.
        // Spill trailing icon/delegates, preserving their evaluation order and callback identity.
        internal static IEnumerable<CodeInstruction> Sinks(IEnumerable<CodeInstruction> instructions,
            MethodBase original, ILGenerator generator)
        {
            int count = 0;
            foreach (var code in instructions)
            {
                if ((code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt) && code.operand is MethodInfo m)
                {
                    string owner = m.DeclaringType.FullName;
                    bool label = m.Name == "set_text" && (owner == "UnityEngine.UI.Text" ||
                        owner == "UnityEngine.TextMesh" || owner == "TMPro.TMP_Text");
                    bool press = original.DeclaringType.FullName == "XianTiHeTiMod.QunXianLu.Press" &&
                        original.Name == "Talk" && m.DeclaringType.Name == "SayDialog" &&
                        (m.Name == "set_StoryText" || m.Name == "SetCharacterName");
                    bool pop = owner == "UIPopTip" && m.Name == "Pop";
                    bool box = owner == "USelectBox" && m.Name == "Show";
                    if (label || pop || box || press)
                    {
                        var args = m.GetParameters();
                        if (args.Length != (box ? 3 : pop || (press && m.Name == "SetCharacterName") ? 2 : 1) || args[0].ParameterType != typeof(string))
                            throw new InvalidOperationException("Display argument drift");
                        var locals = new LocalBuilder[args.Length];
                        var added = new List<CodeInstruction>();
                        for (int i = args.Length - 1; i >= 1; i--)
                        {
                            locals[i] = generator.DeclareLocal(args[i].ParameterType);
                            added.Add(new CodeInstruction(OpCodes.Stloc, locals[i]));
                        }
                        // User-derived sentences are eligible only as whole messages; do not
                        // look up a character, sect or item name embedded inside them.
                        bool structured = label || press || original.Name.StartsWith("<Arts>", StringComparison.Ordinal);
                        bool library = label && original.Name == "<Library>b__2" &&
                            original.DeclaringType.DeclaringType?.FullName == "XianTiMod.CreatedArtPanel";
                        added.Add(CodeInstruction.Call(typeof(WorldUiHooks),
                            library ? nameof(LibraryPreview) : structured ? nameof(Caption) : nameof(Message)));
                        for (int i = 1; i < args.Length; ++i) added.Add(new CodeInstruction(OpCodes.Ldloc, locals[i]));
                        added[0].labels.AddRange(code.labels);
                        code.labels.Clear();
                        foreach (var instruction in added) yield return instruction;
                        count++;
                    }
                }
                yield return code;
            }
            if (count == 0) throw new InvalidOperationException("No display boundary in " + original);
        }
    }
}
