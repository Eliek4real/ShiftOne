using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;

internal static class LoginTask {
    const string Tag = "ShiftOne desktop /tray";
    static readonly string Exe = Assembly.GetExecutingAssembly().Location;
    static readonly string Sid = WindowsIdentity.GetCurrent().User.Value;
    static readonly string Name = "ShiftOne-Login-" + Sid;

    static dynamic Connect() {
        dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        scheduler.Connect();
        return scheduler;
    }

    static dynamic Read(dynamic folder) {
        dynamic task;
        try { task = folder.GetTask(Name); }
        catch (FileNotFoundException) { return null; }
        catch (COMException ex) {
            if (ex.ErrorCode == unchecked((int)0x80070002)) return null;
            throw;
        }
        if (task.Definition.RegistrationInfo.Description != Tag)
            throw new InvalidOperationException("Task name already in use: " + Name);
        return task;
    }

    static bool Matches(dynamic task) {
        if (task == null || !task.Enabled) return false;
        dynamic d = task.Definition;
        return d.Actions.Count == 1 && d.Actions[1].Arguments == "/tray"
            && String.Equals((string)d.Actions[1].Path, Exe, StringComparison.OrdinalIgnoreCase)
            && d.Triggers.Count == 1 && d.Triggers[1].Type == 9 && d.Triggers[1].Enabled;
    }

    internal static bool Active() {
        return Matches(Read(Connect().GetFolder(@"\")));
    }

    internal static bool Toggle() {
        dynamic service = Connect();
        dynamic folder = service.GetFolder(@"\");
        dynamic old = Read(folder);
        if (Matches(old)) {
            folder.DeleteTask(Name, 0);
            return false;
        }
        dynamic d = service.NewTask(0);
        d.RegistrationInfo.Description = Tag;
        d.Principal.UserId = Sid;
        d.Principal.LogonType = 3;
        d.Principal.RunLevel = 1;
        d.Settings.DisallowStartIfOnBatteries = false;
        d.Settings.StopIfGoingOnBatteries = false;
        d.Settings.ExecutionTimeLimit = "PT0S";
        d.Settings.MultipleInstances = 2;
        dynamic trigger = d.Triggers.Create(9);
        trigger.UserId = Sid;
        dynamic action = d.Actions.Create(0);
        action.Path = Exe;
        action.WorkingDirectory = Path.GetDirectoryName(Exe);
        action.Arguments = "/tray";
        folder.RegisterTaskDefinition(Name, d, old == null ? 2 : 4, Sid, null, 3);
        return Active();
    }
}
