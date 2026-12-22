using System;
using System.Collections.Generic;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VisualSupportTool.Models;

public enum PackageArch
{
    X86,
    X64,
    All
}

public enum PackageKind
{
    VcRedist,
    DirectX,
    OpenAl
}

public partial class VcPackageInfo : ObservableObject
{
    public string Key { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string ShortTitle { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public PackageArch Architecture { get; set; }
    public PackageKind Kind { get; set; } = PackageKind.VcRedist;
    public bool RequiresMicrosoftSignature { get; set; } = true;
    public string DownloadUrl { get; set; } = string.Empty;
    public string DefaultFileName { get; set; } = string.Empty;
    public string SilentArgs { get; set; } = string.Empty;
    public string? WebInstallerSilentArgs { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FileSourceDisplay))]
    [NotifyPropertyChangedFor(nameof(FileNameOnly))]
    [NotifyPropertyChangedFor(nameof(IsFromSteam))]
    private string? _localFilePath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FileSourceDisplay))]
    private bool _isLocalFileFound;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMissingInstall))]
    private bool _isSystemInstalled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FileSourceDisplay))]
    private string _localFileVersion = string.Empty;

    [ObservableProperty]
    private string _installedVersion = string.Empty;

    [ObservableProperty]
    private bool _isSelected; // 체크 항목을 쓰는 버튼이 "일괄 제거"뿐이라 처음에는 비워 둔다

    [ObservableProperty]
    private bool _isProcessing;

    [ObservableProperty]
    private double _downloadProgress;

    [ObservableProperty]
    private string _statusMessage = "확인 대기 중";

    public bool IsX64 => Architecture == PackageArch.X64;
    public string ArchTag => Architecture switch
    {
        PackageArch.X64 => "x64",
        PackageArch.X86 => "x86",
        _ => "x86/x64"
    };

    public bool IsMissingInstall => !IsSystemInstalled;

    public List<string> UninstallCommands { get; set; } = [];
    public List<string> InstalledGuids { get; set; } = [];

    public bool IsFromSteam => !string.IsNullOrEmpty(LocalFilePath) &&
        LocalFilePath.Contains("Steamworks Shared", StringComparison.OrdinalIgnoreCase);

    public string FileNameOnly => string.IsNullOrEmpty(LocalFilePath)
        ? DefaultFileName
        : Path.GetFileName(LocalFilePath);

    public string FileSourceDisplay
    {
        get
        {
            if (!IsLocalFileFound || string.IsNullOrEmpty(LocalFilePath))
                return string.IsNullOrWhiteSpace(DownloadUrl)
                    ? "파일 없음 (Steam 캐시 필요)"
                    : "파일 없음 (다운로드 필요)";
            var verSuffix = string.IsNullOrWhiteSpace(LocalFileVersion) ? "" : $" v{LocalFileVersion}";
            return IsFromSteam
                ? $"Steam 캐시 보유 ({FileNameOnly}{verSuffix})"
                : $"다운로드 파일 보유 ({FileNameOnly}{verSuffix})";
        }
    }
}
