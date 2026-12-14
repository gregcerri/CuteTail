@echo off
rem Builds dist\CuteTail (a self-contained exe that needs no .NET on the target PC) and dist\CuteTail-win-x64.zip.
rem Published releases are built by .github\workflows\release.yml instead: keep the publish options of the two the same.
setlocal
cd /d "%~dp0"

dotnet test tests\CuteTail.Tests || goto :error

if exist dist\CuteTail\CuteTail.exe del /q dist\CuteTail\CuteTail.exe
rem Start-up speed: the exe is not compressed (unpacking it took about half a second at every start; the zip
rem compresses it anyway) and the code is precompiled (ReadyToRun), so little is left to compile at start.
dotnet publish src\CuteTail -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=false -p:PublishReadyToRun=true -p:DebugType=none -o dist\CuteTail || goto :error
rem The terminal control package ships debug symbols that are not needed to run.
del /q dist\CuteTail\*.pdb 2>nul
copy /y LEGGIMI.txt dist\CuteTail\ >nul
copy /y README.txt dist\CuteTail\ >nul
copy /y LICENSE dist\CuteTail\LICENSE.txt >nul
copy /y THIRD-PARTY-NOTICES.md dist\CuteTail\ >nul

if exist dist\CuteTail-win-x64.zip del /q dist\CuteTail-win-x64.zip
rem The antivirus may still be scanning the new exe: retry a few times, and fail for real if it never works.
powershell -NoProfile -Command "for ($i = 0; $i -lt 6; $i++) { try { Compress-Archive -Path 'dist\CuteTail' -DestinationPath 'dist\CuteTail-win-x64.zip' -Force -ErrorAction Stop; exit 0 } catch { Start-Sleep -Seconds 5 } }; Write-Host 'Could not create the zip: a file is still in use.'; exit 1" || goto :error

echo.
echo Done: dist\CuteTail  and  dist\CuteTail-win-x64.zip
exit /b 0

:error
echo.
echo Build failed.
exit /b 1
