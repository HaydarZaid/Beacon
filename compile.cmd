@echo off
setlocal
set "fx=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "meta=%WINDIR%\System32\WinMetadata"
"%fx%\csc.exe" /nologo /platform:x64  /r:"%fx%\System.Runtime.InteropServices.WindowsRuntime.dll" /r:"%fx%\System.Runtime.dll" /r:sdk\ref\netstandard2.0\Windows.Foundation.FoundationContract.winmd /r:sdk\ref\netstandard2.0\Windows.Foundation.UniversalApiContract.winmd /r:"%fx%\System.Threading.Tasks.dll" %*


