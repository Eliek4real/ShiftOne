using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Diagnostics;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("AutoTests")]
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("StudioTests")]
[assembly:AssemblyInformationalVersion("6.2.0")]
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("CenterTests")]
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("CompetitiveTests")]
[assembly:AssemblyTitle("Shift One")]
[assembly:AssemblyProduct("Shift One")]
[assembly:AssemblyVersion("6.2.0.0")]
partial class Hub{
 Window w;
 Forms.NotifyIcon tray;
 Forms.ContextMenuStrip menu;
 Drawing.Icon icon;
 bool busy=false;
 Action cancel;
 int seconds;
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 T Get<T>(string key) where T:class{return (T)w.FindName(key);}
 Button Btn(string k){return Get<Button>(k);}
 void Txt(string key,string s){var b=Get<TextBlock>(key);b.Text=s;b.ToolTip=s;}
 ComboBox choice{get{return Get<ComboBox>("Choice");}}
 TextBox output{get{return Get<TextBox>("Log");}}
 void Log(string s){if(!w.Dispatcher.CheckAccess()){w.Dispatcher.BeginInvoke(new Action<string>(Log),s);return;}output.AppendText(s+"\r\n\r\n");output.ScrollToEnd();}
 static Brush Tone(string color){return (Brush)new BrushConverter().ConvertFromString(color);}
 void Draw(){
  var s=Modes.Load();var id=Power.Current();var key=s.Key(id);
  bool valid=key==""||key=="game"||Power.Valid(id,key);
  if((key=="night"||key=="steam")&&Power.Name(id)=="Shift · 挂机下载")
   valid=Power.Values(key).All(x=>Power.Read(id,x.Key)==x.Value);
  Txt("Now",s.Name(id)+(valid?"":L.T(" · 已更改")));
  bool plugged=Power.OnAC();
  Txt("Plug",plugged?L.T("已接通电源"):L.T("未确认接电"));
  Txt("LaptopStatus",plugged?L.T("接电模式可用"):L.T("请先接通电源"));
  Btn("arena").IsEnabled=Btn("thermal").IsEnabled=plugged;
  Txt("Privilege",bench.Trial.Admin()?L.T("管理员"):L.T("普通权限"));
  Txt("Policy",L.T("接电 CPU ")+Power.Read(id,Power.Max)+L.T("%   /   加速")+(Power.Read(id,Power.Boost)==0?L.T("关"):L.T("开"))+L.T("   /   核心下限 ")+Power.Read(id,Power.ParkMin)+"%");
  Txt("Screen",Display.Read());
  foreach(string k in Modes.List){if(k=="esports")continue;
   bool used=valid&&k==key;
   Btn(k).Background=used?Tone("#163D42"):Tone("#1D2632");
   Btn(k).BorderBrush=used?Tone("#51CEC0"):Tone("#303B49");
   Txt("tag"+k,used?L.T("使用中"):"");
  }
  Btn("Restore").IsEnabled=s.original!=Guid.Empty;
  Btn("Back").IsEnabled=s.previous!=Guid.Empty&&s.previous!=id;
  Txt("Before",s.previous==Guid.Empty?L.T("返回上一个模式"):L.T("返回  ·  ")+s.Name(s.previous));
  Txt("Original",s.original==Guid.Empty?L.T("恢复原计划"):L.T("恢复原计划  ·  ")+L.T(Power.Name(s.original)));
  Btn("Off").IsEnabled=valid&&Modes.IsEco(key);
  if(!Btn("Off").IsEnabled)Reset();
  Btn("Recover").IsEnabled=!busy&&(Modes.Interrupted()||ccd.Trial.Pending());
  if(tray!=null){var tip="Shift One  ·  "+s.Name(id);tray.Text=tip.Substring(0,Math.Min(60,tip.Length));}
 }
 void Sync(){try{Draw();}catch(Exception ex){Txt("Note",ex.Message);}}
 void Go(string action){
  if(saving51)return;
  if(busy){Txt("Note",L.T("请先结束测试，再切换模式。"));return;}
  Reset();try{
   if(Hertz.Active)UndoRate();string msg=Modes.Run(action);Manual4();Sync();if(action=="aaa")msg+=Tx("   ·   Gaming → AAA Eco for optional FPS caps.","   ·   可在游戏中心 → 3A 节能设置帧率上限。");Txt("Note",msg);Poll();
   if(!w.IsVisible&&tray!=null)tray.ShowBalloonTip(1400,"Shift One",msg,Forms.ToolTipIcon.Info);
  }catch(Exception e){Sync();Error(e);}
 }
 static void Error(Exception e){Reports5.Log(e);MessageBox.Show(e.GetBaseException().Message,L.T("Shift One · 操作未完成"),MessageBoxButton.OK,MessageBoxImage.Warning);}
 void Show(){w.Show();w.WindowState=WindowState.Normal;w.Activate();Sync();}
 void SetupTray(){
  menu=new Forms.ContextMenuStrip();menu.Items.Add(L.T("打开 Shift One"),null,(a,e)=>Show());menu.Items.Add(new Forms.ToolStripSeparator());
  var pc=new Forms.ToolStripMenuItem(L.T("台式机 PC"));var laptop=new Forms.ToolStripMenuItem(L.T("游戏笔记本"));
  menu.Items.Add(pc);menu.Items.Add(laptop);
  foreach(string key in Modes.List)(key=="arena"||key=="thermal"?laptop:pc).DropDownItems.Add(L.T(Modes.Title(key)),null,(a,e)=>Go(key));
  menu.Items.Add(new Forms.ToolStripSeparator());menu.Items.Add(L.T("返回上一个模式"),null,(a,e)=>Go("back"));menu.Items.Add(L.T("恢复原计划"),null,(a,e)=>Go("restore"));
  menu.Items.Add(L.T("退出并保留计划"),null,(a,e)=>w.Close());
  var startup=new Forms.ToolStripMenuItem();
  menu.Items.Insert(7,startup);
  startup.Click+=(sender,ev)=>{
   try{ startup.Checked=LoginTask.Toggle(); }
   catch(Exception ex){Error(ex);}
  };
  menu.Opening+=(sender,ev)=>{
   try{startup.Checked=LoginTask.Active();startup.Enabled=true;startup.ToolTipText="";}
   catch(Exception ex){startup.Enabled=false;startup.Checked=false;startup.ToolTipText=ex.Message;}
  };
  icon=Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
  tray=new Forms.NotifyIcon{Icon=icon,Visible=true,Text="Shift One",ContextMenuStrip=menu};
  localizeTray=()=>{startup.Text=L.Chinese?"开机自启（登录后进入托盘）":"Start at sign-in (tray)";menu.Items[0].Text=L.T("打开 Shift One");pc.Text=L.T("台式机 PC");laptop.Text=L.T("游戏笔记本");int aIndex=0,bIndex=0;foreach(string key in Modes.List){var entry=key=="arena"||key=="thermal"?laptop.DropDownItems[bIndex++]:pc.DropDownItems[aIndex++];entry.Text=L.T(Modes.Title(key));}menu.Items[5].Text=L.T("返回上一个模式");menu.Items[6].Text=L.T("恢复原计划");menu.Items[menu.Items.Count-1].Text=Tx("Exit Shift One","退出 Shift One");};
  localizeTray(); menu.Opening+=(a,e)=>{Sync();laptop.Enabled=Power.OnAC();};
  tray.MouseClick+=(a,e)=>{if(e.Button==Forms.MouseButtons.Left){if(busy)Show();else Go("toggle");}};
  w.Closed+=(a,e)=>{timer.Stop();tray.Visible=false;tray.Dispose();menu.Dispose();icon.Dispose();};
 }
 [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint msg,IntPtr command,IntPtr state,uint flags,uint timeout,out IntPtr result);
 void Reset(){timer.Stop();seconds=0;Btn("Off").Content=L.T("立即关屏");}
 void ScreenTick(object a,EventArgs e){
  if(--seconds>0){Btn("Off").Content=L.T("取消关屏  ")+seconds;return;}
  Reset();try{Draw();if(!Btn("Off").IsEnabled)return;IntPtr result;
   if(SendMessageTimeout(new System.Windows.Interop.WindowInteropHelper(w).Handle,0x112,(IntPtr)0xF170,(IntPtr)2,2,2000,out result)==IntPtr.Zero)Txt("Note",L.T("系统没有确认关屏。"));
  }catch(Exception ex){Error(ex);}
 }
 void Page(bool tests,bool live=false){

  Get<Grid>("Monitor").Visibility=live?Visibility.Visible:Visibility.Collapsed;
  Reset();Get<Grid>("Profiles").Visibility=tests||live?Visibility.Collapsed:Visibility.Visible;
  Get<Grid>("Tests").Visibility=tests?Visibility.Visible:Visibility.Collapsed;
  var highlight=(Brush)new BrushConverter().ConvertFromString("#254463");
  Btn("Live").Background=live?highlight:Brushes.Transparent;Btn("Home").Background=tests||live?Brushes.Transparent:highlight;Btn("Lab").Background=tests?highlight:Brushes.Transparent;
  Focus5(live?"Live":tests?"Lab":"Home");Txt("Note",live?L.T("最小化到托盘后继续监测，退出程序后停止。曲线仅保存在内存中。"):tests?L.T("测试期间禁用计划切换。结果只保存在本机。"):L.T("退出后保留电源计划，临时刷新率将在正常退出时恢复。"));
 }
 void Selection(){
  int i=choice.SelectedIndex;
  Txt("Hint",i==0?L.T("先切到游戏高性能。12 秒内回到靶场，A 组 60 秒，准备 8 秒，B 组 60 秒。结束恢复。若 B 组复测更好，可在电源页启用 CCD 游戏。"):i==1?L.T("A 组保留筛选键，B 组临时关闭。12 秒内回到靶场，两组各 60 秒，中间准备 8 秒。只对比手感，不测帧率。"):L.T("可选高级采集。需本机 RTSS 的 PresentMon 2.3.1 和 Windows 跟踪权限。将读取 Apex 进程编号并记录帧时间，请先进入靶场。"));
  if(i==5)Txt("Hint",Tx("12 s to return to Apex. A: current plan. B: Competitive AC. Same scene, 60 s each, 8 s break.","12 秒内回到 Apex。A 为当前计划，B 为竞技增强。相同场景各 60 秒，准备 8 秒。"));
  Btn("Run").Content=i<2?L.T("开始对照"):L.T("启动帧采集");
 }
 void Lock(bool on){
  busy=on;Btn("Language").IsEnabled=!on;choice.IsEnabled=!on;
  foreach(string name in new[]{"Input","GameMode","SystemCheck","Home","Live","Rate","Recover"})Btn(name).IsEnabled=!on;
  Btn("Run").IsEnabled=!on||cancel!=null;
  if(on){Btn("Run").Content=cancel==null?L.T("自检中…"):L.T("停止测试");Txt("Note",L.T("测试进行中，完成后会尝试恢复临时设置。"));}
  else{Selection();Txt("Note",L.T("操作已结束，详细信息见上方记录。"));Sync();}
 }
 async Task Test(bool system){
  if(saving51)return;
  if(busy){if(cancel!=null){cancel();Btn("Run").IsEnabled=false;}return;}
  System.Threading.Mutex gate=null;
  try{
   if(Hertz.Active)UndoRate();
   gate=Modes.Enter();
   if(Modes.Interrupted())throw new Exception(L.T("请先恢复中断的测试。"));
   intro=false;output.Clear();int i=choice.SelectedIndex;
   if(system){
    Lock(true);Log(L.T("正在读取各 CCD 状态并测试随机访存…"));
    Log(await Task.Run(()=>ccd.Trial.Info()+"\r\n"+Probe.Baseline()+Probe.Memory()));return;
   }
   if(i==0){
    if(ccd.Trial.Pending())throw new Exception(L.T("请先点恢复中断的测试，清理旧版 CCD 副本。"));
    var t=new ccd.Trial{log=Log};cancel=()=>t.cancel=true;Lock(true);await Task.Run(()=>t.Run());
   }else if(i==1){
    var t=new lite.Trial{log=Log};cancel=()=>t.cancel=true;Lock(true);await Task.Run(()=>t.Run());
   }else{
    bench.Trial.CheckPM();
    if(!bench.Trial.Admin())throw new Exception(L.T("高级帧采集需要管理员身份运行。没有权限时，请选择前两项免 PresentMon 对照。"));
    using(var game=bench.Trial.Game()){
     if(game==null)throw new Exception(L.T("没有检测到 Apex。请先进入靶场。"));
     var t=new bench.Trial{log=Log};cancel=()=>t.cancel=true;Lock(true);await Task.Run(()=>t.Run(i==5?3:i==2?2:i-3,game));if(i==5&&t.resultB!=null){runA=t.resultA;runB=t.resultB;nameA=Tx("Original plan","原计划");nameB=Tx("Competitive AC","竞技增强");}
    }
   }
  }catch(Exception ex){Log(ex.Message);}
  finally{if(gate!=null)Modes.Leave(gate);cancel=null;Lock(false);}
 }
 void Intro(){
  Log(ccd.Trial.Info());Log(L.T("免 PresentMon 对照只采样系统状态，不读取游戏进程。\r\n一声开始 A 组，两声后准备 8 秒，三声结束。\r\n\r\n运行 A/D 测试时，请在弹出窗口里操作。帧时间采集为可选功能，默认关闭。"));
 }
 void Load(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("UI.xaml"))w=(Window)XamlReader.Load(stream);
  double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Width-12)/w.Width,(SystemParameters.WorkArea.Height-12)/w.Height));w.Height*=scale;w.Width*=scale;
  InitLanguage();
  Extras();
  Get<Grid>("Head").MouseLeftButtonDown+=(a,e)=>{if(e.LeftButton==MouseButtonState.Pressed)w.DragMove();};
  Btn("HideBtn").Click+=(a,e)=>w.Hide();Btn("CloseBtn").Click+=(a,e)=>w.Close();
  w.StateChanged+=(a,e)=>{if(w.WindowState==WindowState.Minimized)w.Hide();};
  w.Closing+=(a,e)=>{if(saving51){e.Cancel=true;Show();return;}if(busy){e.Cancel=true;if(cancel!=null)cancel();Show();Txt("Note",L.T("等待测试结束与恢复。完成后请再次关闭。"));}};
  foreach(string k in Modes.List.Where(x=>x!="esports"))Btn(k).Click+=(a,e)=>Go(k);
  Btn("Home").Click+=(a,e)=>Page(false);Btn("Lab").Click+=(a,e)=>Page(true);
  Btn("Restore").Click+=(a,e)=>Go("restore");Btn("Back").Click+=(a,e)=>Go("back");
  Btn("Refresh").Click+=(a,e)=>{Sync();Poll();};
  Btn("Off").Click+=(a,e)=>{if(seconds>0){Reset();return;}seconds=5;Btn("Off").Content=L.T("取消关屏  5");timer.Start();};
  timer.Tick+=ScreenTick;
  Btn("Input").Click+=(a,e)=>{using(var f=new InputWindow())f.ShowDialog();};
  Btn("SystemCheck").Click+=async(a,e)=>await Test(true);Btn("Run").Click+=async(a,e)=>await Test(false);
  Btn("Results").Click+=(a,e)=>{try{var path=choice.SelectedIndex==0?ccd.Trial.Root:choice.SelectedIndex==1?lite.Trial.Root:bench.Trial.Root;Directory.CreateDirectory(path);Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch(Exception ex){Error(ex);}};
  Btn("GameMode").Click+=(a,e)=>{try{Process.Start(new ProcessStartInfo("ms-settings:gaming-gamemode"){UseShellExecute=true});}catch(Exception ex){Error(ex);}};
  Btn("Recover").Click+=(a,e)=>{if(!ccd.Trial.Pending()||ccd.Trial.Temporary()||MessageBox.Show(L.T("旧版保留了 CCD 副本。要恢复高性能并清理旧副本吗？"),"Shift One",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Go("recover");};
  Btn("Links").Click+=(a,e)=>{try{Links(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));Txt("Note",L.T("已添加模式和还原快捷方式。"));}catch(Exception ex){Error(ex);}};
  Btn("Fans").Click+=(a,e)=>{try{
   if(!File.Exists(Cooling.Signal))Cooling.WriteSignal(Modes.IsEco(Modes.Load().Key(Power.Current())));
   if(MessageBox.Show(L.T("默认由硬件自动调速。可在 Fan Control 中添加 File 传感器，读取下方路径。办公和挂机输出 0，游戏输出 100。它们是模式标记，不是实际温度或风扇转速。\n\n用 Graph 映射到已验证的基础转速，再用 Mix / Max 与独立的温控曲线取较高值。仅用于已确认的机箱风扇，勿用于水泵。\n\n")+Cooling.Signal+L.T("\n\n复制路径？"),L.T("可选风扇联动"),MessageBoxButton.YesNo)==MessageBoxResult.Yes)Clipboard.SetText(Cooling.Signal);
  }catch(Exception ex){Error(ex);}};
  choice.SelectionChanged+=(a,e)=>Selection();
  w.Activated+=(a,e)=>Sync();Selection();Page(false);Draw();Start5();
  if(Modes.Interrupted()){Page(true);Txt("Note",L.T("上次测试未完成，请点「恢复中断的测试」。"));}
  Intro();
 }

    static void Links(string folder){
        if(String.IsNullOrWhiteSpace(folder)||!Directory.Exists(folder))throw new Exception(L.T("无法找到桌面目录。"));
        string target=Assembly.GetExecutingAssembly().Location;
        string[] titles=Modes.List.Select(x=>"Shift One - "+L.T(Modes.Title(x))).Concat(new[]{L.T("Shift One - 恢复原计划")}).ToArray();
        string[] args=Modes.List.Select(x=>"/"+x).Concat(new[]{"/restore"}).ToArray();
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        try{
            for(int i=0;i<args.Length;i++){
                string path=Path.Combine(folder,titles[i]+".lnk");
                if(File.Exists(path)) {
                    dynamic prev=shell.CreateShortcut(path);
                    try{
                        if(String.Equals((string)prev.TargetPath,target,StringComparison.OrdinalIgnoreCase) && prev.Arguments==args[i])continue;
                    }finally{Marshal.ReleaseComObject(prev);}
                    throw new Exception(L.T("桌面已存在同名快捷方式，未覆盖：")+titles[i]);
                }
                dynamic link=shell.CreateShortcut(path);
                try{
                    link.TargetPath=target;link.Arguments=args[i];link.WorkingDirectory=Path.GetDirectoryName(target);
                    link.Description=titles[i];link.IconLocation=target+",0";link.Save();
                }finally{Marshal.ReleaseComObject(link);}
            }
        }finally{Marshal.ReleaseComObject(shell);}
    }
    static void Toast(string text){
        var app=new Application();
        var box=new Window{Width=322,Height=64,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
            ShowActivated=false,ShowInTaskbar=false,Topmost=true,Background=new SolidColorBrush(Color.FromRgb(28,32,41)),
            Content=new TextBlock{Text=text,FontFamily=new FontFamily("Microsoft YaHei UI"),Foreground=Brushes.White,
                FontSize=14,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
        var area=SystemParameters.WorkArea;box.Left=area.Right-box.Width-18;box.Top=area.Bottom-box.Height-18;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1.5)};
        timer.Tick+=(a,b)=>{timer.Stop();box.Close();};timer.Start();app.Run(box);
    }
#if PREVIEW
    void Capture(string path){
        var root=(FrameworkElement)w.Content;
        var size=new Size(w.Width,w.Height);
        root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)w.Width,(int)w.Height,96,96,PixelFormats.Pbgra32);
        bmp.Render(root);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(path))png.Save(file);
    }
