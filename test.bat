@echo off
setlocal
cd /d "%~dp0"

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo csc.exe was not found. This script needs the .NET Framework 4.x compiler.
    exit /b 1
)
"%CSC%" /nologo /target:exe /out:tests\TestRunner.exe ^
  src\Localization.cs src\Theme.cs src\XrdData.cs src\XrdAtomicIO.cs src\XrdBaseline.cs ^
  src\SpaceGroup.cs src\SpaceGroupData.cs src\SpaceGroupStandardData.cs ^
  src\XrdScattering.cs src\ScatteringData.cs ^
  src\XrdAnomalous.cs src\AnomalousData.cs ^
  src\XrdResolution.cs src\XrdCif.cs src\XrdRefine.cs ^
  src\XrdCrystallite.cs src\XrdCrystallinity.cs src\XrdKa2Strip.cs ^
  src\XrdDspacing.cs src\XrdProject.cs src\XrdLog.cs src\XrdSettings.cs src\CurvePlotPanel.cs ^
  tests\TestRunner.cs tests\RegressionTests.cs tests\FixRegressionTests.cs tests\AuditRegressionTests.cs ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Xml.Linq.dll /r:System.IO.Compression.dll /r:System.Runtime.Serialization.dll
if %ERRORLEVEL% neq 0 exit /b %ERRORLEVEL%
set "EXAMPLES_ROOT=%CD%"
if not exist "%EXAMPLES_ROOT%\examples\public-xrd\amethyst_quartz.xy" (
    if exist "%CD%\Xplore 2.0\examples\public-xrd\amethyst_quartz.xy" (
        set "EXAMPLES_ROOT=%CD%\Xplore 2.0"
    )
)
tests\TestRunner.exe "%EXAMPLES_ROOT%"
exit /b %ERRORLEVEL%