[Setup]
AppId=Valheim-Modpack
AppName=Valheim 中文整合包
AppVersion={#PackVersion}
DefaultDirName={code:FindGame}
DisableDirPage=no
DirExistsWarning=no
DisableProgramGroupPage=yes
UsePreviousTasks=no
UninstallFilesDir={app}\.valheim-modpack
UninstallDisplayIcon={app}\valheim.exe
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
SetupMutex=ValheimModpackMaintenance
CloseApplications=no
SetupLogging=yes
UninstallLogging=yes
WizardStyle=modern
OutputDir={#StageDir}
OutputBaseFilename=Valheim-Modpack-Setup
Compression=lzma2
SolidCompression=no

[Languages]
Name: "zh"; MessagesFile: "{#ChineseMessages}"

[Messages]
zh.SelectDirDesc=请选择 Valheim 游戏目录。
zh.SelectDirLabel3=请选择包含 valheim.exe 的文件夹。
zh.FinishedLabelNoIcons=整合包已安装。现在可以通过 Steam 启动 Valheim。

[Tasks]
Name: destructiveinstall; Description: "破坏性安装"; GroupDescription: "重新安装（清空整个 BepInEx 目录，含自装 MOD 和个人配置）"; Flags: unchecked
Name: skipbackup; Description: "跳过本次安装的存档和旧 MOD 备份"; GroupDescription: "安装备份"; Flags: unchecked

[Files]
Source: "{#StageDir}\manage.ps1"; Flags: dontcopy
Source: "{#StageDir}\manage.ps1"; DestDir: "{app}\.valheim-modpack"; Flags: ignoreversion
Source: "{#StageDir}\manifest.json"; Flags: dontcopy
Source: "{#StageDir}\mod-options.txt"; Flags: dontcopy

[Code]
const
  WaitObject = 0;
  WaitTimeout = $00000102;
  KeepProcessHandle = $00000040;
  NoShellErrorDialog = $00000400;
  RemoveMessage = $0001;
  QuitMessage = $0012;

type
  TShellExecuteInfo = record
    Size, Mask: LongWord;
    Owner: HWND;
    Verb, FileName, Parameters, Directory: String;
    ShowCommand: Integer;
    Instance, ItemIdList: THandle;
    ClassName: String;
    ClassKey: THandle;
    HotKey: LongWord;
    IconOrMonitor, Process: THandle;
  end;
  TWindowMessage = record
    Window: HWND;
    MessageId: LongWord;
    WParam, LParam: LongInt;
    Time: LongWord;
    X, Y: LongInt;
    PrivateData: LongWord;
  end;

var
  Deployed, Completed, InstallingPack, AlreadyCurrent, DestructiveConfirmed: Boolean;
  InstallPage: TOutputProgressWizardPage;
  ModPage: TInputOptionWizardPage;
  ModIds: TArrayOfString;

function ShellExecuteProcess(var Info: TShellExecuteInfo): Boolean;
  external 'ShellExecuteExW@shell32.dll stdcall';

function WaitForSingleObject(Handle: THandle; Milliseconds: LongWord): LongWord;
  external 'WaitForSingleObject@kernel32.dll stdcall';

function GetExitCodeProcess(Handle: THandle; var ExitCode: Integer): Boolean;
  external 'GetExitCodeProcess@kernel32.dll stdcall';

function CloseHandle(Handle: THandle): Boolean;
  external 'CloseHandle@kernel32.dll stdcall';

function PeekMessage(var Msg: TWindowMessage; Window: HWND; First, Last, Flags: LongWord): Boolean;
  external 'PeekMessageW@user32.dll stdcall';

function TranslateMessage(var Msg: TWindowMessage): Boolean;
  external 'TranslateMessage@user32.dll stdcall';

function DispatchMessage(var Msg: TWindowMessage): LongInt;
  external 'DispatchMessageW@user32.dll stdcall';

procedure PostQuitMessage(ExitCode: Integer);
  external 'PostQuitMessage@user32.dll stdcall';

procedure InitializeWizard;
var
  Options, Parts: TArrayOfString;
  I: Integer;
  RequiredMod: Boolean;
begin
  InstallPage := CreateOutputProgressPage('正在安装整合包', '请等待安装和校验完成。');
  if WizardSilent then
    Exit;

  ExtractTemporaryFile('mod-options.txt');
  if not LoadStringsFromFile(ExpandConstant('{tmp}\mod-options.txt'), Options) then
    RaiseException('无法读取整合包的 MOD 列表。');

  ModPage := CreateInputOptionPage(wpSelectDir, '选择 MOD',
    '勾选要安装的 MOD，所需的包内依赖会自动补齐。',
    '升级时，本次未安装的旧整合包插件会移除。', False, True);
  SetArrayLength(ModIds, GetArrayLength(Options));
  for I := 0 to GetArrayLength(Options) - 1 do begin
    Parts := StringSplit(Options[I], ['|'], stAll);
    if GetArrayLength(Parts) <> 3 then
      RaiseException('整合包的 MOD 列表格式有误。');
    ModIds[I] := Parts[1];
    RequiredMod := Parts[0] = '2';
    if RequiredMod then Parts[2] := Parts[2] + '（必需）';
    ModPage.Add(Parts[2]);
    ModPage.Values[I] := (Parts[0] = '1') or RequiredMod;
    ModPage.CheckListBox.ItemEnabled[I] := not RequiredMod;
  end;
end;

procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  if InstallingPack then
    Cancel := False;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Warning: String;
begin
  Result := True;
  if CurPageID <> wpReady then
    Exit;
  DestructiveConfirmed := False;
  if not WizardIsTaskSelected('destructiveinstall') then
    Exit;
  Result := False;
  if WizardSilent then
    Exit;
  Warning := '确认执行破坏性安装？' + #13#10#13#10 +
    '将清空以下目录并按本次选择重新安装 MOD。' + #13#10 +
    ExpandConstant('{app}\BepInEx') + #13#10#13#10 +
    '其中的自装 MOD、个人配置、缓存、日志和其他文件都将被删除。' + #13#10 +
    '游戏本体、角色和世界存档不会被删除。' + #13#10#13#10;
  if WizardIsTaskSelected('skipbackup') then
    Warning := Warning + '你已选择跳过备份。安装成功后将不保留旧文件副本。'
  else
    Warning := Warning + '安装前将备份原有 MOD 和存档。';
  DestructiveConfirmed := MsgBox(Warning, mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
  Result := DestructiveConfirmed;
end;

procedure UpdateWorkerProgress(const Line: String; Uninstall: Boolean; var Percent: Integer);
var
  Parts: TArrayOfString;
  Status: String;
  Position: Integer;
begin
  Parts := StringSplit(Line, ['|'], stAll);
  if GetArrayLength(Parts) <> 3 then
    Exit;
  if Parts[0] = 'read' then Status := '正在打开整合包…'
  else if Parts[0] = 'scan' then Status := '正在检查现有文件和存档…'
  else if Parts[0] = 'extract' then Status := '正在解压并校验需要安装的文件…'
  else if Parts[0] = 'backup' then Status := '正在备份存档和 MOD'
  else if Parts[0] = 'backup-large' then Status := '正在备份大型文件'
  else if Parts[0] = 'rollback' then Status := '正在准备临时回滚文件…'
  else if Parts[0] = 'deploy' then Status := '正在安装 MOD 并校验写入'
  else if Parts[0] = 'remove' then Status := '正在删除整合包文件'
  else if Parts[0] = 'finish' then begin
    if Uninstall then Status := '正在完成卸载…'
    else Status := '正在完成安装…';
  end
  else if Parts[0] = 'rotate' then Status := '正在清理较早的安装备份…'
  else if Parts[0] = 'current' then Status := '已是当前版本'
  else Exit;
  Position := StrToIntDef(Parts[1], -1);
  if (Position >= Percent) and (Position <= 100) then
    Percent := Position;
  if Uninstall then begin
    if Parts[2] <> '' then
      Status := Status + '  ' + Parts[2];
    UninstallProgressForm.StatusLabel.Caption := Status;
  end else
    InstallPage.SetText(Status, Parts[2]);
end;

procedure PumpUninstallMessages;
var
  Msg: TWindowMessage;
  Count: Integer;
begin
  for Count := 1 to 32 do begin
    if not PeekMessage(Msg, 0, 0, 0, RemoveMessage) then
      Exit;
    if Msg.MessageId = QuitMessage then begin
      PostQuitMessage(Integer(Msg.WParam));
      Exit;
    end;
    TranslateMessage(Msg);
    DispatchMessage(Msg);
  end;
end;

function RunMaintenanceWorker(const Executable, Args, Work: String; Uninstall: Boolean; var ExitCode: Integer): Boolean;
var
  Info: TShellExecuteInfo;
  WaitResult: LongWord;
  Percent, Poll: Integer;
  ProgressPath, Previous, Line: String;
  Data: AnsiString;
begin
  Result := False;
  Percent := 0;
  Poll := 0;
  ProgressPath := Work + '\progress.txt';
  DeleteFile(ProgressPath);
  if Uninstall then begin
    UninstallProgressForm.StatusLabel.Caption := '正在启动卸载…';
    UninstallProgressForm.CancelButton.Enabled := False;
    UninstallProgressForm.ProgressBar.Position := 0;
    UninstallProgressForm.Update;
  end else begin
    InstallPage.SetText('正在启动安装…', '');
    InstallPage.Show;
    InstallPage.SetProgress(0, 100);
  end;
  try
    Info.Size := SizeOf(Info);
    Info.Mask := KeepProcessHandle or NoShellErrorDialog;
    if Uninstall then Info.Owner := UninstallProgressForm.Handle
    else Info.Owner := WizardForm.Handle;
    Info.FileName := Executable;
    Info.Parameters := Args + ' -ReportProgress';
    Info.Directory := Work;
    Info.ShowCommand := SW_HIDE;
    if not ShellExecuteProcess(Info) or (Info.Process = 0) then
      Exit;
    try
      repeat
        WaitResult := WaitForSingleObject(Info.Process, 25);
        if (Poll mod 4 = 0) or (WaitResult = WaitObject) then
          if LoadStringFromFile(ProgressPath, Data) then begin
            Line := String(Data);
            if Line <> Previous then begin
              UpdateWorkerProgress(Line, Uninstall, Percent);
              Previous := Line;
            end;
          end;
        Poll := Poll + 1;
        if Uninstall then begin
          UninstallProgressForm.ProgressBar.Position := Percent * UninstallProgressForm.ProgressBar.Max div 100;
          PumpUninstallMessages;
        end else
          InstallPage.SetProgress(Percent, 100);
      until WaitResult <> WaitTimeout;
      if WaitResult = WaitObject then
        Result := GetExitCodeProcess(Info.Process, ExitCode) and (ExitCode = 0);
    finally
      CloseHandle(Info.Process);
    end;
  finally
    if not Uninstall then
      InstallPage.Hide;
  end;
end;

function RunScript(Mode, Script, GameDir: String): Boolean;
var
  Args, Work, Executable: String;
  ExitCode: Integer;
begin
  Work := ExpandConstant('{tmp}');
  DeleteFile(Work + '\result.txt');
  Args := '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + Script +
    '" -Mode ' + Mode + ' -WorkDirectory "' + Work + '"';
  if GameDir <> '' then
    Args := Args + ' -GameDirectory "' + RemoveBackslashUnlessRoot(GameDir) + '"';
  if Mode = 'Install' then begin
    Args := Args + ' -SetupFile "' + ExpandConstant('{srcexe}') + '"';
    if DestructiveConfirmed then
      Args := Args + ' -DestructiveInstallConfirmed';
    if WizardIsTaskSelected('skipbackup') then
      Args := Args + ' -SkipBackup';
    if FileExists(Work + '\selected-mods.txt') then
      Args := Args + ' -ModSelectionFile "' + Work + '\selected-mods.txt"';
  end;
  Executable := ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe');
  ExitCode := -1;
  if Mode = 'Uninstall' then
    Result := RunMaintenanceWorker(Executable, Args, Work, True, ExitCode)
  else if (Mode = 'Install') and not WizardSilent then
    Result := RunMaintenanceWorker(Executable, Args, Work, False, ExitCode)
  else
    Result := Exec(Executable, Args, Work, SW_HIDE, ewWaitUntilTerminated, ExitCode) and (ExitCode = 0);
  Log('Valheim ' + Mode + ' exit code: ' + IntToStr(ExitCode));
end;

function ScriptResult: String;
var
  Lines: TArrayOfString;
begin
  Result := '';
  if LoadStringsFromFile(ExpandConstant('{tmp}\result.txt'), Lines) then
    if GetArrayLength(Lines) > 0 then
      Result := Lines[0];
end;

procedure ShowMaintenanceError;
var
  Detail: String;
begin
  Detail := ScriptResult;
  if Detail = '' then
    Detail := '无法执行整合包维护脚本。';
  Log(Detail);
  SuppressibleMsgBox(Detail + #13#10 + '日志：' +
    ExpandConstant('{localappdata}\Valheim-Modpack\install.log'), mbError, MB_OK, IDOK);
end;

function FindGame(Param: String): String;
begin
  Result := ExpandConstant('{autopf}\Steam\steamapps\common\Valheim');
  if not FileExists(ExpandConstant('{tmp}\manage.ps1')) then
    ExtractTemporaryFile('manage.ps1');
  if RunScript('Detect', ExpandConstant('{tmp}\manage.ps1'), '') then
    if ScriptResult <> '' then
      Result := ScriptResult;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Selection: TArrayOfString;
  I, Count: Integer;
begin
  Result := '';
  if not FileExists(ExpandConstant('{app}\valheim.exe')) then begin
    Result := '请选择包含 valheim.exe 的游戏目录。';
    Exit;
  end;
  if WizardIsTaskSelected('destructiveinstall') and (WizardSilent or not DestructiveConfirmed) then begin
    Result := '破坏性安装必须在安装向导中手动确认。';
    Exit;
  end;
  if WizardSilent then
    Exit;
  SetArrayLength(Selection, GetArrayLength(ModIds));
  Count := 0;
  for I := 0 to GetArrayLength(ModIds) - 1 do
    if ModPage.Values[I] then begin
      Selection[Count] := ModIds[I];
      Count := Count + 1;
    end;
  SetArrayLength(Selection, Count);
  if not SaveStringsToUTF8File(ExpandConstant('{tmp}\selected-mods.txt'), Selection, False) then
    Result := '无法保存 MOD 选择。';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  RollbackDir: String;
begin
  if CurStep = ssInstall then begin
    InstallingPack := True;
    try
      if not FileExists(ExpandConstant('{tmp}\manage.ps1')) then
        ExtractTemporaryFile('manage.ps1');
      ExtractTemporaryFile('manifest.json');
      Deployed := RunScript('Install', ExpandConstant('{tmp}\manage.ps1'), ExpandConstant('{app}'));
      AlreadyCurrent := Deployed and (ScriptResult = '已是当前版本');
    finally
      InstallingPack := False;
    end;
    if not Deployed then begin
      ShowMaintenanceError;
      Abort;
    end;
  end;
  if CurStep = ssDone then begin
    Completed := True;
    if DestructiveConfirmed then
      if not RunScript('Finalize', ExpandConstant('{tmp}\manage.ps1'), ExpandConstant('{app}')) then
        ShowMaintenanceError;
    RollbackDir := ExpandConstant('{localappdata}\Valheim-Modpack\.rollback-') + ExtractFileName(ExpandConstant('{tmp}'));
    if DirExists(RollbackDir) and not DelTree(RollbackDir, True, True, True) then
      Log('无法清理临时回滚文件：' + RollbackDir);
  end;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpFinished) and AlreadyCurrent then
    WizardForm.FinishedLabel.Caption := '已是当前版本。可以通过 Steam 启动 Valheim。';
end;

procedure DeinitializeSetup;
begin
  if Deployed and not Completed and FileExists(ExpandConstant('{tmp}\transaction.json')) then
    if not RunScript('Rollback', ExpandConstant('{tmp}\manage.ps1'), ExpandConstant('{app}')) then
      ShowMaintenanceError;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    if not RunScript('Uninstall', ExpandConstant('{app}\.valheim-modpack\manage.ps1'), ExpandConstant('{app}')) then begin
      ShowMaintenanceError;
      Abort;
    end;
end;
