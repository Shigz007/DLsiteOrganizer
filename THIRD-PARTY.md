# 第三方组件

## .NET 10 桌面运行时（当前源码）

Windows x64 独立版内置 .NET 和 WPF 运行时。程序中包含 [.NET 许可](docs/runtime/dotnet-license.txt)、[Windows Desktop 许可](docs/runtime/desktop-license.txt)和[第三方声明](docs/runtime/third-party-notices.txt) / [WPF notices](docs/runtime/desktop-third-party-notices.txt)。

## 7-Zip 26.06 x64

Copyright © 1999–2026 Igor Pavlov。程序内置官方发行版中未修改的 `7z.exe`、`7z.dll` 和许可说明。主要使用 GNU LGPL 2.1 或更高版本，部分代码适用 BSD 许可或 unRAR 限制。具体内容见 [engine/License.txt](engine/License.txt)。

- [官方发行文件和源码](https://github.com/ip7z/7zip/releases/tag/26.06)
- [LGPL 2.1](https://www.gnu.org/licenses/old-licenses/lgpl-2.1.html)

构建时由 build.ps1 下载并核验组件。7zr.exe 仅用于构建，不打包进应用。

## libarchive

[测试样本](https://github.com/libarchive/libarchive/tree/851d9a8bd30ad8a73bfb52529e4206f5d0c47371/libarchive/test)只用于本地和 CI 测试，不随应用发布。参见[上游许可](https://github.com/libarchive/libarchive/blob/851d9a8bd30ad8a73bfb52529e4206f5d0c47371/COPYING)。
