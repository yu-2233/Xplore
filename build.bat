@echo off
setlocal
cd /d "%~dp0"

set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FW%\csc.exe" (
    echo csc.exe was not found. This script needs the .NET Framework 4.x compiler
    echo that ships with Windows 10/11.
    exit /b 1
)

"%FW%\csc.exe" /nologo /target:winexe /optimize+ ^
    /win32manifest:"%~dp0src\app.manifest" ^
    /r:System.dll ^
    /r:System.Core.dll ^
    /r:System.Drawing.dll ^
    /r:System.Windows.Forms.dll ^
    /r:System.Xml.dll ^
    /r:System.Xml.Linq.dll ^
    /r:System.IO.Compression.dll ^
    /r:System.Runtime.Serialization.dll ^
    /out:"%~dp0Xplore 2.0\Xplore.exe" ^
    "%~dp0src\Program.cs" ^
    "%~dp0src\Localization.cs" ^
    "%~dp0src\Theme.cs" ^
    "%~dp0src\MainForm.Language.cs" ^
    "%~dp0src\MainForm.Xrd.cs" ^
    "%~dp0src\XrdData.cs" ^
    "%~dp0src\XrdAtomicIO.cs" ^
    "%~dp0src\XrdBaseline.cs" ^
    "%~dp0src\CurvePlotPanel.cs" ^
    "%~dp0src\XrdBatchForm.cs" ^
    "%~dp0src\SpaceGroup.cs" ^
    "%~dp0src\SpaceGroupData.cs" ^
    "%~dp0src\SpaceGroupStandardData.cs" ^
    "%~dp0src\XrdScattering.cs" ^
    "%~dp0src\ScatteringData.cs" ^
    "%~dp0src\XrdAnomalous.cs" ^
    "%~dp0src\AnomalousData.cs" ^
    "%~dp0src\XrdResolution.cs" ^
    "%~dp0src\XrdCif.cs" ^
    "%~dp0src\XrdRefine.cs" ^
    "%~dp0src\XrdRefinePlotPanel.cs" ^
    "%~dp0src\XrdRefineForm.cs" ^
    "%~dp0src\XrdCrystallite.cs" ^
    "%~dp0src\XrdCrystallinity.cs" ^
    "%~dp0src\XrdKa2Strip.cs" ^
    "%~dp0src\XrdDspacing.cs" ^
    "%~dp0src\XrdProject.cs" ^
    "%~dp0src\XrdLog.cs" ^
    "%~dp0src\XrdSettings.cs"

if errorlevel 1 (
    echo.
    echo Build failed.
    exit /b 1
)

echo.
echo Built Xplore 2.0\Xplore.exe successfully.
exit /b 0