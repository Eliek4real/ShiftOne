namespace bench {
using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using System.Security.Principal;

class Trial{
#if SIM
 public static readonly string Root=Path.Combine(Path.GetTempPath(),"ShiftSim"+Guid.NewGuid().ToString("N"));
#else
 public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiftBench");
#endif
 public static readonly string Journal=Path.Combine(Root,"restore-v1.txt");
 public static readonly string PM=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"RivaTuner Statistics Server\Plugins\Client\PresentMonDataProvider\PresentMon-2.3.1-x64.exe");
 const string Hash="364E5D98D4D134BD54DD25C22ED2CA2F4883F8BC3ED6502BEE0C151E3436D30C";
 public static bool Admin(){return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}
 public static void CheckPM(){
  if(!File.Exists(PM))throw new Exception(L.T("未找到本机 RTSS 附带的 PresentMon 2.3.1。"));
  using(var sha=SHA256.Create())using(var f=File.OpenRead(PM))
   if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")!=Hash)throw new Exception(L.T("PresentMon 版本或内容已改变，已停止。"));
 }
 public static Process Game(){
  return Process.GetProcessesByName("r5apex_dx12").Concat(Process.GetProcessesByName("r5apex")).FirstOrDefault();
 }
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 static bool Front(int pid){int cur;GetWindowThreadProcessId(GetForegroundWindow(),out cur);return cur==pid;}
 public static string[] Modes={L.T("A 原状 → B 暂关筛选键"),L.T("A 原状 → B 允许核心停放"),L.T("只测当前设置（60 秒）"),"A → Competitive AC"};
 public Stats resultA,resultB;
 public static void Restore(){
  if(!File.Exists(Journal))return;
  var a=File.ReadAllLines(Journal);
  if(a.Length!=3)throw new Exception(L.T("恢复记录损坏，未更改设置。"));
  if(a[0]=="keys"){
   var k=Probe.Keys();
   if((k[1]&1)==0){
    if(string.Join(",",k)!=a[1])throw new Exception(L.T("筛选键参数已被外部修改，请手动核对。"));
    k[1]|=1;Probe.SetKeys(k);
   }
  }else if(a[0]=="plan"||a[0]=="competitive"){
   Guid orig=Guid.Parse(a[1]),tmp=Guid.Parse(a[2]);
   if(Power.Current()==tmp)Power.Activate(orig);
   if(Power.Current()==tmp)throw new Exception(L.T("未恢复原计划。"));
   Power.Remove(tmp,a[0]=="competitive"?"esports":"frame");
  }else throw new Exception(L.T("未知记录。"));
  File.Delete(Journal);
 }
 static void Save(string kind,string state,string id){
  string tmp=Journal+".new";File.WriteAllLines(tmp,new[]{kind,state,id});File.Move(tmp,Journal);
 }
 internal static void Off(){
  var k=Probe.Keys();if((k[1]&1)==0)throw new Exception(L.T("筛选键已关闭，无需再对照。"));
  k[1]&=~1;Save("keys",string.Join(",",k),"-");Probe.SetKeys(k);
 }
 static Guid Esports(Guid orig){
  if(!Power.OnAC()||Power.Current()!=orig)throw new Exception("AC or power plan changed");
  var temp=Power.Create(Competitive.Source(),"esports");
  try{Save("competitive",orig.ToString(),temp.ToString());}catch{Power.Remove(temp,"esports");throw;}
  if(!Power.OnAC()||Power.Current()!=orig)throw new Exception("AC or power plan changed");
  Power.Activate(temp);return temp;
 }
 internal static Guid Park(Guid original){
  Guid id=Power.Create(original,"frame");
  try{Save("plan",original.ToString(),id.ToString());}
  catch{Power.Remove(id,"frame");throw;}
  Power.Activate(id);return id;
 }
 static void Tone(int n){try{for(int i=0;i<n;i++){Console.Beep(780+110*i,115);Thread.Sleep(50);}}catch{}}
 static Dictionary<int,TimeSpan> Usage(){
  var map=new Dictionary<int,TimeSpan>();foreach(var p in Process.GetProcesses())using(p){try{if(p.Id>0)map[p.Id]=p.TotalProcessorTime;}catch{}}
  return map;
 }
 static string Busy(Dictionary<int,TimeSpan> start,int game,double duration){
  var list=new List<Tuple<double,string>>();
  foreach(var p in Process.GetProcesses())using(p){try{if(p.Id!=game&&start.ContainsKey(p.Id)){
   double load=(p.TotalProcessorTime-start[p.Id]).TotalSeconds*100/(duration*Environment.ProcessorCount);
   if(load>.01)list.Add(Tuple.Create(load,p.ProcessName));}}catch{}}
  return string.Join("、",list.OrderByDescending(x=>x.Item1).Take(5).Select(x=>x.Item2+" "+x.Item1.ToString("F2")+"%"));
 }
 bool competitive;
 public volatile bool cancel;
 public string dir;
 public Action<string> log;
 void Say(string s){log(s);File.AppendAllText(Path.Combine(dir,L.T("结果.txt")),s+"\r\n",Encoding.UTF8);}
 void Pause(int seconds,Process g){
  for(int i=0;i<seconds*10;i++){if(competitive&&!Power.OnAC())throw new Exception("AC disconnected");if(cancel)throw new OperationCanceledException();if(g.HasExited)throw new Exception(L.T("Apex 已退出。"));Thread.Sleep(100);}
  if(!Front(g.Id))throw new Exception(L.T("未检测到 Apex 在前台。请点击开始后切回靶场。"));
 }
 Stats Record(string tag,Process game,Guid expected,int filter){
  string csv=Path.Combine(dir,tag+".csv");
  var psi=new ProcessStartInfo(PM,"--process_id "+game.Id+" --timed 60 --terminate_after_timed --no_console_stats --session_name ShiftBench"+Guid.NewGuid().ToString("N")+" --output_file \""+csv+"\""){
   CreateNoWindow=true,UseShellExecute=false,RedirectStandardError=true,RedirectStandardOutput=true,WorkingDirectory=Path.GetDirectoryName(PM)
  };
  string mode=Display.Read();var first=Probe.Snap();var bg=Usage();var sw=Stopwatch.StartNew();
  int lost=0;bool changed=false;var parking=new List<ulong>();
  using(var pm=Process.Start(psi)){
   var err=pm.StandardError.ReadToEndAsync();var output=pm.StandardOutput.ReadToEndAsync();
   while(!pm.WaitForExit(500)){
    if(!Front(game.Id))lost++;var snapshot=Probe.Parked();if(snapshot.HasValue)parking.Add(snapshot.Value);
    if(game.HasExited||cancel||(competitive&&!Power.OnAC())){try{if(!pm.HasExited)pm.Kill();}catch{} break;}
    if(sw.Elapsed.TotalSeconds>80){try{pm.Kill();}catch{}throw new Exception(L.T("采集超时，请检查 PresentMon。"));}
    if(Power.Current()!=expected||(Probe.Keys()[1]&1)!=filter||Display.Read()!=mode)changed=true;
   }
   if(cancel)throw new OperationCanceledException();
   if(competitive&&!Power.OnAC())throw new Exception("AC disconnected");
   if(game.HasExited)throw new Exception(L.T("游戏退出，样本不完整。"));
   string info=err.Result+"\r\n"+output.Result;File.WriteAllText(Path.Combine(dir,tag+"-log.txt"),info);
   if(pm.ExitCode!=0)throw new Exception(L.T("采集失败。请检查管理员权限及日志。")+info.Substring(0,Math.Min(400,info.Length)));
  }
  var end=Probe.Snap();string processes=Busy(bg,game.Id,sw.Elapsed.TotalSeconds);
  Say(tag+"  ·  "+L.T(Power.Name(expected))+"  ·  "+mode+L.T("  ·  筛选键 ")+(filter==1?L.T("开"):L.T("关"))+"\r\n"+Probe.Diff(first,end)+L.T("后台 CPU 前列（整机占比） ")+processes);
  Say(Probe.ParkReport(parking));var stats=Stats.Analyze(csv);Say(stats.report);
  if(lost>0||changed)throw new Exception(L.T("采集中出现失焦或配置变化，已保留数据，不做对照。"));
  return stats;
 }
 public void Run(int test,Process game){
  dir=Path.Combine(Root,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));Directory.CreateDirectory(dir);
  try{
   if(File.Exists(Journal))throw new Exception(L.T("存在待恢复记录，请先恢复。"));
   competitive=test==3;if(competitive&&!Power.OnAC())throw new Exception("AC required");CheckPM();Guid orig=Power.Current();int fl=Probe.Keys()[1]&1;
   if(test==0&&fl==0)throw new Exception(L.T("筛选键已关闭，请选其他项目。"));
   if(test==1&&Power.Read(orig,Power.ParkMin)!=100)throw new Exception(L.T("当前停放下限并非 100%，请先切回高性能再对照。"));
   if(test==3&&Power.Valid(orig,"esports"))throw new Exception(L.Chinese?"当前已经是竞技增强，请先切换至基准计划。":"Choose a different baseline plan first.");
   if(test!=3&&(Power.Read(orig,Power.Boost)==0||Power.Read(orig,Power.Max)<100))throw new Exception(L.T("检测到处理器限制，请先在 Shift 切到游戏模式。"));
   Say(Modes[test]+L.T("  ·  请在 12 秒内切回靶场。"));
   Pause(12,game);Tone(1);var a=Record("A",game,orig,fl);
   if(test!=2){
    if(Power.Current()!=orig)throw new Exception(L.T("原计划发生变化。"));if(test==3&&(a.secs<55||a.secs>65))throw new Exception(L.T("样本时长不符，不比较。"));
    Guid plan=orig;if(test==0)Off();else if(test==3)plan=Esports(orig);else plan=Park(orig);
    Say(L.T("B 组准备 8 秒，请回到相同位置。"));Tone(2);Pause(8,game);
    var b=Record("B",game,plan,test==0?0:fl);Say(Stats.Compare(a,b));if(test==3&&b.secs>=55&&b.secs<=65){resultA=a;resultB=b;File.WriteAllText(Path.Combine(dir,"Apex-AB.html"),Reports5.Html(a,b),Encoding.UTF8);}
   }
   Say(L.T("1% Low 采用最慢 1% 帧时间均值的倒数。输入相关值来自系统事件，不能当作物理按键端到端延迟。"));
  }catch(Exception e){Say(L.T("停止 · ")+e.Message);}
  finally{
   try{Restore();log(L.T("已结束，临时调整已撤销。"));}catch(Exception e){log(L.T("恢复未完成，请点恢复。")+e.Message);}
   Tone(3);
  }
 }
}

}

