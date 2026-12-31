# Visual support tool (AGENTS.md)

Visual C++ 런타임 헬퍼 데스크톱 앱(Avalonia `12.2.2`, `.NET net10.0-windows`, 버전 `0.2.5`)이다.
설치된 VC++ 재배포 패키지(2005~v14/2026+)와 DirectX Jun2010·OpenAL 2.0 점검, PE(`.exe`/`.dll`) 의존성 진단, Steam `_CommonRedist` 최신 선택, 서명 검증 다운로드(`aka.ms/vc14/...`) 및 설치/복구/제거를 지원한다.
게임 모드가 아닌 독립 앱이며, xUnit 단위 테스트 45개 통과(2026-12-26). 창 표시와 이 PC의 설치 상태 진단은 확인했고, **실제 설치·제거는 실행해 보지 않았다**.

## 핵심 불변 규칙 (Always-On Invariants)

1. **작업 전 기존 문서 우선 확인:** 수정·확장 전 [README.md](README.md)와 [docs/troubleshooting-guide.md](docs/troubleshooting-guide.md)부터 읽는다.
2. **64비트 OS에서 x86 런타임 필수 안내:** 수많은 스팀·인디·모딩 툴이 32비트 바이너리를 요구하므로 `Services\SystemAdvisorService.cs:98` 기준 x86 런타임 중요성을 유지한다.
3. **Windows 11 OS 판별 보정 유지:** 레지스트리 `ProductName`이 `"Windows 10"`으로 남는 호환성 문제 때문에 `Services\SystemAdvisorService.cs:48`의 빌드 번호 보정 로직을 제거하지 않는다.
4. **Avalonia 초기화 순서 준수:** `Program.cs:8` 이전에는 Avalonia·서드파티 API를 호출하지 않으며, `Program.cs:15`의 비주얼 디자이너용 설정을 제거하지 않는다.
5. **실패 이력·주의 문장 사전 확인:** 동일한 시행착오를 피하기 위해 작업 전 `docs/handover/dead-ends-and-gotchas.md`에 기록된 파일:줄을 먼저 확인한다.
6. **서명은 이름이 아니라 유효성으로 확인:** 설치 파일은 `Services\AuthenticodeVerifier.cs`(WinVerifyTrust)로 내려받은 직후와 실행 직전에 검증한다. 서명자 이름만 읽는 방식으로 되돌리지 않는다.
7. **제거는 종료 코드로 판단:** `UninstallerService`는 성공·실패·취소를 구분해 돌려준다. 프로세스를 띄웠다는 것만으로 "제거 완료"라고 하지 않는다.
8. **실측/미확인 구분 유지:** 인게임·실환경 동작을 새로 확인하면 기존 **미확인** 항목을 실측 내용으로 갱신한다.

## 빌드 · 테스트 · 실행

```powershell
dotnet build "VisualSupportTool.csproj" -c Release
dotnet test "VisualSupportTool.Tests\VisualSupportTool.Tests.csproj" -c Release
.\publish.bat
```

- **앱 프로젝트:** `VisualSupportTool.csproj` (`net10.0-windows`, SDK 스타일)
- **테스트 프로젝트:** `VisualSupportTool.Tests\VisualSupportTool.Tests.csproj` (xUnit 45개 테스트 통과)
- **단일 EXE 배포:** `publish\VisualSupportTool.exe` (`win-x64`, `PublishSingleFile=true`, `IncludeNativeLibrariesForSelfExtract=true`)

## 상세 문서 라우팅 (docs/handover/)

| 문서 | 다루는 내용 |
| --- | --- |
| [architecture-and-rationale.md](docs/handover/architecture-and-rationale.md) | 프로젝트 개요, git 원격/커밋, 설계 의도, 주요 소스 파일 목록, 작업자 안내 |
| [environment-and-build.md](docs/handover/environment-and-build.md) | .NET/Avalonia 런타임, 테스트 구성, 빌드·테스트·단일 EXE 배포 스펙 |
| [dead-ends-and-gotchas.md](docs/handover/dead-ends-and-gotchas.md) | Win32 Error 126 진단 맥락, `Program.cs`·Win11 빌드 보정 등 주의사항 |
| [README.md](README.md) | 프로젝트 소개 및 기본 사용법 |
| [troubleshooting-guide.md](docs/troubleshooting-guide.md) | 가짜 `DllNotFoundException` (Win32 Error 126) 실전 트러블슈팅 가이드 |

## 화면 모양 (2026-12-23)

- 화면이 쓰던 `TextFillColor…`·`CardStrokeColor…` 같은 이름은 WinUI에만 있고 Avalonia에는 없다. 정의가 없으면 글자는 검정, 카드 테두리는 투명으로 나온다(버전·연도·파일 이름이 어두운 바탕에 묻혔다). 지금은 `Styles/Hwa.axaml`이 정의한다.
- `Styles/Hwa.axaml`은 도구 31곳이 함께 쓰는 공통 모양이다(버튼·탭 크기, 카드, 순서 번호, 빈 목록 안내). **이 저장소에서만 고치지 말 것.** 이 도구에만 필요한 모양은 `App.axaml`이나 화면 파일에 둔다. 강조색과 바탕색은 `App.axaml`의 `FluentTheme.Palettes`에 있다.
- 빈 목록에는 다음에 할 일을 적는다(`StackPanel Classes="empty"`). 목록 항목 수 바인딩은 `IsVisible="{Binding !#목록이름.ItemCount}"`.
- 화면 확인은 Avalonia.Headless로 실제 앱을 창 없이 띄워 그림으로 뽑아서 했다(어두운 테마). 마우스로 직접 눌러 보는 실기는 하지 않았다.

## 취소와 시간 초과 구분 (2026-12-24)

- `HttpClient`의 응답 시간 초과도 `OperationCanceledException`(`TaskCanceledException`)으로 온다. 그대로 잡으면 사용자가 누르지도 않은 "취소"로 알리게 된다.
- 그래서 취소는 `catch (OperationCanceledException) when (토큰.IsCancellationRequested)`로만 잡고, 나머지는 일반 `catch`에서 `ErrorText.Of(ex)`로 알린다(`ViewModels/ErrorText.cs`).

## 성능·수명 (2026-12-31)

- 패키지 목록을 `<ScrollViewer><ItemsControl>`에서 `<ListBox>`(`Grid.Row="3"`)로 바꿔 가상화를 복원했다(스타일은 투명 유지).
- 설치·복구·제거 후 레지스트리 재조회를 `RefreshInstalledStatusAsync`(`Task.Run`)로 비동기화해 UI 스레드 차단을 제거하고, 창 종료(`Shutdown`) 후 `Dispatcher.UIThread.Post`와 `IsBusy` 갱신이 실행되지 않도록 `_isClosed` 가드를 추가했다.
