param([Parameter(Mandatory=$true)][string]$KSP)
$ErrorActionPreference='Stop'
$m=Join-Path $KSP 'KSP_x64_Data/Managed'
$j=Join-Path $KSP 'GameData/MechJeb2/Plugins'
$refs=@('Assembly-CSharp','UnityEngine','UnityEngine.UI','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','UnityEngine.InputLegacyModule','UnityEngine.CoreModule','UnityEngine.PhysicsModule')|ForEach-Object {"/r:$m\$_.dll"}
$src=Get-ChildItem "$PSScriptRoot/Source" -Filter '*.cs'|Where-Object Name -ne 'FlightTest.cs'|ForEach-Object FullName
$out=Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Path $out -Force|Out-Null
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library @refs "/r:$j\MechJebLib.dll" "/out:$out\RSSMassDriver.dll" @src
if($LASTEXITCODE){throw 'Plugin build failed'}
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/r:$j\MechJebLib.dll" "/out:$out\FlightTest.exe" "$PSScriptRoot\Source\Guidance.cs" "$PSScriptRoot\Source\FlightTest.cs"
if($LASTEXITCODE){throw 'Test build failed'}
Copy-Item "$j\MechJebLib.dll","$j\alglib.dll" $out -Force
& "$out\FlightTest.exe"
if($LASTEXITCODE){throw 'Flight tests failed'}
