using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Linq;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;
using Forms=System.Windows.Forms;

class Route {
 public string File,Mode;
 public bool On=true;
 public override string ToString(){return (On?"●   ":"○   ")+Path.GetFileName(File)+"     →     "+L.T(Modes.Title(Mode))+"       ·       "+File;}
}
class Pref {
 public List<Route> rules=new List<Route>();
 public bool enabled,keys,meter;
 public int idle;
 public double rate;
 public static string Dir{get{return Path.Combine(Modes.Root,"ShiftOne");}}
 public static string Config{get{return Path.Combine(Dir,"auto4.xml");}}
 public static void Put(string file,XElement x){
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  string tmp=file+"."+Guid.NewGuid().ToString("N");
  try{x.Save(tmp);if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static XElement Read(string f){
  using(var r=XmlReader.Create(f,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=512000}))return XElement.Load(r);
 }
 public static string Full(string f){
  if(string.IsNullOrEmpty(f)||f.Length<7||f[1]!=':'||f[2]!='\\'||!f.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||f.IndexOf(':',2)>=0)throw new InvalidDataException("Select a local EXE.");
  return Path.GetFullPath(f);
 }
 public static Pref Load(string f){
  var x=Read(f);if(x.Name!="ShiftOne4")throw new InvalidDataException("Invalid ShiftOne 4 profile");
  var p=new Pref{enabled=(bool)x.Attribute("enabled"),keys=(bool)x.Attribute("keys"),meter=(bool)x.Attribute("meter"),idle=(int)x.Attribute("idle"),rate=(double)x.Attribute("rate")};
  if(p.idle<0||p.idle>240||!(p.rate>=0&&p.rate<=10000))throw new InvalidDataException();
  foreach(var a in x.Elements("rule")){
   string file=Full((string)a.Attribute("file")),mode=(string)a.Attribute("mode");
   if(!Modes.List.Contains(mode)||p.rules.Count>=100||p.rules.Any(v=>Same(v.File,file)))throw new InvalidDataException("Duplicate or invalid rule");
   p.rules.Add(new Route{File=file,Mode=mode,On=(bool)a.Attribute("on")});
  }return p;
 }
 public static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 public void Save(string path){
  Put(path,new XElement("ShiftOne4",new XAttribute("enabled",enabled),new XAttribute("keys",keys),new XAttribute("meter",meter),new XAttribute("idle",idle),new XAttribute("rate",rate),
  rules.Select(v=>new XElement("rule",new XAttribute("file",v.File),new XAttribute("mode",v.Mode),new XAttribute("on",v.On)))));
 }
}
class Round {
 public Guid origin,last;
 public bool hold;
 string candidate;int hits;double? gone;
 public void Clear(bool manual){origin=last=Guid.Empty;hold=manual;candidate=null;hits=0;gone=null;}
 public string Decide(string desired,Guid current,double now){
  if(origin!=Guid.Empty&&last!=current)Clear(true);
  if(desired==null){
   hits=0;candidate=null;
   if(!gone.HasValue)gone=now;
   if(now-gone.Value<5)return null;
   hold=false;return origin==Guid.Empty?null:"return";
  }
  gone=null;if(hold)return null;
  if(candidate!=desired){candidate=desired;hits=1;return null;}
  return ++hits>=2?desired:null;
 }
 public static string Pick(IEnumerable<Route> rules,HashSet<string> running,bool idle,bool ac){
  foreach(var q in rules)if(q.On&&running.Contains(q.File))return !ac&&(q.Mode=="arena"||q.Mode=="thermal")?"blocked":q.Mode;
  return idle?"quiet":null;
 }
}
class Ledger {
 public SortedDictionary<string,double[]> days=new SortedDictionary<string,double[]>();
 DateTime stamp;double? wall,sum;int ticks;
 string file=Path.Combine(Pref.Dir,"energy4.xml");
 public void Load(){if(File.Exists(file))foreach(var x in Pref.Read(file).Elements("day"))
 days[(string)x.Attribute("date")]=new[]{"wall","parts","ws","ps"}.Select(k=>(double)x.Attribute(k)).ToArray();}
 public void Reset(){stamp=DateTime.MinValue;}
 public void Add(DateTime t,double? a,double? b){
  double sec=(t-stamp).TotalSeconds;string day=t.ToLocalTime().ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
  if(sec>0&&sec<=12&&stamp.ToLocalTime().Date==t.ToLocalTime().Date){
   if(!days.ContainsKey(day))days[day]=new double[4];var v=days[day];
   if(a.HasValue&&wall.HasValue){v[0]+=(a.Value+wall.Value)*sec/7200000;v[2]+=sec;}
   if(b.HasValue&&sum.HasValue){v[1]+=(b.Value+sum.Value)*sec/7200000;v[3]+=sec;}
   while(days.Count>30)days.Remove(days.Keys.First());
  }
  stamp=t;wall=a;sum=b;
  if(++ticks>=60)Save();
 }
 public void Save(){ticks=0;Pref.Put(file,new XElement("energy",days.Select(k=>new XElement("day",new XAttribute("date",k.Key),new XAttribute("wall",k.Value[0]),new XAttribute("parts",k.Value[1]),new XAttribute("ws",k.Value[2]),new XAttribute("ps",k.Value[3])))));}
}
partial class Hub {
 static string Tx(string en,string zh){return L.Chinese?zh:en;}
 Pref prefs=new Pref();Round round=new Round();Ledger ledger=new Ledger();
 string journal=Path.Combine(Pref.Dir,"session4.xml"),state="";
 bool suspended,scanning,ending,pending;
 int revision;
 DispatcherTimer beat=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 Stopwatch clock=Stopwatch.StartNew();
 Forms.ToolStripMenuItem holdItem;
 Action updatePanel;
 static EventWaitHandle wake;
 static Mutex single;
 static bool First4(bool silent){
  bool first;
  single=new Mutex(false,@"Local\ShiftOne4_Instance",out first);
  wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\ShiftOne4_Wake");
  if(!first&&!silent)wake.Set();GC.KeepAlive(single);
  return first;
 }
 [StructLayout(LayoutKind.Sequential)]struct IdleInfo{public uint size,time;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref IdleInfo x);
 static bool Idle(int minutes){var x=new IdleInfo{size=8};return minutes>0&&GetLastInputInfo(ref x)&&unchecked((uint)Environment.TickCount-x.time)>=minutes*60000;}
 static HashSet<string> Scan(string[] paths){
  var result=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var name in paths.Select(Path.GetFileNameWithoutExtension).Distinct(StringComparer.OrdinalIgnoreCase)){
   foreach(var p in Process.GetProcessesByName(name))using(p){
    try{if(p.SessionId==session)result.Add(p.MainModule.FileName);}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   }
  }return result;
 }
 static int session=Process.GetCurrentProcess().SessionId;
 void Status4(string s){state=s;AutoLabel5();if(updatePanel!=null)updatePanel();}
 void Clear4(bool manual){round.Clear(manual);if(!pending&&File.Exists(journal))File.Delete(journal);}
 void Manual4(){revision++;if(prefs.enabled&&!pending&&!suspended){Clear4(true);Status4(Tx("Manual override","手动接管"));}}
 void Return4(){
  if(round.origin==Guid.Empty||pending)return;
  var gate=Modes.Enter();try{
   if(Power.Current()==round.last&&round.origin!=round.last){
    if(Modes.Interrupted())throw new Exception("Recover diagnostics first");
    var m=Modes.Load();string k=m.Key(round.origin);
    if(!Power.All().Any(v=>v.Id==round.origin)||(m.ids.ContainsKey(k)&&!Power.Valid(round.origin,k))||((k=="arena"||k=="thermal")&&!Power.OnAC()))throw new Exception(Tx("Original plan unavailable","原计划不可用"));
    if(Power.Current()==round.last){Power.Activate(round.origin);if(Power.Current()!=round.origin)throw new Exception("Plan verification failed");Cooling.WriteSignal(Modes.IsEco(k));}
   }
   Clear4(false);Sync();Status4(Tx("Waiting","等待匹配"));Txt("Note","AutoShift   ·   "+state);
  }finally{Modes.Leave(gate);}
 }
 void Failure4(Exception ex){
  Reports5.Log(ex);suspended=true;pending=File.Exists(journal);Status4(ex.Message);Txt("Note",state);
  if(tray!=null&&!ending)tray.ShowBalloonTip(4000,"AutoShift",state,Forms.ToolTipIcon.Warning);
 }
 void Apply4(string op,Guid current){
  var gate=Modes.Enter();try{
   if(Power.Current()!=current){Manual4();return;}
   if(op=="battery"){Battery52(current);return;}
   if(round.origin==Guid.Empty)round.origin=current;
   if(Modes.Load().Key(current)!=op){
    Pref.Put(journal,new XElement("session",new XAttribute("origin",round.origin),new XAttribute("last",current)));
    Modes.Run(op);
    current=Power.Current();
    if(Modes.Load().Key(current)!=op){Manual4();return;}
    Sync();
   }
   round.last=current;
   if(round.origin!=current)Pref.Put(journal,new XElement("session",new XAttribute("origin",round.origin),new XAttribute("last",current)));
   Status4("AutoShift   ·   "+L.T(Modes.Title(op)));Txt("Note",state);
  }finally{Modes.Leave(gate);}
 }
 bool Blocked4(){return ending||busy||pending||suspended||!prefs.enabled||Hertz.Active;}
 string applied;
 async void Tick4(){
  if(scanning||Blocked4())return;scanning=true;
  try{
   int rev=revision;
   string[] paths=prefs.rules.Where(q=>q.On).Select(q=>q.File).ToArray();
   var running=await Task.Run(()=>Scan(paths));
   if(rev!=revision||Blocked4()||Modes.Interrupted())return;
   bool ac=Power.OnAC();
   string mode=Round.Pick(prefs.rules,running,Idle(prefs.idle),ac);
   mode=Priority52(mode,battery52,Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline);
   Guid id=Power.Current();
   if(round.origin!=Guid.Empty&&round.last!=id){Manual4();}
   if(mode!="battery"&&!ac&&(applied=="thermal"||applied=="arena")&&round.origin!=Guid.Empty){Return4();applied=null;}
   if(mode=="blocked"&&!round.hold){Status4(Tx("AC power required","需要接通电源"));return;}
   bool held=round.hold;
   var op=round.Decide(mode,id,clock.Elapsed.TotalSeconds);
   if((held&&!round.hold)||(mode==null&&round.origin==Guid.Empty&&!round.hold&&state==Tx("AC power required","需要接通电源")))Status4(Tx("Waiting","等待匹配"));
   if(op=="return"){Return4();applied=null;}
   else if(op!=null&&(round.origin==Guid.Empty||op!=applied)){Apply4(op,id);applied=op;}
  }catch(Exception ex){Failure4(ex);}finally{scanning=false;}
 }


 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint vk);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 IntPtr hwnd;bool registered;
 void Keys4(){
  if(registered&&!prefs.keys){UnregisterHotKey(hwnd,404);registered=false;}
  if(prefs.keys&&!registered){
   registered=RegisterHotKey(hwnd,404,0x4003,0x79);
   if(!registered){prefs.keys=false;MessageBox.Show(Tx("Ctrl+Alt+F10 is unavailable.","快捷键已被占用。"),"Shift One");}
  }
 }
 IntPtr Hook4(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
  if(msg==0x312&&wp.ToInt32()==404){handled=true;Pause4();}
  return IntPtr.Zero;
 }
 void Pause4(){
  if(!prefs.enabled||pending||busy||ending)return;
  try{revision++;Clear4(false);suspended=!suspended;Status4(suspended?Tx("Paused · current plan retained","暂停中 · 保留当前计划"):Tx("Waiting","等待匹配"));}
  catch(Exception ex){Failure4(ex);}
 }
 void Resolve4(){
  if(!pending||busy)return;
  try{
   var saved=Pref.Read(journal);Guid origin=Guid.Parse((string)saved.Attribute("origin"));
   Guid current=Power.Current();
   var answer=MessageBox.Show(Tx("Return to the plan from the interrupted session? No keeps your current plan.","回到中断前的电源计划？选择“否”保留当前计划。")+"\n"+origin,"AutoShift",MessageBoxButton.YesNoCancel);
   if(answer==MessageBoxResult.Cancel)return;
   if(current!=Power.Current())throw new Exception("Plan changed");
   pending=false;
   if(answer==MessageBoxResult.Yes){round.origin=origin;round.last=current;Return4();}
   else Clear4(true);
   suspended=false;Status4(Tx("Session reviewed","已处理中断记录"));
  }catch(Exception ex){Failure4(ex);}
 }
 void Start4(){
  hwnd=new WindowInteropHelper(w).EnsureHandle();HwndSource.FromHwnd(hwnd).AddHook(Hook4);
  holdItem=new Forms.ToolStripMenuItem();
  menu.Items.Insert(8,new Forms.ToolStripMenuItem("AutoShift",null,(a,e)=>{Show();Panel4();}));
  menu.Items.Insert(9,holdItem);holdItem.Click+=(a,e)=>Pause4();
  menu.Opening+=(a,e)=>{holdItem.Enabled=prefs.enabled&&!pending&&!busy;holdItem.Text=suspended?Tx("Resume AutoShift","继续自动切换"):Tx("Pause AutoShift","暂停自动切换");};
  Btn("Auto4").Click+=(a,e)=>Panel4();
  pending=File.Exists(journal);
  try{if(File.Exists(Pref.Config))prefs=Pref.Load(Pref.Config);Keys4();ledger.Load();}
  catch(Exception ex){Failure4(ex);}
  AutoLabel5();if(pending){Status4(Tx("Review interrupted session in AutoShift","请在 AutoShift 处理中断记录"));tray.ShowBalloonTip(4000,"AutoShift",state,Forms.ToolTipIcon.Warning);}
  beat.Tick+=(a,e)=>{if(wake!=null&&wake.WaitOne(0)){if(panel!=null)panel.Activate();else Show();}Tick4();if((prefs.meter||GameRecording)&&!w.IsVisible&&!paused&&clock.Elapsed.TotalSeconds>=nextSample){Poll();}};
  beat.Start();
  w.Closing+=(a,e)=>{
   if(e.Cancel)return;
   ending=true;beat.Stop();EndGame(false);
   try{Return4();if(prefs.meter)ledger.Save();}catch(Exception ex){MessageBox.Show(ex.Message,"Shift One");}
   if(registered)UnregisterHotKey(hwnd,404);
  };
 }
 double nextSample;
 void Record4(Cooling.Reading r){
  if(!prefs.meter||ending)return;
  try{ledger.Add(DateTime.UtcNow,r.wall,r.Sum);}
  catch(Exception ex){prefs.meter=false;Status4(ex.Message);}
 }

