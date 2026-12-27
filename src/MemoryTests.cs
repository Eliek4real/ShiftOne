using System;
class MemoryTests {
 static int count;
 static void Assert(bool ok){if(!ok)throw new Exception("Memory "+count);count++;}
 static void Main(){
  Assert(RamMath.TypeOf(26)==4);Assert(RamMath.TypeOf(34)==5);Assert(RamMath.TypeOf(35)==0);
  Assert(RamMath.Common(new[]{4,5})==0);Assert(RamMath.Common(new[]{3200,3200})==3200);
  Assert(RamMath.Ns(16,3200)==10);Assert(RamMath.Ns(30,6000)==10);
  Assert(RamMath.Scale(16,3200,3600)==18);Assert(RamMath.Scale(17,3200,3600)==20);
  Assert(RamMath.Scale(560,3200,3200)==560);Assert(!RamMath.Rate(4,8000));Assert(!RamMath.Rate(5,2666));
  Assert(RamMath.Rate(4,2666));Assert(RamMath.Rate(5,6000));
  Console.WriteLine("PASS DDR4/5: "+count);
 }
}
