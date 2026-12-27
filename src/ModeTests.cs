using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
class Plan {public Guid Id;}
class Power {
 public static Guid Balanced=Guid.NewGuid(); public static bool plugged=true;public static bool OnAC(){return plugged;}
 public static Guid High=Guid.NewGuid(),Saver=Guid.NewGuid(),ParkMin=Guid.NewGuid(),id=High;
 public static Dictionary<Guid,string> d=new Dictionary<Guid,string>{{High,"High"},{Saver,"Saver"}};
 public static bool fail;
 public static Guid Current(){return id;}
 public static void Activate(Guid g){if(fail)throw new IOException(); id=g;}
 public static string Name(Guid g){return d[g];}
 public static string Label(string k){return k;}
 public static bool Valid(Guid g,string k){return d[g]==k;}
 public static IEnumerable<Plan> All(){return d.Keys.Select(x=>new Plan{Id=x});}
 public static int Read(Guid g,Guid k){return 100;}
 public static Guid Create(Guid source,string k){Guid g=Guid.NewGuid();d.Add(g,k);return g;}
 public static void Remove(Guid g,string k){if(id==g||d[g]!=k)throw new Exception();d.Remove(g);}
}
class Probe {public static List<int> Cache(){return new List<int>{1,2};}}
class Cooling {public static void WriteSignal(bool value){}}
class lite {public class Trial{public static string Journal=null; public static void Restore(){}}}
class bench:lite{}
class ccd {public class Trial{public static bool Temporary(){return false;}public static bool Pending(){return false;}public static void Restore(){}}}
class Test {
 static void Check(bool v){if(!v)throw new Exception("Failed");}
 static void Main(){
 Modes.Root=Path.Combine(Path.GetTempPath(),"ShiftOneTest"+Guid.NewGuid());
 Directory.CreateDirectory(Path.Combine(Modes.Root,"ShiftMode"));
 File.WriteAllText(Path.Combine(Modes.Root,"ShiftMode","settings.xml"),"<Settings><Original>"+Power.Saver+"</Original></Settings>");
 Check(Modes.Load().original==Power.Saver);
 var old=Power.id=Power.Create(Power.High,"legacy");
 Directory.CreateDirectory(Path.Combine(Modes.Root,"ShiftNight"));
 File.WriteAllLines(Path.Combine(Modes.Root,"ShiftNight","plan.txt"),new[]{Power.High.ToString(),old.ToString(),"25"});
 Check(Modes.Load().previous==Power.High&&Modes.Load().original==Power.Saver&&Modes.Load().Key(old)=="night");
 Modes.Run("back");Check(Power.id==Power.High);
 Modes.Run("night");Modes.Run("back");Check(Power.id==Power.High);
 // This standalone test process models two vendors with the same mock cache layout.
 Environment.SetEnvironmentVariable("PROCESSOR_IDENTIFIER","Intel64 Family 6 GenuineIntel");
 Power.d.Add(Power.Balanced,"Balanced");var prior=Power.id;int plans=Power.d.Count;bool rejected=false;
 try{Modes.Run("ccd");}catch(Exception ex){rejected=ex.Message==L.T("当前核心停放设置或双 CCD 配置不适用。");}
 Check(rejected && prior==Power.id && Power.d.Count==plans);
 Environment.SetEnvironmentVariable("PROCESSOR_IDENTIFIER","AMD64 Family 26 AuthenticAMD");
 Console.WriteLine("PASS Intel CCD guard, switching mock vendor to AMD");
 Power.d.Remove(Power.Balanced);
 try{Modes.Run("ecogame");throw new Exception("Missing Balanced accepted");}catch(Exception ex){Check(ex.Message==L.T("缺少平衡计划"));}
 Power.d.Add(Power.Balanced,"Balanced");
 Modes.Run("ecogame");var eco=Power.id;Check(!Modes.IsEco("ecogame"));
 Modes.Run("toggle");Check(Modes.Load().Key(Power.id)=="quiet");
 Modes.Run("back");Check(Power.id==eco);
 Modes.Run("aaa");var triple=Power.id;Check(!Modes.IsEco("aaa")&&triple!=eco);
 Modes.Run("toggle");Check(Modes.Load().Key(Power.id)=="quiet");
 Modes.Run("back");Check(Power.id==triple);
 foreach(string k in Modes.List){Modes.Run(k);Check(Modes.Load().Key(Power.id)==k);}
 Check(Modes.IsEco("eco70")&&Modes.IsEco("flex"));Modes.Run("back");Check(Modes.Load().Key(Power.id)=="arena");Modes.Run("flex");Power.plugged=false;foreach(string k in new[]{"esports","arena","thermal","ecogame","aaa","back"}){bool denied=false;try{Modes.Run(k);}catch{denied=true;}Check(denied&&Modes.Load().Key(Power.id)=="flex");}Power.plugged=true;Modes.Run("quiet");Modes.Run("toggle");Check(Power.id==Power.High);Modes.Run("toggle");Check(Modes.Load().Key(Power.id)=="quiet");
 Modes.Run("restore");Check(Power.id==Power.Saver&&Power.d.Count==4&&Power.d.ContainsKey(old));
 Power.fail=true;try{Modes.Run("office");throw new Exception();}catch(IOException){}
 Check(Power.id==Power.Saver&&Power.d.Count==4&&Modes.Load().original==Guid.Empty&&Modes.Load().favorite=="quiet");
 Console.WriteLine("PASS migration, thirteen modes, AC guard, back, toggle, restore, rollback");
 }
}


