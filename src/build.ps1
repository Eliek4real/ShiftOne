param([switch]$Preview)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot;try {
$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$extra=@()
if($Preview){$extra+= "/define:PREVIEW"}else{$extra+="/win32manifest:app.manifest"}
& "$fw\csc.exe" @extra /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /out:ShiftOne.exe /win32icon:Shift.ico /resource:UI.xaml,UI.xaml /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.ServiceProcess.dll /r:System.Xml.Linq.dll /r:System.Management.dll App.cs Aaa.cs Auto61.cs Tune6.cs MemoryLab.cs Competitive.cs Center.cs Gaming.cs Studio.cs AutoShift.cs LoginTask.cs Language.cs LocaleUI.cs Extras.cs Live.cs CpuMeter.cs Power.cs Modes.cs Display.cs Cooling.cs Input.cs Stats.cs Probe.cs ccd.cs lite.cs bench.cs
if($LASTEXITCODE -ne 0){throw "Build failed"}



}finally{Pop-Location}





