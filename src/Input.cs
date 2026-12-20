using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Diagnostics;

class InputWindow:Form{
 [StructLayout(LayoutKind.Sequential)]struct Device{public ushort page,usage;public uint flags;public IntPtr handle;}
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterRawInputDevices(Device[] d,uint num,uint len);
 [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr h,uint cmd,IntPtr p,ref uint len,uint hdr);
 IntPtr buf=Marshal.AllocHGlobal(256);
 Label keys,mouse,info;
 List<double> both=new List<double>(),empty=new List<double>();
 int mask,last,count;double changed,begin,peak;
 Stopwatch clock=Stopwatch.StartNew();
 bool finished;
 static string Med(List<double> nums){return nums.Count==0?"—":nums.OrderBy(x=>x).ElementAt(nums.Count/2).ToString("F1")+" ms";}
 void Record(int bit,bool down){
  int next=down?mask|bit:mask&~bit;if(next==mask)return;
  double t=clock.Elapsed.TotalMilliseconds;
  if(mask==1||mask==2){last=mask;changed=t;}
  else if(last!=0&&next!=last&&t-changed<500)(mask==3?both:empty).Add(t-changed);
  mask=next;
  keys.Text=((mask&1)!=0?"[ A ]":"  ·  ")+"       "+((mask&2)!=0?"[ D ]":"  ·  ");
  info.Text=string.Format(L.T("两键重叠   {0} 次   ·   中位 {1}\r\n两键都松开   {2} 次   ·   中位 {3}"),both.Count,Med(both),empty.Count,Med(empty));
 }
 public InputWindow(){
  Text=L.T("Shift  /  键鼠测试");StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(558,360);Font=new Font("Microsoft YaHei UI",10);BackColor=Color.FromArgb(22,27,37);ForeColor=Color.White;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  Make(18,52,L.T("先交替按 A / D 约 30 次，再连续快速画圈 5 秒。\r\n只统计本窗口前台的输入，不保存按键记录。"));
  keys=Make(78,53,"·           ·");keys.Font=new Font("Segoe UI",22,FontStyle.Bold);keys.ForeColor=Color.PaleGreen;
  info=Make(135,60,L.T("等待换向"));mouse=Make(203,44,L.T("等待鼠标移动"));mouse.ForeColor=Color.LightSteelBlue;
  Make(252,90,L.T("换向间隔只计 500 ms 内的相邻反向操作。重叠和空档反映按法、\r\n触发与释放的组合，不能单独证明键盘延迟。\r\n鼠标数值是 Windows 收到的移动报告频率，非 USB 标称值。"));
  Shown+=(s,e)=>{if(!RegisterRawInputDevices(new[]{new Device{page=1,usage=2,handle=Handle},new Device{page=1,usage=6,handle=Handle}},2,(uint)Marshal.SizeOf(typeof(Device))))MessageBox.Show(L.T("无法注册键鼠输入。"));};
  Deactivate+=(s,e)=>{mask=last=count=0;keys.Text="·           ·";};
  FormClosed+=(s,e)=>{finished=true;RegisterRawInputDevices(new[]{new Device{page=1,usage=2,flags=1},new Device{page=1,usage=6,flags=1}},2,(uint)Marshal.SizeOf(typeof(Device)));Marshal.FreeHGlobal(buf);};
 }
 Label Make(int top,int height,string text){var l=new Label{Location=new Point(12,top),Size=new Size(534,height),TextAlign=ContentAlignment.MiddleCenter,Text=text};Controls.Add(l);return l;}
 protected override void WndProc(ref Message msg){
  if(msg.Msg==255&&!finished&&Form.ActiveForm==this){
   uint size=256;uint read=GetRawInputData(msg.LParam,0x10000003,buf,ref size,24);
   if(read>=40&&read<=256){
    int type=Marshal.ReadInt32(buf);
    if(type==1){int key=Marshal.ReadInt16(buf,30);if(key==65||key==68)Record(key==65?1:2,(Marshal.ReadInt16(buf,26)&1)==0);}
    if(type==0&&read>=48&&(Marshal.ReadInt32(buf,36)!=0||Marshal.ReadInt32(buf,40)!=0)){
      double now=clock.Elapsed.TotalMilliseconds;
      if(count==0)begin=now;
      count++;
      if(now-begin>=1000){double hz=(count-1)*1000.0/(now-begin);peak=Math.Max(hz,peak);mouse.Text=string.Format(L.T("移动报告   {0:F0} 次/秒     ·     最高一秒约 {1:F0} 次/秒"),hz,peak);count=0;}
    }
   }
  }base.WndProc(ref msg);
 }
}

