# RecycleShredder · 桌面回收站碎纸机

把文件拖到 Windows 桌面的回收站，松手后，一张纸会被吸进金属刀口。透过机身的小窗，可以看到纸条被切开、翻转、落进纸仓。程序同步播放一小段电机和切纸声，文件照常可以从回收站还原。

![回收站碎纸机进纸、切纸和纸屑落仓的动画](docs/demo.gif)

*演示使用程序的实际绘图代码离屏录制，放大展示图标细节。GIF 无声。*

## 安装与使用

1. 从 **Releases** 下载 `RecycleShredder-v1.0.0-win-x64.zip`，完整解压到一个固定的、当前用户可写的文件夹。
2. 在解压目录打开 PowerShell，运行下方命令。安装脚本会保存当前回收站图标配置，设置空仓和满仓图标，启动程序，并添加当前用户的登录启动快捷方式。
3. 把一个普通文件拖到桌面上的回收站图标并松手。需要恢复时，双击回收站，使用 Windows 的“还原”。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

脚本的执行策略参数仅影响本次 PowerShell 进程。运行环境为 Windows x64、Explorer 桌面和 .NET Framework 4.x。安装目录需要保留，因为 Windows 从中读取图标和启动程序。

## 卸载

在同一目录运行下方命令。脚本会停止本目录的进程，移除对应的自启快捷方式，并恢复安装前保存的图标配置。随后可以删除解压目录。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1
```

## 工作原理与适用范围

- 鼠标钩子记录左键拖动的起点和松手点。程序仅在收到回收通知并匹配到拖动后，才向 Explorer 查询回收站图标的屏幕位置。
- 程序用 `FileSystemWatcher` 订阅当前用户回收站目录中新建或重命名的 `$I` 元数据文件。每次动画约 2.5 秒，绘图计时器仅在播放时运行。
- Windows 负责实际的文件回收与还原。程序只使用鼠标坐标和本机目录事件，不读取被回收文件的内容，不联网。
- 桌面需要显示系统回收站图标。通过 Delete 键回收、永久删除、网络位置或第三方桌面不属于此版本的动画触发场景。启动时仅订阅已存在的本地回收站目录，接入新盘或首次创建该目录后需要重启程序。

## 从源码构建

在 Windows x64 的仓库根目录运行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

构建脚本调用系统的 .NET Framework 4.x C# 编译器，将 EXE、两枚图标、安装与卸载脚本、说明和许可证放入 `dist\`。构建使用仓库内的资源，无需下载 NuGet 包。进入 `dist\` 后即可按上文安装。

| 路径 | 内容 |
| --- | --- |
| `src/` | 事件匹配、图标定位、声音播放与碎纸动画 |
| `assets/` | 多尺寸 ICO 和嵌入程序的 WAV 音效 |
| `tools/` | 重新生成图标和声音的 Python 脚本。生成图标需要 Pillow |
| `docs/demo.gif` | README 动画演示 |

## 许可

项目代码、原创图标、合成音效和演示 GIF 采用 [MIT 许可证](LICENSE)。欢迎使用、修改及再发布，分发时请保留版权与许可声明。