#if PREVIEW
 bool previewPanel;
#endif
 Window panel;
 void Panel4(){
  if(panel!=null){panel.Activate();return;}
  var win=new Window{Title="Shift One 5.0   /   AutoShift",Owner=w,Width=Math.Min(875,SystemParameters.WorkArea.Width),Height=Math.Min(682,SystemParameters.WorkArea.Height),WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Tone("#101924"),Foreground=Brushes.White,FontFamily=w.FontFamily};
  panel=win;
  var stack=new StackPanel{Margin=new Thickness(24,16,24,18)};
  win.Content=new ScrollViewer{Background=win.Background,Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  Func<string,int,TextBlock> label=(s,z)=>{var t=new TextBlock{Text=s,FontSize=z,Foreground=Tone(z>15?"#EFF6FF":"#A9C1D8"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,6)};stack.Children.Add(t);return t;};
  Func<WrapPanel> row=()=>{var b=new WrapPanel();stack.Children.Add(b);return b;};
  Func<Panel,string,Action,Button> btn=(box,text,act)=>{
   var b=new Button{Content=text,Style=(Style)w.FindResource(typeof(Button)),Margin=new Thickness(0,3,7,3),Height=32,Padding=new Thickness(12,0,12,0)};
   b.Click+=(a,e)=>{try{act();}catch(Exception ex){MessageBox.Show(win,ex.Message,"Shift One");}};box.Children.Add(b);return b;};
  Func<Panel,string,bool,CheckBox> cb=(box,text,val)=>{var c=new CheckBox{Content=text,IsChecked=val,FontSize=14,Foreground=Brushes.White,Margin=new Thickness(0,7,22,7)};box.Children.Add(c);return c;};
  label("AutoShift",24);
  var status=label("",14);status.Foreground=Tone("#76DFCB");
  var top=row();
  var on=cb(top,Tx("Enable rules","启用规则"),prefs.enabled);
  var keys=cb(top,Tx("Ctrl+Alt+F10 to pause / resume","Ctrl+Alt+F10 暂停或继续"),prefs.keys);
  var pause=btn(top,"",Pause4);
  var recover=btn(top,Tx("Review session","处理中断记录"),Resolve4);
  label(Tx("App rules   /   Highest priority first","程序规则   /   上方优先"),17);
  var list=new ListBox{Height=118,Background=Tone("#1C2A3A"),Foreground=Brushes.White,BorderBrush=Tone("#384B60"),FontSize=14,Padding=new Thickness(4)};
  stack.Children.Add(list);
  var edit=row();string selected=null;
  var mode=new ComboBox{Width=200,Height=31,Margin=new Thickness(0,3,8,3),ItemsSource=Modes.List.Select(k=>L.T(Modes.Title(k))).ToArray(),SelectedIndex=2};
  edit.Children.Add(mode);
  var rules=prefs.rules.Select(q=>new Route{File=q.File,On=q.On,Mode=q.Mode}).ToList();
  Action<int> refresh=i=>{list.ItemsSource=null;list.ItemsSource=rules;list.SelectedIndex=Math.Min(i,rules.Count-1);if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);};
  list.SelectionChanged+=(a,e)=>{var q=list.SelectedItem as Route;if(q!=null)mode.SelectedIndex=Array.IndexOf(Modes.List,q.Mode);};
  refresh(0);
  Func<Route> pick=()=>{if(list.SelectedItem==null)throw new Exception(Tx("Select a rule.","请选择规则。"));return (Route)list.SelectedItem;};
  btn(edit,Tx("+ Add EXE","+ 添加程序"),()=>{
   var f=new Microsoft.Win32.OpenFileDialog{Filter="Program|*.exe"};if(f.ShowDialog(win)!=true)return;
   selected=Pref.Full(f.FileName);
   if(rules.Count>=100||rules.Any(q=>Pref.Same(q.File,selected)))throw new Exception(Tx("Duplicate path or 100-rule limit.","路径重复或已达 100 条上限。"));
   rules.Add(new Route{File=selected,Mode=Modes.List[mode.SelectedIndex]});refresh(rules.Count-1);
  });
  btn(edit,Tx("Set mode","指定模式"),()=>{pick().Mode=Modes.List[mode.SelectedIndex];refresh(list.SelectedIndex);});
  btn(edit,Tx("On / Off","启用 / 停用"),()=>{var q=pick();q.On=!q.On;refresh(list.SelectedIndex);});
  Action<int> move=delta=>{var q=pick();int i=list.SelectedIndex+delta;if(i>=0&&i<rules.Count){rules.Remove(q);rules.Insert(i,q);refresh(i);}};
  btn(edit,"↑",()=>move(-1));btn(edit,"↓",()=>move(1));btn(edit,Tx("Remove","移除"),()=>{int i=list.SelectedIndex;rules.Remove(pick());refresh(i);});
  var opts=row();
  var idle=new TextBox{Width=48,Height=26,Text=prefs.idle.ToString(),Margin=new Thickness(0,5,7,5)};
  opts.Children.Add(idle);opts.Children.Add(new TextBlock{Text=Tx("min to Quiet office when unmatched (0 = off)","分钟无操作时转入安静办公（无匹配时，0 关闭）"),Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,12,0)});
  btn(opts,Tx("Preview","预览匹配"),()=>{
   var hit=Round.Pick(rules,Scan(rules.Where(q=>q.On).Select(q=>q.File).ToArray()),false,Power.OnAC());
   MessageBox.Show(win,hit==null?Tx("No matching app","没有匹配的程序"):hit=="blocked"?Tx("AC required","需要接电"):L.T(Modes.Title(hit)),"AutoShift");
  });
  label(Tx("Energy history   /   Local samples only","能耗历史   /   仅统计本地有效样本"),17);
  var cost=row();var met=cb(cost,Tx("Record energy","记录能耗"),prefs.meter);
  cost.Children.Add(new TextBlock{Text=Tx("USD / kWh  ","美元 / 度  "),Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center});
  var price=new TextBox{Width=74,Height=26,Text=prefs.rate.ToString(),Margin=new Thickness(0,4,12,4)};cost.Children.Add(price);
  var summary=new TextBox{IsReadOnly=true,Height=87,FontSize=13,Padding=new Thickness(6),Background=Tone("#192738"),Foreground=Tone("#C5E4F3"),BorderThickness=new Thickness(0),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
  stack.Children.Add(summary);
  Func<double> rate=()=>{double v;if(!double.TryParse(price.Text,NumberStyles.Float,CultureInfo.CurrentCulture,out v)||!(v>=0&&v<=10000))throw new Exception("USD/kWh: 0–10000");return v;};
  Func<string> csv=()=>{
   double r=rate();
   return "Date,Wall_kWh,CPU_GPU_kWh,Wall_hours,Parts_hours,Wall_USD\r\n"+string.Join("\r\n",ledger.days.Reverse().Select(k=>{var d=k.Value;return k.Key+","+string.Join(",",new[]{d[2]>0?d[0]:-1,d[3]>0?d[1]:-1,d[2]/3600,d[3]/3600,r>0&&d[2]>0?r*d[0]:-1}.Select(v=>v<0?"":v.ToString("F5",CultureInfo.InvariantCulture)));}));
  };
  Action report=()=>{summary.Text=ledger.days.Count==0?Tx("No recorded intervals. Enable recording and save. Cost requires a wall meter.","暂无记录。启用并保存后开始采样，电费仅按插座读数计算。"):string.Join("\r\n",ledger.days.Reverse().Select(pair=>{var d=pair.Value;return pair.Key+"     "+Tx("Wall ","整机 ")+(d[2]>0?d[0].ToString("F4")+" kWh ("+(d[2]/3600).ToString("F2")+" h)":"—")+"      CPU + GPU  "+(d[3]>0?d[1].ToString("F4")+" kWh":"—")+"       "+(d[2]>0&&rate()>0?"$"+(d[0]*rate()).ToString("F3"):"");}));};
  report();btn(cost,Tx("Refresh","刷新"),report);
  btn(cost,Tx("Export CSV","导出 CSV"),()=>{var f=new Microsoft.Win32.SaveFileDialog{Filter="CSV|*.csv",FileName="ShiftOne-Energy.csv"};if(f.ShowDialog(win)==true)File.WriteAllText(f.FileName,csv());});
  label(Tx("30 sampled days • Missing sensors stay blank. Imported automation starts disabled.","保留最近 30 个采样日。缺失读数留空。导入后自动规则默认关闭。"),12);
  var bottom=row();
  Func<Pref> collect=()=>{int m;if(!int.TryParse(idle.Text,out m)||m<0||m>240)throw new Exception("Idle: 0–240");return new Pref{enabled=on.IsChecked==true,keys=keys.IsChecked==true,meter=met.IsChecked==true,idle=m,rate=rate(),rules=rules};};
  var save=btn(bottom,Tx("Save changes","保存更改"),()=>{
   if(busy||pending)throw new Exception(Tx("Finish diagnostics or review the session first.","请先完成诊断或处理中断记录。"));
   var next=collect();revision++;
   if(!next.enabled&&prefs.enabled){Return4();Clear4(false);suspended=false;}
   if(prefs.meter&&!next.meter)ledger.Save();
   next.Save(Pref.Config);generation++;prefs=next;if(!suspended&&!round.hold&&round.origin==Guid.Empty)state="";Keys4();ledger.Reset();win.Close();
  });save.Background=Tone("#066B68");
  btn(bottom,Tx("Import XML","导入 XML"),()=>{var f=new Microsoft.Win32.OpenFileDialog{Filter="Profile|*.xml"};if(f.ShowDialog(win)!=true)return;
   var p=Pref.Load(f.FileName);rules=p.rules;refresh(0);idle.Text=p.idle.ToString();price.Text=p.rate.ToString();on.IsChecked=keys.IsChecked=met.IsChecked=false;});
  btn(bottom,Tx("Export XML","导出 XML"),()=>{var f=new Microsoft.Win32.SaveFileDialog{Filter="Profile|*.xml",FileName="ShiftOne-Rules.xml"};if(f.ShowDialog(win)==true)collect().Save(f.FileName);});
  btn(bottom,Tx("Cancel","取消"),()=>win.Close());
  updatePanel=()=>{status.Text=pending?Tx("Review interrupted session","请处理中断记录"):!prefs.enabled?Tx("Rules off","规则已关闭"):state==""?Tx("Waiting","等待匹配"):state;pause.Content=suspended?Tx("Resume","继续"):Tx("Pause","暂停");pause.IsEnabled=prefs.enabled&&!pending;recover.Visibility=pending?Visibility.Visible:Visibility.Collapsed;};
  updatePanel();win.Closed+=(a,e)=>{panel=null;updatePanel=null;AutoLabel5();};
#if PREVIEW
  if(previewPanel)win.Loaded+=(a,e)=>{win.Dispatcher.BeginInvoke(new Action(()=>{
   var content=(FrameworkElement)win.Content;content.UpdateLayout();
   var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,PixelFormats.Pbgra32);
   bitmap.Render(content);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));using(var output=File.Create(L.Chinese?"panel-zh.png":"panel.png"))png.Save(output);win.Close();
  }));};
#endif
  win.ShowDialog();
 }
}

