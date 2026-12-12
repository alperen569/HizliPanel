; HızlıPanel kurulum scripti (Inno Setup 6). Önce publish.bat ile publish\win-x64\HizliPanel.exe üretin.
#define AppName "HızlıPanel"
#define AppVer "0.1.1"

[Setup]
AppId={{7B1C2E64-3A55-4C0E-9F2D-4A7D1E5B8C10}
AppName={#AppName}
AppVersion={#AppVer}
DefaultDirName={autopf}\HizliPanel
DefaultGroupName={#AppName}
PrivilegesRequired=lowest
OutputDir=..\publish
OutputBaseFilename=HizliPanel-Setup-{#AppVer}
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
UninstallDisplayIcon={app}\HizliPanel.exe
WizardStyle=modern

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "startup"; Description: "Windows açıldığında HızlıPanel otomatik başlasın"; Flags: checkedonce
Name: "desktopicon"; Description: "Masaüstü kısayolu oluştur"; Flags: unchecked

[Files]
Source: "..\publish\win-x64\HizliPanel.exe"; DestDir: "{app}"; Flags: ignoreversion
; Everything SDK DLL'i elinizdeyse yanına koyun (isteğe bağlı):
Source: "..\HizliPanel\Everything64.dll"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\HizliPanel.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\HizliPanel.exe"; Tasks: desktopicon

[Registry]
; Uygulamanın kendi ayarıyla aynı kayıt (Ayarlar'daki kutu ile uyumlu)
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "HizliPanel"; \
  ValueData: """{app}\HizliPanel.exe"" --tray"; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\HizliPanel.exe"; Description: "HızlıPanel'i şimdi başlat"; Flags: nowait postinstall skipifsilent
