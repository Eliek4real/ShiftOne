using System;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Management;
public static class CpuMeter {
 static readonly object gate=new object();
 static bool pending;
 static double? current;
 static string status="正在连接 CPU 传感器…";
 static readonly Stopwatch clock=Stopwatch.StartNew();
 static long next,updated=-100000;
 static string method="GetPMTableData";
 static readonly string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"AMD\RyzenMasterSDK\AMDRyzenMasterCLI\bin-prebuilt\AMDRyzenMasterCLI.exe");
 public static double? Parse(string raw){
  var m=Regex.Match(raw,@"(?im)^[ \t]*(?:(?:GetPMTableData|GetPowerMonitorDetails)[ \t]*\.+[ \t]*)?PPT[ \t]+Current[ \t]+Value[ \t]*:[ \t]*(\d+(?:[.,]\d+)?)[ \t]*W[ \t]*\r?$");
  double d;
  return m.Success&&double.TryParse(m.Groups[1].Value.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out d)&&d>0&&d<=1000?(double?)d:null;
 }
 static string lastError;
 internal static readonly object SdkGate=new object(); static double? Query(string api){lock(SdkGate)return LockedQuery(api);} static double? LockedQuery(string api){
  var start=new ProcessStartInfo(exe,"--api "+api){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardInput=true};
  using(var p=Process.Start(start)){
   var output=p.StandardOutput.ReadToEndAsync();p.StandardInput.Close();
   if(!p.WaitForExit(5000)){try{p.Kill();}catch{}throw new TimeoutException();}
   if(!output.Wait(500))throw new TimeoutException();
   string raw=output.Result.Replace("\0","");
   var result=Parse(raw);
   if(!result.HasValue){
    if(raw.IndexOf("not admin",StringComparison.OrdinalIgnoreCase)>=0)lastError="AMD 要求管理员权限";
    else if(raw.IndexOf("not supported processor",StringComparison.OrdinalIgnoreCase)>=0)lastError="AMD 工具未识别处理器";
    else if(raw.IndexOf("PPT Current Value",StringComparison.OrdinalIgnoreCase)>=0)lastError="AMD 返回的 PPT 值或单位无效";
    else if(string.IsNullOrWhiteSpace(raw))lastError="AMD 无输出 · 退出码 "+p.ExitCode;
    else lastError="AMD 未返回 PPT · "+api+" · 退出码 "+p.ExitCode;
   }
   return result;
  }
 }
 static double? Libre(){
  if(Process.GetProcessesByName("LibreHardwareMonitor").Length==0)return null;
  using(var query=new ManagementObjectSearcher(@"root\LibreHardwareMonitor","SELECT Name, Value, Identifier FROM Sensor WHERE SensorType='Power'")){
   query.Options.Timeout=TimeSpan.FromSeconds(2);
   using(var rows=query.Get())foreach(ManagementObject row in rows)using(row){
    if(!string.Equals(row["Name"] as string,"CPU Package",StringComparison.OrdinalIgnoreCase)||!Convert.ToString(row["Identifier"]).ToLowerInvariant().Contains("cpu"))continue;
    double d=Convert.ToDouble(row["Value"]);if(d>0&&d<=1000)return d;
   }
  }
  return null;
 }
 static void Refresh(){
  double? value=null;
  string why="AMD 未返回有效 PPT · 请检查 Ryzen Master SDK 和驱动";
  try{
   try{value=Libre();}catch{}
   if(value.HasValue)why="CPU Package · Libre Hardware Monitor";
   else if(!File.Exists(exe))why="未找到 AMD Ryzen Master SDK · 可启动 Libre Hardware Monitor";
   else if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))why="读取 AMD PPT 需要右键以管理员身份运行 Shift One";
   else{
    value=Query(method);
    if(!value.HasValue){
     string first=lastError;
     method=method=="GetPMTableData"?"GetPowerMonitorDetails":"GetPMTableData";
     value=Query(method);
     if(!value.HasValue)why=first;
    }
    if(!value.HasValue && why.StartsWith("AMD 未返回有效"))why=lastError;
    if(value.HasValue)why="CPU PPT · AMD Ryzen Master";
   }
  }catch(TimeoutException){why="AMD 采样超时 · 稍后自动重试";}
  catch(Exception){why="CPU 采样失败 · 请检查 AMD SDK、权限及驱动";}
  finally{lock(gate){current=value;status=why;updated=clock.ElapsedMilliseconds;next=updated+(value.HasValue?1800:14000);pending=false;}}
 }
 public static void Sample(Cooling.Reading r){
  lock(gate){
   long now=clock.ElapsedMilliseconds;
   if(!pending&&now>=next){pending=true;Task.Run((Action)Refresh);}
   if(current.HasValue&&now-updated<=5000)r.package=current;
   r.source=current.HasValue&&!r.package.HasValue?"CPU 读数过期 · 等待更新":status;
  }
 }
}


