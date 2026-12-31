using System;
using System.Collections.ObjectModel;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VisualSupportTool.Models;
using VisualSupportTool.Services;

namespace VisualSupportTool.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly SteamFinderService _steamFinder = new();
    private readonly RegistryCheckerService _registryChecker = new();
    private readonly DownloaderService _downloader = new();
    private readonly InstallerService _installer = new();
    private readonly UninstallerService _uninstaller = new();
    private readonly SystemAdvisorService _systemAdvisor = new();
    private readonly PeDependencyScannerService _peScanner = new();
    private CancellationTokenSource? _operationCts;
    private volatile bool _isClosed;
    private SystemAdvisorService.SystemInfoResult? _cachedSystemInfo;

    [ObservableProperty]
    private string _steamPath = @"H:\steam\steamapps\common\Steamworks Shared\_CommonRedist\vcredist";

    [ObservableProperty]
    private string _downloadPath = string.Empty;

    [ObservableProperty]
    private string _statusText = "준비 완료";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private double _overallProgress;

    [ObservableProperty]
    private string _detectedSteamLocations = string.Empty;

    [ObservableProperty]
    private int _installedCount;

    [ObservableProperty]
    private int _missingCount;

    [ObservableProperty]
    private int _readyFilesCount;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private bool _hasMissingInstalls;

    [ObservableProperty]
    private string _osDescription = string.Empty;

    [ObservableProperty]
    private string _advisorTitle = string.Empty;

    [ObservableProperty]
    private string _advisorMessage = string.Empty;

    [ObservableProperty]
    private string _advisorActionHint = string.Empty;

    [ObservableProperty]
    private string _advisorLevel = "Info";

    [ObservableProperty]
    private bool _isAdvisorWarning;

    [ObservableProperty]
    private bool _isAdvisorSuccess;

    public ObservableCollection<VcPackageInfo> Packages { get; } = [];

    public MainViewModel()
    {
        DownloadPath = _downloader.DefaultDownloadDirectory;
        InitializePackages();
        InitialScan();
    }

    private void UpdateCounts()
    {
        int total = Packages.Count;
        int installed = 0;
        int ready = 0;

        foreach (var p in Packages)
        {
            if (p.IsSystemInstalled) installed++;
            if (p.IsLocalFileFound) ready++;
        }

        TotalCount = total;
        InstalledCount = installed;
        MissingCount = total - installed;
        ReadyFilesCount = ready;
        HasMissingInstalls = MissingCount > 0;
        UpdateAdvisor();
    }

    private void UpdateAdvisor()
    {
        try
        {
            _cachedSystemInfo ??= _systemAdvisor.GetSystemInfo();
            OsDescription = _cachedSystemInfo.FullOsSummary;

            var rec = _systemAdvisor.GenerateRecommendation(_cachedSystemInfo, Packages);
            AdvisorTitle = rec.Title;
            AdvisorMessage = rec.MainMessage;
            AdvisorActionHint = rec.ActionHint;
            AdvisorLevel = rec.Level;
            IsAdvisorWarning = rec.Level == "Warning";
            IsAdvisorSuccess = rec.Level == "Success";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[UpdateAdvisor] {ex.Message}");
        }
    }

    [RelayCommand]
    public void SelectAll()
    {
        foreach (var p in Packages) p.IsSelected = true;
    }

    [RelayCommand]
    public void DeselectAll()
    {
        foreach (var p in Packages) p.IsSelected = false;
    }

    [RelayCommand]
    public void SelectMissingOnly()
    {
        foreach (var p in Packages) p.IsSelected = !p.IsSystemInstalled;
    }

    [RelayCommand]
    public void CancelOperation()
    {
        try
        {
            _operationCts?.Cancel();
            StatusText = "작업 취소를 요청했습니다...";
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Shutdown()
    {
        _isClosed = true;
        CancelOperation();
    }

    private CancellationTokenSource BeginOperation()
    {
        var cts = new CancellationTokenSource();
        _operationCts = cts;
        IsBusy = true;
        return cts;
    }

    private void EndOperation(CancellationTokenSource cts)
    {
        if (ReferenceEquals(_operationCts, cts))
        {
            _operationCts = null;
        }
        cts.Dispose();
        if (!_isClosed)
        {
            IsBusy = false;
        }
    }

    private void InitialScan()
    {
        _ = ScanAllAsync();
    }
}
