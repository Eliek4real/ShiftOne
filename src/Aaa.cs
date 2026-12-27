using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using System.Linq;
using System.Diagnostics;

internal static class AaaCap {
 // RTSS SDK profile API. Only the standard, administrator-protected installation is supported.
 const string Lib=@"C:\Program Files (x86)\RivaTuner Statistics Server\RTSSHooks64.dll";
 const string Key="FramerateLimit";
 [DllImport(Lib,ExactSpelling=true)] static extern void LoadProfile(string name);
 [DllImport(Lib,ExactSpelling=true)] static extern void SaveProfile(string name);
 [DllImport(Lib,ExactSpelling=true)] static extern bool GetProfileProperty(string key,out uint value,uint size);
 [DllImport(Lib,ExactSpelling=true)] static extern bool SetProfileProperty(string key,ref uint value,uint size);
 [DllImport(Lib,ExactSpelling=true)] static extern void UpdateProfiles();
 internal static bool Valid(string n){
  return !String.IsNullOrEmpty(n)&&n.Length<200&&n.Length>4&&n.Trim()==n&&n.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
   &&n.All(c=>c<128&&c>=32)&&n.IndexOfAny(Path.GetInvalidFileNameChars())<0&&!n.Contains("..");
 }
 internal static uint Next(uint old,uint fps){
  if(fps!=60&&fps!=90&&fps!=120)throw new ArgumentOutOfRangeException("fps");
  return old==0?fps:Math.Min(old,fps);
 }
 static string T(string en,string zh){return L.Chinese?zh:en;}
 internal static uint Read(string n){
  if(!Valid(n))throw new ArgumentException(T("Choose an ASCII game EXE name.","请选择文件名仅含英文、数字或半角符号的游戏 EXE。"));
  if(!File.Exists(Lib)||Process.GetProcessesByName("RTSS").Length==0)throw new Exception(T("Start RTSS from its standard installation first.","请先启动默认路径安装的 RTSS。"));
  LoadProfile(n);uint v;
  if(!GetProfileProperty(Key,out v,4)||v>1000)throw new Exception(T("Unsupported RTSS profile.","不支持此 RTSS 配置。"));
  return v;
 }
 static void Write(string n,uint before,uint target){
  uint requested=target; if(Read(n)!=before||!SetProfileProperty(Key,ref requested,4))throw new Exception(T("Profile changed or unavailable.","配置已变化或不可用。"));
  SaveProfile(n);UpdateProfiles();
  if(Read(n)!=target)throw new Exception(T("Could not verify the saved cap.","无法验证保存的限帧值。"));
 }
 internal static void Change(string n,uint fps){
  uint live=Read(n);
  string file=Path.Combine(Pref.Dir,"aaa-"+n+".xml");
  uint original=live;
  if(File.Exists(file)){
   var state=XElement.Load(file);
   original=(uint)state.Attribute("before");
   if(original>1000||!String.Equals(n,(string)state.Attribute("game"),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
   if(live==original){File.Delete(file);if(fps==0)return;}
   else if(live!=(uint)state.Attribute("applied"))throw new Exception(T("External change detected. No settings overwritten.","检测到外部改动，未覆盖设置。"));
  }else if(fps==0)throw new Exception(T("No saved cap for this game.","该游戏没有可恢复的记录。"));
  uint goal=fps==0?original:Next(original,fps);
  if(goal==live){MessageBox.Show(T("Current limit retained: ","保留现有限帧值：")+live+" FPS");return;}
  string question=n+"   "+live+" → "+goal+" FPS\n"+T("Saved in RTSS for all games with this EXE name, even after leaving AAA Eco. Zero means off. Continue?","写入 RTSS，对同名程序持续生效，退出 3A 模式后仍保留。0 表示不限帧。继续？");
  if(MessageBox.Show(question,"Shift One · RTSS",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  if(goal!=original)Pref.Put(file,new XElement("cap",new XAttribute("game",n),new XAttribute("before",original),new XAttribute("applied",goal)));
  try{Write(n,live,goal);}
  catch{
   // Restore the preceding record only if RTSS still reports its previous cap.
   if(goal!=original&&Read(n)==live){
    if(live==original)File.Delete(file);
    else Pref.Put(file,new XElement("cap",new XAttribute("game",n),new XAttribute("before",original),new XAttribute("applied",live)));
   }
   throw;
  }
  if(goal==original)File.Delete(file);
  MessageBox.Show(n+" · "+goal+" FPS\n"+T("RTSS profile verified. Actual FPS depends on game compatibility.","已回读 RTSS 配置。实际限帧取决于游戏兼容性。"));
 }
}
partial class Hub {
 void AaaPanel(){
  var card=Card5(board5,Tx("AAA ECO   /   SINGLE-PLAYER","3A 节能   /   单机游戏"));
  Text5(card,Tx("AC · EPP 70 · CPU boost on · GPU limit unchanged. Start with 90 FPS in game.","接电 · EPP 70 · 保留 CPU 加速及显卡功耗上限。建议先在游戏内锁 90 帧。"));
  var row=Row5(card);
  Action5(row,Tx("Apply AAA Eco","启用 3A 节能"),()=>Go("aaa")).Background=Tone("#17665F");
  var pick=new ComboBox{Width=114,Height=32,Margin=new Thickness(0,8,8,0),ItemsSource=new[]{"60 FPS","90 FPS","120 FPS"},SelectedIndex=1};
  row.Children.Add(pick);
  Action<bool> select=restore=>{
   var file=new Microsoft.Win32.OpenFileDialog{Filter="Game (*.exe)|*.exe",CheckFileExists=true,Title=Tx("Select game EXE, not launcher","请选择游戏主程序，勿选启动器")};
   if(file.ShowDialog(w)==true)AaaCap.Change(Path.GetFileName(file.FileName),restore?0u:new uint[]{60,90,120}[pick.SelectedIndex]);
  };
  Action5(row,Tx("Set RTSS cap…","选择游戏限帧…"),()=>select(false));
  Action5(row,Tx("Restore cap…","恢复游戏限帧…"),()=>select(true));
  Text5(card,Tx("Optional · Run RTSS first. Caps persist separately by EXE name. Use one limiter at a time. Avoid protected games.","可选 · 请先启动 RTSS。限帧按 EXE 文件名独立保存，切换模式后仍有效。只用一种限帧方式，避免用于反作弊游戏。"),13);
 }
}

