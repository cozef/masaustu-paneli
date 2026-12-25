# İndirilecek paketi yapar: .NET içindedir, kullanan ayrıca bir şey kurmaz.
# Çalıştır: powershell -ExecutionPolicy Bypass -File araclar\paketle.ps1 -Cikti <klasör>
param([Parameter(Mandatory)][string]$Cikti)
$ErrorActionPreference = 'Stop'
$kok = Split-Path $PSScriptRoot
$proje = Join-Path $kok 'kaynak\MasaustuPaneli.csproj'
$surum = ([xml](Get-Content $proje -Encoding UTF8)).Project.PropertyGroup.Version
$ad = "MasaustuPaneli-$surum-win-x64"
$ic = Join-Path $Cikti $ad
if (Test-Path $ic) { throw "$ic zaten var, bos bir klasor ver" }
$dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
& $dotnet publish $proje -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:DebugType=none -o $ic
if ($LASTEXITCODE) { throw 'derlenemedi' }
Copy-Item (Join-Path $kok 'LICENSE') (Join-Path $ic 'LICENSE.txt')
Copy-Item (Join-Path $PSScriptRoot 'BENIOKU.txt') $ic
# Pakete giren .NET'in kendi lisansları
$depo = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
foreach ($p in 'microsoft.netcore.app.runtime.win-x64', 'microsoft.windowsdesktop.app.runtime.win-x64') {
    $son = Get-ChildItem (Join-Path $depo $p) -Directory | Sort-Object LastWriteTime | Select-Object -Last 1
    $yer = New-Item -ItemType Directory -Force (Join-Path $ic "lisanslar\$p")
    Get-ChildItem $son.FullName -File | Where-Object Name -match '^(LICENSE|THIRD-PARTY)' | Copy-Item -Destination $yer
}
$zip = Join-Path $Cikti "$ad.zip"
Compress-Archive $ic $zip
(Get-FileHash $zip -Algorithm SHA256).Hash.ToLower() + "  $ad.zip" | Set-Content "$zip.sha256" -Encoding ascii
Get-Item $zip, "$zip.sha256" | Select-Object Name, Length
