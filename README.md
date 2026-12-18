# DLsite Organizer

**简体中文** | [繁體中文](docs/README.zh-TW.md) | [日本語](docs/README.ja.md) | [English](docs/README.en.md) | [한국어](docs/README.ko.md)

**[下载 Windows 版](https://github.com/Shigz007/DLsiteOrganizer/releases/latest)**

一个自动查询、解压并还原 DLsite Nest 目录结构的作品整理工具。

用 Nest 下载时，它会按「分类 → 社团名 → 作品名」把文件夹建好；但自己从网页下载，拿到的往往是一堆像 `RJ01169914.zip` 这样的压缩包，每次都要挨个查名字、建文件夹，挺麻烦的，所以就做了这个小工具。

> 这是个人开发的**非官方工具**，与 DLsite 官方没有隶属关系。它只整理本地文件，不会修改 Nest 程序或数据库。

<a href="docs/main.png"><img src="docs/main.png" alt="主界面" width="600"></a>

点右上角的地球图标可以切换界面语言（默认跟随系统，支持简体中文、繁體中文、日本語、English、한국어），选完立即生效。作品名、社团名和解压路径本身不会跟着翻译或改动。

## 怎么用

在 Windows 11 x64 或 [.NET 10 支持的 Windows 10 版本](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions)上下载 `DLsiteOrganizer.exe`，放到任意文件夹双击即可运行。.NET 桌面运行时和 7-Zip 都已打包在单文件里，不用额外安装。

1. 选好「解压到」的目录（下次打开会自动记住）。
2. 拖入 ZIP、RAR、7Z，或者直接拖入整个文件夹；分卷压缩包放在同一目录下即可。
3. 检查队列下方的预计解压路径，想改名称或分类时双击那一行就能编辑。
4. 确认无误后点击「开始解压」。默认保留原压缩包，遇到同名目录会跳过。

例如同一个游戏的正式版和体验版会自动分开放置：

```text
你选的目录/
├─ Game/社团名/作品名/
└─ TrialGame/社团名/作品名/
```

如果只是想查一下作品名，在右上角输入 `RJ01169914` 按回车即可；输入 `RJ01499436_trial` 还可以查看游戏体验版的预计路径。直接查询和拖入文件共用同一份本地缓存。

支持识别 RJ、VJ、BJ、RE 和旧台站 RT。旧 RT 编号只能手动整理；已下架或不再公开的作品也可能需要手动填写。

<details>

<summary>常见问题</summary>

* **解压完，Nest 里会显示「已下载」吗？**
  不会。Organizer 只还原文件夹结构，不会往 Nest 写入下载记录。
* **能自动分到哪些文件夹？**
  已支持 [Nest 官方分类表](https://www.dlsite.com/home/api/native-app/nest/all/work/types) 中的 11 个大类（例如 `RJ01769801` 会归到 `Movie`，游戏体验版归到 `TrialGame`）。遇到未知分类或分类冲突时程序会留空，交给你手动核对。
  *(旧缓存如果已经保存了类型代码，升级后会自动补全空白分类；若未显示，点一次「重新查询」即可，不用清空缓存。)*
* **名字里有问号怎么办？**
  直接解压就行。生成文件夹时，半角问号会按 Nest 的规则自动替换成下划线；缓存里仍保留官网原名，最终目录可以在解压前预览。
* **会后台常驻或上传文件吗？**
  不会。关掉窗口就退出，不监听目录。查询作品信息时走系统代理，仅凭作品编号访问公开作品页（缓存命中时不联网），不需要登录账号，也不会上传你的压缩包。
* **首卷是 EXE 怎么办？**
  把 `作品编号.part1.exe` 和后面的 `.part2.rar` 等分卷放在一起即可。程序会直接交给 7-Zip 读取，不会执行 EXE，但仍建议只处理可信来源的文件。

</details>

更多细节（缺卷处理、限流、缓存位置、回收源文件等）见 [使用说明](docs/使用说明.md)。

## 自己编译

源代码现使用 .NET 10。新版支持范围请参考 [微软的 Windows 兼容性表](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions)；上方链接指向已发布的正式版。

准备好 Windows x64、PowerShell 7 和 .NET 10 SDK，在仓库根目录执行：

```powershell
pwsh -File ./build.ps1
```

产物会输出到 `artifacts/publish/DLsiteOrganizer.exe`。首次构建会从 [7-Zip 官方仓库](https://github.com/ip7z/7zip/releases/tag/26.06) 下载指定版本并校验 SHA-256，仅解包所需组件，不安装软件。

如需运行测试，请另外安装 Python 3，按需执行下面任一命令：

```powershell
pwsh -File ./build.ps1 -Test  # 核心测试
pwsh -File ./build.ps1 -UI    # 核心测试 + 桌面界面测试（需交互式桌面）
```

测试脚本会从 libarchive 获取固定版本的 RAR 样本并校验哈希，全程使用临时目录和模拟数据，不会改动你的本地文件。GitHub Actions 的 [Windows 构建](https://github.com/Shigz007/DLsiteOrganizer/actions/workflows/windows.yml) 会自动执行核心测试，并在 Artifacts 中提供构建产物。

## 仓库目录

应用源码在 [src](src)，测试在 [tests](tests)，文档和截图在 [docs](docs)。
