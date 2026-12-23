# 개발 환경 · 빌드 · 테스트 · 배포

> 기준일: `2026-11-15`. 게임 모드가 아닌 `.NET` 데스크톱 앱(`net10.0-windows`)이다.

## 1. 프로젝트 및 런타임 구성

- **UI 프레임워크:** Avalonia `12.2.2`
- **앱 버전:** `0.2.1`
- **메인 프로젝트:** `VisualSupportTool.csproj` — 타깃 프레임워크 `net10.0-windows` (SDK 스타일)
- **단위 테스트 프로젝트:** `VisualSupportTool.Tests\VisualSupportTool.Tests.csproj` (xUnit 43개 테스트 통과, `SafetyTests.cs`는 서명·제거·PE 매핑 검증)

## 2. 빌드 · 테스트 · 게시 명령

```powershell
dotnet build "VisualSupportTool.csproj" -c Release
dotnet test "VisualSupportTool.Tests\VisualSupportTool.Tests.csproj" -c Release
.\publish.bat
```

## 3. 배포 출력

- **단일 EXE 출력 경로:** `publish\VisualSupportTool.exe`
- **배포 옵션:** `win-x64`, `PublishSingleFile=true`, `IncludeNativeLibrariesForSelfExtract=true`
