using System;
using System.Linq;
using System.Management;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text;

public static class RamMath {
 public static int TypeOf(int code){return code==26?4:code==34?5:0;}
 public static bool Rate(int d,int rate){return d==4?rate>=1600&&rate<=6000:d==5&&rate>=3200&&rate<=16000;}
 public static double Ns(int ticks,int rate){if(ticks<=0||rate<=0)throw new ArgumentOutOfRangeException();return ticks*2000.0/rate;}
 public static int Scale(int ticks,int from,int to){
  if(ticks<=0||from<=0||to<=0)throw new ArgumentOutOfRangeException();
  return checked((int)(((long)ticks*to+from-1)/from));
 }
 public static int Common(int[] values){return values.Length>0&&values.All(x=>x==values[0])?values[0]:0;}
}
partial class Hub {
 class Dimms {
  public int gen,speed;
  public string info="";
  public static Dimms Read(){
   var g=new List<int>();var r=new List<int>();var parts=new List<string>();
   try{
    using(var q=new ManagementObjectSearcher("SELECT SMBIOSMemoryType,ConfiguredClockSpeed,PartNumber,Capacity FROM Win32_PhysicalMemory"))
    using(var rows=q.Get())foreach(ManagementObject x in rows)using(x){
     g.Add(RamMath.TypeOf(Convert.ToInt32(x["SMBIOSMemoryType"])));
     r.Add(Convert.ToInt32(x["ConfiguredClockSpeed"]));
     parts.Add((Convert.ToDouble(x["Capacity"])/1073741824).ToString("0.#")+" GiB "+Convert.ToString(x["PartNumber"]).Trim());
    }
   }catch{return new Dimms();}
   return new Dimms{gen=RamMath.Common(g.ToArray()),speed=RamMath.Common(r.ToArray()),info=string.Join("  ·  ",parts)};
  }
 }
 Dimms sticks;
 int ramGen;
 Dictionary<int,Dictionary<string,string>> inputs=new Dictionary<int,Dictionary<string,string>>();
 async void MemoryPage(){
  if(sticks==null){
   Text5(board5,Tx("Reading module information…","正在读取内存条信息…"));
   var data=await Task.Run(()=>Dimms.Read());
   if(ending||sticks!=null)return;
   sticks=data;ramGen=data.gen;
   if(current5=="Memory5")Open5("Memory5");return;
  }
  int d=ramGen;
  var top=Card5(board5,Tx("MEMORY   /   MODULES","内存   /   模组信息"));
  var detected=sticks.gen==0?Tx("Unknown type","类型未知"):"DDR"+sticks.gen;
  Text5(top,sticks.info==""?Tx("No firmware data. Choose a type and enter timings manually.","未读取到固件信息，请手动选择类型并填写时序。"):detected+"   "+(RamMath.Rate(sticks.gen,sticks.speed)?sticks.speed+" MT/s":"—")+"   ·   "+sticks.info,15,"#FFFFFF");
  var row=Row5(top);Action5(row,Tx("Auto calculation","自动计算"),()=>Tab6(5));
  foreach(int n in new[]{4,5}){
   var b=Action5(row,"DDR"+n,()=>{ramGen=n;Open5("Memory5");});
   if(d==n)b.Background=Tone("#AB2143");
  }
  Action5(row,Tx("Read again","重新识别"),()=>{sticks=null;inputs.Clear();Open5("Memory5");}).ToolTip=Tx("Clears manual inputs","将清空手动输入");
  if(d==0)return;
  if(!inputs.ContainsKey(d)){
   var init=new Dictionary<string,string>();
   if(sticks.gen==d&&RamMath.Rate(d,sticks.speed))init["A"]=sticks.speed.ToString();
   inputs[d]=init;
  }
  var values=inputs[d];
  var card=Card5(board5,"DDR"+d+Tx("   /   TIMING WORKSHEET","   /   时序试算"));
  Text5(card,(d==4?"DDR4   ·   XMP 2.0":"DDR5   ·   XMP 3.0 / EXPO")+Tx("   |   Enter cycles from BIOS. Profiles are not detected.","   |   请按 BIOS 填写周期数，未检测配置文件。"));
  var fields=new Dictionary<string,TextBox>();
  Action<Panel,string,string> add=(host,key,label)=>{
   var p=new StackPanel{Width=105,Margin=new Thickness(0,0,10,6)};host.Children.Add(p);
   Text5(p,label,13);
   var t=new TextBox{Text=values.ContainsKey(key)?values[key]:"",Background=Tone("#0E1825"),Foreground=Brushes.White,CaretBrush=Brushes.White,BorderBrush=Tone("#40556C"),Padding=new Thickness(7,4,6,4),FontSize=15,MaxLength=6};
   fields[key]=t;p.Children.Add(t);
  };
  var rates=Row5(card);
  add(rates,"A",Tx("Base MT/s","基准 MT/s"));add(rates,"B",Tx("Target MT/s","目标 MT/s"));
  add(rates,"CL2",Tx("Target CL","目标 CL"));
  var summary=Text5(rates,"",16,"#83E0C2");summary.Width=520;summary.Margin=new Thickness(10,16,0,0);
  string[] keys={"tCL","tRCD","tRP","tRAS","tRC","tRFC","tRRDS","tRRDL","tFAW","tWR","tWTRS","tWTRL","tRTP","tREFI"};
  var grid=Row5(card);foreach(string k in keys)add(grid,k,k);
  var result=Card5(board5,Tx("REFERENCE   /   READ ONLY","换算参考   /   只读"));
  Text5(result,Tx("Same time rounded up to cycles. tREFI shows interval only. No BIOS writes or stability guarantee.","按相同时长向上取整到周期。tREFI 仅显示刷新间隔。不会写入 BIOS，换算值未经稳定性验证。"));
  var output=Text5(result,"",15,"#FFFFFF");output.FontFamily=new FontFamily("Consolas, Microsoft YaHei UI");
  var copy=Action5(Row5(result),Tx("Copy comparison","复制对比"),()=>Clipboard.SetText("DDR"+d+"   "+fields["A"].Text+" → "+fields["B"].Text+" MT/s\n"+summary.Text+"\n"+output.Text));
  Action update=()=>{
   copy.IsEnabled=false;output.Text="";
   var nums=new Dictionary<string,int>();
   foreach(var pair in fields){
    string s=pair.Value.Text.Trim();int v=0;
    bool rate=pair.Key=="A"||pair.Key=="B";
    if((s!=""||rate)&&(!int.TryParse(s,out v)||v<1||(rate?!RamMath.Rate(d,v):v>(pair.Key=="tREFI"?999999:9999)))){
     summary.Text=rate?Tx("Enter both rates in MT/s  ","请填写两组速率  ")+(d==4?"1600–6000":"3200–16000"):pair.Key+Tx(" needs positive cycles"," 请填写有效正整数周期");return;
    }
    nums[pair.Key]=v;
   }
   int a=nums["A"],b=nums["B"];
   summary.Text=Tx("Clock  ","时钟  ")+(a/2.0)+" → "+(b/2.0)+" MHz";
   if(nums["tCL"]>0&&nums["CL2"]>0)summary.Text+=string.Format("    CAS  {0:F2} → {1:F2} ns",RamMath.Ns(nums["tCL"],a),RamMath.Ns(nums["CL2"],b));
   var lines=new StringBuilder();
   foreach(var key in keys){
    int ticks=nums[key];if(ticks==0)continue;
    lines.AppendFormat("{0,-7} {1,6} tCK    {2,10:F3} ns    ",key,ticks,RamMath.Ns(ticks,a));
    if(key!="tREFI")lines.Append("→  "+RamMath.Scale(ticks,a,b)+" tCK");
    lines.AppendLine();
   }
   copy.IsEnabled=lines.Length>0;
   output.Text=copy.IsEnabled?lines.ToString().TrimEnd():Tx("Enter one or more base timings.","请至少填写一项基准时序。");
  };
  foreach(var kv in fields){var entry=kv;entry.Value.TextChanged+=(sender,args)=>{values[entry.Key]=entry.Value.Text;update();};}
  update();Die6(board5,d,fields,values);
 }
}


