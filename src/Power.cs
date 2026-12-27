using System;
using System.Text;
using System.Linq;
using System.ComponentModel;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public sealed class Plan {
    public Guid Id;
    public string Name;
    public override string ToString(){return Name;}
}

public static class Power {
    static readonly IntPtr Z = IntPtr.Zero;
    const string Lib="powrprof.dll";
    [DllImport(Lib)] static extern uint PowerGetActiveScheme(IntPtr root,out IntPtr p);
    [DllImport(Lib)] static extern uint PowerSetActiveScheme(IntPtr root,ref Guid id);
    [DllImport(Lib)] static extern uint PowerDuplicateScheme(IntPtr root,ref Guid from,out IntPtr p);
    [DllImport(Lib)] static extern uint PowerDeleteScheme(IntPtr root,ref Guid id);
    [DllImport(Lib)] static extern uint PowerEnumerate(IntPtr root,IntPtr plan,IntPtr sub,int type,uint i,out Guid data,ref uint size);
    [DllImport(Lib)] static extern uint PowerReadFriendlyName(IntPtr root,ref Guid id,IntPtr sub,IntPtr setting,byte[] data,ref uint size);
    [DllImport(Lib)] static extern uint PowerWriteFriendlyName(IntPtr root,ref Guid id,IntPtr sub,IntPtr setting,byte[] data,uint size);
    [DllImport(Lib)] static extern uint PowerWriteACValueIndex(IntPtr root,ref Guid id,ref Guid sub,ref Guid key,uint v);
    [DllImport(Lib)] static extern uint PowerReadACValueIndex(IntPtr root,ref Guid id,ref Guid sub,ref Guid key,out uint v);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
    public static readonly Guid Balanced=new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
    public static bool OnAC(){return System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online;}
    public static readonly Guid High=new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    public static readonly Guid Saver=new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");
    public static readonly Guid Cpu=new Guid("54533251-82be-4824-96c1-47b60b740d00");
    public static readonly Guid Boost=new Guid("be337238-0d82-4146-a960-4f3749d470c7");
    public static readonly Guid Max=new Guid("bc5038f7-23e0-4960-96da-33abaf5935ec");
    public static readonly Guid Sleep=new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20"), Video=new Guid("7516b95f-f776-4464-8c53-06167f40cc99");
    public static readonly Guid Standby=new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da"),Hibernate=new Guid("9d7815a6-7ee4-497e-8888-515a05f02364"),Unattended=new Guid("7bc4a2f9-d8fc-4469-b07b-33eb785aaca0"),Display=new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e");
    public static readonly Guid Aspm=new Guid("ee12f906-d277-404b-b6da-e5fa1a576df5"), Pcie=new Guid("501a4d13-42af-4429-9fd1-a8218c268e20"); static Guid Group(Guid k){return k==Aspm?Pcie: k==Display?Video:k==Standby||k==Hibernate||k==Unattended?Sleep:Cpu;}
    public static readonly Guid ParkMin=new Guid("0cc5b647-c1df-4637-891a-dec35c318583");
    public static string Label(string mode){
        if(mode=="test")return "Shift CCD · 高性能 50%";
        if(mode=="frame")return "ShiftBench · 临时停放对照";
        return "Shift One · "+Modes.Title(mode);
    }
    public static Dictionary<Guid,uint> Values(string mode){
        // Preserve Balanced core parking, PCIe, sleep and display policies.
        if(mode=="ecogame"||mode=="aaa")return new Dictionary<Guid,uint>{
            {new Guid("893dee8e-2bef-41e0-89c6-b55d0929964c"),5},
            {Max,100},{Boost,1},{Competitive.Epp,mode=="aaa"?70u:50u},
            {new Guid("5d76a2ca-e8c0-402f-a133-2158492d58ad"),0}
        };
        if(mode=="esports")return Competitive.Policy(Competitive.Hybrid);
        if(mode=="test"||mode=="frame"||mode=="ccd")return new Dictionary<Guid,uint>{{ParkMin,50}};
        if(mode=="flex"||mode=="arena"||mode=="thermal"){
            bool eco=mode=="flex",fast=mode=="arena";
            var policy=new Dictionary<Guid,uint>{
                {new Guid("893dee8e-2bef-41e0-89c6-b55d0929964c"),5},
                {Max,100},{Boost,eco?1u:fast?2u:0u},{Aspm,eco?2u:0u},
                {new Guid("36687f9e-e3a5-4dbf-b1dc-15eb381c6863"),eco?80u:fast?10u:35u},
                {new Guid("5d76a2ca-e8c0-402f-a133-2158492d58ad"),0}
            };
            if(eco){policy[Display]=180;policy[ParkMin]=5;}
            else policy[new Guid("94d3a615-a899-4ac5-ae2b-e4d8f634367f")]=1;
            return policy;
        }
        bool night=mode=="eco70"||mode=="night"||mode=="steam";
        var v=new Dictionary<Guid,uint>{
            {new Guid("893dee8e-2bef-41e0-89c6-b55d0929964c"),0},
            {Max,mode=="night"?25u:mode=="office"?80u:60u},{Boost,0},
            {new Guid("94d3a615-a899-4ac5-ae2b-e4d8f634367f"),0},
            {new Guid("36687f9e-e3a5-4dbf-b1dc-15eb381c6863"),night?100u:mode=="office"?85u:95u},
            {new Guid("5d76a2ca-e8c0-402f-a133-2158492d58ad"),0}
        };
        if(night){v[ParkMin]=5;v[Standby]=v[Hibernate]=v[Unattended]=0;v[Display]=60;} if(mode=="eco70"){v[Max]=10;v[Display]=30;v[ParkMin]=0;v[Aspm]=2;}
        return v;
    }
    static void Check(uint rc,string action) {
        if(rc!=0) throw new Exception(action+L.T("失败 (")+rc+") "+new Win32Exception((int)rc).Message+(rc==5?L.T(" 请右键以管理员身份运行。"):""));
    }
    static Guid Unpack(IntPtr p) {
        try{return (Guid)Marshal.PtrToStructure(p,typeof(Guid));}
        finally{LocalFree(p);}
    }
    public static Guid Current() {
        IntPtr p; Check(PowerGetActiveScheme(Z,out p),L.T("读取当前电源计划"));return Unpack(p);
    }
    public static string Name(Guid id) {
        uint size=4096; byte[] buf=new byte[size];
        if(PowerReadFriendlyName(Z,ref id,Z,Z,buf,ref size)!=0)return id.ToString();
        return Encoding.Unicode.GetString(buf,0,(int)size).TrimEnd('\0');
    }
    public static List<Plan> All() {
        var plans=new List<Plan>();
        for(uint i=0;;i++){
            Guid id;uint size=16;
            uint rc=PowerEnumerate(Z,Z,Z,16,i,out id,ref size);
            if(rc==259)break;
            Check(rc,L.T("列出电源计划"));
            plans.Add(new Plan{Id=id,Name=Name(id)});
        }
        return plans;
    }
    public static uint Read(Guid id,Guid key) {
        Guid cpu=Group(key);uint v; Check(PowerReadACValueIndex(Z,ref id,ref cpu,ref key,out v),L.T("读取电源参数"));return v;
    }
    public static bool Valid(Guid id,string mode) {
        return id!=Guid.Empty && Name(id)==Label(mode) && Values(mode).All(x=>Read(id,x.Key)==x.Value);
    }
    public static Guid Create(Guid source,string mode) {
        IntPtr p;
        Check(PowerDuplicateScheme(Z,ref source,out p),L.T("复制电源计划"));
        Guid id=Unpack(p);
        try{
            var name=Encoding.Unicode.GetBytes(Label(mode)+"\0");
            Check(PowerWriteFriendlyName(Z,ref id,Z,Z,name,(uint)name.Length),L.T("命名电源计划"));
            foreach(var item in Values(mode)){
                Guid key=item.Key,cpu=Group(key);
                Check(PowerWriteACValueIndex(Z,ref id,ref cpu,ref key,item.Value),L.T("配置电源计划"));
            }
            if(!Valid(id,mode))throw new Exception(L.T("电源计划校验失败。"));
            return id;
        }catch{PowerDeleteScheme(Z,ref id);throw;}
    }
    public static void Remove(Guid id,string mode) {
        if(id!=Guid.Empty && (Name(id)==Label(mode)) && Current()!=id)
            Check(PowerDeleteScheme(Z,ref id),L.T("清理电源副本"));
    }
    public static void Activate(Guid id) {
        if(Current()!=id) Check(PowerSetActiveScheme(Z,ref id),L.T("切换电源计划"));
        if(Current()!=id) throw new Exception(L.T("系统未保持所选电源计划。请检查其他电源管理软件。"));
    }
}







