@echo off
setlocal
cd /d "%~dp0"
if exist "StripStudio-0.2.1.exe" goto run
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%compiler%" (
 echo Windows .NET Framework 4.x compiler is required.
 pause
 exit /b 1
)
"%compiler%" /nologo /target:winexe /optimize+ /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /out:StripStudio.build.exe StripStudio.cs EffectEngine.cs CabinetDesigner.cs CabinetHardwareTest.cs CabinetArtworkView.cs CabinetTechnicalDrawing.cs DofLedMapping.cs PortableStorage.cs CabinetSetupWizard.cs
if errorlevel 1 goto failed
move /y StripStudio.build.exe StripStudio-0.2.1.exe >nul
if errorlevel 1 goto failed
:run
start "" "%~dp0StripStudio-0.2.1.exe"
exit /b 0
:failed
echo Build failed. Extract the ZIP to a writable folder and retry.
pause
exit /b 1
