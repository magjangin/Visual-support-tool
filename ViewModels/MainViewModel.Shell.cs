using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using VisualSupportTool.Models;

namespace VisualSupportTool.ViewModels;

public partial class MainViewModel
{
    [RelayCommand]
    public void OpenFileLocation(VcPackageInfo? package)
    {
        if (package != null && !string.IsNullOrEmpty(package.LocalFilePath) && File.Exists(package.LocalFilePath))
        {
            TryStartShell("explorer.exe", $"/select,\"{package.LocalFilePath}\"");
            return;
        }

        OpenDownloadFolder();
    }

    [RelayCommand]
    public void OpenSteamFolder()
    {
        if (Directory.Exists(SteamPath))
        {
            TryStartShell(SteamPath);
            return;
        }

        var detected = _steamFinder.FindCommonRedistPaths(SteamPath).FirstOrDefault(Directory.Exists);
        if (!string.IsNullOrEmpty(detected))
        {
            TryStartShell(detected);
            return;
        }

        StatusText = "열 수 있는 Steam vcredist 폴더를 찾지 못했습니다.";
    }

    [RelayCommand]
    public void OpenDownloadFolder()
    {
        try
        {
            Directory.CreateDirectory(DownloadPath);
            TryStartShell(DownloadPath);
        }
        catch (Exception ex)
        {
            StatusText = $"다운로드 폴더를 열 수 없습니다: {ex.Message}";
        }
    }

    private void TryStartShell(string fileName, string? arguments = null)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                UseShellExecute = true
            };
            if (!string.IsNullOrEmpty(arguments))
            {
                startInfo.Arguments = arguments;
            }

            using var _ = Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            StatusText = $"폴더 열기 실패: {ex.Message}";
        }
    }
}
