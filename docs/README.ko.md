# DLsite Organizer

[简体中文](../README.md) | [繁體中文](README.zh-TW.md) | [日本語](README.ja.md) | [English](README.en.md) | **한국어**

**[Windows 버전 다운로드](https://github.com/Shigz007/DLsiteOrganizer/releases/latest)**

DLsite 작품 정보를 자동으로 조회하고 압축을 풀어 DLsite Nest 폴더 구조를 복원하는 정리 도구입니다.

Nest로 다운로드하면 「카테고리 → 서클명 → 작품명」 순으로 폴더가 자동 생성되지만, 웹에서 직접 받으면 `RJ01169914.zip` 같은 압축 파일만 쌓여 매번 제목을 찾고 폴더를 만들기 번거로워 직접 만들었습니다.

> 개인이 제작한 **비공식 도구**이며 DLsite 공식 서비스와 관련이 없습니다. 로컬 파일 정리만 수행하며 Nest 프로그램이나 데이터베이스는 수정하지 않습니다.

<a href="main.ko.png"><img src="main.ko.png" alt="메인 화면" width="600"></a>

오른쪽 위의 지구본 아이콘을 눌러 UI 언어를 바꿀 수 있습니다(기본값은 시스템 언어, 简体中文·繁體中文·日本語·English·한국어 지원). 선택 즉시 적용되며 작품명·서클명·압축 해제 경로 자체는 번역되거나 바뀌지 않습니다.

## 사용 방법

Windows 11 x64 또는 [.NET 10에서 지원하는 Windows 10 x64 버전](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions)에서 `DLsiteOrganizer.exe`를 내려받아 원하는 폴더에 두고 더블클릭하면 바로 실행됩니다. .NET 데스크톱 런타임과 7-Zip이 단일 파일에 포함되어 있어 별도 설치가 필요 없습니다.

1. 「압축 해제 위치」 폴더를 선택합니다(다음 실행 시 자동 기억).
2. ZIP, RAR, 7Z 파일이나 폴더를 통째로 끌어다 놓습니다. 분할 압축 파일은 같은 폴더에 두세요.
3. 대기열 아래의 예상 경로를 확인합니다. 제목이나 카테고리를 바꾸려면 해당 줄을 더블클릭해 수정할 수 있습니다.
4. 확인 후 「압축 해제 시작」을 누릅니다. 기본 설정에서는 원본 파일이 유지되며, 같은 이름의 폴더가 이미 있으면 건너뜁니다.

예를 들어 같은 게임의 정식판과 체험판은 다음과 같이 분리되어 저장됩니다.

```text
선택한 폴더/
├─ Game/서클명/작품명/
└─ TrialGame/서클명/작품명/
```

제목만 확인하고 싶다면 오른쪽 위 검색창에 `RJ01169914`를 입력하고 Enter를 누르세요. `RJ01499436_trial`을 입력하면 게임 체험판의 예상 경로도 미리 볼 수 있습니다. 직접 조회와 파일 드롭은 같은 로컬 캐시를 공유합니다.

RJ, VJ, BJ, RE와 구 대만 사이트의 RT를 인식합니다. RT는 수동 정리만 가능하며, 판매 종료 또는 비공개 작품도 수동 입력이 필요할 수 있습니다.

<details>

<summary>자주 묻는 질문</summary>

* **압축을 풀면 Nest에 「다운로드됨」으로 표시되나요?**
  아니요. Organizer는 폴더 구조만 복원하며 Nest에 다운로드 기록을 쓰지 않습니다.
* **어떤 폴더로 자동 분류되나요?**
  [Nest 공식 분류표](https://www.dlsite.com/home/api/native-app/nest/all/work/types)의 11개 대분류를 지원합니다(예: `RJ01769801`은 `Movie`, 게임 체험판은 `TrialGame`). 알 수 없는 분류나 충돌이 발생하면 비워 두고 직접 확인할 수 있게 합니다.
  *(기존 캐시에 작품 타입 코드가 남아 있다면 업데이트 후 빈 분류가 자동으로 채워집니다. 표시되지 않으면 캐시를 지우지 말고 「다시 조회」를 한 번 눌러 보세요.)*
* **제목에 물음표(`?`)가 있으면 어떻게 되나요?**
  그대로 압축을 풀면 됩니다. 폴더를 만들 때 반각 `?`는 Nest 규칙에 따라 `_`로 자동 치환됩니다. 캐시에는 공식 원제목이 유지되며 실제 경로는 실행 전에 미리 볼 수 있습니다.
* **백그라운드에 상주하거나 파일을 업로드하나요?**
  아니요. 창을 닫으면 완전히 종료되며 폴더를 감시하지 않습니다. 정보 조회 시 시스템 프록시를 통해 작품 번호만으로 공개 작품 페이지에 접속하며(캐시 적중 시 통신 안 함), 계정 로그인이나 파일 업로드는 전혀 없습니다.
* **첫 번째 분할 파일이 EXE인 경우는 어떻게 하나요?**
  `작품번호.part1.exe`와 `.part2.rar` 등의 나머지 파일을 같은 폴더에 두세요. 7-Zip으로 읽기만 하고 EXE를 실행하지는 않지만, 신뢰할 수 있는 출처의 파일만 처리하시기 바랍니다.

</details>

누락된 분할 파일 처리, 요청 제한, 캐시 경로, 원본 파일 휴지통 이동 등 자세한 내용은 [사용 설명서](使用说明.ko.md)를 참고하세요.

## 직접 빌드하기

현재 소스 코드는 .NET 10을 사용합니다. 새 빌드가 지원하는 OS는 [Microsoft의 Windows 지원 표](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions)를 참고하세요. 위 다운로드 링크는 공개된 정식 버전입니다.

Windows x64, PowerShell 7, .NET 10 SDK를 준비한 뒤 저장소 루트에서 아래 명령을 실행하세요.

```powershell
pwsh -File ./build.ps1
```

빌드 결과물은 `artifacts/publish/DLsiteOrganizer.exe`에 생성됩니다. 첫 빌드 시 [7-Zip 공식 저장소](https://github.com/ip7z/7zip/releases/tag/26.06)에서 지정된 버전을 받아 SHA-256을 검증한 뒤 필요한 구성 요소만 압축 해제하며, 별도 설치는 하지 않습니다.

테스트를 실행하려면 Python 3를 추가로 설치하고 아래 명령 중 하나를 실행하세요.

```powershell
pwsh -File ./build.ps1 -Test  # 핵심 테스트
pwsh -File ./build.ps1 -UI    # 핵심 테스트 + 데스크톱 UI 테스트(대화형 데스크톱 필요)
```

테스트 스크립트는 libarchive에서 고정 버전의 RAR 샘플을 받아 해시를 검증하며, 임시 디렉터리와 모의 데이터만 사용하므로 로컬 보관함은 건드리지 않습니다. GitHub Actions의 [Windows 빌드](https://github.com/Shigz007/DLsiteOrganizer/actions/workflows/windows.yml)에서도 핵심 테스트가 실행되며, Artifacts에서 실행 파일을 받을 수 있습니다.

## 저장소 구성

앱 소스는 [src](../src), 테스트는 [tests](../tests), 문서와 스크린샷은 [docs](.)에 있습니다.
