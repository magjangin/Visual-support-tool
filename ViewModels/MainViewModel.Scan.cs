using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using VisualSupportTool.Models;

namespace VisualSupportTool.ViewModels;

public partial class MainViewModel
{
    [RelayCommand]
    public async Task ScanAllAsync()
    {
        if (IsBusy) return;

        IsBusy = true;
        StatusText = "Steam 및 로컬 파일 탐색 및 레지스트리 상태 확인 중...";

        try
        {
            var steamPath = SteamPath;
            var downloadPath = DownloadPath;

            var (installedList, redistDirs, foundFiles, fileVersions) = await Task.Run(() =>
            {
                var installed = _registryChecker.GetInstalledVcList();
                var dirs = _steamFinder.FindCommonRedistPaths(steamPath);
                var commonRoots = _steamFinder.FindCommonRedistRoots(steamPath);
                var files = _steamFinder.ScanVcRedistFiles(dirs);

                // Steam _CommonRedist 내 DirectX / OpenAL 캐시 추가 스캔
                foreach (var kvp in _steamFinder.ScanExtraCommonRedistFiles(commonRoots))
                {
                    if (!files.TryGetValue(kvp.Key, out var existing) || Services.SteamFinderService.IsNewerCandidate(kvp.Value, existing))
                    {
                        files[kvp.Key] = kvp.Value;
                    }
                }

                // Downloads 캐시도 함께 스캔하되, FileVersion이 더 최신인 쪽을 우선 선택
                if (Directory.Exists(downloadPath))
                {
                    var downloadedMap = _steamFinder.ScanVcRedistFiles([downloadPath]);
                    foreach (var kvp in downloadedMap)
                    {
                        if (!files.TryGetValue(kvp.Key, out var existing) || Services.SteamFinderService.IsNewerCandidate(kvp.Value, existing))
                        {
                            files[kvp.Key] = kvp.Value;
                        }
                    }
                }

                // UI 스레드 동기 디스크 I/O 방지를 위해 파일 존재 확인과 버전 읽기를 백그라운드에서 완료한다.
                var versions = new Dictionary<string, string>(files.Count, StringComparer.OrdinalIgnoreCase);
                foreach (var kvp in files)
                {
                    if (!string.IsNullOrEmpty(kvp.Value) && File.Exists(kvp.Value))
                    {
                        versions[kvp.Key] = Services.SteamFinderService.TryReadFileVersion(kvp.Value)?.ToString() ?? string.Empty;
                    }
                }

                return (installed, dirs, files, versions);
            });

            if (_isClosed) return;

            // 1. 레지스트리 설치 상태 반영 (UI 스레드)
            _registryChecker.UpdatePackageInstalledStatus(Packages, installedList);

            // 2. Steam Redist 경로 표시
            DetectedSteamLocations = redistDirs.Count > 0 ? string.Join(", ", redistDirs) : "감지된 Steam vcredist 경로 없음";

            // 3. 각 패키지에 매핑 (v14/2015+ 동적 통합 및 DirectX/OpenAL 포함)
            foreach (var pkg in Packages)
            {
                if (foundFiles.TryGetValue(pkg.Key, out var matchedFile) && fileVersions.TryGetValue(pkg.Key, out var matchedVersion))
                {
                    pkg.LocalFilePath = matchedFile;
                    pkg.LocalFileVersion = matchedVersion;
                    pkg.IsLocalFileFound = true;
                    pkg.DownloadProgress = 100.0;
                    pkg.StatusMessage = "파일 준비됨";
                }
                else
                {
                    pkg.LocalFilePath = null;
                    pkg.LocalFileVersion = string.Empty;
                    pkg.IsLocalFileFound = false;
                    pkg.DownloadProgress = 0.0;
                    pkg.StatusMessage = string.IsNullOrWhiteSpace(pkg.DownloadUrl) ? "Steam 캐시 필요" : "다운로드 필요";
                }
            }

            UpdateCounts();
            StatusText = $"스캔 완료: 파일 {ReadyFilesCount}/{TotalCount}개 준비됨, 시스템 설치 {InstalledCount}/{TotalCount}개 확인됨.";
        }
        catch (Exception ex)
        {
            if (!_isClosed) StatusText = $"스캔 중 오류 발생: {ex.Message}";
        }
        finally
        {
            if (!_isClosed) IsBusy = false;
        }
    }

    public async Task AnalyzePeFileAsync(string filePath)
    {
        if (IsBusy || _isClosed) return;
        IsBusy = true;
        StatusText = $"PE 의존성 분석 중: {Path.GetFileName(filePath)}...";
        try
        {
            var result = await Task.Run(() => _peScanner.ScanFile(filePath));
            if (_isClosed) return;
            var fileName = Path.GetFileName(filePath);
            var archText = result.Is64Bit ? "64-bit (x64)" : "32-bit (x86)";

            var requiredKeySet = new HashSet<string>(result.RequiredVcKeys, StringComparer.OrdinalIgnoreCase);
            var requiredPackages = Packages
                .Where(p => requiredKeySet.Contains(p.Key))
                .ToList();

            foreach (var p in Packages)
            {
                p.IsSelected = requiredPackages.Contains(p);
            }

            var missingRequired = requiredPackages.Where(p => !p.IsSystemInstalled).ToList();

            AdvisorTitle = $"🔎 PE 의존성 진단: {fileName} [{archText}]";

            if (requiredPackages.Count == 0 && result.ExtraRuntimeHints.Count == 0)
            {
                AdvisorMessage = $"Import Table에서 {result.ImportedDlls.Count}개 DLL을 확인했으나 별도의 VC++/DirectX 런타임 종속성이 감지되지 않았습니다.";
                AdvisorActionHint = "정적 링크되었거나 순수 .NET/시스템 DLL만 사용하는 바이너리일 수 있습니다.";
                IsAdvisorWarning = false;
                IsAdvisorSuccess = true;
            }
            else
            {
                var vcSummary = requiredPackages.Count > 0
                    ? string.Join(", ", requiredPackages.Select(p => $"{p.ShortTitle} {p.ArchTag} ({(p.IsSystemInstalled ? "설치됨" : "미설치")})"))
                    : "감지된 VC++ 런타임 없음";

                var extraSummary = result.ExtraRuntimeHints.Count > 0
                    ? $"\n추가 감지: {string.Join(", ", result.ExtraRuntimeHints)}"
                    : string.Empty;

                AdvisorMessage = $"필요 VC++ 런타임: {vcSummary}{extraSummary}";

                if (missingRequired.Count > 0)
                {
                    AdvisorActionHint = $"⚠️ 누락된 {missingRequired.Count}개 런타임이 선택되었습니다. 상단 [미설치 패키지 원클릭 설치]를 누르세요.";
                    IsAdvisorWarning = true;
                    IsAdvisorSuccess = false;
                }
                else
                {
                    AdvisorActionHint = "✅ 이 파일이 요구하는 VC++ 런타임은 현재 PC에 모두 설치되어 있습니다. (손상 의심 시 행의 [복구] 사용)";
                    IsAdvisorWarning = false;
                    IsAdvisorSuccess = true;
                }
            }

            StatusText = $"PE 진단 완료: {fileName} ({archText}) — VC++ {requiredPackages.Count}개, 누락 {missingRequired.Count}개";
        }
        catch (Exception ex)
        {
            if (!_isClosed) StatusText = $"PE 파일 진단 실패: {ex.Message}";
        }
        finally
        {
            if (!_isClosed) IsBusy = false;
        }
    }
}
