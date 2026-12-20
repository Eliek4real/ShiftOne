using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Linq;

public static partial class Cooling {
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] static extern int nvmlInit_v2();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] static extern int nvmlShutdown();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetHandleByIndex_v2(uint i,out IntPtr dev);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetTemperature(IntPtr dev,uint type,out uint t);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetFanSpeed(IntPtr dev,out uint speed);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetPowerUsage(IntPtr dev,out uint mw);
    public static string Folder { get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiftMode");} }
    public static string Signal { get {return Path.Combine(Folder,"Shift.sensor");} }
    public static void WriteSignal(bool office){
        Directory.CreateDirectory(Folder);
        string tmp=Signal+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,office?"0":"100",System.Text.Encoding.ASCII);
            if(File.Exists(Signal))File.Replace(tmp,Signal,null);
            else File.Move(tmp,Signal);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}




