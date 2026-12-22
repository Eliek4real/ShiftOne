using System;
using System.IO;
using System.Collections.Generic;
class AutoTests {
 static int checks;
 static void Check(bool ok){if(!ok)throw new Exception("AutoShift check "+(checks+1));checks++;}
 static void Main(){
  var q=new Round();var a=Guid.NewGuid();var b=Guid.NewGuid();var c=Guid.NewGuid();
  Check(q.Decide("game",a,0)==null);Check(q.Decide("game",a,1)=="game");
  q.origin=a;q.last=b;
  Check(q.Decide("ccd",b,2)==null);Check(q.Decide("ccd",b,3)=="ccd");q.last=c;
  Check(q.Decide(null,c,4)==null);Check(q.Decide(null,c,8)==null);
  Check(q.Decide("game",c,9)==null);Check(q.Decide("game",c,10)=="game"&&q.origin==a);
  q.last=b;Check(q.Decide(null,b,11)==null);Check(q.Decide(null,b,16)=="return"&&q.origin==a);
  Check(q.Decide("game",c,17)==null&&q.hold&&q.origin==Guid.Empty);
  Check(q.Decide("game",c,18)==null);q.Decide(null,c,19);Check(q.Decide(null,c,24)==null&&!q.hold);
  var p=new Pref{enabled=true,rate=.17,idle=7};
  p.rules.Add(new Route{File=@"C:\Game\first.exe",Mode="arena"});
  p.rules.Add(new Route{File=@"C:\Game\b.exe",Mode="game"});
  var r=new HashSet<string>(StringComparer.OrdinalIgnoreCase){@"C:\Game\b.exe",@"C:\Else\first.exe"};
  Check(Round.Pick(p.rules,r,true,true)=="game");r.Add(@"C:\GAME\first.exe");
  Check(Round.Pick(p.rules,r,true,true)=="arena");Check(Round.Pick(p.rules,r,true,false)=="blocked");
  r.Clear();Check(Round.Pick(p.rules,r,true,false)=="quiet");Check(Round.Pick(p.rules,r,false,true)==null);
  string file=Path.GetTempFileName();
  try{
   p.Save(file);Pref copy=Pref.Load(file);Check(copy.rules.Count==2&&copy.rate==.17&&copy.idle==7);
   p.rules.Add(p.rules[0]);p.Save(file);try{Pref.Load(file);Check(false);}catch(InvalidDataException){Check(true);}
   p.rules.RemoveAt(2);p.rules[0].Mode="restore";p.Save(file);try{Pref.Load(file);Check(false);}catch(InvalidDataException){Check(true);}
  }finally{File.Delete(file);}
  var m=new Ledger();var t=new DateTime(2026,6,2,12,0,0,DateTimeKind.Local).ToUniversalTime();
  m.Add(t,300,null);m.Add(t.AddSeconds(10),420,10);var v=m.days["2026-06-02"];
  Check(Math.Abs(v[0]-.001)<1e-10&&v[3]==0);m.Add(t.AddSeconds(70),200,100);Check(v[2]==10);
  m.Add(t.AddSeconds(75),null,100);Check(v[2]==10&&v[3]==5);
  Console.WriteLine("PASS AutoShift: {0} checks",checks);
 }
}
