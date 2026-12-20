namespace lite {
using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using System.Security.Principal;

class Trial{
#if SIM
 public static readonly string Root=Path.Combine(Path.GetTempPath(),"ShiftSim"+Guid.NewGuid().ToString("N"));
#else
 public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiftLite");
#endif
 public static readonly string Journal=Path.Combine(Root,"restore-v1.txt");
 public static void Restore(){
  if(!File.Exists(Journal))return;
  var a=File.ReadAllLines(Journal);
  if(a.Length!=3)throw new Exception(L.T("恢复记录损坏，未更改设置。"));
  if(a[0]=="keys"){
   var k=Probe.Keys();
   if((k[1]&1)==0){
    if(string.Join(",",k)!=a[1])throw new Exception(L.T("筛选键参数已被外部修改，请手动核对。"));
    k[1]|=1;Probe.SetKeys(k);
   }
  }else throw new Exception(L.T("未知记录。"));
  File.Delete(Journal);
 }
 static void Save(string kind,string state,string id){
  string tmp=Journal+".new";File.WriteAllLines(tmp,new[]{kind,state,id});File.Move(tmp,Journal);
 }
 internal static void Off(){
  var k=Probe.Keys();if((k[1]&1)==0)throw new Exception(L.T("筛选键已关闭，无需再对照。"));
  k[1]&=~1;Save("keys",string.Join(",",k),"-");Probe.SetKeys(k);
 }
 static void Tone(int n){try{for(int i=0;i<n;i++){Console.Beep(780+110*i,115);Thread.Sleep(50);}}catch{}}
 public volatile bool cancel;
 public string dir;
 public Action<string> log;
 void Say(string s){log(s);File.AppendAllText(Path.Combine(dir,L.T("结果.txt")),s+"\r\n",Encoding.UTF8);}


 void Wait(int seconds){
  var clock=Stopwatch.StartNew();
  while(clock.Elapsed.TotalSeconds<seconds){
   if(cancel)throw new OperationCanceledException(L.T("手动停止"));Thread.Sleep(60);
  }
 }
 void Stage(string tag,bool enabled){
  string screen=Display.Read();var plan=Power.Current();var initial=Probe.Snap();
  if(((Probe.Keys()[1]&1)!=0)!=enabled)throw new Exception(L.T("筛选键状态与预期不符。"));
  Say(tag+L.T(" 开始  ·  ")+screen+"  ·  "+L.T(Power.Name(plan))+L.T("  ·  筛选键")+(enabled?L.T("开启"):L.T("关闭")));
  var clock=Stopwatch.StartNew();var samples=new List<ulong>();
  while(clock.Elapsed.TotalSeconds<60){
    if(cancel)throw new OperationCanceledException(L.T("手动停止"));
    Thread.Sleep(500);
    var pk=Probe.Parked();if(pk.HasValue)samples.Add(pk.Value);
    if(((Probe.Keys()[1]&1)!=0)!=enabled || Power.Current()!=plan || Display.Read()!=screen)throw new Exception(L.T("检测到系统设置变化，对照中断。"));
  }
  Say(Probe.Diff(initial,Probe.Snap())+Probe.ParkReport(samples));
 }
 public void Run(){
  try{
   if(File.Exists(Journal))throw new Exception(L.T("请先恢复上次设置。"));
   dir=Path.Combine(Root,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));Directory.CreateDirectory(dir);
   if((Probe.Keys()[1]&1)==0)throw new Exception(L.T("筛选键已经关闭，没有进行对照。"));
   Say(L.T("请在 12 秒内切回靶场。"));Wait(12);Tone(1);Stage("A",true);Tone(2);Say(L.T("B 组准备 8 秒。"));Wait(8);Off();Stage("B",false);
   Say(L.T("两组已完成。请按换向手感比较，不要用 CPU 占用代替延迟。"));
  }catch(Exception ex){log(L.T("停止 · ")+ex.Message);}
  finally{try{Restore();log(L.T("已结束，无待恢复的设置。"));}catch(Exception ex){log(L.T("请检查筛选键并恢复。")+ex.Message);}Tone(3);}
 }
}

}

