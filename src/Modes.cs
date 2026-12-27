using System;
using System.Linq;
using System.IO;
using System.Xml.Linq;
using System.Collections.Generic;
using System.Threading;

class Modes {
 public static readonly string[] List={"office","quiet","game","ecogame","aaa","ccd","night","steam","eco70","flex","esports","arena","thermal"};
 static readonly string[] Names={"日常办公","静音办公","游戏高性能","节能游戏","3A 节能","CCD 游戏","极省电下载","下载与解压","挂机 · 70W 目标","弹性节能","竞技增强","游戏本 · 竞技","游戏本 · 控温"};
 public static string Title(string k){int i=Array.IndexOf(List,k);if(i<0)throw new Exception(L.T("未知模式"));return Names[i];}
 public static string Root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 public static string FileName{get{return Path.Combine(Root,"ShiftOne","profiles.xml");}}
 public Guid original,previous;
 public string favorite="quiet";
 public Dictionary<string,Guid> ids=new Dictionary<string,Guid>();
 public string Key(Guid id){
  if(id==Power.High)return "game";
  var known=ids.FirstOrDefault(x=>x.Value==id).Key;
  if(known!=null)return known;
  string path=Path.Combine(Root,"ShiftNight","plan.txt");
  if(File.Exists(path)){
   var rows=File.ReadAllLines(path);
   if(rows.Length==3&&rows[1]==id.ToString())return rows[2]=="25"?"night":"steam";
  }
  return "";
 }
 public string Name(Guid id){var k=Key(id);return L.T(k==""?Power.Name(id):Title(k));}
 public static bool NeedsAC(string k){return k=="aaa"||k=="ecogame"||k=="esports"||k=="arena"||k=="thermal";}
 public static bool IsEco(string k){return k=="flex"||k=="eco70"||k=="night"||k=="steam"||k=="quiet"||k=="office";}
 public static Modes Load(){
  var s=new Modes();
  if(File.Exists(FileName)){
   var root=XElement.Load(FileName);
   s.original=Guid.Parse((string)root.Attribute("origin"));s.previous=Guid.Parse((string)root.Attribute("previous"));
   if((string)root.Attribute("office")=="office")s.favorite="office";
   foreach(var n in root.Elements("plan")){
    string key=(string)n.Attribute("key");Guid id=Guid.Parse(n.Value);
    if(!List.Contains(key)||key=="game"||id==Power.High||id==Power.Saver||id==Guid.Empty||id==s.original||s.ids.ContainsValue(id))throw new Exception(L.T("恢复记录异常，未修改电源计划。"));
    s.ids.Add(key,id);
   }
   return s;
  }
  Guid current=Power.Current(),fallback=current;
  string night=Path.Combine(Root,"ShiftNight","plan.txt");
  if(File.Exists(night)){
   var lines=File.ReadAllLines(night);
   if(lines.Length==3&&lines[1]==current.ToString())s.previous=fallback=Guid.Parse(lines[0]);
  }
  string xml=Path.Combine(Root,"ShiftMode","settings.xml");
  if(File.Exists(xml)){
   var doc=XElement.Load(xml);Guid backup;
   if(Guid.TryParse((string)doc.Element("Original"),out backup)&&backup!=Guid.Empty&&
      (fallback==Power.High||doc.Elements().Any(e=>e.Value==fallback.ToString())))fallback=backup;
  }
  if(current!=fallback)s.original=fallback;
  return s;
 }
 void Save(){
  var root=new XElement("profiles",new XAttribute("origin",original),new XAttribute("previous",previous),new XAttribute("office",favorite),
    ids.Select(x=>new XElement("plan",new XAttribute("key",x.Key),x.Value)));
  Directory.CreateDirectory(Path.GetDirectoryName(FileName));var tmp=FileName+"."+Guid.NewGuid().ToString("N");
  try{root.Save(tmp);if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static bool Interrupted(){return File.Exists(lite.Trial.Journal)||File.Exists(bench.Trial.Journal)||ccd.Trial.Temporary();}
 public static void Recover(){
  if(File.Exists(lite.Trial.Journal))lite.Trial.Restore();
  if(File.Exists(bench.Trial.Journal))bench.Trial.Restore();
  if(ccd.Trial.Pending())ccd.Trial.Restore();
 }
 public static Mutex Enter(){
  var m=new Mutex(false,@"Local\ShiftOne_ModeTransaction_021");
  try{if(!m.WaitOne(100)){m.Dispose();throw new Exception(L.T("正在运行测试或切换模式，请稍后再试。"));}}catch(AbandonedMutexException){}
  return m;
 }
 public static void Leave(Mutex m){m.ReleaseMutex();m.Dispose();}
 public static string Run(string op){
  var gate=Enter();
  try{
   if(op=="recover"){Recover();return L.T("已处理旧版或中断的测试记录。");}
   if(Interrupted())throw new Exception(L.T("请先在诊断页恢复中断的测试。"));
   return Load().Change(op);
  }finally{Leave(gate);}
 }
 string Change(string op){
  Guid old=Power.Current(),target=Guid.Empty;bool created=false;
  string active=Key(old);
  if(op=="toggle")op=(active=="game"||active=="aaa"||active=="ecogame"||active=="ccd"||active=="esports"||active=="arena"||active=="thermal")?favorite:"game";
  if(op=="restore"&&original==Guid.Empty)return L.T("当前没有待恢复的计划。");
  var available=Power.All().Select(p=>p.Id).ToArray();
  if(op=="restore"||op=="back"){
   target=op=="restore"?original:previous;
   if(target==Guid.Empty||!available.Contains(target))throw new Exception(L.T("目标计划已不存在，恢复记录仍保留。"));
   string key=Key(target);
   if(ids.ContainsKey(key)&&!Power.Valid(target,key))throw new Exception(L.T("目标副本已更改，未切换。"));
   if(Modes.NeedsAC(key)&&!Power.OnAC())throw new Exception(L.T("请先连接电源，再启用此模式。"));
  }else if(op=="game")target=Power.High;
  else{
   Title(op);
   if(Modes.NeedsAC(op)&&!Power.OnAC())throw new Exception(L.T("请先连接电源，再启用此模式。"));
   if(op=="ccd"&&((Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")??"").IndexOf("Intel",StringComparison.OrdinalIgnoreCase)>=0||Power.Read(Power.High,Power.ParkMin)!=100||Probe.Cache().Count!=2))throw new Exception(L.T("当前核心停放设置或双 CCD 配置不适用。"));
   if(!ids.TryGetValue(op,out target)||!available.Contains(target)){
    var source=(op=="office"||op=="quiet"||op=="eco70")&&available.Contains(Power.Saver)?Power.Saver:Power.High;
    if(op=="night"||op=="steam")source=old;
    if(op=="flex"||op=="arena"||op=="thermal")source=available.Contains(Power.Balanced)?Power.Balanced:available.Contains(original)?original:old;
    if(!available.Contains(source))source=old;
    if(op=="esports"||op=="aaa"||op=="ecogame"){if(!available.Contains(Power.Balanced))throw new Exception(L.T("缺少平衡计划"));source=Power.Balanced;}
    target=Power.Create(source,op);ids[op]=target;created=true;
   }else if(!Power.Valid(target,op))throw new Exception(L.T("电源副本已被外部修改。请先恢复原计划。"));
  }
  if(!created&&!available.Contains(target))throw new Exception(L.T("找不到目标计划。"));
  var priorOrigin=original;var priorFavorite=favorite;
  if(original==Guid.Empty)original=old;
  var before=previous;
  if(target!=old)previous=old;
  if(op=="office"||op=="quiet")favorite=op;
  bool saved=false;
  try{
   Save();saved=true;
   if(Modes.NeedsAC(Key(target))&&!Power.OnAC())throw new Exception(L.T("已断开电源，取消切换。"));
   if(old!=Power.Current())throw new Exception(L.T("其他程序改变了电源计划。"));
   Power.Activate(target);
   if(ids.ContainsKey(Key(target))&&!Power.Valid(target,Key(target)))throw new Exception(L.T("切换后电源参数不匹配。"));
  }catch{
   if(Power.Current()==target&&target!=old)Power.Activate(old);
   if(created){Power.Remove(target,op);ids.Remove(op);}
   original=priorOrigin;favorite=priorFavorite;previous=before;if(saved)Save();throw;
  }
  string message=L.T("已切换到")+Name(target)+L.T("。"); if(Key(target)=="eco70")message+=L.T("仅节能，无法硬限整机功耗。请用插座功率计核实。");
  if(op=="restore"){
   foreach(var x in ids.ToArray()){
    if(Power.Name(x.Value)==Power.Label(x.Key))Power.Remove(x.Value,x.Key);
    ids.Remove(x.Key);
   }
   original=previous=Guid.Empty;Save();message=L.T("已恢复 ")+L.T(Power.Name(target))+L.T("。");
  }
  try{Cooling.WriteSignal(IsEco(Key(target)));}catch{message+=L.T("风扇信号写入失败。");}
  return message;
 }
}



