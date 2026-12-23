; Lamek EQ installer (Inno Setup 6). It installs the app in a folder of its own and, if the user wants, the three things
; that come from elsewhere: Equalizer APO (the audio engine, required), VB-CABLE (optional, for real 7.1) and HeSuVi
; (optional, more heads and rooms for the 3D). They are downloaded at install time from their official sites and their own
; installers are run, so nothing of theirs is redistributed. A page of its own explains what each one is for.
; Built by .github/workflows/release.yml, or by hand:
;   ISCC.exe /DAppVersion=1.2.0 /DSourceDir=<dotnet publish folder> installer\LamekEQ.iss

#ifndef AppVersion
  #define AppVersion "1.2.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\LamekEQ"
#endif
#define AppName "Lamek EQ"
#define ApoUrl "https://downloads.sourceforge.net/project/equalizerapo/1.4.2/EqualizerAPO-x64-1.4.2.exe"
#define ApoSha "7403be7427bbe1936a40dded082829b6e217fc4f5990fee5cba501f0ae055afa"
#define CableUrl "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip"
#define HesuviUrl "https://downloads.sourceforge.net/project/hesuvi/HeSuVi_2.0.0.1.exe"
#define HesuviSha "a31774714d8f7a87ae4fd5bdbaa4bfa294a808296bdcc9e9935da4b427a601ba"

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
; A folder that exists is fine: with files of the user in it, Lamek EQ goes into one of its own inside (OwnFolder)
DirExistsWarning=no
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
WizardSizePercent=130,135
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

[Messages]
en.SelectDirLabel3=Setup will install Lamek EQ into the following folder, which is its own.
en.SelectDirBrowseLabel=To continue, click Next. If you pick another place, such as the Desktop, Lamek EQ makes its own folder there, so its files never mix with yours.
es.SelectDirLabel3=El programa instalará Lamek EQ en esta carpeta, que es solo suya.
es.SelectDirBrowseLabel=Para continuar, pulsa Siguiente. Si eliges otro sitio, como el Escritorio, Lamek EQ crea allí su propia carpeta: sus archivos nunca se mezclan con los tuyos.
fr.SelectDirLabel3=Le programme installera Lamek EQ dans ce dossier, qui n'est qu'à lui.
fr.SelectDirBrowseLabel=Pour continuer, cliquez sur Suivant. Si vous choisissez un autre endroit, comme le Bureau, Lamek EQ y crée son propre dossier : ses fichiers ne se mélangent jamais aux vôtres.
de.SelectDirLabel3=Lamek EQ wird in diesem Ordner installiert, der nur ihm gehört.
de.SelectDirBrowseLabel=Klicken Sie auf Weiter, um fortzufahren. Wenn Sie einen anderen Ort wählen, etwa den Desktop, legt Lamek EQ dort einen eigenen Ordner an: Seine Dateien mischen sich nie mit Ihren.
it.SelectDirLabel3=Il programma installerà Lamek EQ in questa cartella, che è solo sua.
it.SelectDirBrowseLabel=Per continuare, premi Avanti. Se scegli un altro posto, come il Desktop, Lamek EQ vi crea la propria cartella: i suoi file non si mescolano mai con i tuoi.
pt.SelectDirLabel3=O programa vai instalar o Lamek EQ nesta pasta, que é só dele.
pt.SelectDirBrowseLabel=Para continuar, clique em Avançar. Se você escolher outro lugar, como a Área de Trabalho, o Lamek EQ cria ali a própria pasta: os arquivos dele nunca se misturam com os seus.

