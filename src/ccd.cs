namespace ccd {
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.ServiceProcess;
using Microsoft.Win32;
using System.Text;
class Trial {
#if SIM
 public static readonly string Root=Path.Combine(Path.GetTempPath(),"ShiftCCDTest"+Guid.NewGuid().ToString("N"));
#else
 public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiftCCD");
#endif
 public static readonly string Journal=Path.Combine(Root,"plan.txt");
 public volatile bool cancel;
 public Action<string> log;
 string dir,mode;
 public static string Info(){
  string service=L.T("未知"),gm=L.T("未显式设置");
  try{using(var s=new ServiceController("amd3dvcacheSvc"))service=s.Status.ToString();}catch{service=L.T("无法查询");}
  try{object v=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar","AutoGameModeEnabled",null);if(v!=null)gm=Convert.ToInt32(v)==1?L.T("开"):L.T("关");}catch{}
  return L.T("AMD 3D V-Cache 服务  ")+service+L.T("    /    游戏模式  ")+gm;
 }
 static int Bits(ulong x){int n=0;while(x!=0){x&=x-1;n++;}return n;}
 public static void Check(){
  var c=Probe.Cache();
  if(c.Count!=2||!c.ContainsValue(96)||!c.ContainsValue(32)||c.Keys.Any(m=>Bits(m)!=16))throw new Exception(L.T("未识别到本机预期的 96 MB + 32 MB 双 CCD。"));
  if(!Probe.Parked().HasValue)throw new Exception(L.T("系统未提供 CPU 停放状态。"));
  if(Power.Current()!=Power.High||Power.Read(Power.High,Power.ParkMin)!=100)throw new Exception(L.T("请先切回标准高性能计划（停放下限 100%）。"));
  if(Power.Read(Power.High,Power.Max)!=100||Power.Read(Power.High,Power.Boost)==0)throw new Exception(L.T("当前计划限制了处理器性能，请先核对设置。"));
 }
 public static bool Pending(){return File.Exists(Journal);}
 public static bool Temporary(){return Pending()&&File.ReadAllLines(Journal).FirstOrDefault()=="test";}
 public static void Restore(){
  if(!Pending())return;
  string[] data=File.ReadAllLines(Journal);Guid id;
  if(data.Length!=2||!Guid.TryParse(data[1],out id)||id==Power.High)throw new Exception(L.T("恢复记录异常，请在 Windows 中选择高性能。"));
  if(Power.Current()==id)Power.Activate(Power.High);
  if(Power.Current()==id)throw new Exception(L.T("恢复未生效。"));
  if(Power.All().Any(p=>p.Id==id)){
   if(Power.Name(id)!=Power.Label("test"))throw new Exception(L.T("副本名称已变化，为保护自定义设置未删除。"));
   Power.Remove(id,"test");
  }
  File.Delete(Journal);
 }
 public static Guid Prepare(bool test){
  if(Pending())throw new Exception(L.T("请先恢复上次的计划。"));
  Check();Directory.CreateDirectory(Root);
  var id=Power.Create(Power.High,"test");
  try{
   string tmp=Journal+".tmp";File.WriteAllLines(tmp,new[]{test?"test":"keep",id.ToString()});File.Move(tmp,Journal);
  }catch{Power.Remove(id,"test");throw;}
  return id;
 }
 public static void Use(Guid id){
  if(Power.Current()!=Power.High||!Power.Valid(id,"test"))throw new Exception(L.T("电源计划已变化，请重试。"));
  Power.Activate(id);
  if(Power.Read(Power.Current(),Power.ParkMin)!=50)throw new Exception(L.T("停放下限校验失败。"));
 }
 public static void Keep(){
  var id=Prepare(false);
  try{Use(id);}catch{Restore();throw;}
 }
 static void Tone(int n){
#if !SIM
  try{for(int i=0;i<n;i++){Console.Beep(700+120*i,130);Thread.Sleep(70);}}catch{}
#endif
 }
 void Wait(int ms){
#if !SIM
  var watch=Stopwatch.StartNew();while(watch.ElapsedMilliseconds<ms){if(cancel)throw new OperationCanceledException(L.T("已手动停止。"));Thread.Sleep(50);}
#endif
  if(cancel)throw new OperationCanceledException(L.T("已手动停止。"));
 }
 void Say(string text){log(text);File.AppendAllText(Path.Combine(dir,L.T("结果.txt")),text+"\r\n",Encoding.UTF8);}
 class Sample {public double cache,other; public int full; public int count;}
 Sample Stage(string tag,Guid plan){
  if(mode!=Display.Read()||Power.Current()!=plan)throw new Exception(L.T("显示模式或电源计划改变，已停止对照。"));
  var caches=Probe.Cache();ulong big=caches.Single(x=>x.Value==96).Key,small=caches.Single(x=>x.Value==32).Key;
  var raw=new StringBuilder("elapsed_ms,parked_96MB,parked_32MB\r\n");
  var marks=new List<ulong>();var s=new Sample();
  Say(tag+"  ·  "+mode+L.T("  ·  下限 ")+Power.Read(plan,Power.ParkMin)+"%");
  var init=Probe.Snap();var timer=Stopwatch.StartNew();
#if SIM
  while(marks.Count<8){
#else
  while(timer.ElapsedMilliseconds<60000){
#endif
   Wait(250);var mask=Probe.Parked();if(!mask.HasValue)throw new Exception(L.T("无法继续读取停放状态。"));
   int left=Bits(big&mask.Value),right=Bits(small&mask.Value);
   raw.AppendFormat("{0},{1},{2}\r\n",timer.ElapsedMilliseconds,left,right);
   marks.Add(mask.Value);s.cache+=left;s.other+=right;if(right==16&&left==0)s.full++;
   if(marks.Count%4==0&&(Power.Current()!=plan||Display.Read()!=mode))throw new Exception(L.T("检测到设置变化，已停止对照。"));
  }
  var end=Probe.Snap();s.count=marks.Count;s.cache/=s.count;s.other/=s.count;
  File.WriteAllText(Path.Combine(dir,tag+".csv"),raw.ToString());
  Say(Probe.ParkReport(marks)+string.Format(L.T("只停满 32 MB 组的采样占比 {0:P1}\r\n"),(double)s.full/s.count)+Probe.Diff(init,end));return s;
 }
 public void Run(){
  bool own=false;
  try{
   var id=Prepare(true);own=true;
   dir=Path.Combine(Root,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));Directory.CreateDirectory(dir);
   Say(Info());Say(L.T("12 秒内切回靶场，保持相同的操作节奏。"));
   Wait(12000);mode=Display.Read();Tone(1);var a=Stage("A",Power.High);
   Use(id);Tone(2);Say(L.T("已切换到副本。8 秒后开始 B 组。"));Wait(8000);var b=Stage("B",id);
   Say(string.Format(L.T("B 相对 A 平均停放数量变化    96 MB {0:+0.0;-0.0;0}    32 MB {1:+0.0;-0.0;0}"),b.cache-a.cache,b.other-a.other));
   Say(b.other==0&&b.cache==0?L.T("B 未观察到核心停放，建议维持原计划。"):b.other>a.other&&b.other>b.cache?L.T("B 更偏向停放 32 MB 组。只有多次复测手感也更好时，再考虑保留 B。"):L.T("没有看到更偏向停放 32 MB 组的明确变化，建议维持原计划。"));
   Say(L.T("以上是全系统状态，不能据此确认 Apex 线程位置或输入延迟。"));
  }catch(Exception e){log(L.T("停止 · ")+e.Message);}
  finally{
   if(own){try{Restore();log(L.T("已清理测试副本。当前计划 ")+L.T(Power.Name(Power.Current())));}catch(Exception e){log(L.T("请点击恢复计划。")+e.Message);}}
   Tone(3);
  }
 }
}

}

