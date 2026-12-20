using System;
class CpuMeterTests {
 static void Check(bool b){if(!b)throw new Exception("failed");}
 static void Main(){ string prefix="GetPMTableData ........................... ";
 string data=prefix+"PPT Current Limit : 200.000000 W\r\n"+prefix+"PPT Current Value : 35.125000 W\r\n"+prefix+"PPT Fused Limit : 230.000000 W\r\n";
 Console.WriteLine("AMD formatted test: "+(CpuMeter.Parse(data).ToString() == ""?"missing":CpuMeter.Parse(data).ToString()));
 Check(CpuMeter.Parse(data)==35.125);
 Check(CpuMeter.Parse("GetPowerMonitorDetails .... PPT Current Value : 32,75 W\n")==32.75);
 Check(!CpuMeter.Parse(prefix+"PPT Current Limit : 230 W").HasValue);
 Check(!CpuMeter.Parse(prefix+"Fast PPT Current Value : 230 W").HasValue);
 Check(CpuMeter.Parse(" PPT Current Limit : 200.000000 W\r\n PPT Current Value : 33.250000 W\r\n PPT Fused Limit : 230 W\r\n")==33.25);
 Check(CpuMeter.Parse(" PPT Current Value : 41,20 W\n")==41.2);
 foreach(string s in new[]{"PPT Current Limit : 230 W","PPT Current Value : 60 %","PPT Current Value : NaN W","User is not admin...","PPT Current Value : 0 W",""})Check(!CpuMeter.Parse(s).HasValue);
 var r=new Cooling.Reading{gpu=40};Check(!r.Sum.HasValue);r.package=35;Check(r.Sum==75);r.gpu=null;Check(!r.Sum.HasValue);
 Console.WriteLine("PASS PPT watts, limits, units, missing values, sum");
 }
}

