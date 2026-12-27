using System;
using System.IO;
using System.Linq;
class CompetitiveTests {
 static int n;
 static void Check(bool ok){if(!ok)throw new Exception("Check "+(n+1));n++;}
 static void Main(){
  Check(Competitive.IsIntel("GenuineIntel",2));Check(!Competitive.IsIntel("GenuineIntel",1));Check(!Competitive.IsIntel("AuthenticAMD",2));
  var aaa=Power.Values("aaa");
  Check(aaa[Competitive.Epp]==70&&aaa[Power.Max]==100&&aaa[Power.Boost]==1&&!aaa.ContainsKey(Power.Display));
  Check(Hub.GameRule(new Route{Mode="aaa"}));
  foreach(bool ac in new[]{true,false})Check(Round.Pick(new[]{new Route{Mode="aaa",File="game"}},new System.Collections.Generic.HashSet<string>{"game"},false,ac)==(ac?"aaa":"blocked"));
  Check(AaaCap.Valid("game.exe")&&!AaaCap.Valid("Global")&&!AaaCap.Valid("../game.exe")&&!AaaCap.Valid("*.exe"));
  Check(AaaCap.Next(0,90)==90&&AaaCap.Next(60,120)==60&&AaaCap.Next(144,90)==90);
  var eco=Power.Values("ecogame");
  Check(eco[Power.Max]==100&&eco[Power.Boost]==1&&eco[Competitive.Epp]==50);
  Check(!eco.ContainsKey(Power.ParkMin)&&!eco.ContainsKey(Power.Display)&&!eco.ContainsKey(Power.Aspm));
  Check(Hub.GameRule(new Route{Mode="ecogame"}));
  Check(Round.Pick(new[]{new Route{Mode="ecogame",File="test"}},new System.Collections.Generic.HashSet<string>{"test"},false,true)=="ecogame");
  Check(Round.Pick(new[]{new Route{Mode="ecogame",File="test"}},new System.Collections.Generic.HashSet<string>{"test"},false,false)=="blocked");
  var intel=Competitive.Policy(true);var amd=Competitive.Policy(false);
  Check(intel[Competitive.Schedule]==2&&intel[Competitive.Epp1]==0&&intel[Competitive.Max1]==100);
  Check(!amd.ContainsKey(Competitive.Schedule)&&!amd.ContainsKey(Power.ParkMin));
  Check(amd[Power.Max]==100&&amd[Power.Aspm]==0&&amd[Power.Boost]==2);
  Check(!Competitive.Confirmed(7,7,"a","a"));Check(!Competitive.Confirmed(7,8,"a","b"));Check(Competitive.Confirmed(7,8,"a","a"));
  Check(Hub.GameRule(new Route{Mode="esports"}));
  Check(Round.Pick(new[]{new Route{Mode="esports",File="test"}},new System.Collections.Generic.HashSet<string>{"test"},false,false)=="blocked");
  string file=Path.GetTempFileName();
  try{File.WriteAllLines(file,new[]{"FrameTime"}.Concat(Enumerable.Repeat("4",999)).Concat(new[]{"10"}));var x=Stats.Analyze(file);Check(x.tail==100&&Math.Abs(x.over-.1)<.00001);}finally{File.Delete(file);}
  Console.WriteLine("PASS Competitive: "+n+" checks");
 }
}
