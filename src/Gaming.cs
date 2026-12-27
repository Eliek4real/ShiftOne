using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Text;
using System.Net;
using System.Globalization;
using Forms=System.Windows.Forms;
class Game52 {
 internal string fps;
 internal void Attach(Stats st){fps=string.Format(CultureInfo.InvariantCulture,"PresentMon   /   {0:F1} s    ·    {1:F1} FPS    ·    1% Low {2:F1} FPS    ·    P99 {3:F2} ms",st.secs,st.avg,st.low,st.p99);}
 internal string title;internal DateTime started;
 internal double seconds,wh,coverage;internal double? avgGpu,peakGpu,avgCpu,maxTemp;
 internal int count,cpuN,gpuN;
 double? previous;double at;
 internal void Sample(double t,double? gpu,double? cpu,double? temp){
  count++;
  if(gpu.HasValue){avgGpu=(avgGpu.GetValueOrDefault()*gpuN+gpu.Value)/(++gpuN);peakGpu=Math.Max(gpu.Value,peakGpu??0);}
  if(cpu.HasValue)avgCpu=(avgCpu.GetValueOrDefault()*cpuN+cpu.Value)/(++cpuN);
  if(temp.HasValue)maxTemp=Math.Max(temp.Value,maxTemp??0);
  var sum=gpu+cpu;double dt=t-at;
  if(dt>0&&dt<=8&&sum.HasValue&&previous.HasValue){wh+=(sum.Value+previous.Value)*dt/7200;coverage+=dt;}
  previous=sum;at=t;
 }
 internal XElement Serialize(){return new XElement("game",new XAttribute("name",title),new XAttribute("start",started),new XAttribute("duration",seconds),new XAttribute("wh",wh),new XAttribute("coverage",coverage),new XAttribute("count",count),new XElement("fps",fps),new XElement("gpu",avgGpu),new XElement("cpu",avgCpu),new XElement("peak",peakGpu),new XElement("temp",maxTemp));}
 internal static Game52 Parse(XElement e){
  Func<string,double?> val=k=>string.IsNullOrWhiteSpace((string)e.Element(k))?null:(double?)e.Element(k);
  return new Game52{fps=(string)e.Element("fps"),title=(string)e.Attribute("name"),started=(DateTime)e.Attribute("start"),seconds=(double)e.Attribute("duration"),wh=(double)e.Attribute("wh"),coverage=(double)e.Attribute("coverage"),count=(int)e.Attribute("count"),avgGpu=val("gpu"),avgCpu=val("cpu"),peakGpu=val("peak"),maxTemp=val("temp")};
 }
 internal string Duration(){return TimeSpan.FromSeconds(Math.Max(0,Math.Min(seconds,31536000))).ToString(@"d\.hh\:mm\:ss").TrimStart('0').TrimStart('.').PadLeft(8,'0');}
 internal string Summary(){return title+"    ·    "+started.ToLocalTime().ToString("yyyy-MM-dd HH:mm")+"    ·    "+Duration();}
 internal string Metrics(){
  Func<double?,string> f=v=>v.HasValue?v.Value.ToString("F1"):"—";
  return "GPU Ø "+f(avgGpu)+" W    /    GPU ↑ "+f(peakGpu)+" W    /    CPU Ø "+f(avgCpu)+" W    /    GPU ↑ "+f(maxTemp)+" °C";
 }
 internal string Energy(){return "CPU + GPU   "+(coverage>0?wh.ToString("F2")+" Wh   ("+coverage.ToString("F0")+" s)":"—")+"     ·     n = "+count;}
 internal string Html(){
  return "<!doctype html><meta charset=utf-8><title>Shift One · Gaming</title><style>body{background:#111a26;color:white;font:18px system-ui;padding:8%}b{color:#7adcca}p{line-height:1.8}</style><b>SHIFT ONE 5   /   GAMING</b><h1>"+WebUtility.HtmlEncode(Summary())+"</h1><p>"+Metrics()+"</p><p>"+Energy()+"</p><p>"+WebUtility.HtmlEncode(fps??"No attached frame capture")+"</p><p>System sensors during this session. Ø = sample mean, ↑ = peak. Component energy covers valid intervals only. No whole-system or per-process estimate.</p>";
 }
}
partial class Hub{
 string sessionFile=Path.Combine(Pref.Dir,"games5.xml");
 List<Game52> games=new List<Game52>();
 Game52 game;
 bool autoGame,battery52,checking52;
 string tracked,ignore52;double startTime,missing=-1;int generation;
 TextBlock playTime,playStats,playEnergy;
 bool GameRecording{get{return game!=null;}}
 void LoadGames52(){
  try{if(File.Exists(sessionFile)){
   var x=Pref.Read(sessionFile);autoGame=(bool?)x.Attribute("auto")??false;battery52=(bool?)x.Attribute("battery")??false;
   games=x.Elements("game").Take(30).Select(Game52.Parse).ToList();
  }}catch(Exception e){autoGame=battery52=false;Reports5.Log(e);}
 }
 void SaveGames52(){Pref.Put(sessionFile,new XElement("gaming",new XAttribute("auto",autoGame),new XAttribute("battery",battery52),games.Select(x=>x.Serialize())));}
 void BeginGame(string path){
  if(game!=null||ending)return;
  generation++;tracked=path;missing=-1;startTime=clock.Elapsed.TotalSeconds;
  game=new Game52{title=path==null?Tx("Manual recording","手动记录"):Path.GetFileNameWithoutExtension(path),started=DateTime.UtcNow};
  if(current5=="Gaming5")Open5(current5);
 }
 void EndGame(bool manual){
  if(game==null)return;
  generation++;if(manual)ignore52=tracked;
  game.seconds=(missing>=0?missing:clock.Elapsed.TotalSeconds)-startTime;
  games.Insert(0,game);if(games.Count>30)games.RemoveAt(30);
  game=null;tracked=null;missing=-1;
  try{SaveGames52();}catch(Exception e){Error(e);}
  if(ending)return;
  if(current5=="Gaming5")Open5(current5);
  if(tray!=null&&!manual)tray.ShowBalloonTip(3500,"Gaming   ·   "+games[0].title,games[0].Duration()+"    GPU Ø "+Watts(games[0].avgGpu),Forms.ToolTipIcon.Info);
 }
 void RecordGame(Cooling.Reading r){
  if(game==null||missing>=0)return;
  double val;double? temp=double.TryParse(r.temp.Split(' ')[0],out val)?(double?)val:null;
  game.Sample(r.at,r.gpu,r.package,temp);
 }
 void UpdateGame(){
  if(game==null||playTime==null||current5!="Gaming5")return;
  game.seconds=clock.Elapsed.TotalSeconds-startTime;
  playTime.Text=game.title+"     /     "+game.Duration()+(paused?Tx("   ·   sensors paused","   ·   传感器已暂停"):"");
  playStats.Text=game.Metrics();playEnergy.Text=game.Energy();
 }
 internal static bool GameRule(Route r){return r.On&&(r.Mode=="esports"||r.Mode=="game"||r.Mode=="aaa"||r.Mode=="ecogame"||r.Mode=="ccd"||r.Mode=="arena"||r.Mode=="thermal");}
 async void GamePulse52(){
  UpdateGame();
  if(checking52||!autoGame||(game!=null&&tracked==null)||ending)return;
  int version=generation;checking52=true;
  try{
   string[] paths=prefs.rules.Where(GameRule).Select(x=>x.File).ToArray();
   if(paths.Length==0&&tracked==null)return;
   var active=await Task.Run(()=>Scan(paths));
   if(ending||!autoGame||version!=generation)return;
   if(ignore52!=null&&!active.Contains(ignore52))ignore52=null;
   if(tracked!=null){
    if(active.Contains(tracked)){missing=-1;return;}
    if(missing<0)missing=clock.Elapsed.TotalSeconds;
    if(clock.Elapsed.TotalSeconds-missing>=5)EndGame(false);
    return;
   }
   var next=paths.FirstOrDefault(p=>active.Contains(p)&&!Pref.Same(p,ignore52));
   if(next!=null)BeginGame(next);
  }catch(Exception ex){autoGame=false;Reports5.Log(ex);if(tracked!=null)EndGame(false);}
  finally{checking52=false;}
 }
 void Gaming52(){
  var hero=Card5(board5,game==null?Tx("GAMING   /   READY","游戏中心   /   就绪"):Tx("GAMING   /   RECORDING","游戏中心   /   记录中"));
  playTime=Text5(hero,Tx("Record a play session","记录一次游戏会话"),21,"#FFFFFF");
  playStats=Text5(hero,Tx("Start manually or auto-record Competitive, AAA Eco, Eco Gaming, game, CCD and gaming laptop rules.","可手动开始，或自动记录竞技增强、3A 节能、节能游戏、游戏高性能、CCD 和游戏本模式的启用规则。"));
  playEnergy=Text5(hero,Tx("System sensors only. For FPS, use Test lab and Compare.","记录系统传感器。帧率请通过测试工具采集并在性能对比页分析。"));
  UpdateGame();
  var buttons=Row5(hero);
  Action5(buttons,game==null?Tx("Start recording","开始记录"):Tx("Finish & save","结束并保存"),()=>{if(game==null)BeginGame(null);else EndGame(true);}).Background=Tone("#AE2546");
  Action5(buttons,Tx("Optimize","游戏优化"),()=>Open5("Tune5"));
  Action5(buttons,Tx("Game rules","游戏规则"),()=>{Panel4();Open5("Gaming5");});
  Action5(buttons,Tx("Test lab","测试工具"),()=>Page(true));
  Action5(buttons,Tx("FPS comparison","帧率对比"),()=>Open5("Compare5"));
  AaaPanel();
  var pref=Card5(board5,Tx("AUTOMATION    /    LOCAL ONLY","自动记录    /    仅限本机"));
  var row=Row5(pref);
  Action5(row,(autoGame?"●  ":"○  ")+Tx("Auto-record","自动记录"),()=>{
   autoGame=!autoGame;generation++;if(!autoGame&&tracked!=null)EndGame(true);ignore52=null;SaveGames52();Open5("Gaming5");
  });
  Action5(row,(battery52?"●  ":"○  ")+Tx("Battery saver on unplug","拔电使用节能计划"),()=>{
   battery52=!battery52;revision++;SaveGames52();Open5("Gaming5");
  });
  Text5(pref,Tx("Eligible rules: ","符合条件的规则数：")+prefs.rules.Count(GameRule)+Tx("   ·   Recording is independent. Battery switching needs AutoShift enabled.","   ·   记录独立运行。拔电切换需先启用 AutoShift。"));
  if(battery52)Text5(pref,Tx("On battery, Windows Power saver overrides automatic game modes. AC resumes normal rules.","电池供电时，Windows 节能计划优先于自动游戏规则。接电后重新判断。"));
  var log=Card5(board5,Tx("HISTORY   /   LAST 30 SESSIONS","最近 30 次会话"));
  if(games.Count==0)Text5(log,Tx("Finished sessions appear here. Export individual reports as HTML.","结束后会在这里显示，可逐次导出 HTML 报告。"));
  foreach(var entry in games){
   var item=entry;var r=Row5(log);
   Text5(r,item.Summary(),15,"#FFFFFF").Width=520;
   Action5(r,Tx("Attach FPS CSV","关联帧率 CSV"),()=>{var file=new Microsoft.Win32.OpenFileDialog{Filter="PresentMon|*.csv"};if(file.ShowDialog(w)!=true)return;if(new FileInfo(file.FileName).Length>64000000)throw new Exception("CSV > 64 MB");var st=Stats.Analyze(file.FileName);if(MessageBox.Show(Tx("Use this capture for the session? Check the date and scene.","确认将这份采集结果用于该会话？请核对时间和场景。")+"\n"+item.Summary()+"\n"+file.SafeFileName+"  ·  "+st.secs.ToString("F1")+" s","Gaming",MessageBoxButton.YesNo)==MessageBoxResult.Yes){item.Attach(st);SaveGames52();Open5("Gaming5");}});
   Action5(r,Tx("Export HTML","导出 HTML"),()=>{
    var f=new Microsoft.Win32.SaveFileDialog{Filter="HTML|*.html",FileName="ShiftOne-"+item.started.ToString("yyyyMMdd-HHmmss")+".html"};
    if(f.ShowDialog(w)==true)File.WriteAllText(f.FileName,item.Html(),Encoding.UTF8);
   });
   if(!string.IsNullOrEmpty(item.fps))Text5(log,item.fps,14,"#F4C289");Text5(log,item.Metrics(),13);Text5(log,item.Energy(),13,"#83D5C7");
  }
 }
 internal static string Priority52(string mode,bool saving,bool offline){return saving&&offline?"battery":mode;}
 void Battery52(Guid current){
  if(!Power.All().Any(x=>x.Id==Power.Saver))throw new InvalidOperationException(Tx("Windows Power saver unavailable. AutoShift paused.","未找到 Windows 节能计划，自动切换已暂停。"));
  if(Forms.SystemInformation.PowerStatus.PowerLineStatus!=Forms.PowerLineStatus.Offline||Power.Current()!=current){Manual4();return;}
  if(round.origin==Guid.Empty)round.origin=current;
  if(current!=Power.Saver){
   Pref.Put(journal,new XElement("session",new XAttribute("origin",round.origin),new XAttribute("last",current)));
   Power.Activate(Power.Saver);
   if(Power.Current()!=Power.Saver)throw new Exception("Battery plan verification failed");
   Pref.Put(journal,new XElement("session",new XAttribute("origin",round.origin),new XAttribute("last",Power.Saver)));
  }
  round.last=Power.Saver;Sync();Status4(Tx("On battery · Power saver","电池供电 · 节能计划"));
 }
}

