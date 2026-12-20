using System;
using System.IO;
class LanguageTests {
 static void Main(){
  L.Preference=Path.Combine(Path.GetTempPath(),"ShiftTest-"+Guid.NewGuid()+".txt");
  try{
   L.Load();if(L.Chinese||L.T("电源模式")!="Power modes")throw new Exception();
   L.Save(true);L.Chinese=false;L.Load();if(!L.Chinese||L.T("电源模式")!="电源模式")throw new Exception();
   L.Save(false);L.Chinese=true;L.Load();if(L.Chinese)throw new Exception();
   Console.WriteLine("PASS default EN, save/load Chinese, return to EN");
  }finally{File.Delete(L.Preference);}
 }
}