[CustomMessages]
en.ExtrasTitle=Complete the experience
en.ExtrasDesc=Free programs by other authors. Tick the ones you want: they are downloaded from their official sites.
en.ApoName=Equalizer APO: needed
en.ApoWhy=The engine that applies the sound inside Windows. Without it, Lamek EQ opens but nothing you hear changes. At the end you tick the outputs you use: headphones, speakers... (12 MB)
en.CableName=VB-CABLE: for real 7.1 in games and films
en.CableWhy=A virtual 8-channel speaker. Games and films with 5.1 or 7.1 sound send it every effect on its own channel, and Lamek EQ places each one around you on your headphones. Without it, 3D still works, but starting from stereo. Donationware by VB-Audio. (1 MB)
en.HesuviName=HeSuVi: more heads and rooms for the 3D
en.HesuviWhy=Brings dozens of files with the sound of other virtualizers and rooms. They show up in Lamek EQ under Space, Head, so you can pick the one that places sounds best for you. Lamek EQ already brings two heads. (27 MB)
en.AlreadyThere=already installed
en.TickAll=Tick everything
en.ExtrasNote=Each one opens its own installer, one after another. Then you restart the PC, only once.
en.ExtrasMemo=Also install:
en.ApoStep=Equalizer APO's installer opens now.%n%nAt the end its Configurator appears: tick the outputs you want Lamek EQ on (headphones, speakers...) and click OK. If it offers to restart, say no: there is one restart at the end.
en.CableStep=VB-CABLE's installer opens now: click "Install Driver" and accept.%n%nAfter restarting, open Lamek EQ and go to Space, 3D, Real 7.1: it guides you through the last step. If Windows has no sound, it has picked CABLE Input as its output: choose your headphones again.
en.HesuviStep=HeSuVi's installer opens now: leave the folder it proposes.%n%nIf HeSuVi opens at the end, close it without turning anything on. Lamek EQ only uses its files.
en.TaskAutostart=Start Lamek EQ with Windows
en.DownloadFailed=Could not download: %1%n%nLamek EQ will be installed anyway; you can install it later from its web site.
es.ExtrasTitle=Completa la experiencia
es.ExtrasDesc=Programas gratuitos de otros autores. Marca los que quieras: se descargan de sus webs oficiales.
es.ApoName=Equalizer APO: imprescindible
es.ApoWhy=El motor que aplica el sonido dentro de Windows. Sin él, Lamek EQ se abre, pero no cambia nada de lo que oyes. Al final marcas las salidas que usas: auriculares, altavoces... (12 MB)
es.CableName=VB-CABLE: para el 7.1 real en juegos y películas
es.CableWhy=Un altavoz virtual de 8 canales. Los juegos y películas con sonido 5.1 o 7.1 le mandan cada efecto por su canal, y Lamek EQ coloca cada uno a tu alrededor en los auriculares. Sin él, el 3D funciona igualmente, pero partiendo del estéreo. Donationware de VB-Audio. (1 MB)
es.HesuviName=HeSuVi: más cabezas y salas para el 3D
es.HesuviWhy=Trae decenas de archivos con el sonido de otros virtualizadores y salas. Aparecen en Lamek EQ, en Espacio, Cabeza, para que elijas el que mejor te sitúe los sonidos. Lamek EQ ya trae dos cabezas. (27 MB)
es.AlreadyThere=ya instalado
es.TickAll=Marcar todo
es.ExtrasNote=Cada uno abre su propio instalador, uno detrás de otro. Después se reinicia el PC, una sola vez.
es.ExtrasMemo=Instalar también:
es.ApoStep=Ahora se abre el instalador de Equalizer APO.%n%nAl final aparece su Configurator: marca las salidas donde quieras Lamek EQ (auriculares, altavoces...) y pulsa OK. Si te ofrece reiniciar, di que no: habrá un solo reinicio al final.
es.CableStep=Ahora se abre el instalador de VB-CABLE: pulsa «Install Driver» y acepta.%n%nDespués de reiniciar, abre Lamek EQ y ve a Espacio, 3D, 7.1 real: te guía en el último paso. Si Windows se queda sin sonido, es que ha elegido CABLE Input como salida: vuelve a elegir tus auriculares.
es.HesuviStep=Ahora se abre el instalador de HeSuVi: deja la carpeta que propone.%n%nSi al final se abre HeSuVi, ciérralo sin activar nada. Lamek EQ solo usa sus archivos.
es.TaskAutostart=Iniciar Lamek EQ con Windows
es.DownloadFailed=No se pudo descargar: %1%n%nLamek EQ se instalará igualmente; puedes instalarlo más tarde desde su web.
fr.ExtrasTitle=Complétez l'expérience
fr.ExtrasDesc=Des programmes gratuits d'autres auteurs. Cochez ceux que vous voulez : ils sont téléchargés depuis leurs sites officiels.
fr.ApoName=Equalizer APO : indispensable
fr.ApoWhy=Le moteur qui applique le son dans Windows. Sans lui, Lamek EQ s'ouvre mais ne change rien à ce que vous entendez. À la fin, vous cochez les sorties que vous utilisez : casque, enceintes... (12 Mo)
fr.CableName=VB-CABLE : pour le 7.1 réel dans les jeux et les films
fr.CableWhy=Un haut-parleur virtuel à 8 canaux. Les jeux et les films en 5.1 ou 7.1 lui envoient chaque effet sur son canal, et Lamek EQ place chacun autour de vous dans votre casque. Sans lui, la 3D fonctionne aussi, mais à partir de la stéréo. Donationware de VB-Audio. (1 Mo)
fr.HesuviName=HeSuVi : plus de têtes et de salles pour la 3D
fr.HesuviWhy=Apporte des dizaines de fichiers avec le son d'autres virtualiseurs et salles. Ils apparaissent dans Lamek EQ, sous Espace, Tête, pour choisir celui qui place le mieux les sons pour vous. Lamek EQ apporte déjà deux têtes. (27 Mo)
fr.AlreadyThere=déjà installé
fr.TickAll=Tout cocher
fr.ExtrasNote=Chacun ouvre son propre programme d'installation, l'un après l'autre. Ensuite, vous redémarrez le PC, une seule fois.
fr.ExtrasMemo=Installer aussi :
fr.ApoStep=Le programme d'installation d'Equalizer APO s'ouvre maintenant.%n%nÀ la fin, son Configurator apparaît : cochez les sorties sur lesquelles vous voulez Lamek EQ (casque, enceintes...) et cliquez sur OK. S'il propose de redémarrer, refusez : il y aura un seul redémarrage à la fin.
fr.CableStep=Le programme d'installation de VB-CABLE s'ouvre maintenant : cliquez sur « Install Driver » et acceptez.%n%nAprès le redémarrage, ouvrez Lamek EQ et allez dans Espace, 3D, 7.1 réel : il vous guide pour la dernière étape. Si Windows n'a plus de son, c'est qu'il a choisi CABLE Input comme sortie : choisissez à nouveau votre casque.
fr.HesuviStep=Le programme d'installation de HeSuVi s'ouvre maintenant : gardez le dossier proposé.%n%nSi HeSuVi s'ouvre à la fin, fermez-le sans rien activer. Lamek EQ n'utilise que ses fichiers.
fr.TaskAutostart=Démarrer Lamek EQ avec Windows
fr.DownloadFailed=Téléchargement impossible : %1%n%nLamek EQ sera installé quand même ; vous pourrez l'installer plus tard depuis son site.
de.ExtrasTitle=Das volle Erlebnis
de.ExtrasDesc=Kostenlose Programme anderer Autoren. Haken Sie die gewünschten an: Sie werden von den offiziellen Websites geladen.
de.ApoName=Equalizer APO: erforderlich
de.ApoWhy=Die Engine, die den Klang in Windows anwendet. Ohne sie öffnet sich Lamek EQ zwar, ändert aber nichts an dem, was Sie hören. Am Ende haken Sie die Ausgänge an, die Sie nutzen: Kopfhörer, Lautsprecher... (12 MB)
de.CableName=VB-CABLE: für echtes 7.1 in Spielen und Filmen
de.CableWhy=Ein virtueller Lautsprecher mit 8 Kanälen. Spiele und Filme mit 5.1- oder 7.1-Ton schicken ihm jeden Effekt auf einem eigenen Kanal, und Lamek EQ platziert jeden davon um Sie herum im Kopfhörer. Ohne ihn funktioniert 3D trotzdem, aber ausgehend von Stereo. Donationware von VB-Audio. (1 MB)
de.HesuviName=HeSuVi: mehr Köpfe und Räume für 3D
de.HesuviWhy=Bringt Dutzende Dateien mit dem Klang anderer Virtualisierer und Räume mit. Sie erscheinen in Lamek EQ unter Raumklang, Kopf, damit Sie die Datei wählen, mit der Sie Klänge am besten orten. Zwei Köpfe bringt Lamek EQ schon mit. (27 MB)
de.AlreadyThere=schon installiert
de.TickAll=Alles anhaken
de.ExtrasNote=Jedes öffnet nacheinander sein eigenes Installationsprogramm. Danach wird der PC neu gestartet, nur einmal.
de.ExtrasMemo=Außerdem installieren:
de.ApoStep=Jetzt öffnet sich das Installationsprogramm von Equalizer APO.%n%nAm Ende erscheint sein Configurator: Haken Sie die Ausgänge an, auf denen Lamek EQ wirken soll (Kopfhörer, Lautsprecher...), und klicken Sie auf OK. Wenn es einen Neustart anbietet, lehnen Sie ab: Am Ende gibt es einen einzigen Neustart.
de.CableStep=Jetzt öffnet sich das Installationsprogramm von VB-CABLE: Klicken Sie auf „Install Driver“ und bestätigen Sie.%n%nÖffnen Sie nach dem Neustart Lamek EQ und gehen Sie zu Raumklang, 3D, Echtes 7.1: Dort werden Sie durch den letzten Schritt geführt. Wenn Windows keinen Ton mehr hat, hat es CABLE Input als Ausgang gewählt: Wählen Sie wieder Ihren Kopfhörer.
de.HesuviStep=Jetzt öffnet sich das Installationsprogramm von HeSuVi: Behalten Sie den vorgeschlagenen Ordner bei.%n%nWenn sich HeSuVi am Ende öffnet, schließen Sie es, ohne etwas einzuschalten. Lamek EQ nutzt nur seine Dateien.
de.TaskAutostart=Lamek EQ mit Windows starten
de.DownloadFailed=Herunterladen nicht möglich: %1%n%nLamek EQ wird trotzdem installiert; Sie können es später von seiner Website installieren.
it.ExtrasTitle=Completa l'esperienza
it.ExtrasDesc=Programmi gratuiti di altri autori. Seleziona quelli che vuoi: vengono scaricati dai siti ufficiali.
it.ApoName=Equalizer APO: indispensabile
it.ApoWhy=Il motore che applica il suono dentro Windows. Senza, Lamek EQ si apre ma non cambia nulla di ciò che senti. Alla fine selezioni le uscite che usi: cuffie, altoparlanti... (12 MB)
it.CableName=VB-CABLE: per il 7.1 reale in giochi e film
it.CableWhy=Un altoparlante virtuale a 8 canali. I giochi e i film con audio 5.1 o 7.1 gli mandano ogni effetto sul suo canale, e Lamek EQ colloca ognuno intorno a te nelle cuffie. Senza, il 3D funziona comunque, ma partendo dallo stereo. Donationware di VB-Audio. (1 MB)
it.HesuviName=HeSuVi: più teste e sale per il 3D
it.HesuviWhy=Porta decine di file con il suono di altri virtualizzatori e sale. Compaiono in Lamek EQ, in Spazio, Testa, così scegli quello che ti fa collocare meglio i suoni. Lamek EQ porta già due teste. (27 MB)
it.AlreadyThere=già installato
it.TickAll=Seleziona tutto
it.ExtrasNote=Ognuno apre il proprio programma di installazione, uno dopo l'altro. Poi si riavvia il PC, una sola volta.
it.ExtrasMemo=Installa anche:
it.ApoStep=Ora si apre il programma di installazione di Equalizer APO.%n%nAlla fine compare il suo Configurator: seleziona le uscite su cui vuoi Lamek EQ (cuffie, altoparlanti...) e premi OK. Se propone di riavviare, rifiuta: ci sarà un solo riavvio alla fine.
it.CableStep=Ora si apre il programma di installazione di VB-CABLE: premi «Install Driver» e conferma.%n%nDopo il riavvio, apri Lamek EQ e vai in Spazio, 3D, 7.1 reale: ti guida nell'ultimo passo. Se Windows resta senza audio, ha scelto CABLE Input come uscita: scegli di nuovo le tue cuffie.
it.HesuviStep=Ora si apre il programma di installazione di HeSuVi: lascia la cartella proposta.%n%nSe alla fine si apre HeSuVi, chiudilo senza attivare nulla. Lamek EQ usa solo i suoi file.
it.TaskAutostart=Avvia Lamek EQ con Windows
it.DownloadFailed=Impossibile scaricare: %1%n%nLamek EQ verrà installato comunque; puoi installarlo più tardi dal suo sito.
pt.ExtrasTitle=Complete a experiência
pt.ExtrasDesc=Programas gratuitos de outros autores. Marque os que quiser: eles são baixados dos sites oficiais.
pt.ApoName=Equalizer APO: indispensável
pt.ApoWhy=O motor que aplica o som dentro do Windows. Sem ele, o Lamek EQ abre, mas não muda nada do que você ouve. No fim você marca as saídas que usa: fone, alto-falantes... (12 MB)
pt.CableName=VB-CABLE: para o 7.1 real em jogos e filmes
pt.CableWhy=Um alto-falante virtual de 8 canais. Jogos e filmes com som 5.1 ou 7.1 mandam cada efeito pelo seu canal, e o Lamek EQ coloca cada um ao seu redor no fone. Sem ele, o 3D também funciona, mas a partir do estéreo. Donationware da VB-Audio. (1 MB)
pt.HesuviName=HeSuVi: mais cabeças e salas para o 3D
pt.HesuviWhy=Traz dezenas de arquivos com o som de outros virtualizadores e salas. Eles aparecem no Lamek EQ, em Espaço, Cabeça, para você escolher o que melhor posiciona os sons. O Lamek EQ já traz duas cabeças. (27 MB)
pt.AlreadyThere=já instalado
pt.TickAll=Marcar tudo
pt.ExtrasNote=Cada um abre o próprio instalador, um depois do outro. Depois o PC é reiniciado, uma única vez.
pt.ExtrasMemo=Instalar também:
pt.ApoStep=Agora abre o instalador do Equalizer APO.%n%nNo fim aparece o Configurator dele: marque as saídas em que quer o Lamek EQ (fone, alto-falantes...) e clique em OK. Se ele oferecer reiniciar, recuse: haverá uma única reinicialização no fim.
pt.CableStep=Agora abre o instalador do VB-CABLE: clique em "Install Driver" e confirme.%n%nDepois de reiniciar, abra o Lamek EQ e vá em Espaço, 3D, 7.1 real: ele guia você no último passo. Se o Windows ficar sem som, é porque escolheu o CABLE Input como saída: escolha de novo o seu fone.
pt.HesuviStep=Agora abre o instalador do HeSuVi: deixe a pasta que ele propõe.%n%nSe o HeSuVi abrir no fim, feche sem ativar nada. O Lamek EQ usa só os arquivos dele.
pt.TaskAutostart=Iniciar o Lamek EQ com o Windows
pt.DownloadFailed=Não foi possível baixar: %1%n%nO Lamek EQ será instalado mesmo assim; você pode instalá-lo depois pelo site dele.

