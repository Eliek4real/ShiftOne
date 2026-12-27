using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Management;

class Device5 {
 public string Name,Id;public int Limit,Floor,Default;
 static string Run(string args){
  string tool=Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe");
  if(!File.Exists(tool))throw new Exception("NVIDIA SMI unavailable");
  using(var p=Process.Start(new ProcessStartInfo(tool,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Environment.SystemDirectory})){
   var read=p.StandardOutput.ReadToEndAsync();
   if(!p.WaitForExit(5000)){p.Kill();throw new TimeoutException("NVIDIA SMI");}
   if(p.ExitCode!=0)throw new Exception("NVIDIA SMI "+p.ExitCode);
   return read.Result.Trim();
  }
 }
 public static Device5 Parse(string row){
  var s=row.Split(',').Select(x=>x.Trim()).ToArray();
  if(s.Length!=5||!Regex.IsMatch(s[1],@"^GPU-[0-9A-Fa-f-]{36}$"))throw new InvalidDataException("Unsupported GPU");
  Func<int,int> val=i=>int.Parse(s[i],NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture);
  var d=new Device5{Name=s[0],Id=s[1],Limit=val(2),Floor=val(3),Default=val(4)};
  if(d.Floor<1||d.Default<d.Floor||d.Limit<d.Floor)throw new InvalidDataException();return d;
 }
 public static Device5 Query(){return Parse(Run("-i 0 --query-gpu=name,uuid,power.limit,power.min_limit,power.default_limit --format=csv,noheader,nounits"));}
 public bool CanLower(int watts){return watts>=Floor&&watts<Limit&&Limit<=Default;}
 public void Write(int watts){
  var before=Query();
  if(before.Id!=Id||before.Limit!=Limit||watts<before.Floor||watts>before.Default)throw new InvalidOperationException("GPU state changed");
  Run("-i "+Id+" -pl "+watts.ToString(CultureInfo.InvariantCulture));
  var after=Query();if(after.Id!=Id||after.Limit!=watts)throw new Exception("GPU limit verification failed");
 }
}
class Reports5 {
 public static string Diff(Stats a,Stats b){
  return Stats.Compare(a,b);
 }
 public static string Html(Stats a,Stats b){
  var s=new StringBuilder("<!doctype html><meta charset=utf-8><title>Shift One 6 · A/B</title><style>body{font:18px system-ui;background:#10141d;color:#f4f5fd;margin:6vw}main{max-width:890px;margin:auto}table{width:100%;border-collapse:collapse}td,th{padding:14px;text-align:right;border-bottom:1px solid #394155}td:first-child,th:first-child{text-align:left}b,h2{color:#71e2cc}p{line-height:1.6;white-space:pre-wrap}</style><main><b>SHIFT ONE / 05</b><h1>Frame time comparison</h1><table><tr><th>Metric</th><th>A</th><th>B</th></tr>");
  Action<string,double,double> row=(n,x,y)=>s.AppendFormat(CultureInfo.InvariantCulture,"<tr><td>{0}</td><td>{1:F2}</td><td>{2:F2}</td></tr>",n,x,y);
  row("Duration · s",a.secs,b.secs);row("Average FPS",a.avg,b.avg);row("1% low FPS",a.low,b.low);row("0.1% low FPS",a.tail,b.tail);row("Over 2× 279 FPS budget (%)",a.over,b.over);row("P99 · ms",a.p99,b.p99);
  s.Append("</table><p>"+WebUtility.HtmlEncode(Diff(a,b))+"</p><h2>A</h2><p>"+WebUtility.HtmlEncode(a.report)+"</p><h2>B</h2><p>"+WebUtility.HtmlEncode(b.report)+"</p></main>");return s.ToString();
 }
 public static Version Tag(string value){
  var m=Regex.Match(value,@"^v?(\d{1,4}\.\d{1,4}\.\d{1,4})$");if(!m.Success)throw new InvalidDataException("Release tag");return new Version(m.Groups[1].Value);
 }
 public static string LogFile{get{return Path.Combine(Pref.Dir,"errors5.log");}}
 public static void Log(Exception ex){
  try{Directory.CreateDirectory(Pref.Dir);if(File.Exists(LogFile)&&new FileInfo(LogFile).Length>128000)File.Delete(LogFile);
   File.AppendAllText(LogFile,DateTime.Now.ToString("s")+"   "+ex.GetBaseException().GetType().Name+"   0x"+ex.GetBaseException().HResult.ToString("X8")+Environment.NewLine);
  }catch{}
 }
}
partial class Hub {
 const string releases5="https://github.com/Eliek4real/ShiftOne/releases/latest";
 string current5="";Stats runA,runB;string nameA,nameB;
 string cpu5="…",gpu5="…",driver5="…",ram5="…",update5="";
 Device5 card5;bool changing5;int read5;
 string gpuFile=Path.Combine(Pref.Dir,"gpu5.xml");
 string[] nav5={"Dash5","Cpu5","Gaming5","Memory5","Tune5","Home","Live","Energy5","Device5","Compare5","Lab","Setup5"};
 void Labels5(){
  string[] words=L.Chinese?new[]{"总览","处理器中心","游戏中心","内存调校","游戏与调校","电源模式","实时监测","能耗历史","显卡与诊断","性能对比","测试工具","设置"}:new[]{"Overview","CPU Center","Gaming","Memory Lab","Tuning Center","Power modes","Live monitor","Energy","GPU health","Compare","Test lab","Settings"};
  for(int i=0;i<nav5.Length;i++)Btn(nav5[i]).Content=words[i];
  Txt("Group5",Tx("WORKSPACE","工作区"));Txt("Footer5",Tx("LOCAL  /  WINDOWS","本地  /  WINDOWS"));
 }
 void Focus5(string id){
  current5=id;
  foreach(var k in nav5)Btn(k).Background=id==k?Tone("#AB2143"):Brushes.Transparent;
  Get<ScrollViewer>("Surface5").Visibility=new[]{"Home","Live","Lab"}.Contains(id)?Visibility.Collapsed:Visibility.Visible;
  Txt("Heading5",Btn(id).Content.ToString());
 }
 StackPanel board5{get{return Get<StackPanel>("Body5");}}
 TextBlock Text5(Panel p,string s,double size=14,string color="#BECADD"){
  var t=new TextBlock{Text=s,Foreground=Tone(color),FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,5),FontWeight=size>=19?FontWeights.SemiBold:FontWeights.Normal};p.Children.Add(t);return t;
 }
 StackPanel Card5(Panel host,string title,double width=0){
  var p=new StackPanel();var border=new Border{Child=p,CornerRadius=new CornerRadius(12),Padding=new Thickness(18,12,18,14),Background=Tone("#192331"),Margin=new Thickness(0,0,10,10)};
  if(width>0)border.Width=width;host.Children.Add(border);Text5(p,title,13,"#81DCCB");return p;
 }
 WrapPanel Row5(Panel host){var p=new WrapPanel();host.Children.Add(p);return p;}
 Button Action5(Panel p,string title,Action action){
  var b=new Button{Content=title,Padding=new Thickness(14,0,14,0),Height=35,Margin=new Thickness(0,6,8,2),Background=Tone("#293B50")};p.Children.Add(b);
  b.Click+=(a,e)=>{try{action();}catch(Exception ex){Error(ex);}};return b;
 }
 void Open5(string id){
  if(id!=current5)Get<ScrollViewer>("Surface5").ScrollToTop();
  Reset();foreach(string k in new[]{"Profiles","Monitor","Tests"})Get<Grid>(k).Visibility=Visibility.Collapsed;
  Focus5(id);board5.Children.Clear();
  Txt("Note",Tx("Shift One 6   /   Changes stay local. Review device limits before adjusting power.","Shift One 6   /   配置保存在本机。调整功耗前请核对设备限制。"));
  if(id=="Memory5")MemoryPage();if(id=="Tune5")Tune51();if(id=="Cpu5")Cpu52();if(id=="Gaming5")Gaming52();if(id=="Dash5")Overview5();if(id=="Energy5")Energy5();if(id=="Device5")Health5();if(id=="Compare5")Compare5();if(id=="Setup5")Settings5();
 }
 void Overview5(){
  var row=Row5(board5);
  var left=Card5(row,Tx("PROCESSOR","处理器"),307);Text5(left,cpu5.Replace(" 16-Core Processor","").Replace(" 12-Core Processor",""),16,"#FFFFFF");Text5(left,Environment.ProcessorCount+Tx(" logical processors"," 个逻辑处理器"));
  var mid=Card5(row,Tx("GRAPHICS","显卡"),307);Text5(mid,gpu5,16,"#FFFFFF");Text5(mid,driver5);
  var right=Card5(row,Tx("SYSTEM","系统"),307);Text5(right,ram5,16,"#FFFFFF");Text5(right,System.Windows.Forms.Screen.AllScreens.Length+Tx(" display(s)"," 台显示器"));
  var card=Card5(board5,Tx("LIVE POWER    /    LAST 60 SECONDS","实时功耗    /    最近 60 秒"));
  trend5=new Canvas{Height=107,Width=900,HorizontalAlignment=HorizontalAlignment.Left,ClipToBounds=true};card.Children.Add(trend5);
  legend5=Text5(card,"");Plot5();
  var auto=Card5(board5,"AUTOSHIFT");
  autoLabel5=Text5(auto,"",16,"#FFFFFF");AutoLabel5();
  var tools=Row5(auto);Action5(tools,Tx("Manage rules","管理规则"),Panel4);Action5(tools,Tx("GPU diagnosis","显卡诊断"),()=>Open5("Device5"));Action5(tools,Tx("Compare captures","对比采集结果"),()=>Open5("Compare5"));
 }
 Canvas trend5;TextBlock legend5,autoLabel5;
 void AutoLabel5(){if(autoLabel5!=null)autoLabel5.Text=pending?Tx("Review interrupted session","请处理中断记录"):!prefs.enabled?Tx("Off   ·   Select an app and preset to start.","已关闭   ·   添加程序并选择预设后启用。"):(state==""?Tx("Waiting","等待匹配"):state)+"   /   "+prefs.rules.Count(q=>q.On)+Tx(" enabled"," 条启用规则");}
 void Plot5(){
  if(trend5==null||current5!="Dash5")return;trend5.Children.Clear();var samples=history.Where(x=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency-x.at<=60).ToArray();
  double high=Math.Max(50,Math.Ceiling(samples.Select(r=>Math.Max(r.wall??0,Math.Max(r.package??0,r.gpu??0))).DefaultIfEmpty(0).Max()/50)*50);
  for(int y=3;y<=103;y+=25)trend5.Children.Add(new System.Windows.Shapes.Line{X1=0,X2=900,Y1=y,Y2=y,Stroke=Tone("#304052")});
  legend5.Text=Tx("Waiting for sensors","等待传感器");if(samples.Length==0)return;
  var end=samples.Last();
  Action<Func<Cooling.Reading,double?>,string> draw=(get,color)=>{
   Point? prev=null;double last=0;var brush=Tone(color);
   foreach(var r in samples){var value=get(r);if(!value.HasValue){prev=null;continue;}var pos=new Point(899-(end.at-r.at)*14.96,103-100*value.Value/high);
    if(prev.HasValue&&r.at-last<=poll.Interval.TotalSeconds*2.5)trend5.Children.Add(new System.Windows.Shapes.Line{X1=prev.Value.X,Y1=prev.Value.Y,X2=pos.X,Y2=pos.Y,Stroke=brush,StrokeThickness=2});
    prev=pos;last=r.at;
   }
  };
  draw(r=>r.gpu,"#FF6382");draw(r=>r.package,"#6CDECB");draw(r=>r.wall,"#F9C576");
  legend5.Inlines.Clear();
  Action<string,string> tag=(s,c)=>legend5.Inlines.Add(new System.Windows.Documents.Run(s+"          "){Foreground=Tone(c)});
  tag("GPU  "+Watts(end.gpu),"#FF6382");tag("CPU  "+Watts(end.package),"#6CDECB");tag(Tx("Wall  ","整机  ")+Watts(end.wall),"#F9C576");tag("0 – "+high+" W","#B5C5DD");
 }
 void Energy5(){
  var row=Row5(board5);string today=DateTime.Now.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
  foreach(int span in new[]{1,7,30}){
   string start=DateTime.Today.AddDays(1-span).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
   var data=ledger.days.Where(x=>string.CompareOrdinal(x.Key,start)>=0&&string.CompareOrdinal(x.Key,today)<=0).Select(x=>x.Value).ToArray();
   var p=Card5(row,span==1?Tx("TODAY","今天"):span+Tx(" DAYS"," 天"),307);
   double wall=data.Sum(x=>x[0]),hours=data.Sum(x=>x[2])/3600;
   Text5(p,hours>0?wall.ToString("F3")+" kWh":"— kWh",23,"#FFFFFF");
   Text5(p,Tx("Wall coverage  ","整机覆盖  ")+hours.ToString("F2")+" h     "+(hours>0&&prefs.rate>0?"$"+(wall*prefs.rate).ToString("F2"):"—"));
   Text5(p,"CPU + GPU   "+(data.Sum(x=>x[3])>0?data.Sum(x=>x[1]).ToString("F3")+" kWh":"—"));
  }
  var card=Card5(board5,Tx("DAILY HISTORY    /    WALL METER","每日能耗    /    插座读数"));
  var bar=Row5(card);Action5(bar,Tx("Recording, tariff & CSV","记录、电价与 CSV"),()=>{Panel4();Open5("Energy5");});Action5(bar,Tx("Refresh","刷新"),()=>Open5("Energy5"));
  Text5(card,Tx("Only recorded intervals count. A wall meter is required for whole-system cost.","仅统计有效采样区间。整机电费需要插座功率计数据。"));
  double max=Math.Max(.00001,ledger.days.Values.Select(x=>x[0]).DefaultIfEmpty(0).Max());
  foreach(var kv in ledger.days.Reverse()){
   var r=Row5(card);Text5(r,kv.Key).Width=130;
   r.Children.Add(new ProgressBar{Value=kv.Value[0],Maximum=max,Width=510,Height=9,Foreground=Tone("#63D3C3"),Background=Tone("#2C384D"),BorderThickness=new Thickness(0)});
   Text5(r,"     "+(kv.Value[2]>0?kv.Value[0].ToString("F4")+" kWh":"—")+"   /   "+(kv.Value[2]/3600).ToString("F2")+" h");
  }
 }


 void Health5(){Action5(Row5(board5),Tx("NVIDIA settings","NVIDIA 设置推荐"),()=>Tab6(1));Doctor52();
  var p=Card5(board5,Tx("POWER DIAGNOSIS    /    CURRENT SAMPLE WINDOW","功耗诊断    /    当前采样窗口"));
  var data=history.Where(x=>x.gpu.HasValue&&Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency-x.at<=60).ToArray();
  Text5(p,data.Length==0?Tx("GPU data unavailable","未取得 GPU 数据"):string.Format(Tx("GPU   {0:F1} W mean    /    {1:F1} W peak    /    {2} samples","GPU   平均 {0:F1} W    /    峰值 {1:F1} W    /    {2} 个样本"),data.Average(x=>x.gpu.Value),data.Max(x=>x.gpu.Value),data.Length),19,"#FFFFFF");
  if(data.Length>0)Text5(p,data.Last().extra+"    ·    "+data.Last().temp);
  Text5(p,data.Length<5?Tx("Collect at least five samples, then refresh.","至少采集五次后刷新。"):data.Average(x=>x.gpu.Value)>70?Tx("Above the 70 W reference. If idle, close video apps and test one display at a lower refresh rate. Compare again under the same load.","超过 70 W 参考值。若此时处于空闲，可关闭视频应用，再用单屏低刷新率进行同负载对照。"):Tx("GPU mean within 70 W. This says nothing about total wall power.","GPU 平均值在 70 W 内，不能据此判断整机功耗。"));
  var tools=Row5(p);Action5(tools,Tx("Refresh readings","重新检测"),()=>{Open5("Device5");Detect5();});Action5(tools,Tx("Display settings","显示设置"),()=>Process.Start("ms-settings:display"));
  var card=Card5(board5,Tx("NVIDIA GPU 0    /    TEMPORARY POWER LIMIT","NVIDIA 显卡 0    /    临时功耗上限"));
  var d=card5;
  if(d==null){Text5(card,Tx("Waiting for a compatible NVIDIA driver or unsupported power controls.","等待兼容的 NVIDIA 驱动响应，或设备不支持调节。"));return;}
  Text5(card,d.Name+"    ·    "+d.Limit+" W",20,"#FFFFFF");
  Text5(card,Tx("Minimum / default   ","最低值 / 默认值   ")+d.Floor+" / "+d.Default+Tx(" W. Only reductions are allowed. Normal exit attempts to restore the prior limit."," W。只允许下调，正常退出时尝试恢复原上限。"));
  var controls=Row5(card);
  if(File.Exists(gpuFile)){
   Text5(card,Tx("Saved GPU session. Restore only if the recorded limit still matches.","检测到显卡调整记录。仅当当前上限与记录匹配时恢复。"));
   Action5(controls,Tx("Restore limit","恢复上限"),()=>{RestoreGpu5();Open5("Device5");});
   Action5(controls,Tx("Keep current & clear record","保留现值并清除记录"),()=>{if(MessageBox.Show(Tx("Keep current limit and forget the original?","保留当前上限并放弃原值记录？"),"Shift One",MessageBoxButton.YesNo)==MessageBoxResult.Yes){File.Delete(gpuFile);ownGpu=false;Open5("Device5");}});
  }else{
   var box=new TextBox{Text=d.Limit.ToString(),Width=90,Height=32,Margin=new Thickness(0,6,8,0),VerticalContentAlignment=VerticalAlignment.Center};controls.Children.Add(box);
   Action5(controls,Tx("Apply lower limit (W)","下调上限 (W)"),()=>{
    int v;if(busy||changing5||!int.TryParse(box.Text,out v)||!d.CanLower(v))throw new Exception(Tx("Check the range and stop any test first.","请核对范围并先结束测试。"));
    if(MessageBox.Show(d.Name+"\n"+d.Limit+" W → "+v+" W\n"+Tx("This may reduce performance. Apply now?","可能降低性能。确认应用？"),"Shift One",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
    if(busy||File.Exists(gpuFile))return;
    changing5=true;try{
     Pref.Put(gpuFile,new XElement("limit",new XAttribute("id",d.Id),new XAttribute("old",d.Limit),new XAttribute("new",v)));
     d.Write(v);ownGpu=true;card5=Device5.Query();
    }finally{changing5=false;Open5("Device5");}
   });
  }
 }
 bool ownGpu;
 void RestoreGpu5(){
  if(busy)throw new InvalidOperationException("Test active");
  var x=Pref.Read(gpuFile);var d=Device5.Query();int target=(int)x.Attribute("old"),expected=(int)x.Attribute("new");
  if((string)x.Attribute("id")!=d.Id||target<=expected||target>d.Default||expected<d.Floor||(d.Limit!=target&&d.Limit!=expected))throw new Exception(Tx("Limit changed externally. Left unchanged.","检测到外部更改，已保留当前值。"));
  if(d.Limit==expected)d.Write(target);
  ownGpu=false;File.Delete(gpuFile);card5=Device5.Query();
 }
 void Compare5(){
  var row=Row5(board5);
  for(int i=0;i<2;i++){
   bool first=i==0;var st=first?runA:runB;
   var p=Card5(row,first?"A   /   BASELINE":"B   /   COMPARISON",462);
   Text5(p,(first?nameA:nameB)??Tx("Select a PresentMon CSV","选择 PresentMon CSV"),16,"#FFFFFF");
   Text5(p,st==null?"— FPS":st.avg.ToString("F1")+" FPS    /    "+st.secs.ToString("F1")+" s",22,"#FFFFFF");
   Text5(p,st==null?"1% Low   —     P99   —":"1% Low   "+st.low.ToString("F1")+" FPS      P99   "+st.p99.ToString("F2")+" ms");
   if(st!=null)Text5(p,st.Detail());Action5(p,Tx("Import CSV ","导入 CSV ")+(first?"A":"B"),()=>{var f=new Microsoft.Win32.OpenFileDialog{Filter="PresentMon|*.csv"};if(f.ShowDialog(w)!=true)return;
    if(new FileInfo(f.FileName).Length>64000000)throw new Exception("CSV > 64 MB");
    var stat=Stats.Analyze(f.FileName);if(first){runA=stat;nameA=f.SafeFileName;}else{runB=stat;nameB=f.SafeFileName;}Open5("Compare5");});
  }
  var result=Card5(board5,Tx("RESULTS    /    B VS A","对比结果    /    B 相对 A"));
  Text5(result,runA!=null&&runB!=null?Reports5.Diff(runA,runB):Tx("Use two 55–65 second captures of the same scene. Change one setting between runs. Capture Apex in Test lab or import existing PresentMon files.","使用两份同场景 55–65 秒采集，每次仅改一项设置。可在测试工具中采集 Apex，或导入已有的 PresentMon 文件。"),15,"#FFFFFF");
  var tools=Row5(result);Action5(tools,Tx("Test lab","测试工具"),()=>Page(true));
  Action5(tools,Tx("Export HTML report","导出 HTML 报告"),()=>{var f=new Microsoft.Win32.SaveFileDialog{Filter="HTML|*.html",FileName="ShiftOne-AB.html"};if(f.ShowDialog(w)==true)File.WriteAllText(f.FileName,Reports5.Html(runA,runB),Encoding.UTF8);}).IsEnabled=runA!=null&&runB!=null;
 }
 void Settings5(){Safety51(board5);
  var p=Card5(board5,Tx("PREFERENCES","偏好设置"));var row=Row5(p);
  Action5(row,L.Chinese?"English":"简体中文",()=>{if(!busy)ChangeLanguage(true);});
  Action5(row,Tx("Start at sign-in","开机自启"),()=>{bool active=LoginTask.Active();if(MessageBox.Show(active?Tx("Disable sign-in launch?","关闭开机自启？"):Tx("Launch elevated in tray at sign-in?","登录后以管理员权限启动至托盘？"),"Shift One",MessageBoxButton.YesNo)==MessageBoxResult.Yes){bool now=LoginTask.Toggle();Txt("Note",now?Tx("Enabled","已启用"):Tx("Disabled","已关闭"));}});
  Action5(row,Tx("Rules & hotkey","规则与快捷键"),Panel4);
  var version=Card5(board5,"SHIFT ONE   /   6.1.1");
  Text5(version,update5==""?Tx("Check GitHub for the latest stable release. Nothing is installed automatically.","手动查询 GitHub 最新稳定版，不会自动安装。"):update5);
  var actions=Row5(version);Action5(actions,Tx("Check for updates","检查更新"),Check5);Action5(actions,Tx("View releases","所有版本"),()=>Process.Start("https://github.com/Eliek4real/ShiftOne/releases"));
  var logs=Card5(board5,Tx("LOCAL ERRORS","本地错误记录"));
  Text5(logs,File.Exists(Reports5.LogFile)?string.Join("\n",File.ReadLines(Reports5.LogFile).Reverse().Take(4)):Tx("No recorded errors.","暂无错误记录。"));
  Action5(logs,Tx("Clear log","清空记录"),()=>{if(File.Exists(Reports5.LogFile))File.Delete(Reports5.LogFile);Open5("Setup5");});
 }
 async void Check5(){
  update5=Tx("Checking…","正在检查…");Open5("Setup5");
  try{
   var v=await Task.Run(()=>{
    var req=(HttpWebRequest)WebRequest.Create(releases5);req.AllowAutoRedirect=false;req.Timeout=8000;req.UserAgent="ShiftOne/6.1.1";
    using(var r=(HttpWebResponse)req.GetResponse())return Reports5.Tag((r.Headers["Location"]??"").Split('/').Last());
   });
   update5=Tx("Latest stable release   ","最新稳定版   ")+v+(v>new Version(6,1,1)?Tx("   ·   Upgrade available","   ·   有稳定版可升级"):Tx("   ·   Up to date","   ·   已是最新版本"));
  }catch(Exception ex){Reports5.Log(ex);update5=Tx("Could not check. Open releases to verify.","检查失败，请打开版本页核对。");}
  if(!ending&&current5=="Setup5")Open5("Setup5");
 }
 async void Detect5(){
  int sequence=++read5;
  string cpu="—",gpu="—",driver="—",ram="—";Device5 d=null;
  await Task.Run(()=>{
   try{
    using(var q=new ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))using(var results=q.Get())foreach(ManagementObject x in results){cpu=x["Name"].ToString().Trim();break;}
    using(var q=new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))using(var results=q.Get())foreach(ManagementObject x in results)ram=(Convert.ToDouble(x["TotalPhysicalMemory"])/1073741824).ToString("F1")+" GB RAM";
    using(var q=new ManagementObjectSearcher("SELECT Name,DriverVersion FROM Win32_VideoController"))using(var results=q.Get())foreach(ManagementObject x in results){gpu=x["Name"].ToString();driver="Driver   "+x["DriverVersion"];if(gpu.Contains("NVIDIA"))break;}
   }catch(Exception ex){Reports5.Log(ex);}
   try{if(cpu=="—")cpu=(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString","—")??"—").ToString().Trim();}catch{}
   if(ram=="—")ram=Cooling.RamTotal5();
   try{d=Device5.Query();gpu=d.Name;if(driver=="—")driver=Tx("Power limit   ","功耗上限   ")+d.Limit+" W";}catch{}
  });
  if(ending||sequence!=read5)return;
  cpu5=cpu;gpu5=gpu;driver5=driver;ram5=ram;card5=d;
  if(gpu5=="—"&&adapters52.Length>0)gpu5=adapters52[0];if(cpu5.IndexOf("Intel",StringComparison.OrdinalIgnoreCase)>=0){Btn("ccd").IsEnabled=false;Btn("ccd").ToolTip=Tx("AMD dual CCD only","仅适用于 AMD 双 CCD");}if(current5=="Dash5"||current5=="Device5")Open5(current5);
 }
 void Start5(){Init52();
  Labels5();
  foreach(var item in nav5.Where(k=>k.EndsWith("5"))){string key=item;Btn(key).Click+=(a,e)=>{try{Open5(key);}catch(Exception ex){Error(ex);}};}
  w.Loaded+=(a,e)=>Detect5();
  w.Closing+=(a,e)=>{if(!e.Cancel&&ownGpu)try{RestoreGpu5();}catch(Exception ex){Error(ex);}};
  if(!Modes.Interrupted())Open5("Dash5");
 }
}


public partial class Cooling {
 internal static string RamTotal5(){var mem=new ulong[8];mem[0]=64;return GlobalMemoryStatusEx(mem)?(mem[1]/1073741824.0).ToString("F1")+" GB RAM":"—";}
}
