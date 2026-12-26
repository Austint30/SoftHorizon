@echo off
setlocal
for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VS=%%i"
call "%VS%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
if not exist obj mkdir obj
for %%f in (msvcp140.dll vcruntime140.dll vcruntime140_1.dll) do copy /y "%VCToolsRedistDir%x64\Microsoft.VC143.CRT\%%f" obj\ >nul || exit /b 1
cl /nologo /c /O1 /MT /std:c++17 /EHsc /utf-8 /DUNICODE /D_UNICODE /Foobj\HorizonUI.obj Native\UI.cpp || exit /b 1
lib /nologo /OUT:obj\HorizonUI.lib obj\HorizonUI.obj || exit /b 1
endlocal
dotnet publish -c Release %*

