using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;
var consumers = new Dictionary<string,string>();
string Consumer(Instruction literal) {
 var chain = new List<string>();
 for(var op=literal.Next;op!=null && chain.Count<16;op=op.Next){
  if(op.OpCode.Name.StartsWith("stloc") || op.OpCode.Code is Code.Stfld or Code.Stsfld){
   chain.Add(op.OpCode.Name);break;
  }
  if(op.OpCode.FlowControl==FlowControl.Call && op.Operand is MethodReference target){
   var name=target.DeclaringType.FullName+"::"+target.Name;
   chain.Add(name);
   if(target.ReturnType.FullName=="System.Void" || name.StartsWith("UnityEngine.Debug::") ||
      name.StartsWith("GlobalValue::") || name.StartsWith("UnityEngine.Transform::") ||
      name.StartsWith("System.Text.StringBuilder::Append")) break;
  }
  if(op.OpCode.FlowControl is FlowControl.Return or FlowControl.Throw or FlowControl.Branch or FlowControl.Cond_Branch){
   chain.Add(op.OpCode.Name);break;
  }
 }
 return string.Join(">",chain);
}
var d=args[0];
if(args[1]=="il"){
 var calls=new HashSet<string>();
 foreach(var file in new[]{d+"/raw_mod/plugins/XianTi.dll",d+"/raw_mod/plugins/XianTi.HeTi.dll",args[2]}){
 using var m=ModuleDefinition.ReadModule(file);
 bool game=file==args[2];
 // Traverse local IL method and delegate references. A reachable method is
 // not necessarily a UI sink; preserve its predecessor for manual review.
 var parent=new Dictionary<string,string>();
 if(game){
  var methods=m.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.HasBody)
    .ToLookup(f=>f.FullName);
  var queue=new Queue<string>(calls.Where(methods.Contains));
  while(queue.TryDequeue(out var caller)){
   foreach(var f in methods[caller])
    foreach(var op in f.Body.Instructions)
     if(op.Operand is MethodReference target && methods.Contains(target.FullName)
         && !calls.Contains(target.FullName) && parent.TryAdd(target.FullName,caller))
      queue.Enqueue(target.FullName);
  }
  File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("XJ_WORK")
     ?? throw new InvalidOperationException("XJ_WORK required"),"indirect-parent.json"),JsonSerializer.Serialize(parent));
 }
 foreach(var f in m.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.HasBody)){
 var label=game?(calls.Contains(f.FullName)?"game-direct":parent.ContainsKey(f.FullName)?"game-indirect":"game-other"):m.Name;
 foreach(var i in f.Body.Instructions){
 if(!game && i.Operand is MethodReference mr) calls.Add(mr.FullName);
 if(i.OpCode.Code!=Code.Ldstr || i.Operand is not string s || !Regex.IsMatch(s,@"[㐀-鿿豈-﫿]"))continue;
 if(label!="game-other") consumers.Add((game?"":label+":")+f.FullName+"@"+i.Offset,Consumer(i));
 var next=i.Next?.Operand as MethodReference;
 Console.WriteLine(JsonSerializer.Serialize(new[]{label,f.FullName+"@"+i.Offset,s,next?.Name??""}));
 }
 }
 }
 File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("XJ_WORK"),"consumers.json"), JsonSerializer.Serialize(consumers));
 return;
}
Assembly.LoadFrom(d+"/raw_mod/plugins/LitJson.dll");
var a=Assembly.LoadFrom(args[1]);
Type T(string n)=>a.GetType("XianJie.Korean."+n,true);
var map=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(args[3]));
Func<string,string> fallback=s=>map.GetValueOrDefault(s);
var cat=Activator.CreateInstance(T("TranslationCatalog"),BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{args[2],fallback},null);
var lookup=T("TranslationCatalog").GetMethod("Translate",BindingFlags.NonPublic|BindingFlags.Instance).CreateDelegate<Func<string,string,string>>(cat);
var flags=BindingFlags.Static|BindingFlags.NonPublic;
var fmt=T("DynamicTextTranslator").GetMethod("Format",flags);
var display=a.GetType("XianJie.Korean.DisplayPatterns");
var finished=display?.GetMethod("Render",flags);
var insight=display?.GetMethod("Insight",flags);
var itemDisplay=display?.GetMethod("ItemDisplay",flags);
var itemError=display?.GetMethod("ItemError",flags);
var info=T("TemplateFormatter").GetMethod("Information",flags);
var journal=T("SaveDisplayHooks").GetMethod("LocalizeJournal",flags);
var task=T("TaskHooks").GetMethod("Render",flags);
// Unattributed historical renderer vectors have no registration metadata.
var realm=T("DynamicTextTranslator").GetMethod("Realm",flags);
var instance=BindingFlags.Instance|BindingFlags.NonPublic;
var registered=T("RegisteredText");
var index=Activator.CreateInstance(registered,instance,null,new object[]{cat},null);
object Call(string method,params object[] values)=>registered.GetMethod(method,instance).Invoke(index,values);
using var arts=JsonDocument.Parse(File.ReadAllBytes(d+"/raw_mod/config/XianTi.RealmTechniques.json"));
var stock=arts.RootElement.GetProperty("realms").EnumerateArray()
 .Concat(arts.RootElement.GetProperty("additional").EnumerateArray())
 .SelectMany(r=>new[]{r.GetProperty("technique"),r.GetProperty("ability")})
 .Where(r=>r.GetProperty("enabled").GetBoolean()).ToDictionary(r=>r.GetProperty("id").GetInt32());
