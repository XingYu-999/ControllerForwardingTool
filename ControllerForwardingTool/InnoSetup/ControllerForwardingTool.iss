; 编译器：Inno Setup 6.5.0+；载荷：win-x64 / .NET 10 自包含文件夹发布。
#define MyAppName "ControllerForwardingTool"
#define MyAppId "0D3DCEB5-043B-4C82-ABF0-75BB9F9CBEB3"
#define MyAppExeName "ControllerForwardingTool.exe"
#ifndef MyPublishDir
  #define MyPublishDir "D:\Temp\Publish\ControllerForwardingTool\Release"
#endif
#ifndef MyOutputDir
  #define MyOutputDir "D:\Temp\Publish\ControllerForwardingTool"
#endif
#if !FileExists(MyPublishDir + "\" + MyAppExeName)
  #error "未找到 ControllerForwardingTool.exe，请先在 Visual Studio 手动发布到 D:\Temp\Publish\ControllerForwardingTool，或指定 MyPublishDir。"
#endif
#if !FileExists(MyPublishDir + "\coreclr.dll") || !FileExists(MyPublishDir + "\hostfxr.dll")
  #error "MyPublishDir 必须是 .NET 自包含文件夹发布目录。"
#endif
#if !FileExists(MyPublishDir + "\SDL3.dll") || !FileExists(MyPublishDir + "\libusb-1.0.dll") || !FileExists(MyPublishDir + "\drivers\viiper\viiper-haptic.exe") || !FileExists(MyPublishDir + "\drivers\usbip-win2\v0.9.7.7\USBip-0.9.7.7-x64.exe")
  #error "发布目录缺少 SDL、libusb、VIIPER 或 USB/IP 安装器，请完整发布项目。"
#endif
#ifndef MyAppVersion
  #define MyAppVersion GetVersionNumbersString(MyPublishDir + "\" + MyAppExeName)
#endif

