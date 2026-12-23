# 아키텍처 · 설계 의도 · 소스 구성

> 기준일: `2026-11-15` (최근 파일 수정일: `2026-11-05`).
> 폴더의 코드·프로젝트 파일·기존 문서와 실제 게임 설치 폴더(Steam `.acf`, `UnityPlayer.dll`, `MelonLoader.dll`)를 읽어 정리했으며, 문서 작성 시점에 인게임 재검증은 하지 않았다.
> **"실측"** 표시는 디스크에서 직접 읽은 값, **"미확인"**은 다음 세션에서 확인할 항목이다.

## 1. 프로젝트 개요 및 범위

- **무엇인가:** Visual C++ 런타임 헬퍼(Avalonia `12.2.2`, `net10.0-windows`, 현재 버전 `0.2.1`).
  - 설치된 VC++ 재배포 패키지(2005~v14/2026+) 및 DirectX Jun2010·OpenAL 2.0 점검
  - PE(`.exe`/`.dll`) 의존성 진단
  - Steam `_CommonRedist` 동적 연도/`FileVersion` 최신 선택
  - 서명 검증 다운로드(`aka.ms/vc14/...`), 설치/복구/제거 지원
- **종류:** 게임 모드가 아닌 독립 앱/도구 (게임 버전 고정 및 런타임 디컴파일 대상에 해당 없음)
- **런타임/언어:** `.NET` (`net10.0-windows`)
- **git 원격:** `H:\local-repos\Visual`
- **최근 커밋 이력(작성 시점):**
  - `69c06bf Add GitHub Sponsors funding configuration`
  - `6c7219d docs: Add troubleshooting guide for DllNotFoundException and VC runtime dependencies`
  - `f00aab6 style: Clean up toolbar by replacing long steam path text box with dedicated open folder buttons`
  - `9905eb6 feat: Add silent uninstall and batch removal capabilities (UninstallerService)`
  - `c81b094 feat: Initial release of Visual C++ Runtime Helper with Avalonia UI`
- **먼저 읽을 기존 문서:**
  - [README.md](../../README.md)
  - [docs/troubleshooting-guide.md](../troubleshooting-guide.md)

## 2. 설계 의도와 우회 사유 (Rationale)

코드 주석과 기존 문서에서 작성자가 남긴 의도·주의 문장을 그대로 옮겼다(`파일:줄`).

- `README.md:27` — 비트 Windows 환경에서 수많은 스팀/인디/모딩 툴이 32비트 바이너리를 요구한다는 점을 반영하여, 누락된 핵심 런타임을 안내하고 원클릭 해결을 유도합니다.
- `Services\SystemAdvisorService.cs:98` — 64비트 OS에서 x86 런타임의 중요성 강조
- **클린 재설치 순서:** 설치 파일을 먼저 준비하고 → 제거하고 → 설치한다. 먼저 지우면 내려받기에 실패했을 때 런타임이 없는 PC가 남는다. 제거를 취소하면 설치도 하지 않는다.
- **제거 대상 선택:** 레지스트리의 Package Cache 번들을 먼저 실행하고, 번들이 이미 지운 MSI는 건너뛴다. Debug Runtime·Designtime·컴파일러처럼 Visual Studio가 설치한 항목은 재배포 패키지가 아니므로 건드리지 않는다(`IsRedistributableName`).
- **목록의 체크박스는 기본으로 꺼 둔다.** 체크를 쓰는 버튼이 "선택 항목 일괄 제거"뿐이라, 켜져 있으면 한 번 눌러 전부 지우게 된다.

## 3. 주요 소스 파일 구성 (큰 순)

- `ViewModels\MainViewModel.cs`
- `Services\PeDependencyScannerService.cs`
- `Services\SteamFinderService.cs`
- `Services\RegistryCheckerService.cs`
- `Services\SystemAdvisorService.cs`
- `Services\UninstallerService.cs`
- `Services\AuthenticodeVerifier.cs`
- `Services\InstallerService.cs`
- `Services\DownloaderService.cs`
- `Models\VcPackageInfo.cs`
- `ViewLocator.cs`
- `Program.cs`
- `App.axaml.cs`
- `Views\MainWindow.axaml.cs`

## 4. 다음 작업자에게

- 작업 전 기존 문서([README.md](../../README.md), [docs/troubleshooting-guide.md](../troubleshooting-guide.md))부터 읽는다.
- 인게임 동작을 확인하면 설계 의도·주의사항의 **미확인** 항목을 실제 내용으로 바꾼다.
