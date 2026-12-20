using System;
class MeterTest{
 static void Main(string[] args){
 double w;
 if(!Cooling.ParseMeter("68.5",1,out w)||w!=68.5||Cooling.ParseMeter("68.5",6,out w)||Cooling.ParseMeter("NaN",0,out w)||Cooling.ParseMeter("0",1,out w)||Cooling.ParseMeter("80 W",1,out w))throw new Exception("meter");
 if(Array.IndexOf(args,"--hardware")>=0) for(int j=0;j<3;j++){var r=Cooling.ReadLive();Console.WriteLine("GPU W "+r.gpu+" CPU "+r.cpu+" RAM "+r.ram);System.Threading.Thread.Sleep(1000);}
 Console.WriteLine("PASS");
 }
}

