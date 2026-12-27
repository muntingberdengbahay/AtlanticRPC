@echo off
for %%B in (Chromium Helium Google\Chrome) do (
 reg add "HKCU\Software\%%B\NativeMessagingHosts\bz.atlantic.presence" /ve /t REG_SZ /d "%~dp0host.json" /f || exit /b 1
)
echo Registration complete.