[Setup]
; 本产品独立的固定 AppId；后续升级保持不变。
AppId={{{#MyAppId}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
VersionInfoVersion={#MyAppVersion}
AppVerName=ControllerForwardingTool {#MyAppVersion}
; 根据安装范围自动选择当前用户的 Programs 或系统 Program Files 目录。
DefaultDirName={autopf}\ControllerForwardingTool
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
; 首次安装默认仅当前用户；选择所有用户时才请求管理员权限。
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
; 升级沿用已有安装范围，避免默认切换范围而产生两份安装。
UsePreviousPrivileges=yes
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=6.1
UsePreviousAppDir=yes
UsePreviousTasks=yes
SetupLogging=yes
UninstallLogging=yes
SetupIconFile=..\Assets\ControllerForwardingTool.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
AppModifyPath="{app}\Maintenance\Setup.exe" /MODIFY {code:InstallScopeParameter}
OutputDir={#MyOutputDir}
OutputBaseFilename=ControllerForwardingTool-Setup-{#MyAppVersion}-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
WizardSizePercent=120,120
WizardKeepAspectRatio=yes
SetupMutex=ControllerForwardingTool.Setup
; 通过主程序的退出流程停止转发，避免 Restart Manager 单独关闭后端。
CloseApplications=no
RestartApplications=no

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "taskbaricon"; Description: "{cm:PinToTaskbar}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "{code:StartupTaskDescription}"; GroupDescription: "{cm:OtherOptions}"
Name: "runasadmin"; Description: "{cm:RunAsAdmin}"; GroupDescription: "{cm:OtherOptions}"; Flags: unchecked

[Files]
; 完整发布目录包含 .NET、Avalonia、原生 DLL、drivers 和许可证。
; 用户配置、诊断和开发产物不属于程序载荷，绝不作为升级文件覆盖。
Source: "{#MyPublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,*.tmp,*.log,bridge-settings.json,window-placement.json,diagnostics,logs,*.tar.gz,*.tar.bz2,\Maintenance"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{srcexe}"; DestDir: "{app}\Maintenance"; DestName: "Setup.exe"; Flags: external ignoreversion; Check: ShouldCacheSetup

[Icons]
Name: "{group}\手柄转发工具"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\手柄转发工具"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon
Name: "{autostartup}\手柄转发工具"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: autostart

[InstallDelete]
; Apply unchecked tasks on upgrade as well; remove only this product's shortcuts.
Type: files; Name: "{autodesktop}\手柄转发工具.lnk"; Tasks: not desktopicon
Type: files; Name: "{autostartup}\手柄转发工具.lnk"; Tasks: not autostart

[Registry]
; Current-user installs migrate the two known legacy Run entries to Startup.
; Elevated all-users installs must not edit another account's per-user startup.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "Controller Forwarding Tool"; Flags: deletevalue; Check: not IsAdminInstallMode
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "NS2ProWin11"; Flags: deletevalue; Check: not IsAdminInstallMode

[Run]
; 由原登录用户运行，避免把用户配置初始化到提升后的管理员账户。
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent runasoriginaluser

; 配置由程序写入 %LOCALAPPDATA%\ControllerForwardingTool。
; 不开放 Program Files 写权限、不在安装器中创建用户数据、不随卸载删除用户配置。
; USB/IP 驱动由应用现有的“配置 USB/IP 驱动”入口按需安装/卸载。

[CustomMessages]
chinesesimplified.Update=更新安装
english.Update=Update
chinesesimplified.Reinstall=重新安装
english.Reinstall=Reinstall
chinesesimplified.Maintenance=程序文件将重新写入原目录，保留配置、校准数据和日志。
english.Maintenance=Setup will replace the program files and keep your settings, calibration data and logs.
chinesesimplified.Versions=已安装版本　%1%n安装包版本　%2%n安装目录　%3
english.Versions=Installed version: %1%nPackage version: %2%nInstallation folder: %3
chinesesimplified.InvalidVersion=已安装的版本较新，或无法识别版本号。请使用相同或更新版本的安装包。
english.InvalidVersion=The installed version is newer or the version number is invalid. Use the same or a newer version of Setup.
chinesesimplified.NoInstallation=当前安装范围内没有安装记录。请直接运行安装包进行首次安装。
english.NoInstallation=No installation exists in this scope. Run Setup without /UPDATE or /MODIFY to install for the first time.
chinesesimplified.KeepDirectory=更新或重新安装必须使用原安装目录。%n%1
english.KeepDirectory=Updating or reinstalling requires the original installation folder.%n%1
chinesesimplified.CloseClient=手柄转发工具正在运行。是否退出该程序并继续安装？手柄转发将停止。%n%n%1
english.CloseClient=Exit the running Controller Forwarding Tool and continue installing? Controller forwarding will stop.%n%n%1
chinesesimplified.Blocked=程序文件仍被占用或无法写入。请从托盘选择“退出”，等待转发停止后重试。如程序在其他登录会话中运行，请在该会话中退出。%n%n%1
english.Blocked=Setup cannot replace this file. Choose Exit from the tray in the session running the application, wait for forwarding to stop, then retry.%n%n%1
chinesesimplified.LegacyExit=旧版程序未退出。建议从托盘选择“退出”后重试。是否强制结束这个程序？未保存的更改可能丢失，设备连接可能无法正常释放。%n%n%1
english.LegacyExit=The older application is still running. We recommend choosing Exit from the tray and retrying. Force it to stop? Unsaved changes may be lost and devices may remain connected.%n%n%1
chinesesimplified.OtherOptions=其他选项：
chinesesimplified.PinToTaskbar=尝试固定到任务栏（取决于 Windows 支持）
chinesesimplified.StartupCurrentUser=开机时自动启动（当前用户）
chinesesimplified.StartupAllUsers=开机时自动启动（所有用户）
chinesesimplified.RunAsAdmin=以管理员身份启动
chinesesimplified.StartupAdminConflict=Startup 文件夹自启无法保证启动需要管理员权限的程序。请取消“开机时自动启动”或“以管理员身份启动”中的一项。
english.OtherOptions=Other options:
english.PinToTaskbar=Try to pin to taskbar (depends on Windows support)
english.StartupCurrentUser=Start automatically at sign-in (current user)
english.StartupAllUsers=Start automatically at sign-in (all users)
english.RunAsAdmin=Run as administrator
english.StartupAdminConflict=Startup folder shortcuts cannot reliably start an application that requires elevation. Please deselect either automatic startup or running as administrator.
chinesesimplified.InstallDirNotWritable=无法写入以下安装目录：%n%1%n%n请确认目录可用，并选择有写入权限的目录。
chinesesimplified.InstallDirCurrentUserHint=如果需要安装到受保护的目录，请退出并重新启动安装程序，选择“为所有用户安装”。升级已有安装时会沿用原范围，可使用 /ALLUSERS 指定所有用户模式。
english.InstallDirNotWritable=Setup cannot write to this installation folder:%n%1%n%nMake sure the location is available and choose a folder you can write to.
english.InstallDirCurrentUserHint=To install in a protected folder, exit and restart Setup, then select "Install for all users". Upgrades keep the previous install mode; use /ALLUSERS to select all-users mode explicitly.

[Code]
const
  CompatibilityKey = 'Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers';
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#MyAppId}}_is1';
var
  InstalledDirectory, InstalledVersion, MaintenanceAction: String;
  UpdateMode: Boolean;

function HasParameter(const Value: String): Boolean;
var I: Integer;
begin
  Result := True;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), Value) = 0 then Exit;
  Result := False;
end;

function InstallScopeParameter(Param: String): String;
begin
  if IsAdminInstallMode then Result := '/ALLUSERS'
  else Result := '/CURRENTUSER';
end;

function ShouldCacheSetup: Boolean;
begin
  Result := CompareText(ExpandFileName(ExpandConstant('{srcexe}')),
    ExpandFileName(ExpandConstant('{app}\Maintenance\Setup.exe'))) <> 0;
end;

function InitializeSetup: Boolean;
var
  OldVersion, PackageVersion: Int64;
  Error: String;
begin
  UpdateMode := HasParameter('/UPDATE');
  Error := '';
  if RegQueryStringValue(HKA, UninstallKey, 'Inno Setup: App Path', InstalledDirectory) then
  begin
    RegQueryStringValue(HKA, UninstallKey, 'DisplayVersion', InstalledVersion);
    if not StrToVersion(InstalledVersion, OldVersion) or
       not StrToVersion('{#MyAppVersion}', PackageVersion) then
      Error := CustomMessage('InvalidVersion')
    else if ComparePackedVersion(OldVersion, PackageVersion) > 0 then
      Error := CustomMessage('InvalidVersion')
    else if ComparePackedVersion(OldVersion, PackageVersion) = 0 then
      MaintenanceAction := CustomMessage('Reinstall')
    else
      MaintenanceAction := CustomMessage('Update');
    Log(MaintenanceAction + ' ' + InstalledVersion + ' -> {#MyAppVersion}: ' + InstalledDirectory);
  end
  else if UpdateMode or HasParameter('/MODIFY') then
    Error := CustomMessage('NoInstallation');
  Result := Error = '';
  if not Result then SuppressibleMsgBox(Error, mbError, MB_OK, IDOK);
end;

function MaintenanceDetails: String;
begin
  Result := FmtMessage(CustomMessage('Versions'), [
    InstalledVersion, '{#MyAppVersion}', InstalledDirectory]);
end;

procedure InitializeWizard;
begin
  if (MaintenanceAction <> '') and not UpdateMode and not WizardSilent then
    CreateOutputMsgPage(wpWelcome, MaintenanceAction,
      CustomMessage('Maintenance'), MaintenanceDetails);
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := UpdateMode and (PageID < wpReady);
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if (MaintenanceAction <> '') and (CurPageID = wpReady) then
  begin
    if UpdateMode then WizardForm.ReadyMemo.Text := MaintenanceDetails;
    WizardForm.NextButton.Caption := MaintenanceAction;
  end;
end;

function StartupTaskDescription(Param: String): String;
begin
  if IsAdminInstallMode then Result := CustomMessage('StartupAllUsers')
  else Result := CustomMessage('StartupCurrentUser');
end;

function AdditionalTasksError: String;
begin
  Result := '';
  if WizardIsTaskSelected('autostart') and WizardIsTaskSelected('runasadmin') then
    Result := CustomMessage('StartupAdminConflict');
end;

{ Preserve unrelated compatibility flags when changing RUNASADMIN. }
function WithRunAsAdmin(const Layers: String; Enabled: Boolean): String;
var
  Remaining, Token: String;
  P: Integer;
begin
  Result := '';
  Remaining := Trim(Layers);
  while Remaining <> '' do
  begin
    P := Pos(' ', Remaining);
    if P = 0 then P := Length(Remaining) + 1;
    Token := Copy(Remaining, 1, P - 1);
    Delete(Remaining, 1, P);
    Remaining := Trim(Remaining);
    if (CompareText(Token, 'RUNASADMIN') <> 0) and (Token <> '~') then
      Result := Trim(Result + ' ' + Token);
  end;
  if Enabled then Result := Trim(Result + ' RUNASADMIN');
  if Result <> '' then Result := '~ ' + Result;
end;

procedure SetRunAsAdmin(Enabled: Boolean);
var
  Existing, Updated, ExePath: String;
begin
  ExePath := ExpandConstant('{app}\{#MyAppExeName}');
  RegQueryStringValue(HKA, CompatibilityKey, ExePath, Existing);
  Updated := WithRunAsAdmin(Existing, Enabled);
  if Updated = Existing then Exit;
  if Updated = '' then
  begin
    if not RegDeleteValue(HKA, CompatibilityKey, ExePath) then
      RaiseException('Cannot remove administrator startup setting: ' + ExePath);
  end
  else if not RegWriteStringValue(HKA, CompatibilityKey, ExePath, Updated) then
    RaiseException('Cannot save administrator startup setting: ' + ExePath);
end;

procedure TryPinToTaskbar;
var
  ScriptPath, ScriptText: String;
  ExitCode: Integer;
begin
  { Execute the Shell request as the original user, including elevated installs. }
  ScriptPath := ExpandConstant('{tmp}\cft-pin-taskbar.vbs');
  ScriptText := 'Option Explicit' + #13#10 +
    'Dim sh, fso, folder, item, link' + #13#10 +
    'link = WScript.Arguments(0)' + #13#10 +
    'Set fso = CreateObject("Scripting.FileSystemObject")' + #13#10 +
    'Set sh = CreateObject("Shell.Application")' + #13#10 +
    'Set folder = sh.NameSpace(fso.GetParentFolderName(link))' + #13#10 +
    'Set item = folder.ParseName(fso.GetFileName(link))' + #13#10 +
    'item.InvokeVerb "taskbarpin"' + #13#10;
  try
    if SaveStringToFile(ScriptPath, AnsiString(ScriptText), False) then
      if ExecAsOriginalUser(ExpandConstant('{sys}\cscript.exe'),
        '//B //NoLogo ' + AddQuotes(ScriptPath) + ' ' +
        AddQuotes(ExpandConstant('{group}\手柄转发工具.lnk')), '',
        SW_HIDE, ewWaitUntilTerminated, ExitCode) then
        Log(Format('Taskbar pin request exited with code %d; Windows may ignore this request.', [ExitCode]));
  except
    Log('Taskbar pin request unavailable: ' + GetExceptionMessage);
  end;
end;

function ImageLocked(const Path: String): Boolean;
var Stream: TFileStream;
begin
  Result := False;
  if not FileExists(Path) then Exit;
  try
    { Open without truncation. This also detects processes in other sessions. }
    Stream := TFileStream.Create(Path, fmOpenWrite or fmShareDenyNone);
    Stream.Free;
  except
    Result := True;
  end;
end;

function LockedFileError: String;
var Path: String;
begin
  Result := '';
  Path := ExpandConstant('{app}\{#MyAppExeName}');
  if not ImageLocked(Path) then
  begin
    Path := ExpandConstant('{app}\drivers\viiper\viiper-haptic.exe');
    if not ImageLocked(Path) then Exit;
  end;
  Result := FmtMessage(CustomMessage('Blocked'), [Path]);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var Error: String;
begin
  if CurStep = ssInstall then
  begin
    Error := LockedFileError;
    if Error <> '' then
    begin
      SuppressibleMsgBox(Error, mbError, MB_OK, IDOK);
      Abort;
    end;
  end;
  if CurStep = ssPostInstall then
  begin
    SetRunAsAdmin(WizardIsTaskSelected('runasadmin'));
    if WizardIsTaskSelected('taskbaricon') then TryPinToTaskbar;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then SetRunAsAdmin(False);
end;

function CreateProbeFile(FileName: String; DesiredAccess, ShareMode: Cardinal;
  SecurityAttributes: THandle; CreationDisposition, FlagsAndAttributes: Cardinal;
  TemplateFile: THandle): THandle;
  external 'CreateFileW@kernel32.dll stdcall';

function CloseProbeFile(Handle: THandle): Boolean;
  external 'CloseHandle@kernel32.dll stdcall';

function FindClientWindow(Parent, After: HWND; ClassName: THandle; Title: String): HWND;
  external 'FindWindowExW@user32.dll stdcall';
function WindowProcess(Window: HWND; var PID: Cardinal): Cardinal;
  external 'GetWindowThreadProcessId@user32.dll stdcall';
function OpenProcess(Access: Cardinal; Inherit: Boolean; PID: Cardinal): THandle;
  external 'OpenProcess@kernel32.dll stdcall';
function ProcessPath(Process: THandle; Flags: Cardinal; Path: String; var Size: Cardinal): Boolean;
  external 'QueryFullProcessImageNameW@kernel32.dll stdcall';
function RegisterExitMessage(Name: String): Cardinal;
  external 'RegisterWindowMessageW@user32.dll stdcall';
function SendExitMessage(Window: HWND; Msg: Cardinal; WParam, LParam: THandle;
  Flags, Timeout: Cardinal; var Reply: THandle): THandle;
  external 'SendMessageTimeoutW@user32.dll stdcall';
function WaitForExit(Process: THandle; Timeout: Cardinal): Cardinal;
  external 'WaitForSingleObject@kernel32.dll stdcall';
function TerminateProcess(Process: THandle; ExitCode: Cardinal): Boolean;
  external 'TerminateProcess@kernel32.dll stdcall';

{ FindWindowEx also sees the hidden tray window. Keep the verified process
  handle open so its PID cannot be recycled during either confirmation. }
procedure CloseInstalledClient(const Path: String);
var
  Window: HWND;
  Process, ForceHandle, Reply: THandle;
  PID, Owner, Size, Msg: Cardinal;
  Buffer: String;
begin
  Msg := RegisterExitMessage('ControllerForwardingTool.ExitForSetup');
  if Msg = 0 then Exit;
  Window := 0;
  while True do
  begin
    Window := FindClientWindow(0, Window, 0, '手柄转发工具');
    if Window = 0 then Exit;
    if WindowProcess(Window, PID) = 0 then Continue;
    Process := OpenProcess($101000, False, PID); { SYNCHRONIZE | QUERY_LIMITED_INFORMATION }
    if Process = 0 then Continue;
    try
      Size := 32768;
      SetLength(Buffer, Size);
      if not ProcessPath(Process, 0, Buffer, Size) then Continue;
      if CompareText(Copy(Buffer, 1, Size), Path) <> 0 then Continue;
      if not WizardSilent then
        if MsgBox(FmtMessage(CustomMessage('CloseClient'), [Path]), mbConfirmation,
          MB_YESNO) <> IDYES then Exit;
      if (WindowProcess(Window, Owner) = 0) or (Owner <> PID) then Exit;
      if SendExitMessage(Window, Msg, 0, 0, 2, 2000, Reply) = 0 then Exit;
      if Reply = 1 then
      begin
        Log(Format('Requested graceful shutdown of PID %d.', [PID]));
        WaitForExit(Process, 30000);
        Exit;
      end;

      { Older builds may hide on WM_CLOSE. Never force a silent shutdown or
        leave an active VIIPER backend without its controlling application. }
      if (WindowProcess(Window, Owner) = 0) or (Owner <> PID) then Exit;
      if SendExitMessage(Window, $0010, 0, 0, 2, 2000, Reply) = 0 then Exit;
      if (WaitForExit(Process, 5000) <> 258) or WizardSilent or
         HasParameter('/NOFORCECLOSEAPPLICATIONS') or
         ImageLocked(ExpandConstant('{app}\drivers\viiper\viiper-haptic.exe')) then Exit;
      if MsgBox(FmtMessage(CustomMessage('LegacyExit'), [Path]), mbConfirmation,
         MB_YESNO or MB_DEFBUTTON2) <> IDYES then Exit;
      if ImageLocked(ExpandConstant('{app}\drivers\viiper\viiper-haptic.exe')) then Exit;
      ForceHandle := OpenProcess(1, False, PID);
      if ForceHandle <> 0 then
      begin
        if TerminateProcess(ForceHandle, 1) then WaitForExit(Process, 5000);
        CloseProbeFile(ForceHandle);
      end;
      Exit;
    finally
      CloseProbeFile(Process);
    end;
  end;
end;

function CreateProbeDirectories(const Directory: String; Created: TStringList): Boolean;
var
  Parent: String;
begin
  Result := DirExists(Directory);
  if Result then Exit;
  Parent := ExtractFileDir(Directory);
  if (Parent = '') or (CompareText(Parent, Directory) = 0) then Exit;
  if not CreateProbeDirectories(Parent, Created) then Exit;
  Result := CreateDir(Directory);
  if Result then
    Created.Add(Directory)
  else
    Result := DirExists(Directory); { Another process may have created it. }
end;

function CanWriteInstallDirectory(const Directory: String): Boolean;
var
  Created: TStringList;
  Target, Probe: String;
  Handle: THandle;
  I: Integer;
begin
  Result := False;
  Created := TStringList.Create;
  try
    try
      Target := RemoveBackslashUnlessRoot(ExpandFileName(Directory));
      if not CreateProbeDirectories(Target, Created) then
      begin
        Log('Cannot create installation directory: ' + Target);
        Exit;
      end;

      Probe := GenerateUniqueName(AddBackslash(Target), '.tmp');
      { CREATE_NEW never overwrites existing files. Request write and delete access;
        DELETE_ON_CLOSE removes only our probe, including if Setup is interrupted. }
      Handle := CreateProbeFile(Probe, $40010000, 0, 0, 1, $04000100, 0);
      if Handle = THandle(-1) then
      begin
        Log(Format('Installation directory write check failed (%d): %s', [DLLGetLastError, Target]));
        Exit;
      end;
      Result := CloseProbeFile(Handle);
    except
      Log('Installation directory write check failed: ' + GetExceptionMessage);
      Result := False;
    end;
  finally
    { Remove only empty directories created by this check, never existing data. }
    for I := Created.Count - 1 downto 0 do
      if not RemoveDir(Created[I]) then
        Log('Could not remove empty write-check directory: ' + Created[I]);
    Created.Free;
  end;
end;

function InstallDirectoryError(const Directory: String): String;
begin
  Result := '';
  if (MaintenanceAction <> '') and
     (CompareText(RemoveBackslashUnlessRoot(ExpandFileName(InstalledDirectory)),
       RemoveBackslashUnlessRoot(ExpandFileName(Directory))) <> 0) then
  begin
    Result := FmtMessage(CustomMessage('KeepDirectory'), [InstalledDirectory]);
    Exit;
  end;
  if CanWriteInstallDirectory(Directory) then Exit;
  Result := FmtMessage(CustomMessage('InstallDirNotWritable'), [Directory]);
  if not IsAdminInstallMode then
    Result := Result + #13#10#13#10 + CustomMessage('InstallDirCurrentUserHint');
  Log(Result);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Error: String;
begin
  Result := True;
  if CurPageID = wpSelectTasks then
  begin
    Error := AdditionalTasksError;
    Result := Error = '';
    if not Result and not WizardSilent then MsgBox(Error, mbError, MB_OK);
    Exit;
  end;
  if CurPageID <> wpSelectDir then Exit;
  Error := InstallDirectoryError(WizardDirValue);
  Result := Error = '';
  if not Result and not WizardSilent then
    MsgBox(Error, mbError, MB_OK);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var Path: String;
begin
  { Recheck immediately before installing, including silent/skipped-page installs. }
  Result := InstallDirectoryError(WizardDirValue);
  if Result = '' then Result := AdditionalTasksError;
  if Result <> '' then Exit;
  Path := ExpandConstant('{app}\{#MyAppExeName}');
  if ImageLocked(Path) and not HasParameter('/NOCLOSEAPPLICATIONS') then
    CloseInstalledClient(Path);
  Result := LockedFileError;
end;
