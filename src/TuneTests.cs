using System;
using System.Threading;
class TuneTests{
 static int n;
 static void Check(bool x){if(!x)throw new Exception("Tune "+n);n++;}
 static void Main(){
 Check(TuneLogic.Cap(280,1)==277);Check(TuneLogic.Cap(480,0)==480);Check(TuneLogic.Cap(0,1)==0);
 Check(TuneLogic.Cap(144,2)==120);Check(TuneLogic.Cap(120,3)==60);
 Check(TuneLogic.Step(0,true,false)==-2);Check(TuneLogic.Step(-20,true,false)==-20);Check(TuneLogic.Step(-1,true,true)==0);
 Check(TuneLogic.Step(-50,false,false)==-50);Check(TuneLogic.Step(-20,false,true)==-15);
 Check(TuneLogic.Watts(125)==112);Check(TuneLogic.Watts(-10)==0);
 Check(TuneLogic.Refresh(3200,350)==560);Check(TuneLogic.Refresh(6000,295)==885);Check(TuneLogic.Refresh(3333,351)==585);
 Check(TuneLogic.Verify(new int[65537],123,CancellationToken.None));
 try{TuneLogic.Verify(new int[20],0,new CancellationToken(true));throw new Exception();}catch(OperationCanceledException){n++;}
 Console.WriteLine("PASS Tuning 6: "+n);
 }
}
