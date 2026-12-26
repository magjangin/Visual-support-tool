using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using VisualSupportTool.Models;

namespace VisualSupportTool.Services;

public partial class UninstallerService
{
    /// <param name="Cancelled">사용자가 취소했거나 UAC를 거부함. 이어지는 단계(재설치)를 멈춰야 한다.</param>
    public record UninstallResult(bool Success, string Message, bool Cancelled = false);

    [GeneratedRegex(@"^""?([^""]+\.exe)""?\s*(.*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExeCommandRegex();

    private readonly Func<string, string, CancellationToken, Task<int>> _run;
    private readonly Func<string, bool> _isProductRegistered;

    public UninstallerService() : this(RunProcessAsync, IsProductRegistered) { }

    /// <summary>테스트에서 실제 제거 프로그램을 띄우지 않도록 실행·조회를 바꿔 끼운다.</summary>
    public UninstallerService(Func<string, string, CancellationToken, Task<int>> run, Func<string, bool> isProductRegistered)
    {
        _run = run;
        _isProductRegistered = isProductRegistered;
    }

    /// <summary>제거 명령이 번들(exe)이면 그 실행 파일 경로, msiexec이면 null.</summary>
    public static string? GetBundleExePath(string? command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        var match = ExeCommandRegex().Match(command);
        if (!match.Success) return null;
        var path = match.Groups[1].Value;
        return Path.GetFileName(path).Equals("msiexec.exe", StringComparison.OrdinalIgnoreCase) ? null : path;
    }

    public async Task<UninstallResult> UninstallAsync(VcPackageInfo package, CancellationToken cancellationToken = default)
    {
        const string bundleArgs = "/uninstall /quiet /norestart";
        var bundles = package.UninstallCommands.Select(GetBundleExePath).OfType<string>().ToList();
        var productCodes = package.InstalledGuids.ToList();
        var succeeded = 0;
        var rebootNeeded = false;
        int? failedCode = null;

        try
        {
            // 1. 레지스트리에 등록된 번들 제거 프로그램. 로컬 설치 파일은 버전이 다르면 아무것도 지우지 않고
            //    성공(0)으로 끝나므로, 설치된 것과 같은 Package Cache 쪽을 먼저 쓴다.
            var existing = bundles.Where(File.Exists).ToList();
            if (existing.Count == 0 && bundles.Count > 0 && package.IsLocalFileFound &&
                File.Exists(package.LocalFilePath) && AuthenticodeVerifier.IsMicrosoftSigned(package.LocalFilePath!))
            {
                existing.Add(package.LocalFilePath!);
            }

            foreach (var exe in existing)
            {
                var code = await _run(exe, bundleArgs, cancellationToken);
                if (Classify(code) is { } stop) return stop;
            }

            // 2. 번들이 함께 지운 구성 요소는 건너뛰어 불필요한 UAC 창을 띄우지 않는다.
            foreach (var code in productCodes.Where(_isProductRegistered).ToList())
            {
                var exitCode = await _run("msiexec.exe", $"/X{code} /qn /norestart", cancellationToken);
                if (Classify(exitCode) is { } stop) return stop;
            }

            if (failedCode is { } failed) return new UninstallResult(false, $"제거 실패 (종료 코드: {failed})");
            if (succeeded == 0) return new UninstallResult(false, "제거 명령 또는 설치 레지스트리 정보를 찾을 수 없습니다.");
            return new UninstallResult(true, rebootNeeded ? "제거 완료 (시스템 재부팅 필요)" : "제거 완료");
        }
        catch (OperationCanceledException)
        {
            return new UninstallResult(false, "제거 대기 작업이 취소되었습니다.", Cancelled: true);
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return new UninstallResult(false, "UAC 관리자 권한 승인이 거부되었습니다.", Cancelled: true);
        }
        catch (Exception ex)
        {
            return new UninstallResult(false, $"제거 오류: {ex.Message}");
        }

        UninstallResult? Classify(int exitCode)
        {
            switch (exitCode)
            {
                case 1602:
                    return new UninstallResult(false, "사용자에 의해 제거가 취소되었습니다.", Cancelled: true);
                case 0 or 1605 or 1614: // 1605/1614: 이미 제거된 제품
                    succeeded++;
                    return null;
                case 3010 or 1641:
                    succeeded++;
                    rebootNeeded = true;
                    return null;
                default:
                    failedCode = exitCode;
                    return null;
            }
        }
    }

    private static bool IsProductRegistered(string productCode)
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var key = root.OpenSubKey($@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{productCode}");
                if (key is not null) return true;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
                return true; // 확인할 수 없으면 제거를 시도한다.
            }
        }
        return false;
    }

    private static async Task<int> RunProcessAsync(string fileName, string arguments, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = true,
            Verb = "runas"
        };

        using var process = Process.Start(startInfo);
        if (process == null) return -1;

        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode;
    }
}
