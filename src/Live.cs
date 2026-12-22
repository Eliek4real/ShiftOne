using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Globalization;
public partial class Cooling {
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")] static extern int nvmlDeviceGetPowerState(IntPtr d,out uint state);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")] static extern int nvmlDeviceGetClockInfo(IntPtr d,uint type,out uint hz);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")] static extern int nvmlDeviceGetUtilizationRates(IntPtr d,out ulong data);
 [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out]ulong[] data);
 static long lastIdle,lastTotal;
 public class Reading {
  public uint? use52;public double? gpu,wall,package; public string source; public double? Sum { get{return package+gpu;} }
  public string temp="—",fan="—",cpu="—",ram="—";
  public double at;
  public string Stamp; public string extra=L.T("NVIDIA 数据不可用");
 }
 public static Reading ReadLive(){
  var r=new Reading();CpuMeter.Sample(r);
  long i,k,u;
  if(GetSystemTimes(out i,out k,out u)){
   long delta=k+u-lastTotal;
   if(lastTotal>0&&delta>0)r.cpu=Math.Min(100,Math.Max(0,100.0*(delta-i+lastIdle)/delta)).ToString("F0")+"%";
   lastIdle=i;lastTotal=k+u;
  }
  var mem=new ulong[8];mem[0]=64;
  if(GlobalMemoryStatusEx(mem))r.ram=((mem[1]-mem[2])/1073741824.0).ToString("F1")+" GB";
  try{
   if(nvmlInit_v2()==0)try{
    IntPtr d;uint x;
    if(nvmlDeviceGetHandleByIndex_v2(0,out d)==0){
     if(nvmlDeviceGetPowerUsage(d,out x)==0)r.gpu=x/1000.0;
     if(nvmlDeviceGetTemperature(d,0,out x)==0)r.temp=x+" °C";
     if(nvmlDeviceGetFanSpeed(d,out x)==0)r.fan=x+"%";
     ulong rates;if(nvmlDeviceGetUtilizationRates(d,out rates)==0)r.use52=(uint)rates;
     r.extra=(nvmlDeviceGetPowerState(d,out x)==0?"P"+x:"—")+(nvmlDeviceGetClockInfo(d,2,out x)==0?L.T("    显存 ")+x+" MHz":"")+(r.use52.HasValue?L.T("    负载 ")+(uint)rates+"%":"");
    }
   }finally{nvmlShutdown();}
  }catch{}
  try{
   var file=new FileInfo(Path.Combine(Modes.Root,"ShiftOne","wall-watts.txt"));
   double v;
   if(file.Exists&&file.Length<=64&&ParseMeter(File.ReadAllText(file.FullName), (DateTime.UtcNow-file.LastWriteTimeUtc).TotalSeconds,out v))r.wall=v;
  }catch{}
  r.at=Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;r.Stamp=DateTime.Now.ToString("HH:mm:ss");return r;
 }
 public static bool ParseMeter(string text,double age,out double value){
  return double.TryParse(text,NumberStyles.Float,CultureInfo.InvariantCulture,out value)&&value>0&&value<=10000&&age>=0&&age<=5;
 }
}
partial class Hub{
 readonly DispatcherTimer poll=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 readonly List<Cooling.Reading> history=new List<Cooling.Reading>();
 bool reading,paused,closed;
 int chart;
 void Watch(){
  Btn("Cycle").Click+=(a,e)=>{chart=(chart+1)%5;if(history.Count>0)RenderChart(history[history.Count-1]);};
  poll.Tick+=(a,e)=>Poll();
  Btn("Live").Click+=(a,e)=>{Page(false,true);if(history.Count>0)RenderChart(history[history.Count-1]);};
  Btn("Pause").Click+=(a,e)=>{
   paused=!paused;Btn("Pause").Content=paused?L.T("继续监测"):L.T("暂停监测");
   if(paused){poll.Stop();Txt("Stamp",L.T("已暂停 · 保留上次读数"));Txt("GPU",L.T("监测已暂停"));Txt("Bus","");if(tray!=null)tray.Text=L.T("Shift One · 已暂停监测");}
   else{history.Clear();poll.Start();Poll();}
  };
  w.Closed+=(a,e)=>{closed=true;poll.Stop();};
  poll.Start();Poll();
 }
 async void Poll(){
  if(reading||paused||closed||(!w.IsVisible&&((!prefs.meter&&!GameRecording)||clock.Elapsed.TotalSeconds<nextSample)))return;
  if(!w.IsVisible)nextSample=clock.Elapsed.TotalSeconds+5;reading=true;
  try{
   var r=await Task.Run(()=>Cooling.ReadLive());
   if(!closed&&!paused)Present(r);
  }catch{if(!closed){Txt("GPU",L.T("采样失败"));Txt("Stamp",L.T("采样失败 · 等待重试"));}}
  finally{reading=false;}
 }
 static string Watts(double? v){return v.HasValue?v.Value.ToString("F1")+" W":"—";}
 void Present(Cooling.Reading r){
  history.RemoveAll(x=>r.at-x.at>60);history.Add(r);Plot5();Record4(r);RecordGame(r);Energy(r);
  RenderValues(r);
 }
 void RenderValues(Cooling.Reading r){
  bool wall=r.wall.HasValue,high=wall?r.wall>70:(r.Sum>=70||r.package>=70||r.gpu>=70);
  string alert=wall?(high?L.T("整机超过 70 W"):L.T("整机读数 ≤ 70 W")):(high?L.T("部件功耗已达 70 W"):L.T("未接入整机功率计"));
  Txt("Package",Watts(r.package));Txt("Sum",Watts(r.Sum));Txt("Source",L.T(r.source));
  Txt("Details",L.T("CPU 占用 ")+r.cpu+L.T("    /    内存 ")+r.ram+L.T("    ·    合计不含其他部件及电源损耗    ·    虚线 70 W"));  var color=high?Tone("#EDBE7B"):Brushes.WhiteSmoke;
  Txt("GPU","CPU "+Watts(r.package)+"    GPU "+Watts(r.gpu)+L.T("\n温度 ")+r.temp+L.T("    风扇 ")+r.fan);
  Get<TextBlock>("GPU").Foreground=r.gpu>=70?Tone("#EDBE7B"):Brushes.White;
  Txt("Wall",wall?Watts(r.wall):L.T("未接入"));Txt("Card",Watts(r.gpu));
  Txt("Stamp",r.Stamp+L.T("   ·   实时监测"));Txt("Alert",alert);Get<TextBlock>("Alert").Foreground=color;
  if(tray!=null)tray.Text="Shift One · "+(wall?L.T("整机 ")+Watts(r.wall):L.T("显卡 ")+Watts(r.gpu))+" · CPU "+Watts(r.package)+(high?L.T(" · 超标"):"");
  if(w.IsVisible&&Get<Grid>("Monitor").Visibility==Visibility.Visible)RenderChart(r);
 }
 void RenderChart(Cooling.Reading r){
  bool wall=r.wall.HasValue;
  var color=Get<TextBlock>("Alert").Foreground;
  int k=chart==0?(wall?4:r.package.HasValue?1:2):chart;
  Func<Cooling.Reading,double?> pick=x=>k==4?x.wall:k==3?x.Sum:k==1?x.package:x.gpu;
  var vals=history.Select(pick).Where(x=>x.HasValue).Select(x=>x.Value).ToArray();
  Txt("Metric",(chart==0?L.T("自动 · "):"")+new[]{"","CPU",L.T("显卡"),L.T("合计"),L.T("整机")}[k]+L.T("  /  60 秒"));
  Txt("Summary",vals.Length==0?L.T("暂无有效数据"):L.T("平均 ")+Watts(vals.Average())+L.T("     峰值 ")+Watts(vals.Max()));
  double max=Math.Max(100,Math.Ceiling(vals.DefaultIfEmpty().Max()/50)*50);
  var plot=Get<Canvas>("Plot");plot.Children.Clear();
  double y=120-8400/max;
  plot.Children.Add(new System.Windows.Shapes.Line{X2=880,Y1=y,Y2=y,Stroke=Brushes.SandyBrown,StrokeDashArray=new DoubleCollection{4,4}});
  var label=new TextBlock{Text="70 W",Foreground=Brushes.SandyBrown};Canvas.SetLeft(label,890);Canvas.SetTop(label,y-9);plot.Children.Add(label);
  System.Windows.Shapes.Polyline line=null;double prev=-10;
  foreach(var item in history){
   double? v=pick(item);if(v==null){line=null;continue;}
   if(line==null||item.at-prev>poll.Interval.TotalSeconds*2.5){line=new System.Windows.Shapes.Polyline{Stroke=Tone("#64CFBF"),StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round};plot.Children.Add(line);}
   double px=880-(r.at-item.at)*(880.0/60),py=120-v.Value*120/max;
   line.Points.Add(new Point(px,py));prev=item.at;
   if(item==r){var dot=new System.Windows.Shapes.Ellipse{Width=7,Height=7,Fill=color};Canvas.SetLeft(dot,px-3.5);Canvas.SetTop(dot,py-3.5);plot.Children.Add(dot);}
  }
 }
}






