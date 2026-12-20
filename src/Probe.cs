using System;
using System.Text;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class Probe {
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetSystemCpuSetInformation(IntPtr p,uint len,out uint used,IntPtr process,uint flags);
 public static ulong? Parked(){
  IntPtr p=Marshal.AllocHGlobal(16384);
  try{
   uint used; if(!GetSystemCpuSetInformation(p,16384,out used,IntPtr.Zero,0))return null;
   ulong bits=0; int length;
   for(int i=0;i+20<=used;i+=length){
    length=Marshal.ReadInt32(p,i);if(length<20)return null;
    if(Marshal.ReadInt32(p,i+4)==0&&Marshal.ReadInt16(p,i+12)==0&&(Marshal.ReadByte(p,i+19)&1)!=0)bits|=1UL<<Marshal.ReadByte(p,i+14);
   }
   return bits;
  }catch(EntryPointNotFoundException){return null;}finally{Marshal.FreeHGlobal(p);}
 }
 public static string ParkReport(List<ulong> samples){
  if(samples.Count==0)return L.T("无停放采样");
  var sb=new StringBuilder();
  foreach(var c in Cache()){
   int[] counts=samples.Select(mask=>Enumerable.Range(0,64).Count(i=>((mask&c.Key)&(1UL<<i))!=0)).ToArray();
   sb.AppendFormat(L.T("L3 {0} MB 停放逻辑处理器 · 平均 {1:F1}，峰值 {2}\r\n"),c.Value,counts.Average(),counts.Max());
  }return sb.ToString();
 }
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetLogicalProcessorInformation(IntPtr p,ref int size);
 [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int type,IntPtr p,int length,out int used);
 [DllImport("user32.dll",SetLastError=true)] static extern bool SystemParametersInfo(int action,int len,[In,Out] int[] data,int flags);
 public static int[] Keys(){var a=new int[]{24,0,0,0,0,0};if(!SystemParametersInfo(50,24,a,0))throw new Exception(L.T("无法读取筛选键"));return a;}
 public static void SetKeys(int[] a){if(!SystemParametersInfo(51,24,(int[])a.Clone(),2)||!Keys().SequenceEqual(a))throw new Exception(L.T("筛选键未通过回读校验，请检查 Windows 辅助功能。"));}
 public static Dictionary<ulong,int> Cache(){
  var list=new Dictionary<ulong,int>();int size=0;GetLogicalProcessorInformation(IntPtr.Zero,ref size);
  var p=Marshal.AllocHGlobal(size);
  try{if(GetLogicalProcessorInformation(p,ref size))for(int i=0;i+32<=size;i+=32){
    if(Marshal.ReadInt32(p,i+8)==2&&Marshal.ReadByte(p,i+16)==3)list[(ulong)Marshal.ReadInt64(p,i)]=Marshal.ReadInt32(p,i+20)>>20;
  }}finally{Marshal.FreeHGlobal(p);}return list;
 }
 public static long[][] Snap(){
  var p=Marshal.AllocHGlobal(48*256);int used=0;
  try{if(NtQuerySystemInformation(8,p,48*256,out used)!=0)return null;
   var rows=new long[used/48][];for(int i=0;i<rows.Length;i++)rows[i]=Enumerable.Range(0,5).Select(j=>Marshal.ReadInt64(p,i*48+j*8)).ToArray();return rows;
  }finally{Marshal.FreeHGlobal(p);}
 }
 public static string Diff(long[][] a,long[][] b){
  if(a==null||b==null||a.Length!=b.Length)return L.T("无每核数据");
  var sb=new StringBuilder();
  foreach(var c in Cache()){
   long[] v=new long[5];var ids=new List<int>();
   for(int i=0;i<Math.Min(a.Length,64);i++)if((c.Key & (1UL<<i))!=0){ids.Add(i);for(int j=0;j<5;j++)v[j]+=b[i][j]-a[i][j];}
   double total=v[1]+v[2];if(total<=0)continue;
   sb.AppendFormat(L.T("L3 {0} MB · 逻辑处理器 {1} · 总占用 {2:F1}% · DPC {3:F3}% · 中断 {4:F3}%\r\n"),c.Value,string.Join(",",ids),100-100*v[0]/total,100*v[3]/total,100*v[4]/total);
  }return sb.ToString();
 }
 public static string Baseline(){
  var sb=new StringBuilder();var a=Snap();var k=Keys();
  sb.AppendLine(L.T("主屏 ")+Display.Read()+L.T(" · 电源 ")+L.T(Power.Name(Power.Current())));
  sb.AppendFormat(L.T("筛选键 {0} · 接受 {1} ms · 重复起始 {2} ms · 重复间隔 {3} ms · 去抖 {4} ms\r\n"),k[1]&1,k[2],k[3],k[4],k[5]);
  var samples=new List<ulong>();for(int i=0;i<12;i++){System.Threading.Thread.Sleep(250);var p=Parked();if(p.HasValue)samples.Add(p.Value);}
  sb.AppendLine(Diff(a,Snap()));sb.AppendLine(ParkReport(samples));return sb.ToString();
 }
 public static string Memory(){
  const int n=1<<22; int[] x=new int[n*16];int[] perm=Enumerable.Range(0,n).ToArray();
  Random r=new Random(812);for(int i=n-1;i>0;i--){int j=r.Next(i+1);int h=perm[i];perm[i]=perm[j];perm[j]=h;}
  for(int i=0;i<n;i++)x[perm[i]*16]=perm[(i+1)%n]*16;
  int pos=0;var ns=new List<double>();
  for(int k=0;k<4;k++){var sw=Stopwatch.StartNew();for(int i=0;i<n;i++)pos=x[pos];sw.Stop();if(k>0)ns.Add(sw.Elapsed.TotalMilliseconds*1000000/n);}
  GC.KeepAlive(pos);return L.T("256 MiB · 随机依赖读取 ns/次：")+string.Join(", ",ns.Select(x1=>x1.ToString("F1")))+L.T(" · 中位 ")+ns.OrderBy(y=>y).ElementAt(1).ToString("F1");
 }
#if PROBE
 public static void Main(){Console.WriteLine(Baseline());Console.WriteLine(Memory());}
#endif
}