using var items=JsonDocument.Parse(File.ReadAllBytes(d+"/raw_mod/config/XianTi.ImmortalItems.json"));
Call("Publish","Items",items.RootElement.GetProperty("items").EnumerateArray().Select(r=>new Dictionary<string,object>{
 ["Id"]=r.GetProperty("id").GetInt32(),["Name"]=r.GetProperty("name").GetString(),
 ["Description"]=r.GetProperty("description").GetString()}).ToArray());
string Registered(string[] q){
 string s=q[1];
 if(q[0]=="realm"){
  int key=int.Parse(q[3]),root=key>1000000?key/10:key;
  bool tech=q[2].EndsWith("tech",StringComparison.Ordinal);
  string table=tech?"StaticSkillJsonData":"_skillJsonData";
  if(q[2].StartsWith("personal-",StringComparison.Ordinal)){
   string kind=tech?"Technique":"Ability";
   var def=new Dictionary<string,object>{{kind+"Id",root},{kind+"Enabled",true},{kind+"Name",q[4]}};
   var row=new Dictionary<string,object>();
   foreach(string field in new[]{"name","descr","TuJiandescr"})
    row[field]=new Dictionary<string,string>{{"str",field=="name"?q[4]:s}};
   Func<string,int,object> read=(t,id)=>t==table && id==key?row:null;
   Call("PersonalRows",new[]{def},read);
   if((string)Call("Skill",key,q[4])!=q[4] || (string)Call("Skill",-1,s)!=s)
    throw new InvalidDataException("Personal registration leaked");
  }else{
   if(stock[root].GetProperty("name").GetString()!=q[4])throw new InvalidDataException("Unknown skill");
   Call("RealmRow",table,key,q[4],s,s);
  }
  return (string)Call("Skill",key,s);
 }
 int site=int.Parse(q[2]);
 if(site==19568 || site==19670){
  foreach(var pair in stock){
   int id=pair.Key;
   string name=pair.Value.GetProperty("name").GetString(),desc=pair.Value.GetProperty("description").GetString();
   if(site==19568 && !s.StartsWith(desc+"\\n需要境界：",StringComparison.Ordinal))continue;
   Call("RealmRow","item",20000000+id,name,id.ToString(),site==19568?s:null);
   Call("RealmRow",id<998000?"StaticSkillJsonData":"_skillJsonData",id,name,null,null);
   Call("RealmCodex",id,desc);
   return (string)Call(site==19568?"Skill":"CodexQuality",id,s);
  }
  return s;
 }
 if(site is 2072 or 2127 or 2545 or 2612)Call("RealmRow","item",9901001,"鸿蒙仙元丹",s,null);
 if(site is 2072 or 2127 or 2545 or 2612 or 7565 or 21976)return (string)Call("View",s);
 if(site is not (7951 or 8161 or 8175 or 8576) &&
    !s.Contains("本品进阶：") && !s.Contains("仙界淬炼至") && !s.StartsWith("从上界妖兽身上取得的"))return s;
 return (string)itemDisplay.Invoke(null,new object[]{s,lookup});
}
var msg=T("WorldUiHooks").GetMethod("TranslateMessage",flags);
var ability=T("PanelHooks").GetMethod("AbilityRow",flags);
var battle=T("WorldUiHooks").GetMethod("BattleCaption",flags);
var tip=T("WorldUiHooks").GetMethod("BattleTip",flags);
var honorific=T("StoryHooks").GetMethod("Honorific",flags);
foreach(var line in File.ReadLines(args[4])){
 var q=JsonSerializer.Deserialize<string[]>(line);var c=q[0];var s=q[1];
 try{
 string ko=q.Length>2 && c is ("realm" or "registered-display")?Registered(q):
 c=="ability-row"?(string)ability.Invoke(null,new object[]{s,lookup}):
 c=="battle-caption"?(string)battle.Invoke(null,new object[]{s,lookup}):
 c=="battle-tip"?(string)tip.Invoke(null,new object[]{s,lookup}):
 c=="item-error"?(itemError==null?s:(string)itemError.Invoke(null,new object[]{s,lookup})):
 c=="honorific"?(honorific==null?s:(string)honorific.Invoke(null,new object[]{s})):
 c=="insight"?(insight==null?s:(string)insight.Invoke(null,new object[]{s,lookup})):
 c=="finished"?(finished==null?s:(string)finished.Invoke(null,new object[]{s,lookup})):
 c=="realm"?(realm==null?s:(string)realm.Invoke(null,new object[]{s,lookup})):
 c=="task"?(task==null?s:(string)task.Invoke(null,new object[]{s,true,lookup})):
 c=="journal-body"?(journal==null?s:(string)journal.Invoke(null,new object[]{s,lookup})):
 c=="registered-display"?(itemDisplay==null?lookup("dll.literal",s):(string)itemDisplay.Invoke(null,new object[]{s,lookup})):
 c is "action-info" or "sect-info" or "campaign"?(info==null?s:(string)info.Invoke(null,new object[]{
   c=="sect-info"?"宗门事务":c=="campaign"?"仙路长明":null,"story.info",s,lookup})):
 c=="msg"?(msg==null?s:(string)msg.Invoke(null,new object[]{s,lookup})):
 c=="synthetic-panel"?(string)fmt.Invoke(null,new object[]{"panel",s,lookup}):
 c is "panel" or "story.choice" or "journal.rank" or "journal.reward" or "npc.card"?(string)fmt.Invoke(null,new object[]{c,s,lookup}):lookup(c,s);
 Console.WriteLine(JsonSerializer.Serialize(ko));
 }catch(Exception ex){Console.Error.WriteLine(ex.GetBaseException().Message);Console.WriteLine("null");}
}
