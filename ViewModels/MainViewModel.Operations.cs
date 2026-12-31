using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VisualSupportTool.Models;

namespace VisualSupportTool.ViewModels;

public partial class MainViewModel
{
    [RelayCommand]
    public async Task DownloadSingleAsync(VcPackageInfo package)
    {
        if (package == null || IsBusy) return;

        using var cts = BeginOperation();
        package.IsProcessing = true;
        package.StatusMessage = "다운로드 중...";
        StatusText = $"{package.ShortTitle} {package.ArchTag} 다운로드 중...";

        try
        {
            var lastPct = -1;
            var lastTick = 0L;
            var progress = new Progress<double>(p =>
            {
                if (_isClosed) return;
                var pct = (int)p;
                var now = Environment.TickCount64;
                if (p < 100.0 && pct == lastPct && now - lastTick < 50) return;
                lastPct = pct;
                lastTick = now;
                package.DownloadProgress = p;
            });
            // 개별 다운로드 버튼 클릭 시 구버전 캐시 고착을 막기 위해 최신 빌드를 강제 다시 받음
            var savedPath = await _downloader.DownloadPackageAsync(package, DownloadPath, progress, cts.Token, forceRedownload: true);
            if (_isClosed) return;
            var version = await Task.Run(() => Services.SteamFinderService.TryReadFileVersion(savedPath)?.ToString() ?? string.Empty);
            if (_isClosed) return;
            package.LocalFilePath = savedPath;
            package.LocalFileVersion = version;
            package.IsLocalFileFound = true;
            package.StatusMessage = "최신 다운로드 완료";
            StatusText = $"{package.ShortTitle} {package.ArchTag} 최신 다운로드 완료";
            UpdateCounts();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            if (!_isClosed)
            {
                package.StatusMessage = "다운로드 취소됨";
                StatusText = "다운로드가 취소되었습니다.";
            }
        }
        catch (Exception ex)
        {
            if (!_isClosed)
            {
                package.StatusMessage = $"다운로드 실패: {ErrorText.Of(ex)}";
                StatusText = $"다운로드 오류: {ErrorText.Of(ex)}";
            }
        }
        finally
        {
            if (!_isClosed) package.IsProcessing = false;
            EndOperation(cts);
        }
    }

