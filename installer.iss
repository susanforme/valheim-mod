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
Source: "{#StageDir}\payload-*.part"; Flags: dontcopy nocompression
Source: "{#StageDir}\manifest.json"; Flags: dontcopy

[Code]
var
  Deployed, Completed, InstallingPack, WindowReenabled: Boolean;
  ReadPage: TOutputProgressWizardPage;

function EnableWindow(Window: HWND; Enable: LongBool): LongBool;
  external 'EnableWindow@user32.dll stdcall';

procedure InitializeWizard;
begin
  ReadPage := CreateOutputProgressPage('正在读取整合包', '正在将安装文件读取到临时目录。');
end;

procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  if InstallingPack then
    Cancel := False;
end;

procedure ReadPayload;
var
  I: Integer;
  Work, Name: String;
  Buffer: AnsiString;
  Payload, Part: TFileStream;
begin
  Work := ExpandConstant('{tmp}\');
  if not WizardSilent then begin
    ReadPage.SetText('正在读取整合包…', '');
    ReadPage.SetProgress(0, {#PayloadParts});
    ReadPage.Show;
  end;
  try
    Payload := TFileStream.Create(Work + 'valheim-payload.zip', fmCreate);
    try
      for I := 1 to {#PayloadParts} do begin
        Name := 'payload-' + IntToStr(I) + '.part';
        ExtractTemporaryFile(Name);
        Part := TFileStream.Create(Work + Name, fmOpenRead);
        try
          SetLength(Buffer, Part.Size);
          Part.ReadBuffer(Buffer, Length(Buffer));
          Payload.WriteBuffer(Buffer, Length(Buffer));
        finally
          Part.Free;
        end;
        DeleteFile(Work + Name);
        if not WizardSilent then begin
          ReadPage.SetText('正在读取整合包…',
            IntToStr(I) + ' / ' + IntToStr({#PayloadParts}) + ' 段');
          ReadPage.SetProgress(I, {#PayloadParts});
        end;
      end;
    finally
      Payload.Free;
    end;
  finally
    if not WizardSilent then
      ReadPage.Hide;
  end;
end;

procedure InstallProgress(const S: String; const Error, FirstLine: Boolean);
var
  Parts: TArrayOfString;
  Caption: String;
  Percent: Integer;
begin
  // Inno disables its windows while waiting for ExecAndLogOutput, even though it pumps messages.
  if not WindowReenabled then begin
    EnableWindow(WizardForm.Handle, True);
    WindowReenabled := True;
  end;
  if Error or (Pos('VALHEIM_PROGRESS|', S) <> 1) then begin
    Log(S);
    Exit;
  end;
  Parts := StringSplit(S, ['|'], stAll);
  if GetArrayLength(Parts) <> 4 then
    Exit;
  if Parts[1] = 'extract' then Caption := '正在解压安装文件…'
  else if Parts[1] = 'verify' then Caption := '正在校验安装文件…'
  else if Parts[1] = 'scan' then Caption := '正在检查现有存档和 MOD…'
  else if Parts[1] = 'backup' then Caption := '正在备份存档和 MOD'
  else if Parts[1] = 'backup-large' then Caption := '正在备份大型文件'
  else if Parts[1] = 'deploy' then Caption := '正在安装 MOD 并校验写入'
  else if Parts[1] = 'finish' then Caption := '正在完成安装…'
  else Exit;
  if Parts[3] <> '' then
    Caption := Caption + '（' + Parts[3] + ' 个文件）';
  WizardForm.StatusLabel.Caption := Caption;
  Percent := StrToIntDef(Parts[2], -1);
  if (Percent >= 0) and (Percent <= 100) then begin
    WizardForm.ProgressGauge.Style := npbstNormal;
    WizardForm.ProgressGauge.Position := Percent;
  end else
    WizardForm.ProgressGauge.Style := npbstMarquee;
end;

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
  if (Mode = 'Install') and not WizardSilent then
    Result := ExecAndLogOutput(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
      Args + ' -ReportProgress', Work, SW_SHOWNORMAL, ewWaitUntilTerminated, ExitCode,
      @InstallProgress) and (ExitCode = 0)
  else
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
var
  StockMax, StockPosition: Integer;
  CancelEnabled: Boolean;
begin
  if CurStep = ssInstall then begin
    StockMax := WizardForm.ProgressGauge.Max;
    StockPosition := WizardForm.ProgressGauge.Position;
    CancelEnabled := WizardForm.CancelButton.Enabled;
    InstallingPack := True;
    try
      if not FileExists(ExpandConstant('{tmp}\manage.ps1')) then
        ExtractTemporaryFile('manage.ps1');
      ExtractTemporaryFile('manifest.json');
      ReadPayload;
      if not WizardSilent then begin
        WizardForm.CancelButton.Enabled := False;
        WizardForm.StatusLabel.Caption := '正在准备安装…';
        WizardForm.ProgressGauge.Max := 100;
        WizardForm.ProgressGauge.Style := npbstMarquee;
        WizardForm.Refresh;
      end;
      Deployed := RunScript('Install', ExpandConstant('{tmp}\manage.ps1'), ExpandConstant('{app}'));
    finally
      InstallingPack := False;
      if not WizardSilent then begin
        WizardForm.CancelButton.Enabled := CancelEnabled;
        WizardForm.ProgressGauge.Style := npbstNormal;
        WizardForm.ProgressGauge.Max := StockMax;
        WizardForm.ProgressGauge.Position := StockPosition;
      end;
    end;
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
