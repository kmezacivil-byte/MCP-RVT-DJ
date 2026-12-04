; ============================================================
;  Inno Setup Script — Digital Jump MCP Revit (solo lectura) para Revit (año via /DMyRevitYear=2021..2025)
;  Digital Jump
;  Generado para Inno Setup 6.x
; ============================================================

#define MyAppName      "Digital Jump MCP Revit (solo lectura)"
#define MyAppVersion   "1.0.0"
#define MyAppPublisher "Digital Jump"
#ifndef MyRevitYear
  #define MyRevitYear  "2021"
#endif
#define MyAddInId      "A7C41E52-9B3D-4F60-8E21-5D0B7C93A1F4"
#define MyAddInFile    "DjRevitMcp.addin"
#define MyDllFile      "DjRevitMcp.dll"

[Setup]
AppId                    ={{A7C41E52-9B3D-4F60-8E21-5D0B7C93A1{#MyRevitYear}}
AppName                  ={#MyAppName}
AppVersion               ={#MyAppVersion}
AppVerName               ={#MyAppName} {#MyAppVersion} (Revit {#MyRevitYear})
AppPublisher             ={#MyAppPublisher}
AppPublisherURL          =https://digitaljump.lat
DefaultDirName           ={commonpf64}\{#MyAppPublisher}\DjRevitMcp\{#MyRevitYear}
DefaultGroupName         ={#MyAppName}
OutputDir                =..\installer
OutputBaseFilename       =DjRevitMcp_{#MyRevitYear}_Setup
Compression              =lzma2/ultra64
SolidCompression         =yes
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion               =6.1sp1
PrivilegesRequired       =admin
UninstallDisplayName     ={#MyAppName} (Revit {#MyRevitYear})
UninstallDisplayIcon     ={app}\{#MyDllFile}
DisableProgramGroupPage  =yes
WizardStyle              =modern

; Ícono del instalador (opcional — comentar si no existe el archivo)
; SetupIconFile=assets\icon.ico

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

; ─────────────────────────────────────────────
;  Textos personalizados en español
; ─────────────────────────────────────────────
[CustomMessages]
spanish.RevitNotFound=Revit {#MyRevitYear} no fue encontrado en este equipo.%nEl plugin puede instalarse igual, pero no funcionará hasta que instales Revit {#MyRevitYear}.%n%n¿Deseas continuar de todas formas?
spanish.AddinCreated=Archivo .addin creado correctamente en:%n%1
spanish.AddinFailed=No se pudo crear el archivo .addin en:%n%1%n%nVerifica los permisos de la carpeta.

; ─────────────────────────────────────────────
;  Archivos a instalar
; ─────────────────────────────────────────────
[Files]
; Plugin (Newtonsoft.Json se toma del que ya viene con Revit) y puente para Claude Desktop
#if Int(MyRevitYear) >= 2025
; Revit 2025+: el plugin + DjRevitMcp.deps.json
Source: "build-output-{#MyRevitYear}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs
#else
Source: "build-output-{#MyRevitYear}\{#MyDllFile}"; DestDir: "{app}"; Flags: ignoreversion
#endif
Source: "..\bridge\build-output\DjRevitMcpBridge.exe"; DestDir: "{app}"; Flags: ignoreversion

[Run]
; Registra el servidor "digital-jump-revit" en los clientes MCP detectados (Claude Desktop, Gemini CLI, Cursor, VS Code, Codex) del usuario que ejecuta el instalador
Filename: "{app}\DjRevitMcpBridge.exe"; Parameters: "--install all"; Flags: runasoriginaluser runhidden; StatusMsg: "Registrando el servidor en los clientes MCP detectados..."

[UninstallRun]
Filename: "{app}\DjRevitMcpBridge.exe"; Parameters: "--uninstall all"; Flags: runhidden; RunOnceId: "UnregisterClaudeDesktop"

; ─────────────────────────────────────────────
;  Accesos directos (Inicio)
; ─────────────────────────────────────────────
[Icons]
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"

; ─────────────────────────────────────────────
;  Limpieza al desinstalar
; ─────────────────────────────────────────────
[UninstallDelete]
; El .addin se borra manualmente desde el Code (ver DeinitializeUninstall)
Type: filesandordirs; Name: "{app}"

; ─────────────────────────────────────────────
;  Código Pascal — lógica de instalación
; ─────────────────────────────────────────────
[Code]

// ── Constantes ─────────────────────────────────────────────────────────────
const
  RevitAddinsDir = '{commonappdata}\Autodesk\Revit\Addins\{#MyRevitYear}\';
  AddinFileName  = '{#MyAddInFile}';

// ── Comprueba si Revit 2021 está instalado ──────────────────────────────────
function IsRevitInstalled(): Boolean;
var
  RevitPath: string;
begin
  RevitPath := ExpandConstant('{commonpf64}\Autodesk\Revit {#MyRevitYear}\RevitAPI.dll');
  Result := FileExists(RevitPath);
  // Fallback: intentar x86
  if not Result then
  begin
    RevitPath := ExpandConstant('{commonpf32}\Autodesk\Revit {#MyRevitYear}\RevitAPI.dll');
    Result := FileExists(RevitPath);
  end;
end;

// ── Genera y guarda el archivo .addin ───────────────────────────────────────
function WriteAddinFile(DllPath: string): Boolean;
var
  AddinDir, AddinPath, Content: string;
begin
  AddinDir  := ExpandConstant(RevitAddinsDir);
  AddinPath := AddinDir + AddinFileName;

  // Crear directorio si no existe
  ForceDirectories(AddinDir);

  Content :=
    '<?xml version="1.0" encoding="utf-8"?>' + #13#10 +
    '<RevitAddIns>' + #13#10 +
    '  <AddIn Type="Application">' + #13#10 +
    '    <Name>DjRevitMcp</Name>' + #13#10 +
    '    <Assembly>' + DllPath + '</Assembly>' + #13#10 +
    '    <AddInId>{#MyAddInId}</AddInId>' + #13#10 +
    '    <FullClassName>DjRevitMcp.Plugin</FullClassName>' + #13#10 +
    '    <VendorId>DigitalJump</VendorId>' + #13#10 +
    '    <VendorDescription>Digital Jump</VendorDescription>' + #13#10 +
    '  </AddIn>' + #13#10 +
    '</RevitAddIns>';

  Result := SaveStringToFile(AddinPath, Content, False);

  if Result then
    MsgBox(FmtMessage(CustomMessage('AddinCreated'), [AddinPath]),
           mbInformation, MB_OK)
  else
    MsgBox(FmtMessage(CustomMessage('AddinFailed'), [AddinPath]),
           mbError, MB_OK);
end;

// ── Elimina el .addin al desinstalar ────────────────────────────────────────
procedure DeleteAddinFile();
var
  AddinPath: string;
begin
  AddinPath := ExpandConstant(RevitAddinsDir) + AddinFileName;
  if FileExists(AddinPath) then
    DeleteFile(AddinPath);
end;

// ── Verificación antes de instalar ──────────────────────────────────────────
function InitializeSetup(): Boolean;
begin
  Result := True;
  if not IsRevitInstalled() then
  begin
    if MsgBox(FmtMessage(CustomMessage('RevitNotFound'), ['']),
              mbConfirmation, MB_YESNO) = IDNO then
      Result := False;
  end;
end;

// ── Post-instalación: escribir el .addin ────────────────────────────────────
procedure CurStepChanged(CurStep: TSetupStep);
var
  DllPath: string;
begin
  if CurStep = ssPostInstall then
  begin
    DllPath := ExpandConstant('{app}\{#MyDllFile}');
    WriteAddinFile(DllPath);
  end;
end;

// ── Pre-desinstalación: eliminar el .addin ──────────────────────────────────
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    DeleteAddinFile();
end;
