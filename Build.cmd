@echo off
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /r:System.Web.Extensions.dll /r:System.Security.dll /out:MoviePresence.new.exe AtlanticRPC.cs Metadata.cs
