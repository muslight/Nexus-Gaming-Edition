@echo off
cd /d "%~dp0"
set "C=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%C%" /codepage:65001 /target:winexe /win32icon:Nexus.ico /r:System.Management.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:"Nexus Gaming Edition 0.16.1.exe" Nexus.cs Memory.cs Benchmark.cs Frames.cs Minimal.cs Overlay.cs Gaming.cs /resource:Concept.png,Concept.png || exit /b 1
makensis core.nsi || exit /b 1
"%C%" /codepage:65001 /target:winexe /win32icon:Nexus.ico /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:Core.exe,Core.exe /out:Nexus-Gaming-Edition-0.16.1-Setup.exe Setup.cs
