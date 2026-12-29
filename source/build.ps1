# Compiles the generator. Needs SOLIDWORKS 2026 and its two interop DLLs copied into ..\build
# (they come with SOLIDWORKS, in its api\redist folder).
# Then, with SOLIDWORKS open:  build\jz.exe . parts ; build\jz.exe . groups ; build\jz.exe . steps ; build\jz.exe . check ; build\jz.exe . engine ; build\jz.exe . motion
$root = Split-Path $PSScriptRoot
$b = Join-Path $root 'build'
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 "/out:$b\jz.exe" "/r:$b\SolidWorks.Interop.sldworks.dll" "/r:$b\SolidWorks.Interop.swconst.dll" /r:System.Drawing.dll "$PSScriptRoot\*.cs"
