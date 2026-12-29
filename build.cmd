@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /target:winexe /platform:x64 /win32icon:src\icon.ico /resource:src\compact.js,compact.js /resource:src\widget.js,widget.js /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /optimize+ /out:messengur.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll src\Messengur.cs src\Updates.cs src\ChatBridge.cs src\Bundle.cs
