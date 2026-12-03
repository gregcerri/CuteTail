@echo off
rem Builds dist\LogFlowStudio (a self-contained exe that needs no .NET on the target PC) and dist\LogFlowStudio-win-x64.zip.
setlocal
cd /d "%~dp0"

dotnet test tests\LogFlowStudio.Tests || goto :error

if exist dist\LogFlowStudio\LogFlowStudio.exe del /q dist\LogFlowStudio\LogFlowStudio.exe
dotnet publish src\LogFlowStudio -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist\LogFlowStudio || goto :error
rem The terminal control package ships debug symbols that are not needed to run.
del /q dist\LogFlowStudio\*.pdb 2>nul
copy /y LEGGIMI.txt dist\LogFlowStudio\ >nul
copy /y README.txt dist\LogFlowStudio\ >nul
copy /y LICENSE dist\LogFlowStudio\LICENSE.txt >nul
copy /y THIRD-PARTY-NOTICES.md dist\LogFlowStudio\ >nul

if exist dist\LogFlowStudio-win-x64.zip del /q dist\LogFlowStudio-win-x64.zip
rem The antivirus may still be scanning the new exe: retry a few times, and fail for real if it never works.
powershell -NoProfile -Command "for ($i = 0; $i -lt 6; $i++) { try { Compress-Archive -Path 'dist\LogFlowStudio' -DestinationPath 'dist\LogFlowStudio-win-x64.zip' -Force -ErrorAction Stop; exit 0 } catch { Start-Sleep -Seconds 5 } }; Write-Host 'Could not create the zip: a file is still in use.'; exit 1" || goto :error

echo.
echo Done: dist\LogFlowStudio  and  dist\LogFlowStudio-win-x64.zip
exit /b 0

:error
echo.
echo Build failed.
exit /b 1
