using System;
using System.Linq;
class CenterTests{
 static int n;
 static void Check(bool b){if(!b)throw new Exception("Check "+(n+1));n++;}
 static void Main(){
  Check(Top52.Kind("Intel",1,new[]{0,1})=="P");
  Check(Top52.Kind("Intel",0,new[]{0,1})=="E");
  Check(Top52.Kind("Intel",0,new[]{0,1,2})=="Class 0");
  Check(Top52.Kind("Intel",0,new[]{0})=="CPU");
  Check(Top52.Kind("AMD",1,new[]{0,1})=="CPU");
  var a=new[]{new long[]{0,0,0},new long[]{0,0,0}};var b=new[]{new long[]{10,50,50},new long[]{90,100,0}};
  var cores=new[]{new Top52.Unit{lp=0},new Top52.Unit{lp=1}};
  Check(Top52.Load(a,b,cores)==50);Check(Top52.Load(a,b,cores.Take(1))==90);Check(!Top52.Load(a,a,cores).HasValue);
  var g=new Game52{started=DateTime.UtcNow,title="<img>",seconds=65};
  g.Sample(0,300,60,52);g.Sample(5,340,20,51);g.Sample(20,200,null,55);
  Check(Math.Abs(g.wh-.5)<.000001&&g.coverage==5);Check(g.maxTemp==55&&g.peakGpu==340&&g.avgCpu==40);
  var j=Game52.Parse(g.Serialize());Check(j.count==3&&j.avgCpu==40&&j.Duration()=="00:01:05");
  Check(!j.Html().Contains("<img>"));Check(!Game52.Parse(new Game52{title="Test"}.Serialize()).avgCpu.HasValue);
  Check(Hub.GameRule(new Route{Mode="ccd"}));Check(!Hub.GameRule(new Route{Mode="office"}));Check(!Hub.GameRule(new Route{Mode="game",On=false}));
  Check(Hub.Priority52("game",true,true)=="battery");Check(Hub.Priority52("arena",true,false)=="arena");Check(Hub.Priority52(null,false,true)==null);
  g.Attach(new Stats{avg=200,low=175,p99=6,secs=60});Check(Game52.Parse(g.Serialize()).Html().Contains("175.0 FPS"));
  Console.WriteLine("PASS CPU Center, Gaming, battery: "+n+" checks");
 }
}
