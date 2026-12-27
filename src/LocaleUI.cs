using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
partial class Hub {
 readonly List<Action> translations=new List<Action>();
 Action localizeTray;
 bool intro=true;
 void Collect(DependencyObject d){
  var block=d as TextBlock;
  var item=d as ContentControl;
  var el=d as FrameworkElement;
  if(block!=null){
   string key=block.Text;
   if(L.Known(key))translations.Add(()=>block.Text=L.T(key));
  }
  if(item!=null){
   string key=item.Content as string;
   if(L.Known(key))translations.Add(()=>item.Content=L.T(key));
  }
  if(el!=null){
   string tip=el.ToolTip as string;
   if(L.Known(tip))translations.Add(()=>el.ToolTip=L.T(tip));
  }
  foreach(object child in LogicalTreeHelper.GetChildren(d))if(child is DependencyObject)Collect((DependencyObject)child);
 }
 void Labels(){
  foreach(var update in translations)update();
  Btn("Language").Content=L.Chinese?"English":"中文";
  Btn("Slow").Content=L.T("采样  ")+poll.Interval.TotalSeconds+L.T(" 秒");
  if(localizeTray!=null)localizeTray();
 }
 void InitLanguage(){
  Collect(w);
  foreach(ComboBoxItem option in choice.Items){
   string key=option.Content.ToString();
   string[] en={"Dual CCD parking comparison · No PresentMon","A/D Filter Keys comparison · No PresentMon","PresentMon / Current configuration · 60 s","PresentMon / Filter Keys comparison","PresentMon / Core parking comparison","PresentMon / Current vs Competitive AC"};
   int index=choice.Items.IndexOf(option);
   translations.Add(()=>option.Content=L.Chinese?key:en[index]);
  }
  Labels();
  Btn("Language").Click+=(a,e)=>{try{ChangeLanguage(true);}catch(Exception ex){Error(ex);}};
 }
 void ChangeLanguage(bool persist){
  if(busy)return;
  if(persist)L.Save(!L.Chinese);else L.Chinese=!L.Chinese;
  Labels();Labels5();if(current5.EndsWith("5"))Open5(current5);else
  Page(Get<Grid>("Tests").Visibility==Visibility.Visible,Get<Grid>("Monitor").Visibility==Visibility.Visible);
  Selection();UpdateRate();Sync();
  if(intro){output.Clear();Intro();}
  Btn("Slow").Content=L.T("采样  ")+poll.Interval.TotalSeconds+L.T(" 秒");
  Btn("Mark").Content=L.T(reference.HasValue?"清除基准":"记录显卡基准");
  Btn("Pause").Content=L.T(paused?"继续监测":"暂停监测");
  if(history.Count>0){
   var last=history[history.Count-1];
   RenderValues(last);Energy(last);
   if(Get<Grid>("Monitor").Visibility!=Visibility.Visible)RenderChart(last);
  }
  if(paused){Txt("Stamp",L.T("已暂停 · 保留上次读数"));Txt("GPU",L.T("监测已暂停"));Txt("Bus","");}
  else Poll();
 }
}

