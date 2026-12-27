using System;
class Check3{
 static void Check(bool ok){if(!ok)throw new Exception("failure");}
 static void Main(){
 var a=Power.Values("arena");var b=Power.Values("thermal");var c=Power.Values("flex");
 Check(a[Power.Boost]==2&&b[Power.Boost]==0&&c[Power.Aspm]==2&&c[Power.Display]==180);
 Check(!a.ContainsKey(Power.Standby)&&!b.ContainsKey(Power.Hibernate));
 foreach(var d in new[]{a,b,c,Power.Values("ecogame"),Power.Values("aaa")})foreach(var key in d.Keys)Power.Read(Power.Balanced,key);
 Console.WriteLine("Policies readable. AC="+Power.OnAC());
 try{Console.WriteLine("CDS_TEST "+Hertz.Probe(false));}catch(Exception ex){Console.WriteLine(ex.Message);}
 Console.WriteLine(Display.Read()+" active="+Hertz.Active);
 }
}
