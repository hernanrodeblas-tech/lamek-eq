; Lamek EQ installer (Inno Setup 6). It installs the app and, if the user wants, the two things that come from elsewhere:
; Equalizer APO (the audio engine, required) and VB-CABLE (optional, for real 7.1). Both are downloaded at install time
; from their official sites and their own installers are run, so nothing of theirs is redistributed.
; Built by .github/workflows/release.yml, or by hand:
;   ISCC.exe /DAppVersion=1.0.4 /DSourceDir=<dotnet publish folder> installer\LamekEQ.iss

#ifndef AppVersion
  #define AppVersion "1.0.4"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\LamekEQ"
#endif
#define AppName "Lamek EQ"
#define ApoUrl "https://downloads.sourceforge.net/project/equalizerapo/1.4.2/EqualizerAPO-x64-1.4.2.exe"
#define CableUrl "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip"

[Setup]
AppId={{7E3A2C5B-4F1D-4C8E-9B2A-6D5E4F3C2B1A}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Lamek EQ
AppPublisherURL=https://hernanrodeblas-tech.github.io/lamek-eq/
AppSupportURL=https://github.com/hernanrodeblas-tech/lamek-eq/issues
AppUpdatesURL=https://github.com/hernanrodeblas-tech/lamek-eq/releases
DefaultDirName={autopf}\Lamek EQ
DefaultGroupName=Lamek EQ
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=LamekEQ-Setup-{#AppVersion}
SetupIconFile=..\src\LamekEQ.App\Assets\LamekEQ.ico
UninstallDisplayIcon={app}\LamekEQ.exe
UninstallDisplayName={#AppName}
LicenseFile=..\LICENSE
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
PrivilegesRequired=admin
CloseApplications=yes
ShowLanguageDialog=auto
; The start-with-Windows entry is the installing user's, as the app's own switch writes it.
UsedUserAreasWarning=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
en.GroupExtras=Also install (downloaded from their official sites):
en.TaskApo=Equalizer APO: the free audio engine Lamek EQ needs
en.TaskCable=VB-CABLE: free virtual cable for real 7.1 in games and films (donationware, by VB-Audio)
en.TaskAutostart=Start Lamek EQ with Windows
en.ApoStep=Equalizer APO's installer opens now. At the end its Configurator appears: tick the outputs you want Lamek EQ on (headphones, speakers...) and click OK.
en.CableStep=VB-CABLE's installer opens now: click "Install Driver" and accept.
en.DownloadFailed=Could not download: %1%n%nLamek EQ will be installed anyway; you can install it later from its web site.
es.GroupExtras=Instalar también (se descargan de sus webs oficiales):
es.TaskApo=Equalizer APO: el motor de audio gratuito que necesita Lamek EQ
es.TaskCable=VB-CABLE: cable virtual gratuito para el 7.1 real en juegos y películas (donationware, de VB-Audio)
es.TaskAutostart=Iniciar Lamek EQ con Windows
es.ApoStep=Ahora se abre el instalador de Equalizer APO. Al final aparece su Configurator: marca las salidas donde quieras Lamek EQ (auriculares, altavoces...) y pulsa OK.
es.CableStep=Ahora se abre el instalador de VB-CABLE: pulsa «Install Driver» y acepta.
es.DownloadFailed=No se pudo descargar: %1%n%nLamek EQ se instalará igualmente; puedes instalarlo más tarde desde su web.
fr.GroupExtras=Installer aussi (téléchargés depuis leurs sites officiels) :
fr.TaskApo=Equalizer APO : le moteur audio gratuit dont Lamek EQ a besoin
fr.TaskCable=VB-CABLE : câble virtuel gratuit pour le 7.1 réel dans les jeux et les films (donationware, de VB-Audio)
fr.TaskAutostart=Démarrer Lamek EQ avec Windows
fr.ApoStep=Le programme d'installation d'Equalizer APO s'ouvre maintenant. À la fin, son Configurator apparaît : cochez les sorties sur lesquelles vous voulez Lamek EQ (casque, enceintes...) et cliquez sur OK.
fr.CableStep=Le programme d'installation de VB-CABLE s'ouvre maintenant : cliquez sur « Install Driver » et acceptez.
fr.DownloadFailed=Téléchargement impossible : %1%n%nLamek EQ sera installé quand même ; vous pourrez l'installer plus tard depuis son site.
de.GroupExtras=Außerdem installieren (von den offiziellen Websites geladen):
de.TaskApo=Equalizer APO: die kostenlose Audio-Engine, die Lamek EQ braucht
de.TaskCable=VB-CABLE: kostenloses virtuelles Kabel für echtes 7.1 in Spielen und Filmen (Donationware, von VB-Audio)
de.TaskAutostart=Lamek EQ mit Windows starten
de.ApoStep=Jetzt öffnet sich das Installationsprogramm von Equalizer APO. Am Ende erscheint sein Configurator: Haken Sie die Ausgänge an, auf denen Lamek EQ wirken soll (Kopfhörer, Lautsprecher...), und klicken Sie auf OK.
de.CableStep=Jetzt öffnet sich das Installationsprogramm von VB-CABLE: Klicken Sie auf „Install Driver“ und bestätigen Sie.
de.DownloadFailed=Herunterladen nicht möglich: %1%n%nLamek EQ wird trotzdem installiert; Sie können es später von seiner Website installieren.
it.GroupExtras=Installa anche (scaricati dai siti ufficiali):
it.TaskApo=Equalizer APO: il motore audio gratuito di cui Lamek EQ ha bisogno
it.TaskCable=VB-CABLE: cavo virtuale gratuito per il 7.1 reale in giochi e film (donationware, di VB-Audio)
it.TaskAutostart=Avvia Lamek EQ con Windows
it.ApoStep=Ora si apre il programma di installazione di Equalizer APO. Alla fine compare il suo Configurator: seleziona le uscite su cui vuoi Lamek EQ (cuffie, altoparlanti...) e premi OK.
it.CableStep=Ora si apre il programma di installazione di VB-CABLE: premi «Install Driver» e conferma.
it.DownloadFailed=Impossibile scaricare: %1%n%nLamek EQ verrà installato comunque; puoi installarlo più tardi dal suo sito.
pt.GroupExtras=Instalar também (baixados dos sites oficiais):
pt.TaskApo=Equalizer APO: o motor de áudio gratuito de que o Lamek EQ precisa
pt.TaskCable=VB-CABLE: cabo virtual gratuito para o 7.1 real em jogos e filmes (donationware, da VB-Audio)
pt.TaskAutostart=Iniciar o Lamek EQ com o Windows
pt.ApoStep=Agora abre o instalador do Equalizer APO. No fim aparece o Configurator dele: marque as saídas em que quer o Lamek EQ (fone, alto-falantes...) e clique em OK.
pt.CableStep=Agora abre o instalador do VB-CABLE: clique em "Install Driver" e confirme.
pt.DownloadFailed=Não foi possível baixar: %1%n%nO Lamek EQ será instalado mesmo assim; você pode instalá-lo depois pelo site dele.

[Tasks]
Name: "apo"; Description: "{cm:TaskApo}"; GroupDescription: "{cm:GroupExtras}"; Check: not ApoInstalled
Name: "cable"; Description: "{cm:TaskCable}"; GroupDescription: "{cm:GroupExtras}"; Flags: unchecked
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "{cm:TaskAutostart}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\LamekEQ.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\LamekEQ.exe"; Tasks: desktopicon

[Registry]
; The same entry the app's own "Start with Windows" switch writes, so either can turn it off.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "LamekEQ"; \
  ValueData: """{app}\LamekEQ.exe"" --minimized"; Tasks: autostart; Flags: uninsdeletevalue

[Run]
Filename: "{app}\LamekEQ.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent; Check: not RebootNeeded
; In-app updates (/UPDATE=1, silent): Lamek EQ closed itself to be replaced, so it is opened again, as the user.
Filename: "{app}\LamekEQ.exe"; Flags: nowait runasoriginaluser; Check: IsUpdate

[UninstallRun]
; Unhooks from Equalizer APO (its Include line and our folder) and from Windows start-up. Settings in %APPDATA% stay.
Filename: "{app}\LamekEQ.exe"; Parameters: "--uninstall-apo"; Flags: runhidden waituntilterminated; RunOnceId: "UnhookApo"

[Code]
var
  DownloadPage: TDownloadWizardPage;
  Reboot: Boolean;

function ApoInstalled: Boolean;
var
  Path: String;
begin
  Result := RegQueryStringValue(HKLM64, 'SOFTWARE\EqualizerAPO', 'InstallPath', Path) and DirExists(Path);
end;

{ Started by Lamek EQ's own updater (Updater.RunInstaller): same app, no extras, open it again at the end. }
function IsUpdate: Boolean;
begin
  Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;

function RebootNeeded: Boolean;
begin
  Result := Reboot;
end;

function NeedRestart: Boolean;
begin
  Result := Reboot;
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage(SetupMessage(msgWizardPreparing), SetupMessage(msgPreparingDesc), nil);
end;

{ The extras are downloaded on the Ready page, before anything is installed; a failed download only skips that extra. }
function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpReady) and not IsUpdate and (WizardIsTaskSelected('apo') or WizardIsTaskSelected('cable')) then
  begin
    DownloadPage.Clear;
    if WizardIsTaskSelected('apo') then DownloadPage.Add('{#ApoUrl}', 'EqualizerAPO-x64.exe', '');
    if WizardIsTaskSelected('cable') then DownloadPage.Add('{#CableUrl}', 'VBCABLE.zip', '');
    DownloadPage.Show;
    try
      try
        DownloadPage.Download;
      except
        if not DownloadPage.AbortedByUser then
          SuppressibleMsgBox(FmtMessage(CustomMessage('DownloadFailed'), [GetExceptionMessage]), mbError, MB_OK, IDOK);
      end;
    finally
      DownloadPage.Hide;
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
  Zip, Dest: String;
begin
  if (CurStep <> ssPostInstall) or IsUpdate then Exit;

  if WizardIsTaskSelected('apo') and FileExists(ExpandConstant('{tmp}\EqualizerAPO-x64.exe')) then
  begin
    SuppressibleMsgBox(CustomMessage('ApoStep'), mbInformation, MB_OK, IDOK);
    if Exec(ExpandConstant('{tmp}\EqualizerAPO-x64.exe'), '', '', SW_SHOW, ewWaitUntilTerminated, Code) and ApoInstalled then
      Reboot := True;
  end;

  if WizardIsTaskSelected('cable') and FileExists(ExpandConstant('{tmp}\VBCABLE.zip')) then
  begin
    Zip := ExpandConstant('{tmp}\VBCABLE.zip');
    Dest := ExpandConstant('{tmp}\vbcable');
    Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
      '-NoProfile -ExecutionPolicy Bypass -Command "Expand-Archive -LiteralPath ''' + Zip + ''' -DestinationPath ''' + Dest + ''' -Force"',
      '', SW_HIDE, ewWaitUntilTerminated, Code);
    if FileExists(Dest + '\VBCABLE_Setup_x64.exe') then
    begin
      SuppressibleMsgBox(CustomMessage('CableStep'), mbInformation, MB_OK, IDOK);
      if Exec(Dest + '\VBCABLE_Setup_x64.exe', '', '', SW_SHOW, ewWaitUntilTerminated, Code) then
        Reboot := True;
    end;
  end;
end;
