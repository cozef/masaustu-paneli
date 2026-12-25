; Kurulum dosyası (Inno Setup 7). Elle değil, araclar\paketle.ps1 ile derlenir.
; Yönetici izni istemez, yalnız kuran kullanıcıya kurar. Ayarlar %APPDATA%\MasaustuPaneli içinde kalır, kaldırınca silinmez.
#ifndef Surum
  #error Surum verilmedi
#endif

[Setup]
AppId={{6E0B7C52-3D0F-4B53-9C0E-8A1D5F2C7B41}
AppName=Masaüstü Paneli
AppVersion={#Surum}
AppPublisher=cozef
AppPublisherURL=https://github.com/cozef/masaustu-paneli
AppSupportURL=https://github.com/cozef/masaustu-paneli/issues
VersionInfoVersion={#Surum}
DefaultDirName={autopf}\MasaustuPaneli
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
SetupIconFile=..\kaynak\panel.ico
UninstallDisplayIcon={app}\MasaustuPaneli.exe
UninstallDisplayName=Masaüstü Paneli
WizardStyle=modern
ShowLanguageDialog=no
CloseApplications=no
Compression=lzma2/max
SolidCompression=yes
OutputDir={#Cikti}
OutputBaseFilename=MasaustuPaneli-{#Surum}-Kurulum

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
tr.Acilis=Bilgisayarla birlikte başlasın
en.Acilis=Start with Windows
tr.Secenekler=Seçenekler:
en.Secenekler=Options:

[Tasks]
Name: "masaustu"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:Secenekler}"
Name: "acilis"; Description: "{cm:Acilis}"; GroupDescription: "{cm:Secenekler}"; Flags: unchecked

[Files]
Source: "{#Paket}\*"; DestDir: "{app}"; Excludes: "BENIOKU.txt"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\Masaüstü Paneli"; Filename: "{app}\MasaustuPaneli.exe"
Name: "{autodesktop}\Masaüstü Paneli"; Filename: "{app}\MasaustuPaneli.exe"; Tasks: masaustu

[Run]
Filename: "{app}\MasaustuPaneli.exe"; Description: "{cm:LaunchProgram,Masaüstü Paneli}"; Flags: nowait postinstall skipifsilent

[Code]
const
  AcilisYeri = 'Software\Microsoft\Windows\CurrentVersion\Run';
  AcilisAdi = 'MasaustuPaneli';

{ Açık paneli kapatır. Kurarken hangi klasörden açılmış olursa olsun, kaldırırken yalnız kaldırılanı. }
procedure PaneliKapat(YalnizBu: Boolean);
var
  Bulucu, Wmi, Liste, Surec: Variant;
  I: Integer;
begin
  try
    Bulucu := CreateOleObject('WbemScripting.SWbemLocator');
    Wmi := Bulucu.ConnectServer('.', 'root\cimv2');
    Liste := Wmi.ExecQuery('SELECT * FROM Win32_Process WHERE Name = "MasaustuPaneli.exe"');
    for I := 0 to Liste.Count - 1 do
    begin
      Surec := Liste.ItemIndex(I);
      if not VarIsNull(Surec.ExecutablePath) then
        if (not YalnizBu) or (CompareText(Surec.ExecutablePath, ExpandConstant('{app}\MasaustuPaneli.exe')) = 0) then
          Surec.Terminate();
    end;
    if Liste.Count > 0 then Sleep(800);
  except
    Log('Panel kapatılamadı: ' + GetExceptionMessage);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  PaneliKapat(False);
  Result := '';
end;

{ Açılışta başlama zaten seçiliyse (örneğin zip'ten kullanırken) yeni yeri göstersin. }
procedure CurStepChanged(CurStep: TSetupStep);
var
  Eski: String;
begin
  if CurStep = ssPostInstall then
    if WizardIsTaskSelected('acilis') or RegQueryStringValue(HKCU, AcilisYeri, AcilisAdi, Eski) then
      RegWriteStringValue(HKCU, AcilisYeri, AcilisAdi, '"' + ExpandConstant('{app}\MasaustuPaneli.exe') + '"');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Eski: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    PaneliKapat(True);
    if RegQueryStringValue(HKCU, AcilisYeri, AcilisAdi, Eski) then
      if CompareText(RemoveQuotes(Eski), ExpandConstant('{app}\MasaustuPaneli.exe')) = 0 then
        RegDeleteValue(HKCU, AcilisYeri, AcilisAdi);
  end;
end;
