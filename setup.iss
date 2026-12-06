#define Product "桌面回收站碎纸机"
#define Version "1.0.1"
[Setup]
AppId=RecycleShredder.Desktop
AppName={#Product}
AppVersion={#Version}
AppPublisher=RecycleShredder contributors
AppPublisherURL=https://github.com/15078012385/windows-recycle
DefaultDirName={code:InstallDirectory}
DefaultGroupName={#Product}
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=dist
OutputBaseFilename=RecycleShredder-Setup-v{#Version}-win-x64
SetupIconFile=assets\shredder-metal-empty.ico
UninstallDisplayIcon={app}\RecycleShredder.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ChangesAssociations=yes
RestartApplications=no
DisableWelcomePage=no
DisableReadyPage=yes

[Files]
Source: "dist\RecycleShredder.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "assets\shredder-metal-*.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "install.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "uninstall.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\启动碎纸特效"; Filename: "{app}\RecycleShredder.exe"
Name: "{group}\卸载碎纸特效"; Filename: "{uninstallexe}"

[Messages]
SetupWindowTitle=安装 %1
WelcomeLabel1=安装 [name]
WelcomeLabel2=安装后，把文件拖进桌面回收站即可看到碎纸动画。程序会设置回收站图标，并随当前用户登录自动启动。
ButtonNext=下一步(&N) >
ButtonInstall=安装(&I)
ButtonFinish=完成(&F)
ButtonCancel=取消
FinishedHeadingLabel=安装完成
FinishedLabel=桌面回收站碎纸机已安装。把文件拖到桌面的回收站即可体验。
WizardInstalling=正在安装
InstallingLabel=正在安装 [name]，请稍候。
ConfirmUninstall=确认卸载 %1 并恢复回收站图标吗？
UninstalledAll=%1 已卸载。

[Code]
function InstallDirectory(Param: String): String;
var
  Shortcut, Shell: Variant;
  Target, Dir, Link: String;
begin
  Result := ExpandConstant('{localappdata}\Programs\RecycleShredder');
  Link := ExpandConstant('{userstartup}\RecycleShredder.lnk');
  if not FileExists(Link) then exit;
  Shell := CreateOleObject('WScript.Shell');
  Shortcut := Shell.CreateShortcut(Link);
  Target := Shortcut.TargetPath;
  Dir := ExtractFileDir(Target);
  if (CompareText(ExtractFileName(Target), 'RecycleShredder.exe') = 0)
      and FileExists(Target) and FileExists(Dir + '\previous-icons.clixml') then
    Result := Dir;
end;

procedure RunConfiguration(ScriptName: String);
var
  Code: Integer;
begin
  if not Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
      '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' +
      ExpandConstant('{app}\') + ScriptName + '"', ExpandConstant('{app}'),
      SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) then
    RaiseException('配置失败，请检查当前用户是否可以写入安装目录及启动目录。');
end;

procedure CurStepChanged(Step: TSetupStep);
begin
  if Step = ssPostInstall then RunConfiguration('install.ps1');
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if (Step = usUninstall) and FileExists(ExpandConstant('{app}\previous-icons.clixml')) then
    RunConfiguration('uninstall.ps1');
end;
