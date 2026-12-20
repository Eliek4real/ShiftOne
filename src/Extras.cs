using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Diagnostics;
using Forms=System.Windows.Forms;
public static class Hertz {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool EnumDisplaySettingsW(string device,int index,IntPtr mode);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int ChangeDisplaySettingsExW(string device,IntPtr mode,IntPtr hwnd,int flags,IntPtr data);
 static string name;
 static int original,width,height,depth,target,tw,th;
 public static bool Active {get{return original>0;}}
 public static int Previous {get{return original;}}
 static int At(IntPtr p,int offset){return Marshal.ReadInt32(p,offset);}
 static bool Get(IntPtr p,int index){
  Marshal.WriteInt16(p,68,220);Marshal.WriteInt16(p,70,0);
  return EnumDisplaySettingsW(name,index,p);
 }
 static bool Same(IntPtr p){return At(p,172)==width&&At(p,176)==height&&At(p,168)==depth;}
 static void Set(IntPtr p,int hz,bool test,bool restore=false){
  int dw=restore?width:tw,dh=restore?height:th;
  Marshal.WriteInt32(p,72,0x580000);Marshal.WriteInt32(p,172,dw);Marshal.WriteInt32(p,176,dh);Marshal.WriteInt32(p,184,hz);
  int rc=ChangeDisplaySettingsExW(name,p,IntPtr.Zero,test?2:0,IntPtr.Zero);
  if(rc!=0)throw new Exception(L.T("Windows 未通过显示模式检查 (")+rc+")。");
 }
 public static int Probe(bool apply){
  if(Active)throw new Exception(L.T("请先恢复刷新率。"));
  name=Forms.Screen.PrimaryScreen.DeviceName;
  IntPtr p=Marshal.AllocHGlobal(220);
  try{
   if(!Get(p,-1))throw new Exception(L.T("无法读取主屏。"));
   int hz=At(p,184);width=At(p,172);height=At(p,176);depth=At(p,168);target=0;tw=width;th=height;bool fallback=false;
   for(int i=0;i<4096&&Get(p,i);i++){
    int f=At(p,184);
    if(width==1728&&height==1080&&hz>60&&At(p,172)==1920&&At(p,176)==1080&&At(p,168)==depth&&f==60&&(At(p,180)&2)==0)fallback=true;
    if(Same(p)&&f<hz&&f>=59&&f<=120&&(At(p,180)&2)==0&&(target==0||Math.Abs(60-f)<Math.Abs(60-target)))target=f;
   }
   if(target==0&&fallback){tw=1920;target=60;}
   if(target==0||!Get(p,-1)||!Same(p)||At(p,184)!=hz)throw new Exception(L.T("当前分辨率下没有可试用的 59–120 Hz 低刷模式，或显示配置已变化。"));
   Set(p,hz,true,true);
   Set(p,target,true);
   if(apply){
    if(tw!=width&&MessageBox.Show(L.T("当前分辨率只支持高刷。试用 1920 × 1080 / 60 Hz？画面比例可能改变，15 秒未确认将恢复。"),L.T("Shift One · 低刷新率"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return 0;
    Set(p,target,false);original=hz;
   }
   return target;
  }finally{Marshal.FreeHGlobal(p);}
 }
 public static void Undo(){
  if(!Active)return;
  IntPtr p=Marshal.AllocHGlobal(220);
  try{
   if(!Get(p,-1))throw new Exception(L.T("未检测到原显示器，请重新连接后恢复。"));
   if(At(p,172)==tw&&At(p,176)==th&&At(p,184)==target){Set(p,original,true,true);Set(p,original,false,true);}
   original=0;
  }finally{Marshal.FreeHGlobal(p);}
 }
}
partial class Hub{
 readonly DispatcherTimer hzTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 int countdown;
 double? reference;
 string refPlan;
 void UpdateRate(){
  Btn("Rate").Content=countdown>0?L.T("保留低刷  ")+countdown+" s":Hertz.Active?L.T("恢复 ")+Hertz.Previous+" Hz":L.T("试用低刷新率");
  Txt("Screen",Display.Read());
 }
 void UndoRate(){hzTimer.Stop();countdown=0;Hertz.Undo();UpdateRate();}
 void Extras(){
  UpdateRate();
  Microsoft.Win32.SystemEvents.PowerModeChanged+=PowerChanged;
  w.Closed+=(s,e)=>Microsoft.Win32.SystemEvents.PowerModeChanged-=PowerChanged;
  hzTimer.Tick+=(a,e)=>{try{if(--countdown<=0){UndoRate();Txt("Note",L.T("未确认，已结束低刷试用。"));}else UpdateRate();}catch(Exception ex){UpdateRate();Error(ex);}};
  Btn("Rate").Click+=(a,e)=>{
   try{
    if(countdown>0){hzTimer.Stop();countdown=0;UpdateRate();Txt("Note",L.T("已保留低刷。再次点击、从本窗口切换计划或正常退出可恢复。"));}
    else if(Hertz.Active){UndoRate();Txt("Note",L.T("低刷试用已结束。"));}
    else{int hz=Hertz.Probe(true);if(hz==0)return;countdown=15;hzTimer.Start();UpdateRate();Txt("Note",L.T("主屏试用 ")+hz+L.T(" Hz。15 秒内点击「保留低刷」，否则自动恢复。"));}
   }catch(Exception ex){
    if(Hertz.Active){Error(ex);return;}
    if(MessageBox.Show(ex.Message+L.T(" 未自动修改显示设置。打开 Windows 高级显示设置手动选择吗？手动更改需自行恢复。"),L.T("Shift One · 主屏"),MessageBoxButton.YesNo,MessageBoxImage.Information,MessageBoxResult.No)==MessageBoxResult.Yes)
     try{Process.Start(new ProcessStartInfo("ms-settings:display-advanced"){UseShellExecute=true});}catch(Exception launch){Error(launch);}
   }
  };
  w.Closing+=(a,e)=>{if(!e.Cancel&&Hertz.Active)try{UndoRate();}catch(Exception ex){e.Cancel=MessageBox.Show(ex.Message+L.T(" 仍要退出吗？"),L.T("刷新率恢复失败"),MessageBoxButton.YesNo)!=MessageBoxResult.Yes;}};
  Btn("Mark").Click+=(a,e)=>{
   if(reference.HasValue){reference=null;Btn("Mark").Content=L.T("记录显卡基准");Txt("Delta",L.T("清除基准后可重新记录。"));return;}
   var samples=history.Where(x=>x.gpu.HasValue&&x.at>=Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency-15).ToList();
   if(paused||samples.Count<(poll.Interval.TotalSeconds>1?3:5)){Txt("Delta",L.T("请保持监测，等待约 15 秒积累有效样本。"));return;}
   reference=samples.Average(x=>x.gpu.Value);refPlan=Get<TextBlock>("Now").Text;
   Btn("Mark").Content=L.T("清除基准");Txt("Delta",L.T("显卡基准 ")+Watts(reference)+L.T(" · 调整设置后等待 15 秒。"));
  };
  Btn("Graphics").Click+=(a,e)=>{try{Process.Start(new ProcessStartInfo("ms-settings:display-advancedgraphics"){UseShellExecute=true});}catch(Exception ex){Error(ex);}};
  Btn("Slow").Click+=(a,e)=>{poll.Interval=TimeSpan.FromSeconds(poll.Interval.TotalSeconds==1?5:1);Btn("Slow").Content=L.T("采样  ")+poll.Interval.TotalSeconds+L.T(" 秒");};
 }
 void PowerChanged(object sender,Microsoft.Win32.PowerModeChangedEventArgs args){
  if(args.Mode==Microsoft.Win32.PowerModes.StatusChange||args.Mode==Microsoft.Win32.PowerModes.Resume)w.Dispatcher.BeginInvoke(new Action(()=>{if(!closed){Sync();Txt("Note",Power.OnAC()?L.T("已连接电源，接电策略生效。"):L.T("正在使用电池或电源状态未知。新档位的接电参数不作用于电池。"));}}));
 }
 void Energy(Cooling.Reading r){
  Txt("Bus",r.extra);
  if(!reference.HasValue)return;
  var v=history.Where(x=>x.gpu.HasValue&&r.at-x.at<=15).Select(x=>x.gpu.Value).ToList();
  Txt("Delta",v.Count==0?L.T("暂无显卡功耗"):refPlan+"  "+Watts(reference)+L.T("   /   近 15 秒  ")+Watts(v.Average())+L.T("   /   差值 ")+(v.Average()-reference.Value).ToString("+0.0;-0.0;0.0")+" W");
 }
}