[Tasks]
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
  ExtrasPage: TWizardPage;
  ApoBox, CableBox, HesuviBox: TNewCheckBox;
  Reboot: Boolean;

function ApoFolder: String;
begin
  if not RegQueryStringValue(HKLM64, 'SOFTWARE\EqualizerAPO', 'InstallPath', Result) or not DirExists(Result) then
    Result := '';
end;

function ApoInstalled: Boolean;
begin
  Result := ApoFolder <> '';
end;

function CableInstalled: Boolean;
begin
  Result := RegKeyExists(HKLM64, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VB:VBCABLE {87459874-1236-4469}')
    or RegKeyExists(HKLM32, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VB:VBCABLE {87459874-1236-4469}');
end;

{ HeSuVi lives inside Equalizer APO's config folder. }
function HesuviInstalled: Boolean;
begin
  Result := ApoInstalled and DirExists(AddBackslash(ApoFolder) + 'config\HeSuVi\hrir');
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

{ ───── A folder of its own ───── }

function HasFiles(const Dir: String): Boolean;
var
  Found: TFindRec;
begin
  Result := False;
  if FindFirst(AddBackslash(Dir) + '*', Found) then
  try
    repeat
      if (Found.Name <> '.') and (Found.Name <> '..') then Result := True;
    until Result or not FindNext(Found);
  finally
    FindClose(Found);
  end;
end;

{ The app is hundreds of files: where there is anything else (the Desktop, a drive, Program Files...) it goes into a
  "Lamek EQ" folder inside. An empty or new folder is taken as it is, and so is one that already holds Lamek EQ. }
function OwnFolder(const Dir: String): String;
begin
  Result := RemoveBackslashUnlessRoot(Trim(Dir));
  if FileExists(AddBackslash(Result) + 'LamekEQ.exe') then Exit;
  if CompareText(ExtractFileName(Result), '{#AppName}') = 0 then Exit;
  if (Length(Result) <= 3) or HasFiles(Result) then
    Result := AddBackslash(Result) + '{#AppName}';
end;

{ ───── The extras, each with what it is for ───── }

function Wanted(Box: TNewCheckBox): Boolean;
begin
  Result := Box.Enabled and Box.Checked;
end;

{ HeSuVi's files go inside Equalizer APO: without it there is nowhere to put them. }
procedure ApoBoxClick(Sender: TObject);
begin
  if HesuviInstalled then Exit;
  HesuviBox.Enabled := ApoInstalled or ApoBox.Checked;
  if not HesuviBox.Enabled then HesuviBox.Checked := False;
end;

procedure TickAllClick(Sender: TObject);
begin
  if ApoBox.Enabled then ApoBox.Checked := True;
  if CableBox.Enabled then CableBox.Checked := True;
  if HesuviBox.Enabled then HesuviBox.Checked := True;
end;

function AddText(const Text: String; Left, Top: Integer): TNewStaticText;
begin
  Result := TNewStaticText.Create(ExtrasPage);
  Result.Parent := ExtrasPage.Surface;
  Result.AutoSize := False;
  Result.WordWrap := True;
  Result.Left := Left;
  Result.Top := Top;
  Result.Width := ExtrasPage.SurfaceWidth - Left;
  Result.Caption := Text;
  Result.AdjustHeight;
end;

function AddExtra(const Name: String; There, Tick: Boolean; var Top: Integer): TNewCheckBox;
var
  Why: TNewStaticText;
begin
  Result := TNewCheckBox.Create(ExtrasPage);
  Result.Parent := ExtrasPage.Surface;
  Result.Top := Top;
  Result.Width := ExtrasPage.SurfaceWidth;
  Result.Height := ScaleY(19);
  Result.Font.Style := [fsBold];
  Result.Caption := CustomMessage(Name + 'Name');
  Result.Checked := There or Tick;
  Result.Enabled := not There;
  if There then Result.Caption := Result.Caption + ' (' + CustomMessage('AlreadyThere') + ')';
  Why := AddText(CustomMessage(Name + 'Why'), ScaleX(18), Top + Result.Height + ScaleY(1));
  Top := Why.Top + Why.Height + ScaleY(10);
end;

procedure InitializeWizard;
var
  Top: Integer;
  All: TNewButton;
begin
  DownloadPage := CreateDownloadPage(SetupMessage(msgWizardPreparing), SetupMessage(msgPreparingDesc), nil);

  ExtrasPage := CreateCustomPage(wpSelectDir, CustomMessage('ExtrasTitle'), CustomMessage('ExtrasDesc'));
  Top := 0;
  ApoBox := AddExtra('Apo', ApoInstalled, True, Top);
  CableBox := AddExtra('Cable', CableInstalled, False, Top);
  HesuviBox := AddExtra('Hesuvi', HesuviInstalled, False, Top);
  ApoBox.OnClick := @ApoBoxClick;

  All := TNewButton.Create(ExtrasPage);
  All.Parent := ExtrasPage.Surface;
  All.Caption := CustomMessage('TickAll');
  All.Width := WizardForm.CalculateButtonWidth([All.Caption]);
  All.Height := WizardForm.NextButton.Height;
  All.Top := Top;
  All.OnClick := @TickAllClick;
  All.Visible := CableBox.Enabled or HesuviBox.Enabled;
  if All.Visible then AddText(CustomMessage('ExtrasNote'), All.Width + ScaleX(12), Top);
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = ExtrasPage.ID) and (IsUpdate or not (ApoBox.Enabled or CableBox.Enabled or HesuviBox.Enabled));
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
var
  Extras: String;
begin
  Result := MemoDirInfo;
  if Wanted(ApoBox) then Extras := Extras + NewLine + Space + 'Equalizer APO';
  if Wanted(CableBox) then Extras := Extras + NewLine + Space + 'VB-CABLE';
  if Wanted(HesuviBox) then Extras := Extras + NewLine + Space + 'HeSuVi';
  if Extras <> '' then Result := Result + NewLine + NewLine + CustomMessage('ExtrasMemo') + Extras;
  if MemoTasksInfo <> '' then Result := Result + NewLine + NewLine + MemoTasksInfo;
end;

{ One at a time, so that a failed download only skips that extra. False: the user cancelled. }
function Fetch(const Name, Url, FileName, Sha: String): Boolean;
begin
  Result := True;
  DownloadPage.Clear;
  DownloadPage.Add(Url, FileName, Sha);
  try
    DownloadPage.Download;
  except
    Result := not DownloadPage.AbortedByUser;
    if Result then
      SuppressibleMsgBox(FmtMessage(CustomMessage('DownloadFailed'), [Name + #13#10 + GetExceptionMessage]), mbError, MB_OK, IDOK);
  end;
end;

{ The extras are downloaded on the Ready page, before anything is installed. }
function NextButtonClick(CurPageID: Integer): Boolean;
var
  Go: Boolean;
begin
  Result := True;
  if (CurPageID = wpSelectDir) and not IsUpdate then
    WizardForm.DirEdit.Text := OwnFolder(WizardForm.DirEdit.Text);

  if (CurPageID = wpReady) and not IsUpdate and (Wanted(ApoBox) or Wanted(CableBox) or Wanted(HesuviBox)) then
  begin
    DownloadPage.Show;
    try
      Go := True;
      if Wanted(ApoBox) then Go := Fetch('Equalizer APO', '{#ApoUrl}', 'EqualizerAPO-x64.exe', '{#ApoSha}');
      if Go and Wanted(CableBox) then Go := Fetch('VB-CABLE', '{#CableUrl}', 'VBCABLE.zip', '');
      if Go and Wanted(HesuviBox) then Fetch('HeSuVi', '{#HesuviUrl}', 'HeSuVi.exe', '{#HesuviSha}');
    finally
      DownloadPage.Hide;
    end;
  end;
end;

procedure InstallCable;
var
  Code: Integer;
  Zip, Dest: String;
begin
  Zip := ExpandConstant('{tmp}\VBCABLE.zip');
  Dest := ExpandConstant('{tmp}\vbcable');
  Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -ExecutionPolicy Bypass -Command "Expand-Archive -LiteralPath ''' + Zip + ''' -DestinationPath ''' + Dest + ''' -Force"',
    '', SW_HIDE, ewWaitUntilTerminated, Code);
  if not FileExists(Dest + '\VBCABLE_Setup_x64.exe') then Exit;
  SuppressibleMsgBox(CustomMessage('CableStep'), mbInformation, MB_OK, IDOK);
  if Exec(Dest + '\VBCABLE_Setup_x64.exe', '', '', SW_SHOW, ewWaitUntilTerminated, Code) then
    Reboot := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
begin
  if (CurStep <> ssPostInstall) or IsUpdate then Exit;

  if Wanted(ApoBox) and FileExists(ExpandConstant('{tmp}\EqualizerAPO-x64.exe')) then
  begin
    SuppressibleMsgBox(CustomMessage('ApoStep'), mbInformation, MB_OK, IDOK);
    if Exec(ExpandConstant('{tmp}\EqualizerAPO-x64.exe'), '', '', SW_SHOW, ewWaitUntilTerminated, Code) and ApoInstalled then
      Reboot := True;
  end;

  { After Equalizer APO: its files go inside. }
  if Wanted(HesuviBox) and ApoInstalled and FileExists(ExpandConstant('{tmp}\HeSuVi.exe')) then
  begin
    SuppressibleMsgBox(CustomMessage('HesuviStep'), mbInformation, MB_OK, IDOK);
    Exec(ExpandConstant('{tmp}\HeSuVi.exe'), '', '', SW_SHOW, ewWaitUntilTerminated, Code);
  end;

  if Wanted(CableBox) and FileExists(ExpandConstant('{tmp}\VBCABLE.zip')) then InstallCable;
end;
