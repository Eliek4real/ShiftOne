using System;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public static class TuneLogic {
 public static int Cap(int hz,int scene){
  if(hz<24||hz>1000)return 0;
  return scene==1?hz-3:scene==3?Math.Min(60,hz):scene==2?Math.Min(120,hz):hz;
 }
 public static int Step(int offset,bool amd,bool failed){
  int delta=amd?2:5;
  if(offset>0||offset<(amd?-50:-250))throw new ArgumentOutOfRangeException();
  return failed?Math.Min(0,offset+delta):Math.Min(offset,Math.Max(amd?-12:-50,offset-delta));
 }
 public static int Watts(int limit){return limit>=10&&limit<=1000?limit*9/10:0;}
 public static int Refresh(int rate,int minNs){if(rate<1||rate>16000||minNs<1||minNs>5000)throw new ArgumentOutOfRangeException();return (rate*minNs+1999)/2000;}
 public static string Whea(int seconds){
  if(seconds<1||seconds>604800)throw new ArgumentOutOfRangeException();
  var query=new EventLogQuery("System",PathType.LogName,"*[System[Provider[@Name='Microsoft-Windows-WHEA-Logger'] and TimeCreated[timediff(@SystemTime) <= "+(seconds*1000)+"]]]"){ReverseDirection=true};
  var ids=new List<string>();
  using(var reader=new EventLogReader(query)){
   while(ids.Count<100)using(var e=reader.ReadEvent()){
    if(e==null)break;
    ids.Add("ID "+e.Id+"  "+e.TimeCreated);
   }
  }
  return ids.Count+(ids.Count==100?"+":"")+(ids.Count==0?"":"\n"+string.Join("\n",ids.Take(5)));
 }
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
 [DllImport("kernel32.dll",SetLastError=true)]static extern UIntPtr SetThreadAffinityMask(IntPtr h,UIntPtr mask);
 public static bool Verify(int[] a,int seed,CancellationToken stop){
  for(int i=0;i<a.Length;i++){if((i&65535)==0)stop.ThrowIfCancellationRequested();a[i]=unchecked(i*1000003)^seed;}
  for(int i=a.Length-1;i>=0;i--){if((i&65535)==0)stop.ThrowIfCancellationRequested();if((a[i]^seed)!=unchecked(i*1000003))return false;}
  return true;
 }
 public static void Core(int lp,int ms,CancellationToken token){
  if(lp<0||lp>63||ms<1||ms>30000)throw new ArgumentOutOfRangeException();
  var h=GetCurrentThread();var old=SetThreadAffinityMask(h,new UIntPtr(1UL<<lp));
  if(old==UIntPtr.Zero)throw new System.ComponentModel.Win32Exception();
  try{
   var timer=Stopwatch.StartNew();uint seed=17;
   do{
    token.ThrowIfCancellationRequested();
    uint a=seed,b=seed;
    unchecked{for(int n=0;n<50000;n++){a=a*1664525+1013904223;b=(uint)((long)b*1664525L+1013904223L);}}
    if(a!=b)throw new InvalidOperationException("CPU mismatch LP "+lp);seed=a;
   }while(timer.ElapsedMilliseconds<ms);
  }finally{if(SetThreadAffinityMask(h,old)==UIntPtr.Zero)throw new System.ComponentModel.Win32Exception();}
 }
}
partial class Hub {
 int tab6=5,scene6;
 bool reflex6=true;
 string ceiling6="",hz6="",status6="",whea6="";
 CancellationTokenSource stop6;
 void Tab6(int i){tab6=i;Open5("Tune5");Get<ScrollViewer>("Surface5").ScrollToTop();}
 bool Tuning6(){
  var row=Row5(board5);
  string[] names={Tx("Game plans","游戏计划"),Tx("NVIDIA settings","NVIDIA 设置"),Tx("CPU tuning","CPU 调校"),Tx("Stability","稳定性检查"),Tx("Memory Lab","内存调校")};
  var auto=Action5(row,Tx("Auto","自动计算"),()=>Tab6(5));if(tab6==5)auto.Background=Tone("#AB2143");
  for(int i=0;i<names.Length;i++){
   int n=i;var b=Action5(row,names[n],()=>{if(n==4)Open5("Memory5");else Tab6(n);});
   if(n==tab6)b.Background=Tone("#AB2143");
  }
  if(tab6==5)AutoPage61();if(tab6==1)Nvidia6();if(tab6==2)Cpu6();if(tab6==3)Screen6();
  return tab6!=0;
 }
 TextBox Field6(Panel p,string label,string value,int width=110){
  var holder=new StackPanel{Width=width,Margin=new Thickness(0,0,12,6)};p.Children.Add(holder);
  Text5(holder,label,13);
  var box=new TextBox{Text=value,FontSize=15,MaxLength=12,Padding=new Thickness(7,5,7,5),Background=Tone("#0D1723"),BorderBrush=Tone("#40556C"),Foreground=Brushes.White,CaretBrush=Brushes.White};
  holder.Children.Add(box);return box;
 }
 void Nvidia6(){
  var p=Card5(board5,Tx("NVIDIA   /   PER-GAME SETTINGS","NVIDIA   /   单游戏设置"));
  var gpu=adapters52.Concat(new[]{gpu5}).FirstOrDefault(x=>x!=null&&x.IndexOf("NVIDIA",StringComparison.OrdinalIgnoreCase)>=0);
  Text5(p,(gpu??Tx("NVIDIA not detected · preview","未识别到 NVIDIA · 预览模式"))+"     /     "+Display.Read(),17,"#FFFFFF");
  var presets=Row5(p);
  string[] names={Tx("Competitive","竞技低延迟"),Tx("G-SYNC","G-SYNC 防撕裂"),Tx("Quality","画质优先"),Tx("Efficiency","节能")};
  for(int i=0;i<4;i++){int n=i;var b=Action5(presets,names[i],()=>{scene6=n;Tab6(1);});if(i==scene6)b.Background=Tone("#AB2143");}
  if(hz6=="")hz6=Regex.Match(Display.Read(),@"(\d+) Hz").Groups[1].Value;
  var controls=Row5(p);var rate=Field6(controls,Tx("Game screen Hz","游戏屏 Hz"),hz6,137);
  var target=Field6(controls,Tx("FPS ceiling (optional)","游戏帧率上限（可选）"),ceiling6,178);
  var refbox=new CheckBox{Content=Tx("Game supports Reflex (e.g. Apex)","游戏支持 Reflex（如 Apex）"),IsChecked=reflex6,Foreground=Brushes.White,Margin=new Thickness(12,36,10,0)};
  controls.Children.Add(refbox);
  var sheet=Card5(board5,Tx("CONTROL PANEL   /   MANAGE 3D SETTINGS → PROGRAM SETTINGS","控制面板   /   管理 3D 设置 → 程序设置"));
  var result=Text5(sheet,"",15,"#FFFFFF");
  var buttons=Row5(sheet);var copy=Action5(buttons,Tx("Copy settings","复制设置"),()=>Clipboard.SetText(names[scene6]+"\n"+result.Text));
  Action5(buttons,Tx("NVIDIA latency guide","NVIDIA 延迟指南"),()=>Process.Start("https://www.nvidia.com/en-us/geforce/guides/system-latency-optimization-guide/"));
  Text5(sheet,Tx("Manual suggestions only. Keep one limiter. Confirm VRR support on the game screen. No driver changes.","仅提供手动建议。限帧器只用一个，先确认游戏屏是否支持可变刷新率。不会改动驱动。"));
  Action draw=()=>{
   int hz;int.TryParse(rate.Text,out hz);hz6=rate.Text;reflex6=refbox.IsChecked==true;
   int cap=TuneLogic.Cap(hz,scene6);copy.IsEnabled=cap>0;
   if(cap==0){result.Text=Tx("Enter 24–1000 Hz.","请输入 24–1000 Hz。");return;}
   bool fast=scene6==0,vr=scene6==1;
   ceiling6=target.Text.Trim();int ceiling;
   if(ceiling6!=""){
    if(!int.TryParse(ceiling6,out ceiling)||ceiling<10||ceiling>1000){result.Text=Tx("Enter 10–1000 FPS or leave blank.","请填 10–1000 FPS 或留空。");copy.IsEnabled=false;return;}
    cap=Math.Min(cap,ceiling);
   }
   string sync=vr?Tx("G-SYNC on if supported · driver V-Sync on · in-game V-Sync off (full screen)","支持时开 G-SYNC · 驱动垂直同步开 · 游戏内关（全屏）"):fast?Tx("V-Sync off · tearing possible","垂直同步关 · 可能撕裂"):Tx("V-Sync application controlled","垂直同步由游戏控制");
   string low=reflex6?Tx("Reflex On in game · driver Low Latency Mode off","游戏内 Reflex 开 · 驱动低延迟模式关"):fast||vr?Tx("Try Ultra for DX9/11 · DX12/Vulkan use game controls","DX9/11 可试低延迟模式「超高」 · DX12/Vulkan 用游戏内选项"):Tx("Low Latency Mode default","低延迟模式默认");
   string power=fast?Tx("Normal first · A/B test Prefer maximum performance only if clocks drop","先用正常模式 · 频率波动时对照测试最高性能优先"):Tx("Use driver default power mode","电源管理使用驱动默认值");
   string limit=vr&&reflex6?Tx("Check Reflex auto-cap first. Manual fallback ","先检查 Reflex 是否已自动限帧，手动备选 "):Tx("In-game cap to try  ","游戏内限帧试算  ");
   result.Text=limit+cap+" FPS    ·    "+(1000.0/cap).ToString("F2")+" ms\n"+low+"\n"+sync+"\n"+power+"\n"+(fast?Tx("Frame generation off · compare uncapped against capped","关闭帧生成 · 对照测试不限帧与限帧"):scene6==2?Tx("Try native resolution or DLSS Quality where available","优先原生分辨率或支持时试 DLSS 质量"):scene6==3?Tx("Background application cap 30 FPS","后台应用程序最大帧速率 30 FPS"):Tx("Confirm G-SYNC in display settings before use","先在显示设置确认 G-SYNC 已开启"));
  };
  target.TextChanged+=(s,e)=>draw();rate.TextChanged+=(s,e)=>draw();refbox.Click+=(s,e)=>draw();draw();
 }
 bool? amd6;
 Dictionary<string,string> rows6=new Dictionary<string,string>();
 void Cpu6(){
  bool amd=amd6??cpu5.IndexOf("Intel",StringComparison.OrdinalIgnoreCase)<0;
  var p=Card5(board5,Tx("CPU   /   MANUAL WORKSHEET","CPU   /   手动调校试算"));
  Text5(p,cpu5,17,"#FFFFFF");var bar=Row5(p);
  foreach(bool a in new[]{true,false}){
   var b=Action5(bar,a?"AMD Curve Optimizer":"Intel Offset / PL",()=>{amd6=a;Tab6(2);});
   if(amd==a)b.Background=Tone("#AB2143");
  }
  Action5(bar,Tx("Stability check","稳定性检查"),()=>Tab6(3));
  Text5(p,amd?Tx("CO steps, not mV. Check BIOS core numbering. Use only if Curve Optimizer is supported.","CO 为步数，单位与 mV 不同。先核对 BIOS 核心编号，仅适用于支持 CO 的处理器。"):Tx("Verify offset support first. If undervolt protection blocks changes, leave defaults. Keep vendor power limits.","先确认支持降压。降压保护生效时保留默认值，遵守厂商功耗上限。"));
  var fields=Row5(p);
  var offset=Field6(fields,amd?Tx("Current CO","当前 CO"):Tx("Offset mV","当前偏移 mV"),"0",125);
  ComboBox core=null;TextBox pl1=null,pl2=null;
  if(amd){
   var units=Top52.Read().Select(x=>x.core).Distinct().OrderBy(x=>x).ToArray();
   core=new ComboBox{Width=140,Height=32,Margin=new Thickness(0,28,10,5)};
   foreach(int i in units)core.Items.Add("Core "+i);
   if(units.Length>0)core.SelectedIndex=0;
   core.SelectionChanged+=(s,e)=>{offset.Text="";};
   fields.Children.Add(core);
  }else{
   pl1=Field6(fields,"PL1 W","");pl2=Field6(fields,"PL2 W","");
  }
  var report=Text5(p,"",15,"#83E0C2");
  var actions=Row5(p);
  var sheet=Card5(board5,Tx("SESSION NOTES   /   NOT APPLIED","本次试算   /   未应用"));
  var output=Text5(sheet,string.Join("\n",rows6.Values),15,"#FFFFFF");
  Action<bool> record=failed=>{
   int v;if(!int.TryParse(offset.Text,out v)||v>0||v<(amd?-50:-250)){report.Text=amd?"−50 … 0 CO":"−250 … 0 mV";return;}
   if(amd&&core.SelectedIndex<0){report.Text=Tx("Core list unavailable","核心列表不可用");return;}
   string key=amd?"AMD "+core.SelectedItem:"Intel";
   string line=key+"   "+v+" → "+TuneLogic.Step(v,amd,failed)+(amd?" CO":" mV");
   if(!amd&&(pl1.Text!=""||pl2.Text!="")){
    int a,b;if(!int.TryParse(pl1.Text,out a)||!int.TryParse(pl2.Text,out b)||b<a||TuneLogic.Watts(a)==0||TuneLogic.Watts(b)==0){report.Text="10 ≤ PL1 ≤ PL2 ≤ 1000 W";return;}
    line+=Tx("   /   Separate efficiency trial   ","   /   单独节能试验   ")+"PL1 "+TuneLogic.Watts(a)+" W   PL2 "+TuneLogic.Watts(b)+" W";
   }
   rows6[key]=line+(failed?Tx("   · rollback","   · 回退"):Tx("   · candidate","   · 候选"));output.Text=string.Join("\n",rows6.Values);
   report.Text=failed?Tx("Restore known-good settings first. Review any hardware errors.","优先恢复已知稳定值，检查硬件错误。"):Tx("Test only one change at a time. Stop on errors.","每次只改一项，异常立即停止。");
  };
  Action5(actions,Tx("Last test passed · next","上轮通过 · 下一步"),()=>record(false));
  Action5(actions,Tx("Errors · back off","出现错误 · 回退"),()=>record(true));
  Action5(actions,Tx("Copy notes","复制记录"),()=>{if(output.Text.Length>0)Clipboard.SetText(output.Text);});
  Text5(sheet,Tx("Heuristic only. CO step 2 or Intel 5 mV. Optional PL trial uses 90% of entered limits. Windows restore points cannot restore BIOS settings.","仅按规则试算，CO 步长 2，Intel 步长 5 mV。可选功耗试验取输入上限的 90%。Windows 还原点无法恢复 BIOS 设置。"));
 }
 void Screen6(){
  var p=Card5(board5,Tx("STABILITY   /   QUICK SCREEN","稳定性   /   快速筛查"));
  Text5(p,Tx("One thread per physical core in group 0, 2 seconds each. Four 64 MiB memory passes. Save work first. A clean run cannot certify stability.","处理器组 0 每个物理核心轮测一个线程，各 2 秒。64 MiB 内存读写 4 轮。请先保存工作，短测通过不能证明长期稳定。"));
  var tools=Row5(p);
  Action5(tools,Tx("Start quick check","开始快速筛查"),Start6).IsEnabled=!busy&&!saving51;
  Action5(tools,Tx("Stop","停止"),()=>{if(stop6!=null)stop6.Cancel();}).IsEnabled=stop6!=null;
  Action5(tools,Tx("Auto results","自动计算结果"),()=>Tab6(5)).IsEnabled=!busy;
  Text5(p,status6,16,"#83E0C2");
  var q=Card5(board5,"WINDOWS   /   WHEA-LOGGER");
  Text5(q,Tx("Shows newest five events. A hardware event alone does not identify the faulty component.","显示最新五条事件。单凭事件不能判定故障部件。"));
  var row=Row5(q);
  foreach(int hours in new[]{1,24,168})Action5(row,hours+" h",()=>Read6(hours)).IsEnabled=!busy;
  Text5(q,whea6,15,"#FFFFFF");
 }
 void Refresh6(){if(!ending&&current5=="Tune5"&&tab6==3)Open5("Tune5");}
 int request6;
 async void Read6(int hours){
  int id=++request6;
  try{var s=await Task.Run(()=>TuneLogic.Whea(hours*3600));if(id==request6)whea6=hours+" h   /   "+s;}
  catch(Exception e){if(id==request6)whea6=Tx("Unavailable · ","无法读取 · ")+e.GetBaseException().Message;}
  Refresh6();
 }
 async void Start6(){
  if(busy||saving51||ending)return;
  if(MessageBox.Show(w,Tx("Save work first. Run a short CPU and memory load?","请先保存工作。开始短时 CPU 和内存负载测试？"),"Shift One",MessageBoxButton.YesNo)!=MessageBoxResult.Yes||busy||saving51||ending)return;
  bool complete61=false;check61="hold";request6++;whea6="";stop6=new CancellationTokenSource();var token=stop6.Token;cancel=()=>stop6.Cancel();
  var clock=Stopwatch.StartNew();
  try{
   Lock(true);var cores=Top52.Read().GroupBy(x=>x.core).Select(g=>g.First()).ToArray();
   if(cores.Length==0)throw new Exception(Tx("No CPU topology","未读取到 CPU 拓扑"));
   foreach(var item in cores){
    status6="Core "+item.core+"   /   LP "+item.lp+" …";Refresh6();
    await Task.Factory.StartNew(()=>TuneLogic.Core(item.lp,2000,token),token,TaskCreationOptions.LongRunning,TaskScheduler.Default);
   }
   status6="RAM 64 MiB …";Refresh6();
   await Task.Run(()=>{int[] buffer=new int[16777216];foreach(int seed in new[]{0,-1,1431655765,-1431655766})if(!TuneLogic.Verify(buffer,seed,token))throw new Exception("RAM mismatch");});
   token.ThrowIfCancellationRequested();
   complete61=true;status6=cores.Length+Tx(" cores · 4 memory passes · no calculation mismatches"," 个核心 · 内存 4 轮 · 未发现计算不一致");
  }catch(OperationCanceledException){status6=Tx("Stopped","已停止");}
  catch(Exception e){status6=Tx("Incomplete · ","未完成 · ")+status6+"   "+e.GetBaseException().Message;}
  try{
   try{var n=await Task.Run(()=>TuneLogic.Whea((int)clock.Elapsed.TotalSeconds+1));whea6=Tx("Test window   /   ","测试期间   /   ")+n;if(n=="0"&&complete61&&!token.IsCancellationRequested&&scan61!=null)check61="ok";if(n!="0")status6+=Tx(" · Review WHEA"," · 请检查 WHEA");}
   catch(Exception e){whea6=Tx("Unavailable · ","无法读取 · ")+e.GetBaseException().Message;}
  }finally{
   cancel=null;stop6.Dispose();stop6=null;Lock(false);if(current5=="Tune5"&&tab6==5)Open5("Tune5");else Refresh6();
  }
 }
}
partial class Hub { void Die6(Panel host,int d,Dictionary<string,TextBox> fields,Dictionary<string,string> data){
  var card=Card5(host,Tx("IC REFERENCE   /   tRFC1","颗粒参考   /   tRFC1"));
  Text5(card,Tx("Use the exact DRAM chip datasheet for density and refresh mode. Enter its minimum tRFC1 in ns. Do not substitute tRFC2 or tRFCsb.","请核对颗粒型号、密度与刷新模式，按颗粒规格表填写最低 tRFC1 纳秒数。不可混用 tRFC2 或 tRFCsb。"));
  var row=Row5(card);
  var die=Field6(row,Tx("IC label","颗粒标记"),data.ContainsKey("die")?data["die"]:"",185);die.MaxLength=35;
  var min=Field6(row,Tx("Min ns","最低 ns"),data.ContainsKey("ns")?data["ns"]:"");
  var note=Text5(card,"",15,"#83E0C2");
  Action draw=()=>{
   data["die"]=die.Text;data["ns"]=min.Text;
   int rate,ns;
   if(!RamMath.Rate(d,int.TryParse(fields["B"].Text,out rate)?rate:0)||!int.TryParse(min.Text,out ns)||ns<1||ns>5000||string.IsNullOrWhiteSpace(die.Text)){
    note.Text=Tx("Enter target MT/s, IC label and a verified minimum (whole ns, round up).","请输入目标速率、颗粒标记和已核对的最低时间（整纳秒，向上取整）。");return;
   }
   note.Text="DDR"+d+"-"+rate+"   /   "+die.Text+"   /   tRFC1 ≥ "+TuneLogic.Refresh(rate,ns)+Tx(" cycles · reference only"," 周期 · 仅为规格换算下限");
  };
  die.TextChanged+=(s,e)=>draw();min.TextChanged+=(s,e)=>draw();fields["B"].TextChanged+=(s,e)=>draw();draw();
  Action5(Row5(card),Tx("Copy reference","复制参考"),()=>{if(note.Text.StartsWith("DDR"))Clipboard.SetText(note.Text);});
 }
}


