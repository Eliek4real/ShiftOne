using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Text;
class Stats {
 public double tail,over;
 public string Detail(){return "0.1% Low   "+tail.ToString("F1")+" FPS    /    > 7.17 ms   "+over.ToString("F2")+"%";}
 public double avg,low,p99,secs;
 public string report;
 static double Value(string[] r,int col){
  double d;
  return col>=0 && col<r.Length && double.TryParse(r[col],NumberStyles.Float,CultureInfo.InvariantCulture,out d)&&d>0&&!double.IsInfinity(d)?d:0;
 }
 public static Stats Analyze(string path){
  if(!File.Exists(path))throw new Exception(L.T("没有生成帧数据。请确认游戏仍在运行。"));
  var lines=File.ReadAllLines(path);
  if(lines.Length<3)throw new Exception(L.T("没有有效帧。请保持 Apex 在前台。"));
  var h=lines[0].Split(',').Select(x=>x.Trim(' ','"')).ToList();
  int f=h.FindIndex(s=>s=="FrameTime"||s=="MsBetweenPresents"||s=="CPUFrameTime");
  int sc=h.IndexOf("SwapChainAddress");
  if(f<0)throw new Exception(L.T("当前 CSV 缺少帧时间列。")+lines[0]);
  var rows=lines.Skip(1).Select(s=>s.Split(',')).Where(x=>x.Length==h.Count).GroupBy(x=>sc<0?"":x[sc]).OrderByDescending(g=>g.Count()).FirstOrDefault();
  if(rows==null)throw new Exception(L.T("无法识别主交换链。"));
  var sorted=rows.Select(x=>Value(x,f)).Where(x=>x>0).OrderBy(x=>x).ToArray();
  if(sorted.Length<100)throw new Exception(L.T("有效样本不足 100 帧。"));
  int n=sorted.Length;
  var stats=new Stats{avg=1000/sorted.Average(),low=1000/sorted.Skip(n-(int)Math.Ceiling(n*.01)).Average(),p99=sorted[(int)Math.Ceiling(.99*n)-1],secs=sorted.Sum()/1000};
  stats.tail=1000/sorted.Skip(n-(int)Math.Ceiling(n*.001)).Average();stats.over=100.0*sorted.Count(t=>t>2000.0/279)/n;
  var b=new StringBuilder();b.AppendLine(stats.Detail());
  b.AppendFormat(L.T("平均 {0:F1} FPS   ·   1% Low {1:F1} FPS   ·   P99 {2:F2} ms\r\n"),stats.avg,stats.low,stats.p99);
  b.AppendFormat(L.T("主交换链 {0} 帧，共 {1:F1} 秒，帧时间 > 8.33 ms 有 {2} 帧，> 16.67 ms 有 {3} 帧。\r\n"),n,stats.secs,sorted.Count(d=>d>8.33),sorted.Count(d=>d>16.67));
  foreach(string name in new[]{"GPUTime","GPUBusy","DisplayLatency","MsUntilDisplayed","AllInputToPhotonLatency","ClickToPhotonLatency","MsSinceInput","MsGPUBusy"}){
   int col=h.IndexOf(name);if(col<0)continue;
   var v=rows.Select(x=>Value(x,col)).Where(x=>x>0).OrderBy(x=>x).ToArray();
   if(v.Length>0)b.AppendFormat(L.T("{0}  中位 {1:F2} ms，P95 {2:F2} ms，有效 {3} 帧\r\n"),name,v[v.Length/2],v[(int)Math.Ceiling(v.Length*.95)-1],v.Length);
  }
  if(stats.secs<55||stats.secs>65)b.AppendLine(L.T("警告：采集时长偏离 60 秒，请重测。"));
  stats.report=b.ToString();return stats;
 }
 public static string Compare(Stats a,Stats b){
  if(a.secs<55||b.secs<55||a.secs>65||b.secs>65)return L.T("样本时长不符，不比较。");
  return string.Format(L.T("B 相对 A    平均 {0:+0.0;-0.0;0}%   ·   1% Low {1:+0.0;-0.0;0}%   ·   P99 {2:+0.00;-0.00;0} ms\r\n帧率越高越好，P99 越低越好。建议重复三组，结合手感判断。"),100*(b.avg/a.avg-1),100*(b.low/a.low-1),b.p99-a.p99);
 }
}

