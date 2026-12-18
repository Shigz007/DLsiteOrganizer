# DLsite Organizer

[简体中文](../README.md) | [繁體中文](README.zh-TW.md) | [日本語](README.ja.md) | **English** | [한국어](README.ko.md)

**[Download for Windows](https://github.com/Shigz007/DLsiteOrganizer/releases/latest)**

A local utility that looks up DLsite metadata, extracts archives, and recreates the DLsite Nest folder structure.

When downloading via Nest, folders are organized automatically as `Category / Circle / Work Title`. Downloading manually from the website leaves you with archives like `RJ01169914.zip`, and looking up each title and creating folders by hand quickly gets tedious—so I built this tool.

> This is an **unofficial personal project** with no affiliation with DLsite. It only organizes local files and never modifies the Nest application or its database.

<a href="main.en.png"><img src="main.en.png" alt="Main Window" width="600"></a>

Click the globe icon in the top-right corner to switch UI languages (defaults to your system language; supports 简体中文, 繁體中文, 日本語, English, and 한국어). Changes take effect immediately, while work titles, circle names, and extraction paths remain untouched.

## Usage

On Windows 11 x64 or [a Windows 10 x64 edition supported by .NET 10](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions), download `DLsiteOrganizer.exe`, place it in any folder, and double-click to run. Both the .NET Desktop Runtime and 7-Zip are bundled in this single executable—no extra installation required.

1. Choose your destination folder (remembered on next launch).
2. Drag in ZIP, RAR, or 7Z files, or drop an entire folder. Keep multi-volume parts in the same directory.
3. Check the preview path below the queue. Double-click any row to edit its title or category.
4. Click **Start Extract** when ready. Original archives are kept by default, and existing target folders are skipped.

Full and trial versions of the same game are separated automatically:

```text
Your Destination/
├─ Game/Circle Name/Work Title/
└─ TrialGame/Circle Name/Work Title/
```

Just want to look up a title? Enter `RJ01169914` in the top-right search box and press Enter. You can also enter `RJ01499436_trial` to preview the expected path for a game trial. Direct lookups and dropped archives share the same local cache.

Recognized prefixes: RJ, VJ, BJ, RE, and legacy RT. RT is for manual organization only. Delisted or non-public works may also need manual details.

<details>

<summary>FAQ</summary>

* **Will works show up as "Downloaded" in Nest after extraction?**
  No. Organizer only recreates the folder layout and does not write download records into Nest.
* **Which category folders are supported?**
  All 11 categories from the [official Nest work types list](https://www.dlsite.com/home/api/native-app/nest/all/work/types) are supported (e.g., `RJ01769801` goes to `Movie`, and game trials go to `TrialGame`). Unknown or conflicting categories are left blank for manual review.
  *(If an older cache already stores the work type code, upgrading fills in blank categories automatically; if not, click **Re-query** once without clearing the cache.)*
* **What if the title contains a question mark?**
  Extract as usual. Half-width `?` characters are automatically replaced with `_` when creating folders, matching Nest's naming rules. The cache keeps the original title, and you can preview the final path beforehand.
* **Does it run in the background or upload files?**
  No. Closing the window exits the app completely, with no folder watching. Metadata lookups use your system proxy and only request public work pages by work ID (offline when cached)—no account login is needed, and no archives are uploaded.
* **What if the first volume is an `.exe`?**
  Place `WorkID.part1.exe` alongside `.part2.rar`, etc. The app passes it directly to 7-Zip to read and never executes the `.exe`, though you should still only process files from trusted sources.

</details>

See the [User Guide](使用说明.en.md) for details on missing volumes, rate limiting, cache location, and moving source files to the Recycle Bin.

## Build from Source

The current source uses .NET 10. For new builds, see [Microsoft’s Windows support table](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions). The link at the top points to the published stable release.

With Windows x64, PowerShell 7, and the .NET 10 SDK installed, run from the repository root:

```powershell
pwsh -File ./build.ps1
```

The output executable is placed at `artifacts/publish/DLsiteOrganizer.exe`. On the first build, it downloads the pinned release from the [official 7-Zip repository](https://github.com/ip7z/7zip/releases/tag/26.06), verifies its SHA-256 hash, and extracts only the required components without installing anything.

To run tests, install Python 3 and choose either command:

```powershell
pwsh -File ./build.ps1 -Test  # Core tests
pwsh -File ./build.ps1 -UI    # Core tests + desktop UI tests (requires an interactive desktop)
```

The test script fetches pinned RAR samples from libarchive, verifies their hashes, and runs solely against temporary directories and mock data without touching your library. The [Windows workflow](https://github.com/Shigz007/DLsiteOrganizer/actions/workflows/windows.yml) in GitHub Actions runs the core tests and publishes the binary in its Artifacts.

## Repository layout

App source lives in [src](../src), tests in [tests](../tests), and guides and screenshots in [docs](.).
