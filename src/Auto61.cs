using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows;
using System.Security.Principal;

public class Auto61 {
 public static readonly string[] Keys={"tCL","tRCD","tRP","tRAS","tRC","tRFC","tRRDS","tRRDL","tFAW","tWR","tWTRS","tWTRL","tRTP"};
 public static int[] Curve(string raw,int count){
  if(count<1||count>64)return null;
  if(raw.Contains("Curve Optimizer Disabled or All PSM values are zero"))return new int[count];
  var a=Regex.Match(raw,@"All Core Mode, PSM Offset Value\s*:\s*(-?\d+)\s*(?:\r?\n|$)");
  int v;
  if(a.Success&&int.TryParse(a.Groups[1].Value,out v)&&Math.Abs((long)v)<=100)return Enumerable.Repeat(v,count).ToArray();
  if(!raw.Contains("Per Core Mode")&&!raw.Contains("Per CCD Mode"))return null;
  var r=Enumerable.Repeat(int.MaxValue,count).ToArray();
  foreach(Match m in Regex.Matches(raw,@"(?im)^ *PSM Offset of Core +(\d+) *:[. ]*(-?\d+)[ \r]*$")){
   int i;if(!int.TryParse(m.Groups[1].Value,out i)||i<0||i>=count||r[i]!=int.MaxValue||!int.TryParse(m.Groups[2].Value,out v)||Math.Abs((long)v)>100)return null;
   r[i]=v;
  }
  return r.Contains(int.MaxValue)?null:r;
 }
 public static int Number(string raw,string pattern){
  int n;var match=Regex.Match(raw,pattern,RegexOptions.IgnoreCase);
  return match.Success&&int.TryParse(match.Groups[1].Value,out n)&&n>0&&n<65535?n:0;
 }
 public static Dictionary<string,int> Timings(string text,bool profile){
  var map=new Dictionary<string,int>();
  foreach(string k in Keys){
   string name=k=="tRCD"&&!profile?"Trcdrd":k=="tRFC"&&profile?"Trfc1":k;
   int n=Number(text,@"\b"+name+(profile?@"\s*=\s*(\d+)\b":@"\s*:\s*(\d+)\s+Memory clock cycles"));
   if(n>0&&n<(k=="tRFC"?10000:255))map[k]=n;
  }
  return map;
 }
 public static int Target(int gen,int rate){
  if(!RamMath.Rate(gen,rate))return 0;
  int next=(rate/200+1)*200;
  if(next-rate<100)next+=200;
  return RamMath.Rate(gen,next)?next:rate;
 }
 public static string[] Profiles(string raw){
  return Regex.Split(raw,@"(?i)(?=Profile-\d+,\s*MemClock)").Where(x=>Regex.IsMatch(x,@"(?i)^Profile-\d+,")).ToArray();
 }
 [DllImport("kernel32.dll")]static extern uint GetSystemFirmwareTable(uint provider,uint id,byte[] buffer,uint len);
 public static int[] Firmware(){
  uint len=GetSystemFirmwareTable(0x52534D42,0,null,0);
  if(len<12||len>4194304)return new int[2];
  var buf=new byte[len];if(GetSystemFirmwareTable(0x52534D42,0,buf,len)!=len)return new int[2];
  return ParseTable(buf);
 }
 public static int[] ParseTable(byte[] b){
  var gens=new List<int>();var rates=new List<int>();
  for(int i=8;i+4<=b.Length;){
   int t=b[i],size=b[i+1];if(t==127)break;
   if(size<4||i+size>b.Length)return new int[2];
   if(t==17&&size>=19&&BitConverter.ToUInt16(b,i+12)!=0){
    gens.Add(RamMath.TypeOf(b[i+18]));
    rates.Add(size>=34?BitConverter.ToUInt16(b,i+32):0);
   }
   i+=size;while(i+1<b.Length&&(b[i]!=0||b[i+1]!=0))i++;i+=2;
  }
  return new[]{RamMath.Common(gens.ToArray()),RamMath.Common(rates.ToArray())};
 }
 public static string Fetch(string api){
  if(api!="GetMemInfo"&&api!="GetCurveOptimizerStatus"&&api!="GetEXPOProfileInfo")throw new ArgumentException();
  var file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"AMD\RyzenMasterSDK\AMDRyzenMasterCLI\bin-prebuilt\AMDRyzenMasterCLI.exe");
  if(!File.Exists(file))throw new FileNotFoundException("AMD Ryzen Master SDK");
  if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))throw new UnauthorizedAccessException();
  lock(CpuMeter.SdkGate){
   using(var proc=Process.Start(new ProcessStartInfo(file,"--api "+api){CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(file),RedirectStandardInput=true,RedirectStandardOutput=true})){
    proc.StandardInput.Close();var result=proc.StandardOutput.ReadToEndAsync();
    if(!proc.WaitForExit(8000)){try{proc.Kill();}catch{}throw new TimeoutException(api);}
    if(!result.Wait(1000)||proc.ExitCode!=0)throw new InvalidOperationException(api);
    return result.Result.Replace("\0","");
   }
  }
 }
 public int gen,rate,cores,hz;public string cpu="",error="",vendor="",expo="";
 public int[] offsets;
 public Dictionary<string,int> mem=new Dictionary<string,int>();
 public static Auto61 Scan(){
  var a=new Auto61();a.vendor=Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")??"";
  try{a.cpu=Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString","")).Trim();}catch{}
  try{a.cores=Top52.Read().Select(x=>x.core).Distinct().Count();}catch{}
  try{var d=Firmware();a.gen=d[0];a.rate=d[1];}catch{}
  if(a.gen==0||!RamMath.Rate(a.gen,a.rate))try{
   using(var q=new System.Management.ManagementObjectSearcher("SELECT SMBIOSMemoryType,ConfiguredClockSpeed FROM Win32_PhysicalMemory"))
   using(var list=q.Get()){
    var types=new List<int>();var rates=new List<int>();
    foreach(System.Management.ManagementObject x in list)using(x){types.Add(RamMath.TypeOf(Convert.ToInt32(x["SMBIOSMemoryType"])));rates.Add(Convert.ToInt32(x["ConfiguredClockSpeed"]));}
    if(types.Count>0){a.gen=RamMath.Common(types.ToArray());a.rate=RamMath.Common(rates.ToArray());}
   }
  }catch{}
  a.hz=Number(Display.Read(),@"(\d+) Hz");
  if(a.vendor.Contains("AuthenticAMD")){
   try{a.offsets=Curve(Fetch("GetCurveOptimizerStatus"),a.cores);}catch(Exception e){a.error=e.Message;}
   try{
    var raw=Fetch("GetMemInfo");a.mem=Timings(raw,false);
    var mhz=Number(raw,@"Memory clock:\s*(\d+) MHz");
    if(mhz>0&&RamMath.Rate(a.gen,mhz*2)&&(a.rate==0||Math.Abs(mhz*2-a.rate)<=6))a.rate=mhz*2;
    else if(mhz>0&&Math.Abs(mhz-a.rate)>6){a.rate=0;a.error+="  RAM clock mismatch";}
   }catch(Exception e){if(a.error=="")a.error=e.Message;}
   if(a.gen==5)try{a.expo=Fetch("GetEXPOProfileInfo");}catch(Exception e){if(a.error=="")a.error=e.Message;}
  }
  return a;
 }
}
partial class Hub {
 Auto61 scan61;
 bool scanning61;
 string check61="";
 async void Load61(){
  if(scanning61)return;
  scanning61=true;if(check61=="ok")check61="";
  try{scan61=await Task.Run(()=>Auto61.Scan());}
  catch(Exception e){scan61=new Auto61{error=e.GetBaseException().Message};}
  finally{scanning61=false;if(!ending&&current5=="Tune5"&&tab6==5)Open5("Tune5");}
 }
 void AutoPage61(){
  var top=Card5(board5,Tx("AUTO   /   READ ONLY","自动计算   /   只读"));
  if(scan61==null){Text5(top,Tx("Reading CPU, memory and display…","正在扫描处理器、内存及显示器…"));Load61();return;}
  var a=scan61;int target=Auto61.Target(a.gen,a.rate);
  Text5(top,a.cpu+"   ·   "+a.cores+Tx(" cores (group 0)"," 核（组 0）")+"   /   "+(a.gen==0?"RAM —":"DDR"+a.gen)+(target>0?"-"+a.rate:""),17,"#FFFFFF");
  var bar=Row5(top);
  Action5(bar,Tx("Rescan","重新扫描"),()=>{if(!busy){scan61=null;Tab6(5);}}).IsEnabled=!busy;
  Action5(bar,Tx("Check & calculate","筛查并计算"),()=>{Tab6(3);Start6();}).IsEnabled=!busy&&!saving51;
  var report=new StringBuilder(a.cpu+"\n");
  Action5(bar,Tx("Copy results","复制结果"),()=>Clipboard.SetText(report.ToString()));
  if(a.error!="")Text5(top,Tx("AMD read unavailable · ","AMD 读取受限 · ")+a.error,13,"#FFC479");
  var cpu=Card5(board5,Tx("CPU   /   CURRENT → TRIAL","处理器   /   当前值 → 试算值"));
  string info;
  if(a.offsets==null){
   info=a.vendor.Contains("GenuineIntel")?Tx("Intel offset unavailable. No voltage assumed.","当前接口无法读取 Intel 偏移，不推测电压。"):Tx("CO not available. Check AMD SDK, support and elevation.","未取得 CO，请检查 AMD SDK、处理器支持和管理员权限。");
  }else{
   var lines=new List<string>();
   bool hold=check61=="hold";
   for(int i=0;i<a.offsets.Length;i++){
    int v=a.offsets[i];string trial=(hold||v>0||v< -50)?"—":TuneLogic.Step(v,true,false).ToString();
    lines.Add("C"+i+"   "+v+" → "+trial);
   }
   info=string.Join("\n",lines.Select((s,i)=>new{s,i}).GroupBy(x=>x.i/4).Select(g=>string.Join("      |      ",g.Select(x=>x.s))));
   info+="\n"+(hold?Tx("Paused. Check incomplete, errors or WHEA unavailable.","已暂停试算。筛查未完成、出现错误或 WHEA 不可用。"):check61=="ok"?Tx("Current settings screened. Candidates not tested.","已筛查当前配置，候选值未测试。"):Tx("Untested estimate only.","未测试的试算值。"));
   info+=Tx(" SDK index · one 2-step trial down to −12. Confirm BIOS mapping."," 按 SDK 编号，试降 2 步，到 −12 停止。请核对 BIOS 编号。");
  }
  Text5(cpu,info,15,"#FFFFFF");report.AppendLine(info);
  var ram=Card5(board5,Tx("MEMORY   /   CYCLES","内存   /   时序周期"));
  var result=new StringBuilder();
  if(target>0){
   result.AppendLine(a.rate+" → "+target+" MT/s    ·    MCLK "+(a.rate/2.0)+" → "+(target/2.0)+" MHz");
   foreach(var pair in a.mem){
    int n=RamMath.Scale(pair.Value,a.rate,target);
    result.AppendLine(pair.Key+"    "+pair.Value+" → "+n+"    /    "+RamMath.Ns(pair.Value,a.rate).ToString("F2")+" ns");
   }
   if(a.mem.Count>0){
    result.AppendLine(Tx("Equal-time projection, tRCD uses read timing. Not verified BIOS settings.","等时长换算，tRCD 取读取时序。未经 BIOS 验证。"));
    Action5(Row5(ram),Tx("Open calculated worksheet","带入内存试算表"),()=>{
     var d=new Dictionary<string,string>{{"A",a.rate.ToString()},{"B",target.ToString()}};
     foreach(var kv in a.mem)d[kv.Key]=kv.Value.ToString();
     if(a.mem.ContainsKey("tCL"))d["CL2"]=RamMath.Scale(a.mem["tCL"],a.rate,target).ToString();
     if(inputs.ContainsKey(a.gen)&&inputs[a.gen].Count>1&&MessageBox.Show(w,Tx("Replace this worksheet?","覆盖本代内存试算表？"),"Shift One",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
     inputs[a.gen]=d;ramGen=a.gen;if(sticks==null)sticks=new Dimms{gen=a.gen,speed=a.rate,info="SMBIOS"};Open5("Memory5");
    });
   }
  }
  if(target==0||a.mem.Count==0)result.AppendLine(Tx("No verified timing/rate pair. No timings inferred.","未读到匹配的时序和速率，不猜测小参。"));
  foreach(var profile in Auto61.Profiles(a.expo)){
   int clk=Auto61.Number(profile,@"MemClock\s*=\s*(\d+)");
   var values=Auto61.Timings(profile,true);
   if(clk>0&&values.Count>0)result.AppendLine("EXPO "+Auto61.Number(profile,@"Profile-(\d+)")+"   "+clk+" MHz   /   "+string.Join("  ",values.Select(k=>k.Key+" "+k.Value)));
  }
  Text5(ram,result.ToString());report.AppendLine(result.ToString());
  if(a.hz>0){
   var gpu=Card5(board5,Tx("PRIMARY DISPLAY   /   FPS","主屏   /   帧率试算"));
   string caps=Tx("Competitive ","竞技 ")+TuneLogic.Cap(a.hz,0)+Tx("    ·    VRR if supported ","    ·    支持 VRR 时 ")+TuneLogic.Cap(a.hz,1)+Tx("    ·    Quality ","    ·    画质 ")+TuneLogic.Cap(a.hz,2)+Tx("    ·    Eco ","    ·    节能 ")+TuneLogic.Cap(a.hz,3);
   Text5(gpu,caps);report.AppendLine(caps);
   Action5(Row5(gpu),Tx("NVIDIA settings","NVIDIA 设置"),()=>Tab6(1));
  }
 }
}
