$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
New-Item -ItemType Directory out/Windows -Force | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /target:winexe /optimize+ /out:out\Windows\M3U8.exe Windows\Converter.cs
if ($LASTEXITCODE) {throw 'Build failed'}
Compress-Archive -Path out/Windows/M3U8.exe,README.md,LICENSE,ThirdParty -DestinationPath out/M3U8-Windows-x64.zip -Force

