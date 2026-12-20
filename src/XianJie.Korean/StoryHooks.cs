using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace XianJie.Korean
{
    internal static class StoryHooks
    {
        private static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone",
            BindingFlags.NonPublic | BindingFlags.Instance);
        private static FieldInfo lineText, choiceText, patches;

        internal static void Install(PresentationHooks hooks)
        {
            var self = typeof(StoryHooks);
            var controller = hooks.World("ImmortalWorldController");
            lineText = AccessTools.Field(hooks.World("ImmortalDialogueLine"), "Text");
            choiceText = AccessTools.Field(controller.GetNestedType("Choice", BindingFlags.NonPublic), "Text");
            patches = AccessTools.Field(hooks.World("StoryPackRuntime"), "Patches");
            if (lineText == null || choiceText == null || patches == null) throw new MissingFieldException("Story schema");
            // Show delegates to ShowInformation. Only this outer boundary receives the whole message.
            // InformationPages is also called on already-paged text inside ShowSequence.
            hooks.Patch(controller, "Void ShowInformation(String,String,List`1,Int32)", self, prefix: nameof(BeforePages));
            hooks.Patch(controller, "Void ShowSequence(List`1,List`1,Int32,Boolean,UnityAction)", self,
                        prefix: nameof(Sequence));
            hooks.Patch(controller, "Void ShowLine(List`1,Int32,List`1,Int32,Int32,UnityAction)", self,
                        transpiler: nameof(Speaker));
            hooks.Patch(hooks.World("QunXianLu.Press"), "Void Option(String,Action)", self, prefix: nameof(PressOption));
            hooks.Patch(controller, "Void Add(Choice)", self, prefix: nameof(Choice));
            hooks.Patch(hooks.World("ImmortalAddress"), "String Speech(String,ImmortalNpc,Avatar)", self,
                        transpiler: nameof(Speech));
            hooks.Patch(hooks.World("SpiritMainline"), "String Text(String)", self, postfix: nameof(Mainline));
            hooks.Patch(hooks.World("StoryPackRuntime"), "Boolean ApplyOperation(Flowchart,StoryPatchOperation)",
                        self, prefix: nameof(Operation));
        }

        private static void PressOption(ref string __0) => __0 = Plugin.Show("story.choice", __0);

        private static void BeforePages(ref string __0, ref string __1)
        {
            __1 = TemplateFormatter.Information(__0, PresentationHooks.Context(__1, "story.info"), __1, Plugin.Show);
            __0 = Plugin.Show(PresentationHooks.Context(__0, "story.info"), __0);
        }

        private static void Mainline(string __0, ref string __result)
        {
            // This UI key is the identity argument to ImmortalDialogueLine.Speech, not dialogue.
            // ShowLine must resolve the NPC and portrait before Speaker translates its display copy.
            if (__0 != "ui_041" && __result != __0) __result = Plugin.Show("story.ui", __result);
        }

        private static object DisplayCopy(object original, FieldInfo field, string context)
        {
            object copy = Clone.Invoke(original, null);
            string source = (string)field.GetValue(original);
            field.SetValue(copy, field == lineText ? TemplateFormatter.Lines(context, source) :
                field == choiceText ? DynamicTextTranslator.Show(context, source) :
                Plugin.Show(context, source));
            return copy;
        }

        // InformationPages splits again inside ShowSequence. Do not look up already-paged fragments.
        private static void Sequence(ref object __0, bool __3)
        {
            if (__3 || !(__0 is IList lines)) return;
            try
            {
                IList copy = (IList)Activator.CreateInstance(lines.GetType());
                foreach (object line in lines)
                    copy.Add(line == null ? null : DisplayCopy(line, lineText, "story.dialogue"));
                __0 = copy;
            }
            catch (Exception) { /* Do not replace the list unless all display copies succeeded. */ }
        }

        private static void Choice(ref object __0)
        {
            // ImmortalCampaign.ShowObjective closes over 诸宗共守 / 仙路共行. Only Add receives
            // the copy: its Run delegate still calls CommitAndShow with the original key.
            try { if (__0 != null) __0 = DisplayCopy(__0, choiceText, "story.choice"); }
            catch (Exception) { }
        }

        private static string DisplayName(string text) => Plugin.Show("story.speaker", text);
        private static string NpcTitle(string text) => Plugin.Show("ImmortalNpcs.title", text);

        // Only loads feeding the title label and SayDialog.SetCharacterName. AvatarBase.name,
        // the identity tests, portrait lookup, and all global SayDialog methods are untouched.
        private static IEnumerable<CodeInstruction> Speaker(IEnumerable<CodeInstruction> instructions)
        {
            int count = 0;
            bool displaying = false;
            foreach (var code in instructions)
            {
                yield return code;
                if (code.opcode != OpCodes.Ldfld || !(code.operand is FieldInfo f)) continue;
                if (f.DeclaringType.Name == "ImmortalNpc" && f.Name == "Title")
                {
                    displaying = true;
                    yield return CodeInstruction.Call(typeof(StoryHooks), nameof(NpcTitle));
                    count++;
                }
                else if (displaying && ((f.DeclaringType.Name == "ImmortalNpc" && f.Name == "Name") ||
                         (f.DeclaringType.Name == "ImmortalDialogueLine" && f.Name == "Speaker")))
                {
                    yield return CodeInstruction.Call(typeof(StoryHooks), nameof(DisplayName));
                    count++;
                }
            }
            if (count != 3) throw new InvalidOperationException("Speaker callsite drift");
        }

        private static string Honorific(string address)
        {
            if (address != null && address.EndsWith("道祖", StringComparison.Ordinal))
                return address.Substring(0, address.Length - 2) + "도조";
            switch (address)
            {
                case "小友": return "소우";
                case "道友": return "도우";
                case "上仙": return "상선";
                case "前辈": return "선배";
                default: return address;
            }
        }

        // Let Speech decide the rank first; localize only ForStages' result on the way into
        // String.Replace. NativeTokens also calls ForStages, but its logic must see original values.
        private static IEnumerable<CodeInstruction> Speech(IEnumerable<CodeInstruction> instructions)
        {
            int edits = 0;
            foreach (var code in instructions)
            {
                yield return code;
                if (code.operand is MethodInfo m && m.Name == "ForStages" && m.DeclaringType.Name == "ImmortalAddress")
                {
                    yield return CodeInstruction.Call(typeof(StoryHooks), nameof(Honorific));
                    edits++;
                }
            }
            if (edits != 1) throw new InvalidOperationException("Speech callsite drift");
        }

        private static void Operation(ref object __1)
        {
            if (__1 == null) return;
            try
            {
                foreach (object patch in (IEnumerable)patches.GetValue(null))
                {
                    var type = patch.GetType();
                    if ((string)AccessTools.Field(type, "PackageId").GetValue(patch) != "xianti.chaos_daozu.original_story_diffs")
                        continue;
                    if (!((IList)AccessTools.Field(type, "Operations").GetValue(patch)).Contains(__1)) continue;
                    __1 = DisplayCopy(__1, AccessTools.Field(__1.GetType(), "Text"), "story.patch");
                    return;
                }
            }
            catch (Exception) { }
        }
    }
}
