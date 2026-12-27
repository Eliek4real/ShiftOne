using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using System.Text;
using System.Net;
using Forms=System.Windows.Forms;

class Top52 {
 internal class Unit {internal int lp,core,rank,cache;internal bool parked;}
 [DllImport("kernel32.dll")]static extern bool GetSystemCpuSetInformation(IntPtr data,uint len,out uint size,IntPtr proc,uint flags);
 public static List<Unit> Read(){
  var list=new List<Unit>();uint n;GetSystemCpuSetInformation(IntPtr.Zero,0,out n,IntPtr.Zero,0);
  if(n==0||n>1048576)return list;
  var p=Marshal.AllocHGlobal((int)n);
  try{
   uint used;if(!GetSystemCpuSetInformation(p,n,out used,IntPtr.Zero,0)||used>n)return list;
   for(int i=0,size;i+20<=used;i+=size){
    size=Marshal.ReadInt32(p,i);if(size<20||size>used-i)break;
    if(Marshal.ReadInt32(p,i+4)!=0||Marshal.ReadInt16(p,i+12)!=0)continue;
    list.Add(new Unit{lp=Marshal.ReadByte(p,i+14),core=Marshal.ReadByte(p,i+15),cache=Marshal.ReadByte(p,i+16),rank=Marshal.ReadByte(p,i+18),parked=(Marshal.ReadByte(p,i+19)&1)!=0});
   }
  }finally{Marshal.FreeHGlobal(p);}
  return list;
 }
 public static string Kind(string cpu,int rank,int[] levels){
  if(cpu.IndexOf("Intel",StringComparison.OrdinalIgnoreCase)<0||levels.Length<2)return "CPU";
  if(rank==levels.Max())return "P";
  if(levels.Length==2||rank==levels.OrderByDescending(x=>x).Skip(1).First())return "E";
  return "Class "+rank;
 }
 public static double? Load(long[][] a,long[][] b,IEnumerable<Unit> group){
  if(a==null||b==null||a.Length!=b.Length)return null;
  double idle=0,total=0;
  foreach(var u in group){int i=u.lp;if(i>=a.Length)return null;
   double t=b[i][1]-a[i][1]+b[i][2]-a[i][2],z=b[i][0]-a[i][0];
   if(t<=0||z<0||z>t)return null;idle+=z;total+=t;
  }
  return total>0?(double?)(100*(1-idle/total)):null;
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Adapter{
  public int size;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string desc;
  public int flags;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string id;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string key;
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevices(string dev,int i,ref Adapter a,int flags);
 public static string[] Gpus(){
  var names=new HashSet<string>();var a=new Adapter{size=Marshal.SizeOf(typeof(Adapter))};
  for(int i=0;i<64&&EnumDisplayDevices(null,i,ref a,0);i++)if(!string.IsNullOrWhiteSpace(a.desc)&&(a.flags&8)==0)names.Add(a.desc);return names.ToArray();
 }
}
partial class Hub {
 long[][] last52;string[] adapters52=new string[0];
 string Class52(Top52.Unit u,int[] ranks,Dictionary<ulong,int> caches){
  string kind=Top52.Kind(cpu5,u.rank,ranks);
  if(cpu5.Contains("AMD")||cpu5.Contains("Ryzen")){
   var entry=caches.FirstOrDefault(x=>(x.Key&(1UL<<u.lp))!=0);
   return "L3 #"+(entry.Value>0?Array.IndexOf(caches.Keys.OrderBy(mask=>mask).ToArray(),entry.Key):u.cache)+(entry.Value>0?"   /   "+entry.Value+" MB":"");
  }
  return kind=="CPU"?Tx("Processor group 0","处理器组 0"):kind+"  ·  "+Tx("Efficiency class ","效率等级 ")+u.rank;
 }
 void Cpu52(){Action5(Row5(board5),Tx("CPU tuning & stability","CPU 调校与稳定性"),()=>Tab6(2));
  try{
   var units=Top52.Read();var now=Probe.Snap();var prev=last52;last52=now;
   var ranks=units.Select(x=>x.rank).Distinct().ToArray();var caches=Probe.Cache();
   var header=Card5(board5,Tx("CPU TOPOLOGY    /    GROUP 0","CPU 拓扑    /    处理器组 0"));
   Text5(header,cpu5+"    ·    "+units.Select(x=>x.core).Distinct().Count()+" C   /   "+units.Count+" T",17,"#FFFFFF");
   Text5(header,cpu5.Contains("AMD")?Tx("L3 groups approximate CCD layout. Values show system load, not per-game affinity.","按共享三级缓存分组，近似展示 CCD 分布。数值为系统负载，不代表游戏绑定。"):Tx("P/E labels are inferred from Windows efficiency classes. Lower classes are not proof of LP E-cores.","根据 Windows 效率等级推断大小核，不凭等级断定低功耗 E 核。"));
   if(units.Count==0)Text5(header,Tx("No CPU set information.","无法读取 CPU 集信息。"));
   foreach(var group in units.GroupBy(u=>Class52(u,ranks,caches))){
    double? load=Top52.Load(prev,now,group);
    var card=Card5(board5,group.Key+"     •     "+(load.HasValue?load.Value.ToString("F1")+"%":"—")+"      /      "+group.Count(x=>x.parked)+Tx(" parked threads"," 个停放线程"));
    var row=Row5(card);
    foreach(var core in group.GroupBy(u=>u.core).OrderBy(x=>x.Key)){
     var val=Top52.Load(prev,now,core);var cell=new StackPanel{Width=102,Margin=new Thickness(0,0,9,7)};row.Children.Add(cell);
     Text5(cell,"C"+core.Key.ToString("00")+"    "+(val.HasValue?val.Value.ToString("F0")+"%":"—"),13,"#FFFFFF");
     cell.Children.Add(new ProgressBar{Height=7,Value=val??0,Maximum=100,BorderThickness=new Thickness(0),Background=Tone("#364358"),Foreground=Tone(core.All(x=>x.parked)?"#71819B":"#63D3C3")});
    }
   }
  }catch(Exception ex){Text5(board5,ex.Message);}
 }
 void Doctor52(){
  var p=Card5(board5,Tx("POWER DOCTOR    /    DISPLAY ADAPTERS","功耗诊断    /    显示适配器"));
  Text5(p,adapters52.Length==0?gpu5:string.Join("   ·   ",adapters52),16,"#FFFFFF");
  var recent=history.Where(r=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency-r.at<=60).ToArray();
  var gpu=recent.Where(x=>x.gpu.HasValue&&x.use52.HasValue).ToArray();
  if(gpu.Length>=5){
   var mean=gpu.Average(x=>x.gpu.Value);var usage=gpu.Average(x=>x.use52.Value);
   Text5(p,Tx("Mean GPU load  ","平均显卡负载  ")+usage.ToString("F1")+"%    /    "+Forms.Screen.AllScreens.Length+Tx(" displays"," 台显示器"));
   Text5(p,usage<10&&mean>70?Tx("Low GPU load with high power. Compare one display at a time and check memory clocks. This is a clue, not a fault diagnosis.","低负载下功耗偏高。可逐台断开副屏对比显存频率，当前结果仅供排查。"):Tx("Use the same scene for comparisons. A busy GPU can exceed the desktop reference.","请在相同场景对比。显卡繁忙时可能超过桌面参考值。"));
  }
  if(!recent.Any(x=>x.wall.HasValue))Text5(p,Tx("No wall meter samples. Whole-system power is unknown.","暂无插座采样，无法判断整机功耗。"),13,"#F2C18C");
  if(!recent.Any(x=>x.package.HasValue))Text5(p,Tx("CPU watts missing. Check the CPU Package sensor in Libre Hardware Monitor.","缺少 CPU 功耗。请检查 Libre Hardware Monitor 的 CPU Package 传感器。"));
 }
 void Pulse52(){
  if(ending)return;
  try{
   if(w.IsVisible&&!paused&&current5=="Cpu5"){board5.Children.Clear();Cpu52();}
   if(current5!="Cpu5")last52=null;
   GamePulse52();
  }catch(Exception ex){Reports5.Log(ex);}
 }
 void Init52(){
  try{adapters52=Top52.Gpus();}catch(Exception ex){Reports5.Log(ex);}
  LoadGames52();
  var tick=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  tick.Tick+=(a,e)=>Pulse52();tick.Start();w.Closed+=(a,e)=>tick.Stop();
 }
}

