using System;
using System.Runtime.InteropServices;

public static class Display {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplaySettings(string name,int i,IntPtr mode);
    public static string Read(){
        IntPtr buf=Marshal.AllocHGlobal(220);
        try{
            Marshal.WriteInt16(buf,68,220);Marshal.WriteInt16(buf,70,0);
            if(!EnumDisplaySettings(null,-1,buf))return L.T("保持不变");
            return Marshal.ReadInt32(buf,172)+" × "+Marshal.ReadInt32(buf,176)+"   /   "+Marshal.ReadInt32(buf,184)+" Hz";
        }finally{Marshal.FreeHGlobal(buf);}
    }
}

