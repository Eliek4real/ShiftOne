using System;
using System.IO;
using System.Linq;
class StudioTests {
 static int n;
 static void Check(bool b){if(!b)throw new Exception("Studio check "+(n+1));n++;}
 static void Main(){
  const string line="GPU sample,GPU-00000000-0000-0000-0000-000000000000,600.00,400.00,600.00";
  var d=Device5.Parse(line);
  Check(d.Floor==400&&d.Default==600);Check(d.CanLower(400));Check(!d.CanLower(399));Check(!d.CanLower(600));Check(!d.CanLower(601));
  try{Device5.Parse("N/A");Check(false);}catch(InvalidDataException){Check(true);}
  Check(Reports5.Tag("v5.0.1")>new Version(5,0,0));try{Reports5.Tag("v5.0.0-beta");Check(false);}catch(InvalidDataException){Check(true);}
  string f=Path.GetTempFileName();
  try{
   File.WriteAllLines(f,new[]{"FrameTime"}.Concat(Enumerable.Repeat("5",12000)));var a=Stats.Analyze(f);
   File.WriteAllLines(f,new[]{"MsBetweenPresents"}.Concat(Enumerable.Repeat("4",15000)));var b=Stats.Analyze(f);
   Check(a.avg==200&&a.low==200&&a.p99==5);Check(b.avg==250&&b.secs==60);
   Check(Reports5.Diff(a,b).Contains("+25"));a.report="<script>";var html=Reports5.Html(a,b);Check(html.Contains("&lt;script&gt;")&&!html.Contains("<script>"));
   a.secs=54;Check(!Reports5.Diff(a,b).Contains("+25"));
  }finally{File.Delete(f);}
  Console.WriteLine("PASS Studio: "+n+" checks");
 }
}
