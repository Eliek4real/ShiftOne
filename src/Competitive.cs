using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Management;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

class Competitive {
 public static readonly Guid Epp=new Guid("36687f9e-e3a5-4dbf-b1dc-15eb381c6863"),Epp1=new Guid("36687f9e-e3a5-4dbf-b1dc-15eb381c6864"),Max1=new Guid("bc5038f7-23e0-4960-96da-33abaf5935ed"),Schedule=new Guid("93b8b6dc-0698-4d1c-9ee4-0644e900c85d");
 internal static bool IsIntel(string name,int levels){return name.IndexOf("Intel",StringComparison.OrdinalIgnoreCase)>=0&&levels>1;}
 static readonly Lazy<bool> hybrid=new Lazy<bool>(()=>{try{return IsIntel(Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")??"",Top52.Read().Select(x=>x.rank).Distinct().Count());}catch{return false;}});
 internal static bool Hybrid{get{return hybrid.Value;}}
 internal static Dictionary<Guid,uint> Policy(bool intel){
  var values=new Dictionary<Guid,uint>{{Power.Max,100},{Power.Boost,2},{Epp,0},{Power.Aspm,0}};
  if(intel){values.Add(Schedule,2);values.Add(Epp1,0);values.Add(Max1,100);}
  return values;
 }
 internal static Guid Source(){
  var ids=Power.All().Select(x=>x.Id).ToArray();
  if(ids.Contains(Power.Balanced))return Power.Balanced;
  throw new InvalidOperationException(L.Chinese?"缺少 Windows 平衡计划，未执行。":"Windows Balanced plan is missing.");
 }
 internal static bool Confirmed(uint before,uint after,string expected,string actual){
  return after>before&&!string.IsNullOrEmpty(expected)&&string.Equals(expected,actual,StringComparison.Ordinal);
 }
 static uint Find(string name,uint before){
  uint last=0;
  using(var search=new ManagementObjectSearcher(@"root\default","SELECT SequenceNumber,Description FROM SystemRestore"))
  using(var result=search.Get())foreach(ManagementObject item in result)using(item){
   uint id=Convert.ToUInt32(item["SequenceNumber"]);
   if(name==null||Confirmed(before,id,name,Convert.ToString(item["Description"])))last=Math.Max(last,id);
  }
  return last;
 }
 internal static uint Point(){
  var before=Find(null,0);
  string label="ShiftOne 6.1.1 "+DateTime.Now.ToString("yyyyMMdd-HHmmss")+" "+Guid.NewGuid().ToString("N").Substring(0,6);
  using(var restore=new ManagementClass(@"root\default:SystemRestore"))
  using(var args=restore.GetMethodParameters("CreateRestorePoint")){
   args["Description"]=label;args["RestorePointType"]=(uint)12;args["EventType"]=(uint)100;
   using(var output=restore.InvokeMethod("CreateRestorePoint",args,null)){
    if(output==null||output["ReturnValue"]==null)throw new InvalidOperationException("SystemRestore unavailable");
    uint code=Convert.ToUInt32(output["ReturnValue"]);if(code!=0)throw new InvalidOperationException("SystemRestore 0x"+code.ToString("X8"));
   }
  }
  for(int i=0;i<5;i++){var id=Find(label,before);if(id!=0)return id;System.Threading.Thread.Sleep(1000);}
  return 0;
 }
}
partial class Hub {
 bool saving51;string point51="";
 void Win51(string name){Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,name)){UseShellExecute=true});}
 void Safety51(Panel host){
  var panel51=Card5(host,Tx("WINDOWS RECOVERY","Windows 系统恢复"));
  Text5(panel51,point51==""?Tx("Create a system restore point before tuning. The power plan can also be reverted separately.","调整前可创建 Windows 还原点。仅撤销电源配置时可直接返回上一计划。"):point51);
  var buttons=Row5(panel51);
  Action5(buttons,Tx("Create restore point","创建还原点"),()=>CreatePoint51(false)).IsEnabled=!saving51&&!busy;
  Action5(buttons,Tx("System protection","系统保护"),()=>Win51("SystemPropertiesProtection.exe"));
  Action5(buttons,Tx("Restore wizard","系统还原向导"),()=>Win51("rstrui.exe"));
 }
 void Refresh51(){if(!ending&&(current5=="Tune5"||current5=="Setup5"))Open5(current5);}
 async void CreatePoint51(bool apply){
  if(saving51||busy||ending)return;
  if(round.origin!=Guid.Empty||pending||Hertz.Active||Modes.Interrupted()){MessageBox.Show(Tx("Finish automatic or temporary changes first.","请先结束自动会话或临时测试，再创建还原点。"));return;}
  if(MessageBox.Show(w,apply?Tx("Create a Windows restore point, then apply Competitive only after verification?","创建 Windows 还原点，核验成功后应用竞技配置？"):Tx("Create a Windows system restore point now?","现在创建 Windows 系统还原点？"),"Shift One",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  saving51=true;revision++;point51=Tx("Creating and verifying…","正在创建并核验，请稍候…");Refresh51();
  try{
   Guid start=Power.Current();
   uint id=await Task.Run(()=>Competitive.Point());
   if(id==0)point51=Tx("No new point verified. Check System Protection or Windows creation limits. No tuning applied.","未核验到新还原点。请检查系统保护或创建频率限制。未应用优化。");
   else{
    point51=Tx("Verified Windows restore point #","已核验 Windows 还原点 #")+id;
    if(apply&&!ending){
     if(!busy&&Power.Current()==start&&Power.OnAC()&&!Hertz.Active&&!Modes.Interrupted()){saving51=false;Go("esports");}
     else point51+=Tx(" · State changed, tuning skipped."," · 状态已变化，未应用配置。");
    }
   }
  }catch(Exception ex){Reports5.Log(ex);point51=Tx("Not verified. Check System Protection and admin rights. ","未核验成功，请检查系统保护和管理员权限。")+ex.GetBaseException().Message;}
  finally{saving51=false;if(!ending){Refresh51();Txt("Note",point51);}}
 }
 void Tune51(){if(Tuning6())return;
  var card=Card5(board5,Tx("COMPETITIVE   /   AC POWER","竞技配置   /   接电使用"));
  bool intel=Competitive.Hybrid;
  Text5(card,intel?Tx("Intel hybrid   ·   Prefer performance cores","Intel 混合架构   ·   优先性能核"):cpu5.Contains("AMD")?"AMD Ryzen   /   "+Tx("Native core scheduling","保留原生核心调度"):Tx("Native Windows scheduling","保留 Windows 原生调度"),19,"#FFFFFF");
  Text5(card,Tx("Balanced copy  ·  CPU max 100%  ·  Boost 2  ·  EPP 0  ·  PCIe link savings off","平衡计划副本  ·  CPU 上限 100%  ·  加速 2  ·  EPP 0  ·  取消 PCIe 链路节能"));
  Text5(card,intel?Tx("Long-running threads prefer P-cores. E-cores stay enabled. May raise heat and power.","长线程优先性能核，保留能效核。功耗与温度可能升高。"):Tx("Keeps Balanced core parking. No affinity or clock changes. May raise heat and power.","保留平衡计划的核心停放策略，不绑核、不超频。功耗与温度可能升高。"));
  var row=Row5(card);
  Action5(row,Tx("Restore point + apply","创建还原点并应用"),()=>CreatePoint51(true)).IsEnabled=!saving51&&!busy&&Power.OnAC();
  Action5(row,Tx("Apply only","仅应用配置"),()=>{Go("esports");}).IsEnabled=!busy&&!saving51&&Power.OnAC();
  Action5(row,Tx("Previous plan","返回上个计划"),()=>Go("back")).IsEnabled=!busy&&!saving51;
  Action5(row,Tx("App rules","游戏规则"),Panel4);
  var ab=Card5(board5,Tx("APEX   /   FRAME PACING","APEX   /   帧时间稳定性"));
  Text5(ab,Tx("Compare your current plan with Competitive in the firing range. Return in 12 s. Two 60 s captures, 8 s apart. Keep the scene and FPS cap identical.","在靶场对比当前计划与竞技配置。开始后 12 秒内切回游戏，两组各 60 秒，中间间隔 8 秒。保持相同场景和帧率上限。"));
  var tools=Row5(ab);
  Action5(tools,Tx("Start Apex A/B","开始 Apex 对照"),()=>{Page(true);choice.SelectedIndex=5;Btn("Run").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}).IsEnabled=!busy&&!saving51&&Power.OnAC();
  Action5(tools,Tx("View results","查看对比"),()=>Open5("Compare5"));
  Action5(tools,Tx("Windows Game Mode","Windows 游戏模式"),()=>Process.Start("ms-settings:gaming-gamemode"));
  Safety51(board5);
 }
}