    [RelayCommand]
    public async Task DownloadAllMissingFilesAsync()
    {
        if (IsBusy) return;

        var targets = Packages.Where(p => !p.IsLocalFileFound && !string.IsNullOrWhiteSpace(p.DownloadUrl)).ToList();
        if (targets.Count == 0)
        {
            StatusText = "모든 패키지 파일이 이미 로컬에 준비되어 있습니다.";
            return;
        }

        using var cts = BeginOperation();
        int completed = 0;
        int succeeded = 0;
        int finished = 0;

        try
        {
            foreach (var pkg in targets)
            {
                pkg.IsProcessing = true;
                pkg.StatusMessage = "대기 중...";
            }

            StatusText = $"총 {targets.Count}개 패키지 병렬 다운로드 중 (최대 3개 동시)...";
            using var gate = new SemaphoreSlim(3, 3);
            var downloadPath = DownloadPath;

            var tasks = targets.Select(async pkg =>
            {
                await gate.WaitAsync(cts.Token);
                try
                {
                    cts.Token.ThrowIfCancellationRequested();
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (_isClosed) return;
                        pkg.StatusMessage = "다운로드 중...";
                    });

                    var lastPct = -1;
                    var lastTick = 0L;
                    var progress = new Progress<double>(p =>
                    {
                        if (_isClosed) return;
                        var pct = (int)p;
                        var now = Environment.TickCount64;
                        if (p < 100.0 && pct == lastPct && now - lastTick < 50) return;
                        lastPct = pct;
                        lastTick = now;
                        pkg.DownloadProgress = p;
                    });
                    var saved = await _downloader.DownloadPackageAsync(pkg, downloadPath, progress, cts.Token);
                    var version = await Task.Run(() => Services.SteamFinderService.TryReadFileVersion(saved)?.ToString() ?? string.Empty);

                    Dispatcher.UIThread.Post(() =>
                    {
                        if (_isClosed) return;
                        pkg.LocalFilePath = saved;
                        pkg.LocalFileVersion = version;
                        pkg.IsLocalFileFound = true;
                        pkg.StatusMessage = "다운로드 완료";
                    });
                    Interlocked.Increment(ref succeeded);
                }
                catch (OperationCanceledException) when (cts.IsCancellationRequested)
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (!_isClosed) pkg.StatusMessage = "취소됨";
                    });
                    throw;
                }
                catch (Exception ex)
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (!_isClosed) pkg.StatusMessage = $"다운로드 실패: {ErrorText.Of(ex)}";
                    });
                }
                finally
                {
                    gate.Release();
                    var done = Interlocked.Increment(ref completed);
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (_isClosed) return;
                        pkg.IsProcessing = false;
                        OverallProgress = (double)done / targets.Count * 100.0;
                        if (Volatile.Read(ref finished) == 0 && done < targets.Count)
                        {
                            StatusText = $"[{done}/{targets.Count}] 다운로드 진행 중...";
                        }
                    });
                }
            });

            await Task.WhenAll(tasks);

            Volatile.Write(ref finished, 1);
            if (_isClosed) return;
            UpdateCounts();
            StatusText = $"총 {targets.Count}개 중 {succeeded}개 다운로드 완료되었습니다.";
        }
        catch (OperationCanceledException)
        {
            Volatile.Write(ref finished, 1);
            if (_isClosed) return;
            foreach (var pkg in targets.Where(p => p.IsProcessing))
            {
                pkg.IsProcessing = false;
                pkg.StatusMessage = "취소됨";
            }
            UpdateCounts();
            StatusText = $"다운로드가 취소되었습니다. ({completed}/{targets.Count})";
        }
        finally
        {
            Volatile.Write(ref finished, 1);
            EndOperation(cts);
        }
    }

    [RelayCommand]
    public async Task InstallSingleAsync(VcPackageInfo package)
    {
        if (package == null || IsBusy) return;

        if (!package.IsLocalFileFound)
        {
            await DownloadSingleAsync(package);
            if (!package.IsLocalFileFound) return;
        }

        using var cts = BeginOperation();
        package.IsProcessing = true;
        package.StatusMessage = "설치 실행 중...";
        StatusText = $"{package.ShortTitle} {package.ArchTag} 설치 중...";

        try
        {
            var result = await _installer.InstallAsync(package, cts.Token);
            package.StatusMessage = result.Message;
            StatusText = $"{package.ShortTitle} {package.ArchTag}: {result.Message}";
            await RefreshInstalledStatusAsync([package]);
            UpdateCounts();
        }
        catch (Exception ex)
        {
            package.StatusMessage = $"설치 오류: {ex.Message}";
            StatusText = $"설치 실패: {ex.Message}";
        }
        finally
        {
            package.IsProcessing = false;
            EndOperation(cts);
        }
    }

    [RelayCommand]
    public async Task RepairSingleAsync(VcPackageInfo package)
    {
        if (package == null || IsBusy) return;

        // 설치된 것보다 오래된 파일로는 복구할 수 없다(번들이 1638로 거절).
        if (!package.IsLocalFileFound || IsLocalInstallerOutdated(package))
        {
            await DownloadSingleAsync(package);
            if (!package.IsLocalFileFound) return;
        }

        using var cts = BeginOperation();
        package.IsProcessing = true;
        package.StatusMessage = "복구 실행 중...";
        StatusText = $"{package.ShortTitle} {package.ArchTag} 복구 중...";

        try
        {
            var result = await _installer.RepairAsync(package, cts.Token);
            package.StatusMessage = result.Message;
            StatusText = $"{package.ShortTitle} {package.ArchTag}: {result.Message}";
            await RefreshInstalledStatusAsync([package]);
            UpdateCounts();
        }
        catch (Exception ex)
        {
            package.StatusMessage = $"복구 오류: {ex.Message}";
            StatusText = $"복구 실패: {ex.Message}";
        }
        finally
        {
            package.IsProcessing = false;
            EndOperation(cts);
        }
    }

    [RelayCommand]
    public async Task InstallMissingAsync()
    {
        if (IsBusy) return;

        var targets = Packages.Where(p => !p.IsSystemInstalled).ToList();
        if (targets.Count == 0)
        {
            StatusText = "현재 시스템에 모든 Visual C++ 런타임이 이미 설치되어 있습니다!";
            return;
        }

        using var cts = BeginOperation();
        int index = 0;
        int failures = 0;

        try
        {
            foreach (var pkg in targets)
            {
                cts.Token.ThrowIfCancellationRequested();
                index++;
                StatusText = $"[{index}/{targets.Count}] {pkg.ShortTitle} {pkg.ArchTag} 준비 및 설치 중...";
                pkg.IsProcessing = true;

                if (!pkg.IsLocalFileFound)
                {
                    pkg.StatusMessage = "자동 다운로드 중...";
                    try
                    {
                        var saved = await _downloader.DownloadPackageAsync(pkg, DownloadPath, null, cts.Token);
                        pkg.LocalFilePath = saved;
                        pkg.LocalFileVersion = Services.SteamFinderService.TryReadFileVersion(saved)?.ToString() ?? string.Empty;
                        pkg.IsLocalFileFound = true;
                    }
                    catch (OperationCanceledException) when (cts.IsCancellationRequested)
                    {
                        pkg.StatusMessage = "취소됨";
                        pkg.IsProcessing = false;
                        throw;
                    }
                    catch (Exception ex)
                    {
                        pkg.StatusMessage = $"다운로드 실패: {ErrorText.Of(ex)}";
                        pkg.IsProcessing = false;
                        failures++;
                        OverallProgress = (double)index / targets.Count * 100.0;
                        continue;
                    }
                }

                try
                {
                    pkg.StatusMessage = "설치 중...";
                    var result = await _installer.InstallAsync(pkg, cts.Token);
                    pkg.StatusMessage = result.Message;
                    if (!result.Success) failures++;
                }
                catch (OperationCanceledException)
                {
                    pkg.StatusMessage = "취소됨";
                    throw;
                }
                catch (Exception ex)
                {
                    pkg.StatusMessage = $"설치 실패: {ex.Message}";
                    failures++;
                }
                finally
                {
                    pkg.IsProcessing = false;
                    OverallProgress = (double)index / targets.Count * 100.0;
                }
            }

            await RefreshInstalledStatusAsync(Packages);
            UpdateCounts();
            StatusText = failures == 0
                ? $"미설치 패키지 {targets.Count}개를 모두 설치했습니다."
                : $"일괄 설치를 마쳤습니다. {targets.Count}개 중 {failures}개는 설치하지 못했습니다(각 행의 상태 확인).";
        }
        catch (OperationCanceledException)
        {
            await RefreshInstalledStatusAsync(Packages);
            UpdateCounts();
            StatusText = "일괄 설치 작업이 취소되었습니다.";
        }
        finally
        {
            EndOperation(cts);
        }
    }

    [RelayCommand]
    public async Task UninstallSingleAsync(VcPackageInfo package)
    {
        if (package == null || IsBusy) return;

        using var cts = BeginOperation();
        package.IsProcessing = true;
        package.StatusMessage = "제거 실행 중 (UAC 권한 요청)...";
        StatusText = $"{package.ShortTitle} {package.ArchTag} 제거 중...";

        try
        {
            var result = await _uninstaller.UninstallAsync(package, cts.Token);
            package.StatusMessage = result.Message;
            StatusText = $"{package.ShortTitle} {package.ArchTag}: {result.Message}";
            await RefreshInstalledStatusAsync(Packages);
            UpdateCounts();
        }
        catch (OperationCanceledException)
        {
            package.StatusMessage = "취소됨";
            StatusText = "제거 작업이 취소되었습니다.";
        }
        catch (Exception ex)
        {
            package.StatusMessage = $"제거 실패: {ex.Message}";
            StatusText = $"제거 실패: {ex.Message}";
        }
        finally
        {
            package.IsProcessing = false;
            EndOperation(cts);
        }
    }

    [RelayCommand]
    public async Task CleanReinstallSingleAsync(VcPackageInfo package)
    {
        if (package == null || IsBusy) return;

        using var cts = BeginOperation();
        package.IsProcessing = true;
        StatusText = $"{package.ShortTitle} {package.ArchTag} 클린 재설치 중 (제거 후 재설치)...";

        try
        {
            // 1단계: 설치 파일부터 준비한다. 먼저 지우면 다운로드가 실패했을 때 런타임이 없는 상태로 남고,
            //        설치된 것보다 오래된 파일을 쓰면 이전 버전으로 내려간다.
            if (!package.IsLocalFileFound || IsLocalInstallerOutdated(package))
            {
                package.StatusMessage = "설치 파일 다운로드 중...";
                var saved = await _downloader.DownloadPackageAsync(package, DownloadPath, null, cts.Token, forceRedownload: true);
                package.LocalFilePath = saved;
                package.LocalFileVersion = Services.SteamFinderService.TryReadFileVersion(saved)?.ToString() ?? string.Empty;
                package.IsLocalFileFound = true;
            }

            // 2단계: 제거. 취소·UAC 거부면 여기서 멈추고, 지울 정보가 없거나 실패한 경우는 덮어 설치한다.
            package.StatusMessage = "기존 버전 제거 중...";
            var removed = await _uninstaller.UninstallAsync(package, cts.Token);
            await RefreshInstalledStatusAsync(Packages);
            UpdateCounts();
            if (removed.Cancelled)
            {
                package.StatusMessage = removed.Message;
                StatusText = $"{package.ShortTitle} {package.ArchTag}: {removed.Message}";
                return;
            }

            // 3단계: 설치
            package.StatusMessage = "재설치 실행 중...";
            var installResult = await _installer.InstallAsync(package, cts.Token);
            package.StatusMessage = $"클린 재설치: {installResult.Message}";
            StatusText = $"{package.ShortTitle} {package.ArchTag}: {installResult.Message}";

            await RefreshInstalledStatusAsync(Packages);
            UpdateCounts();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            package.StatusMessage = "취소됨";
            StatusText = "클린 재설치 작업이 취소되었습니다.";
        }
        catch (Exception ex)
        {
            package.StatusMessage = $"클린 재설치 오류: {ErrorText.Of(ex)}";
            StatusText = $"클린 재설치 실패: {ErrorText.Of(ex)}";
        }
        finally
        {
            package.IsProcessing = false;
            EndOperation(cts);
        }
    }

    private async Task RefreshInstalledStatusAsync(IEnumerable<VcPackageInfo> targets)
    {
        if (_isClosed) return;
        var installedList = await Task.Run(() => _registryChecker.GetInstalledVcList());
        if (_isClosed) return;
        _registryChecker.UpdatePackageInstalledStatus(targets, installedList);
    }

    private static bool IsLocalInstallerOutdated(VcPackageInfo package)
        => !string.IsNullOrWhiteSpace(package.DownloadUrl) &&
           Services.SteamFinderService.IsOlderThanInstalled(package.LocalFileVersion, package.InstalledVersion);

    [RelayCommand]
    public async Task UninstallSelectedAsync()
    {
        if (IsBusy) return;

        var targets = Packages.Where(p => p.IsSelected && p.IsSystemInstalled).ToList();
        if (targets.Count == 0)
        {
            StatusText = "제거할 선택된 설치 패키지가 없습니다.";
            return;
        }

        using var cts = BeginOperation();
        int completed = 0;
        int failures = 0;

        try
        {
            foreach (var pkg in targets)
            {
                cts.Token.ThrowIfCancellationRequested();
                completed++;
                StatusText = $"[{completed}/{targets.Count}] {pkg.ShortTitle} {pkg.ArchTag} 제거 중...";
                pkg.IsProcessing = true;
                pkg.StatusMessage = "제거 중...";

                try
                {
                    var result = await _uninstaller.UninstallAsync(pkg, cts.Token);
                    pkg.StatusMessage = result.Message;
                    if (!result.Success) failures++;
                }
                catch (OperationCanceledException)
                {
                    pkg.StatusMessage = "취소됨";
                    throw;
                }
                catch (Exception ex)
                {
                    pkg.StatusMessage = $"제거 실패: {ex.Message}";
                    failures++;
                }
                finally
                {
                    pkg.IsProcessing = false;
                    OverallProgress = (double)completed / targets.Count * 100.0;
                }
            }

            await RefreshInstalledStatusAsync(Packages);
            UpdateCounts();
            StatusText = failures == 0
                ? $"선택한 {targets.Count}개 패키지를 제거했습니다."
                : $"선택한 {targets.Count}개 중 {failures}개는 제거하지 못했습니다(각 행의 상태 확인).";
        }
        catch (OperationCanceledException)
        {
            await RefreshInstalledStatusAsync(Packages);
            UpdateCounts();
            StatusText = "일괄 제거 작업이 취소되었습니다.";
        }
        finally
        {
            EndOperation(cts);
        }
    }
}
