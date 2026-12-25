# İndirilecekleri yapar: kurulum dosyası ve zip. .NET ikisinin de içindedir, kullanan ayrıca bir şey kurmaz.
# Kurulum dosyası için Inno Setup 7 gerekir (jrsoftware.org); yoksa yalnız zip yapılır.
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
$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe", "$env:ProgramFiles\Inno Setup 7\ISCC.exe" | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) {
    & $iscc /Q "/DSurum=$surum" "/DPaket=$ic" "/DCikti=$Cikti" (Join-Path $PSScriptRoot 'kurulum.iss')
    if ($LASTEXITCODE) { throw 'kurulum dosyasi yapilamadi' }
} else { Write-Warning 'Inno Setup 7 bulunamadi, yalniz zip yapildi' }
$cikanlar = Get-ChildItem $Cikti -File | Where-Object Name -match "^MasaustuPaneli-$([regex]::Escape($surum))-.*\.(zip|exe)$"
foreach ($d in $cikanlar) { (Get-FileHash $d.FullName -Algorithm SHA256).Hash.ToLower() + "  $($d.Name)" | Set-Content "$($d.FullName).sha256" -Encoding ascii }
$cikanlar | Select-Object Name, Length
