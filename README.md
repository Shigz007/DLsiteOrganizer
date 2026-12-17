# DLsite Organizer

每次下完一堆 `RJ……zip`，还得挨个查名字、建文件夹。这个小工具就是用来省掉这几步的。

把压缩包拖进来，先看一眼它准备放到哪里。觉得合适就点「开始解压」，想换个名字或分类，双击那一行就能改。

![主界面](docs/main.png)

## 怎么用

在 Windows 10 / 11 x64 上打开 `DLsiteOrganizer.exe`。如果系统提示缺少运行时，请安装 [.NET 8 桌面运行时（x64）](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)。7-Zip 已经打包在程序里，不用另装。

1. 选好「解压到」的目录，下次打开会记住。
2. 拖入 ZIP、RAR、7Z，或者直接拖一个文件夹。分卷放在一起即可。
3. 核对队列下方的路径，再点「开始解压」。默认保留原包，遇到同名目录会跳过。

举个例子，同一个游戏的正式版和体验版会分开放。

```text
你选的目录/
├─ Game/社团名/作品名/
└─ TrialGame/社团名/作品名/
```

只想查名字？在右上角输入 `RJ01760920`，按回车就行。输入 `RJ01499436_trial` 还能看游戏体验版的预计路径。直接查询和拖入文件会用同一份缓存。

## 几个容易碰到的问题

**会动我的 Nest 吗？** 不会修改 Nest 程序或数据库。这里只是按类似的目录结构整理文件，Nest 不一定会显示「已下载」。这是个人项目，和 DLsite 官方没有隶属关系。

**为什么有的分类是空的？** 目前只自动填写部分游戏和 CG 分类。拿不准时会停下来让你选。编号来自文件名，文件改过名的话记得核对一下。

**会一直在后台运行吗？** 不会。用完关掉就行，不监听目录。查资料时走系统代理，只用 RJ 编号访问公开作品页，不需要账号，也不会上传压缩包。缓存命中时不用联网。

**首卷是 EXE 怎么办？** 把 `RJ编号.part1.exe` 和后面的 `.part2.rar` 等放在一起。程序会交给 7-Zip 读取，不会运行首卷。请只处理可信来源的文件。

更多细节见[使用说明](docs/使用说明.md)，包括缺卷、限流、缓存位置和回收源文件的注意事项。

点标题旁的 ⓘ 就能看到[作者介绍](docs/about.png)和项目链接。

## 自己编译

准备好 Windows x64、PowerShell 7 和 .NET 8 SDK，在仓库根目录运行下面的命令。

```powershell
pwsh -File ./build.ps1
```

编译好的程序在 `artifacts/publish/DLsiteOrganizer.exe`。第一次会从 [7-Zip 官方仓库](https://github.com/ip7z/7zip/releases/tag/26.06)下载指定版本并核对 SHA-256。只解包需要的组件，不安装软件。

想跑测试的话，另装 Python 3。下面两条选一条即可。

```powershell
pwsh -File ./build.ps1 -Test  # 核心测试
pwsh -File ./build.ps1 -UI    # 核心测试和桌面界面测试，需要交互式桌面
```

测试脚本会从 libarchive 获取固定版本的 RAR 样本并检查哈希。测试使用独立目录和模拟查询数据，不会往你的作品库里解压。GitHub Actions 的 [Windows 构建](https://github.com/Shigz007/DLsiteOrganizer/actions/workflows/windows.yml)会跑核心测试，成功后在该次运行的 Artifacts 里提供程序。

[更新记录](CHANGELOG.md) · [第三方组件](THIRD-PARTY.md)

## 作者

<a href="https://github.com/Shigz007"><img src="avatar.jpg" width="56" height="56" alt="Shigz007 头像" align="left"></a>

**[Shigz007](https://github.com/Shigz007)**<br>
哪里用着不顺手，欢迎[提个 Issue](https://github.com/Shigz007/DLsiteOrganizer/issues)。告诉我文件名的格式和你希望它放到哪里就好，不用发压缩包、账号或下载链接。
