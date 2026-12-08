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
ExtraDiskSpaceRequired={#PayloadBytes}

[Languages]
Name: "zh"; MessagesFile: "{#ChineseMessages}"

[Messages]
zh.SelectDirDesc=请选择 Valheim 游戏目录。
zh.SelectDirLabel3=请选择包含 valheim.exe 的文件夹。
zh.FinishedLabelNoIcons=整合包已安装。现在可以通过 Steam 启动 Valheim。

[Tasks]
Name: overwriteconfigs; Description: "备份后，用整合包配置覆盖已有同名配置"; GroupDescription: "MOD 配置"; Flags: unchecked

[Files]
Source: "{#StageDir}\manage.ps1"; Flags: dontcopy
Source: "{#StageDir}\manage.ps1"; DestDir: "{app}\.valheim-modpack"; Flags: ignoreversion
Source: "{#StageDir}\valheim-payload.zip"; Flags: dontcopy nocompression
Source: "{#StageDir}\manifest.json"; Flags: dontcopy

[Code]
var
  Deployed, Completed: Boolean;

function RunScript(Mode, Script, GameDir: String): Boolean;
var
  Args, Work: String;
  ExitCode: Integer;
begin
  Work := ExpandConstant('{tmp}');
  DeleteFile(Work + '\result.txt');
  Args := '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + Script +
    '" -Mode ' + Mode + ' -WorkDirectory "' + Work + '"';
  if GameDir <> '' then
    Args := Args + ' -GameDirectory "' + RemoveBackslashUnlessRoot(GameDir) + '"';
  if Mode = 'Install' then
    if WizardIsTaskSelected('overwriteconfigs') then
      Args := Args + ' -OverwriteConfigs';
  ExitCode := -1;
  Result := Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    Args, Work, SW_HIDE, ewWaitUntilTerminated, ExitCode) and (ExitCode = 0);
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
begin
  Result := '';
  if not FileExists(ExpandConstant('{app}\valheim.exe')) then
    Result := '请选择包含 valheim.exe 的游戏目录。';
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then begin
    WizardForm.StatusLabel.Caption := '正在备份存档并安装 MOD，请稍候…';
    if not FileExists(ExpandConstant('{tmp}\manage.ps1')) then
      ExtractTemporaryFile('manage.ps1');
    ExtractTemporaryFile('valheim-payload.zip');
    ExtractTemporaryFile('manifest.json');
    Deployed := RunScript('Install', ExpandConstant('{tmp}\manage.ps1'), ExpandConstant('{app}'));
    if not Deployed then begin
      ShowMaintenanceError;
      Abort;
    end;
  end;
  if CurStep = ssDone then
    Completed := True;
end;

procedure DeinitializeSetup;
begin
  if Deployed and not Completed then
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