#endif
    [STAThread] public static int Main(string[] args){
#if PREVIEW
        bool preview=args.Length==2 && args[0]=="/preview";
#else
        bool preview=false;
#endif
        try{
            if(!preview)L.Load();
            bool trayOnly=args.Length==1 && args[0]=="/tray"; if(args.Length>0 && !preview && !trayOnly){
                string op=args[0].TrimStart('/','-').ToLowerInvariant();
                if(!Modes.List.Concat(new[]{"back","restore","toggle"}).Contains(op))throw new Exception(L.T("可用参数 /eco70、/office、/ecogame、/aaa、/game、/toggle、/restore"));
                Toast(Modes.Run(op));return 0;
            }
            if(!preview&&!First4(trayOnly))return 0;
            var app=new Application();
            #if PREVIEW

            #endif
            var ui=new Hub();
#if PREVIEW
            if(preview)Modes.Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","Local");
#endif
            ui.Load();
#if PREVIEW
            if(preview){ui.SetupTray();ui.Page(false,true);ui.w.Loaded+=(a,e)=>{ui.Watch();var stop=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2.7)};stop.Tick+=(b,f)=>{stop.Stop();if(!ui.Btn("Slow").Content.ToString().StartsWith("Sample")||!((ComboBoxItem)ui.choice.Items[0]).Content.ToString().StartsWith("Dual CCD"))throw new Exception("EN controls");ui.Capture(args[1]);ui.Page(false);ui.Capture("home.png");foreach(var key in new[]{"Dash5","Memory5","Tune5","Cpu5","Gaming5","Device5","Energy5","Compare5","Setup5"}){ui.Open5(key);ui.Capture(key+".png");}ui.Page(false);ui.previewPanel=true;ui.Panel4();ui.Page(true);ui.Capture("lab.png");ui.Page(false);ui.ChangeLanguage(false);ui.Capture("zh.png");ui.Open5("Cpu5");ui.Capture("cpu-zh.png");ui.Open5("Gaming5");ui.Capture("gaming-zh.png");ui.Open5("Tune5");ui.Capture("tune-zh.png");for(int k=1;k<=3;k++){ui.Tab6(k);ui.Capture("tab"+k+".png");}ui.Tab6(0);ui.Open5("Memory5");ui.Capture("mem-zh.png");ui.Page(false);ui.Panel4();if(!ui.Btn("Slow").Content.ToString().StartsWith("采样")||!((ComboBoxItem)ui.choice.Items[0]).Content.ToString().StartsWith("双 CCD"))throw new Exception("ZH controls");if(!L.Chinese||ui.Btn("Home").Content.ToString()!="电源模式"||ui.menu.Items[2].Text!="台式机 PC")throw new Exception("Chinese switch failed");ui.ChangeLanguage(false);if(L.Chinese||ui.Btn("Home").Content.ToString()!="Power modes"||ui.menu.Items[2].Text!="Desktop PC")throw new Exception("English switch failed");ui.Page(false,true);ui.Btn("Slow").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));if(ui.poll.Interval.TotalSeconds!=5||ui.Btn("Rate").Content==null)throw new Exception("Controls failed");ui.Btn("Cycle").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));ui.Btn("Pause").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));if(!ui.paused)throw new Exception("Pause failed");ui.w.Close();};stop.Start();};ui.w.ShowInTaskbar=false;ui.w.Left=-4000;ui.w.WindowStartupLocation=WindowStartupLocation.Manual;app.Run(ui.w);return 0;}
#endif
            ui.SetupTray();
            ui.Start4(); ui.w.Loaded+=(a,e)=>ui.Watch(); if(trayOnly)app.Run();else app.Run(ui.w);return 0;
        }catch(Exception e){
            if(preview)File.WriteAllText(args[1]+".log",e.ToString());
            else Error(e);return 1;
        }
    }
}

















