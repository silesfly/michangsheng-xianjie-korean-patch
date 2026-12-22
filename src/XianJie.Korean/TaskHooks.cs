using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using HarmonyLib;

namespace XianJie.Korean
{
    internal static class TaskHooks
    {
        // NTaskAllType (rumours/requests) and TaskJsonData are different ID spaces.
        // In the pinned HeTi version Register publishes only the latter, Type=1.
        private static readonly Dictionary<int, string[]> Published = new Dictionary<int, string[]>();
        // The chapter marker the title builder writes after the campaign prefix (제일장, 제5장…).
        // The base chapters use Korean numerals and the continuations Arabic ones.
        private static readonly Regex Chapter = new Regex(
            @"\A제[0-9일이삼사오육칠팔구십백천]+장\z", RegexOptions.CultureInvariant);
        // The list cell caption separates its pieces with « · » in the catalog rows and with «·» in
        // the KOPATCH rows, so both split a caption into the same pieces.
        private static readonly Regex Caption = new Regex(@"\s*·\s*", RegexOptions.CultureInvariant);
        // Section heads the list may break a caption after, as the catalog publishes them for
        // 灵界 / 仙界 / 支线 (kept), for 主线 / 仙路长明 (dropped because the realm places the
        // chapter; «주선» is DynamicTextTranslator's fragment for 主线) and for 仙界委托 /
        // 宗门事务 (the whole head is kept). A caption with any other head piece keeps its shape.
        private static readonly string[] Realms = { "영계", "선계", "지선" };
        private static readonly string[] Tags = { "메인 스토리", "주선", "선로장명" };
        private static readonly string[] Groups = { "선계 의뢰", "종문 사무" };
        private static FieldInfo database;
        internal static void Install(PresentationHooks hooks)
        {
            var self = typeof(TaskHooks);
            Type Game(string name) => hooks.Runtime.Game.GetType(name, true);
            database = Game("jsonData").GetField("instance");
            hooks.Patch(hooks.World("ImmortalNativeTasks"), "Void Register(Int32,String,String,List`1)", self, postfix: nameof(Register));
            // The list builder sets each caption and then supplies the task cell. Hook the single
            // entry point that fills TaskList instead of the two per-cell setters: a caller-side
            // transpiler that pre-empts a small callee also drops a postfix attached to it
            // (.local/rc-evidence/inline-repro, reproduced on the game Mono, not yet in a task window).
            hooks.Patch(Game("TaskUIManager"), "Void initTaskList(Int32)", self, postfix: nameof(List));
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

        // NTaskAllType (rumours/requests) and TaskJsonData are different ID spaces. initTaskList
        // routes type 2 (requests) and the isChuanWen cells to NTaskAllType, everything else to
        // TaskJsonData (TaskUIManager.cs:101, :111).
        internal static bool RequestSpace(int curType, bool isChuanWen) => curType == 2 || isChuanWen;

        private static void List(object __instance, int __0)
        {
            try
            {
                if (!(RegisteredText.Member(__instance, "TaskList") is IEnumerable cells)) return;
                foreach (object cell in cells)
                {
                    object task = RegisteredText.Member(cell, "CurTask");
                    if (task == null) continue;
                    if (!Owned(task, RequestSpace(__0, true.Equals(RegisteredText.Member(cell, "isChuanWen"))), out _)) continue;
                    UiTreeLocalizer.Label(RegisteredText.Member(cell, "TaskName"), ListTitle);
                }
            }
            catch (Exception) { /* A tab switch can replace the list while it is being read. */ }
        }

        // The list cell is one narrow label and the unread badge sits over its top-right corner,
        // so a long caption wraps exactly where the badge is. Every owned caption the mod publishes
        // therefore breaks after its section head, and the first line stays within the eight
        // characters the badge leaves:
        //   «메인 스토리 · 제일장 · 영계에 첫발을 딛다»  → «제일장»  / «영계에 첫발을 딛다»
        //   «메인 스토리 · 영계 · 제5장 · 백봉의 단절»  → «영계 제5장» / «백봉의 단절»
        //   «지선 · 선로장명 · 제이장 · 안개 바다의 손님» → «지선 제이장» / «안개 바다의 손님»
        //   «선계 의뢰·태허 진수», «종문 사무·능소검종» → head / title on two lines
        // A caption whose shape matches no rule keeps its old translation, and the detail and
        // tracker windows keep the whole caption (they use Translate). A second pass is a no-op:
        // the shaped result has no separator left, and the untouched captions match no rule.
        internal static string ListTitle(string source)
        {
            // A null or empty caption has nothing to break, and Translate(null) would reach Caption.Split.
            if (string.IsNullOrEmpty(source)) return source;
            string shown = Translate(source);
            if (!Shape(shown, out string head, out string title, out _)) return shown;
            return head.Length <= 8 && title.Length > 0 ? head + "\n" + title : shown;
        }

        // The tracker title cell is 300 wide but the quest scroll icon covers its right end, so
        // only 235 stays visible (live preferredWidth: 232.5 is clear, 252 is covered). A chapter
        // caption keeps only its chapter marker and title, and a quest or sect caption keeps its
        // whole name; the name alone is used when that caption still exceeds the visible width.
        // The detail window keeps the whole caption.
        internal static string TrackerTitle(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            string shown = Translate(source);
            if (!Shape(shown, out _, out string title, out string marker)) return shown;
            string caption = marker == null ? shown : marker + " " + title;
            return Width(caption) <= TitleWidth ? caption : title;
        }

        // The tracker title draws at 21 point: Korean glyphs measure 21, digits 12 (제10장) and
        // spaces 10.5, which reproduces the live label's preferredWidth.
        private const double TitleWidth = 235, GlyphWidth = 21, DigitWidth = 12, SpaceWidth = 10.5;
        private static double Width(string caption)
        {
            double width = 0;
            foreach (char c in caption)
                width += c == ' ' ? SpaceWidth : c >= '0' && c <= '9' ? DigitWidth : GlyphWidth;
            return width;
        }

        // The list cell and the tracker title shorten the same owned caption, so they share this
        // split. A chapter caption yields the section head (구역 + 장 번호) and the chapter title;
        // a quest or sect caption yields its group head and the name and no chapter marker. Any
        // other caption keeps its shape and false is returned.
        private static bool Shape(string shown, out string head, out string title, out string marker)
        {
            head = title = marker = null;
            string[] parts = Caption.Split(shown);
            int at = Array.FindIndex(parts, Chapter.IsMatch);
            if (at > 0 && at < parts.Length - 1 && Head(parts, at, out string realm))
            {
                marker = parts[at];
                head = realm == null ? marker : realm + " " + marker;
                title = string.Join(" · ", parts, at + 1, parts.Length - at - 1);
                return true;
            }
            if (at < 0 && parts.Length == 2 && Array.IndexOf(Groups, parts[0]) >= 0)
            {
                head = parts[0];
                title = parts[1];
                return true;
            }
            return false;
        }

        // Reads the section head of a chapter caption: every piece before the chapter marker must
        // be a realm (kept) or a campaign tag (dropped). An unknown piece means the caption is a
        // title that happens to contain «·», so it keeps its old shape.
        private static bool Head(string[] parts, int marker, out string realm)
        {
            realm = null;
            for (int i = 0; i < marker; i++)
            {
                if (Array.IndexOf(Tags, parts[i]) >= 0) continue;
                if (Array.IndexOf(Realms, parts[i]) < 0) return false;
                if (realm == null) realm = parts[i];
            }
            return true;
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
            UiTreeLocalizer.Label(___TitleText, TrackerTitle);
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
