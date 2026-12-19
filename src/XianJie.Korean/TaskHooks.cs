using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace XianJie.Korean
{
    internal static class TaskHooks
    {
        // NTaskAllType (rumours/requests) and TaskJsonData are different ID spaces.
        // In the pinned HeTi version Register publishes only the latter, Type=1.
        private static readonly Dictionary<int, string[]> Published = new Dictionary<int, string[]>();
        private static FieldInfo database;
        internal static void Install(PresentationHooks hooks)
        {
            var self = typeof(TaskHooks);
            Type Game(string name) => hooks.Runtime.Game.GetType(name, true);
            database = Game("jsonData").GetField("instance");
            hooks.Patch(hooks.World("ImmortalNativeTasks"), "Void Register(Int32,String,String,List`1)", self, postfix: nameof(Register));
            var cell = Game("TaskRenWuCell");
            // The list builder sets the caption BEFORE supplying the task. Wait for the ID.
            hooks.Patch(cell, "Void setTaskInfo(JSONObject)", self, postfix: nameof(Cell));
            hooks.Patch(cell, "Void setWeTuoInfo(JSONObject)", self, postfix: nameof(Cell));
            var details = Game("TaskDescManager");
            hooks.Patch(details, "Void setCurTaskDesc(JSONObject)", self, postfix: nameof(Details), transpiler: nameof(Steps));
            hooks.Patch(details, "Void setChuanMiaoShu(JSONObject)", self, postfix: nameof(Details));
            hooks.Patch(details, "Void setChuanWenWenTuo(JSONObject)", self, postfix: nameof(Details));
            hooks.Patch(details, "Void setWeiTuoDesc(JSONObject)", self, postfix: nameof(Details));
            hooks.Patch(details, "String getShengYuShiJi(JSONObject)", self, postfix: nameof(Time));
            var mini = Game("UIMiniTaskPanel");
            hooks.Patch(mini, "Void RefreshTask()", self, postfix: nameof(Tracker));
            hooks.Patch(mini, "Void RefreshChuanWen()", self, postfix: nameof(Tracker));
            hooks.Patch(mini, "Void RefreshWeiTuo()", self, postfix: nameof(Tracker));
        }

        private static void Register(int __0, string __1, string __2, List<string> __3)
        {
            var copy = new List<string> { __1, __2 };
            if (__3 != null) copy.AddRange(__3);
            Published[__0] = copy.ToArray();
        }

        private static bool Owned(object task, bool request, out int id)
        {
            id = 0;
            try
            {
                object number = RegisteredText.Member(task, "id");
                if (number == null) return false;
                id = (int)number.GetType().GetProperty("I").GetValue(number);
                object rows = RegisteredText.Member(database.GetValue(null), request ? "NTaskAllType" : "TaskJsonData");
                object row = RegisteredText.Member(rows, id.ToString());
                object marker = RegisteredText.Member(row, "XianTiImmortalTask");
                return true.Equals(RegisteredText.Member(marker, "b"));
            }
            catch (Exception) { return false; }
        }

        internal static string Render(string text, bool owned, Func<string,string,string> lookup)
        {
            if (!owned || string.IsNullOrEmpty(text)) return text;
            text = text.Replace("\\r\\n", "\n").Replace("\\n", "\n").Replace("\\r", "\n");
            return DynamicTextTranslator.Format(text == "不限时" ? "task.time" : "task", text, lookup);
        }

        private static string Translate(string source) => Render(source, true, Plugin.Show);
        private static void Cell(MethodBase __originalMethod, object __0, object ___TaskName)
        {
            if (Owned(__0, __originalMethod.Name == "setWeTuoInfo", out _))
                UiTreeLocalizer.Label(___TaskName, Translate);
        }

        private static void Details(MethodBase __originalMethod, object __0, object ___Name, object ___Desc,
            object ___HasTime, object ___TaskStatus, object ___TaskJinDu, object ___TaskDes)
        {
            if (!Owned(__0, __originalMethod.Name == "setChuanWenWenTuo" || __originalMethod.Name == "setWeiTuoDesc", out _)) return;
            foreach (object label in new[] { ___Name, ___Desc, ___HasTime, ___TaskStatus, ___TaskJinDu, ___TaskDes })
                UiTreeLocalizer.Label(label, Translate);
        }

        private static void Time(object __0, ref string __result)
        {
            if (Owned(__0, false, out _)) __result = Translate(__result);
        }

        private static void Tracker(MethodBase __originalMethod, object ___curTask, object ___TitleText,
            object ___TaskText, bool ___需要显示任务追踪)
        {
            if (!___需要显示任务追踪) return;
            bool request = __originalMethod.Name == "RefreshWeiTuo";
            if (__originalMethod.Name == "RefreshChuanWen")
            {
                // A shared number cannot prove which branch ran. Require an independently marked NTask.
                if (!Owned(___curTask, true, out _)) return;
                request = true;
            }
            if (!Owned(___curTask, request, out int id)) return;
            UiTreeLocalizer.Label(___TitleText, Translate);
            UiTreeLocalizer.Label(___TaskText, text =>
            {
                if (!request && Published.TryGetValue(id, out var fields))
                    for (int i = 2; i < fields.Length; i++)
                        if (fields[i]?.Replace("\n", "\\n") == text) return Translate(fields[i]);
                return Translate(text);
            });
        }

        private static string Step(string source, object task) => Owned(task, false, out _) ? Translate(source) : source;

        // Stack at setContent: cell, description, finished. Keep the original bool and task row.
        private static IEnumerable<CodeInstruction> Steps(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var finished = generator.DeclareLocal(typeof(bool));
            int count = 0;
            foreach (var code in instructions)
            {
                if (code.operand is MethodInfo m && m.DeclaringType.Name == "TaskIndexCell" && m.Name == "setContent")
                {
                    var save = new CodeInstruction(OpCodes.Stloc, finished);
                    save.labels.AddRange(code.labels);
                    code.labels.Clear();
                    yield return save;
                    yield return new CodeInstruction(OpCodes.Ldarg_1);
                    yield return CodeInstruction.Call(typeof(TaskHooks), nameof(Step));
                    yield return new CodeInstruction(OpCodes.Ldloc, finished);
                    count++;
                }
                yield return code;
            }
            if (count != 3) throw new InvalidOperationException("Task index callsite drift");
        }
    }
}
