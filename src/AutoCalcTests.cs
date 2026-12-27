using System;
using System.Linq;
class AutoCalcTests {
 static int count;
 static void Check(bool ok){if(!ok)throw new Exception("Auto "+count);count++;}
 static void Main(){
  Check(Auto61.Curve("not admin",16)==null);
  Check(Auto61.Curve("Curve Optimizer Disabled or All PSM values are zero",16).All(v=>v==0));
  Check(Auto61.Curve(" All Core Mode, PSM Offset Value : -6\r\n",16)[15]==-6);
  string r="Per Core Mode, value of PSM Offset for each core : \r\nPSM Offset of Core         0 :................... -4\r\nPSM Offset of Core         1 :................... 0 \r\n";
  Check(Auto61.Curve(r,2).SequenceEqual(new[]{-4,0}));Check(Auto61.Curve(r,3)==null);Check(Auto61.Curve(r+r,2)==null);
  var m=Auto61.Timings("Tcl: 30 Memory clock cycles\nTrcdrd: 36 Memory clock cycles\nTrcdwr: 38 Memory clock cycles\nTrfc: 560 Memory clock cycles\nTrfc2: 200 Memory clock cycles",false);
  Check(m.Count==3);Check(m["tRFC"]==560);Check(m["tRCD"]==36);
  var e=Auto61.Profiles("Profile-1, MemClock = 3000 MHz, Tcl = 30 Memory Clock Cycles\nTrfc1 = 490, Trfc2 = 50\nProfile-2, MemClock = 2800 MHz, Tcl = 32 Memory Clock Cycles");
  Check(e.Length==2);Check(Auto61.Timings(e[0],true)["tRFC"]==490);Check(Auto61.Timings(e[1],true)["tCL"]==32);
  Check(Auto61.Target(4,3200)==3400);Check(Auto61.Target(5,6000)==6200);Check(Auto61.Target(0,0)==0);
  var b=new byte[44];b[8]=17;b[9]=34;b[20]=1;b[26]=34;b[40]=112;b[41]=23;
  Check(Auto61.ParseTable(b).SequenceEqual(new[]{5,6000}));b[9]=90;Check(Auto61.ParseTable(b)[0]==0);
  try{Auto61.Fetch("unknown");throw new Exception();}catch(ArgumentException){count++;}
  Console.WriteLine("PASS Auto calculation: "+count);
 }
}
