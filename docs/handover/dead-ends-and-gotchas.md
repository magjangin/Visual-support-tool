# 시도했다가 실패한 것들 (Dead Ends) · 주의사항

> 코드 주석과 기존 문서에서 실패·크래시·금지 관련 문장을 그대로 옮겼다(`파일:줄`). 같은 방법을 다시 시도하기 전에 해당 위치를 반드시 먼저 읽을 것.

## 1. 가짜 `DllNotFoundException` (Win32 Error 126) 진단 맥락

- `README.md:43` — ❓ **"플러그인 폴더에 DLL 파일이 분명히 존재하는데 왜 `DllNotFoundException`이 발생할까요?"**
- `README.md:44` — Unity(Mono/Il2Cpp) 및 스팀 게임 실행 시 자주 발생하는 **가짜 `DllNotFoundException` (Win32 Error 126)**의 작동 원리와, 왜 Visual C++ 런타임(특히 32비트 x86)이 필요한지에 대한 실전 사례 분석은 `[**실전 트러블슈팅 가이드 (docs/troubleshooting-guide.md)**](docs/troubleshooting-g`
- `docs\troubleshooting-guide.md:3` — 이 문서는 게임 및 애플리케이션 실행 중 자주 마주치는 **"가짜 `DllNotFoundException`"**과 **런타임 종속성 문제**의 원인을 심층 분석하고, **Visual Support Tool**을 통해 이를 진단하고 해결하는 방법을 설명합니다.
- `docs\troubleshooting-guide.md:7` — 📌 1. 핵심 문제: "DLL 파일이 폴더에 멀쩡히 있는데 왜 찾을 수 없다고 할까?"
- `docs\troubleshooting-guide.md:9` — Unity 게임(Mono/Il2Cpp 기반), 스팀 게임, 혹은 모딩 도구를 실행할 때 다음과 같은 에러 로그를 마주하는 경우가 매우 많습니다.
- `docs\troubleshooting-guide.md:19` — 사용자가 직접 에러 메시지에 적힌 경로(`Plugins/CommunityExpressSW.dll`)를 열어보면, **해당 파일은 이미 그 자리에 정확히 존재**합니다. 그럼에도 불구하고 엔진은 왜 `DllNotFoundException`을 뱉어낼까요?
- `docs\troubleshooting-guide.md:25` — 이 현상의 근본 원인은 **Windows 운영체제의 동적 링크 라이브러리(DLL) 로딩 방식**과 **.NET/Mono 런타임의 에러 처리 구조**에 있습니다.
- `docs\troubleshooting-guide.md:44` — 이때 **다음 두 경우 모두 Windows는 똑같이 `ERROR_MOD_NOT_FOUND` (에러 코드 126)를 반환**합니다:

## 2. 2026-12-22 점검에서 재현한 것

- **서명자 이름만 확인하면 변조한 파일도 통과한다.** 실제 `vc_redist` 파일의 바이트를 바꿔도 인증서 주체는 그대로 읽혔다. `WinVerifyTrust`로 해시와 체인까지 확인해야 한다.
- **`/uninstall` 뒤에 MSI GUID를 모두 지우면 Visual Studio의 Debug Runtime까지 지워진다.** 표시 이름이 비슷해 v14 항목으로 묶였기 때문이다(이 PC 레지스트리로 확인).
- **PE 매핑에 넣으면 안 되는 것:** `XAudio2_8`·`XAudio2_9`·`d3dcompiler_47`은 Windows에 들어 있어 DirectX Jun2010을 권하면 오진이다. `…D.dll` 디버그 런타임은 재배포 패키지로 해결되지 않으므로 안내만 한다.
- **설치 종료 코드:** `3010`·`1641`은 성공(재시작 필요), `5100`은 더 새 버전이 이미 있거나 이 Windows에서 지원하지 않음, `1602`는 취소다.

## 3. 초기화 및 OS 버전 판별 주의사항

- `Program.cs:8` — `Initialization code. Don't use any Avalonia, third-party APIs or any`
- `Program.cs:15` — `Avalonia configuration, don't remove; also used by visual designer.`
- `Services\SystemAdvisorService.cs:48` — Windows 11은 레지스트리 `ProductName`에 호환성 문제로 `"Windows 10"`으로 남아있는 경우가 많으므로 빌드 번호로 보정
