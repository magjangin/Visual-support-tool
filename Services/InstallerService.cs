using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace VisualSupportTool.Services;

public class InstallerService
{
    public record InstallResult(bool Success, int ExitCode, string Message);

    public Task<InstallResult> InstallAsync(Models.VcPackageInfo package, CancellationToken cancellationToken = default)
    {
        return RunInstallerAsync(package, GetInstallArgs(package), "설치", cancellationToken);
    }

    public static string GetInstallArgs(Models.VcPackageInfo package)
        => !string.IsNullOrWhiteSpace(package.WebInstallerSilentArgs) &&
           Path.GetFileName(package.LocalFilePath ?? string.Empty).Contains("dxwebsetup", StringComparison.OrdinalIgnoreCase)
            ? package.WebInstallerSilentArgs
            : package.SilentArgs;

    public Task<InstallResult> RepairAsync(Models.VcPackageInfo package, CancellationToken cancellationToken = default)
    {
        string repairArgs = package.Year switch
        {
            "v14" or "2015-2022" or "2013" or "2012" => "/repair /quiet /norestart",
            "2010" => "/repair /q /norestart",
            _ => GetInstallArgs(package) // 복구 스위치가 없는 구형·DirectX는 다시 설치
        };
        return RunInstallerAsync(package, repairArgs, "복구", cancellationToken);
    }

    private async Task<InstallResult> RunInstallerAsync(
        Models.VcPackageInfo package,
        string arguments,
        string actionLabel,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(package.LocalFilePath) || !File.Exists(package.LocalFilePath))
        {
            return new InstallResult(false, -1, $"{actionLabel}할 로컬 파일이 없습니다. 먼저 다운로드하거나 파일을 확인해주세요.");
        }

        // Steam 캐시·다운로드 폴더의 파일을 관리자 권한으로 실행하므로, 실행 직전에 서명을 확인한다.
        if (package.RequiresMicrosoftSignature &&
            !await Task.Run(() => AuthenticodeVerifier.IsMicrosoftSigned(package.LocalFilePath), cancellationToken))
        {
            return new InstallResult(false, -1, $"Microsoft 서명을 확인할 수 없는 파일이라 {actionLabel}하지 않았습니다. 다시 다운로드해 주세요.");
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = package.LocalFilePath,
                Arguments = arguments,
                UseShellExecute = true,
                Verb = "runas" // UAC 관리자 권한 요청
            };

            using var process = Process.Start(startInfo);
            if (process == null)
            {
                return new InstallResult(false, -1, "프로세스를 시작할 수 없습니다.");
            }

            await process.WaitForExitAsync(cancellationToken);

            int exitCode = process.ExitCode;

            // 표준 성공 및 허용 가능한 종료 코드
            // 0: 성공
            // 3010: 성공 (재부팅 필요)
            // 1638: 이미 동일하거나 상위 버전 설치됨
            // 5100: 컴퓨터가 운영 체제 요구 사항을 충족하지 않음 또는 이미 설치됨
            if (exitCode == 0)
            {
                return new InstallResult(true, exitCode, $"{actionLabel} 완료 (성공)");
            }
            else if (exitCode is 3010 or 1641)
            {
                return new InstallResult(true, exitCode, $"{actionLabel} 완료 (시스템 재부팅 필요)");
            }
            else if (exitCode == 1638)
            {
                return new InstallResult(true, exitCode, "이미 최신 버전이 설치되어 있습니다.");
            }
            else if (exitCode == 1602)
            {
                return new InstallResult(false, exitCode, $"사용자에 의해 {actionLabel}이(가) 취소되었습니다.");
            }
            else if (exitCode == 5100)
            {
                return new InstallResult(false, exitCode, "이미 더 새 버전이 있거나 이 Windows에서 지원하지 않는 패키지입니다. (5100)");
            }
            else
            {
                return new InstallResult(false, exitCode, $"{actionLabel} 종료 코드: {exitCode}");
            }
        }
        catch (OperationCanceledException)
        {
            return new InstallResult(false, -1, $"{actionLabel} 대기 작업이 취소되었습니다.");
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // 사용자가 UAC 창에서 '아니오'를 누름
            return new InstallResult(false, 1223, "UAC 관리자 권한 승인이 거부되었습니다.");
        }
        catch (Exception ex)
        {
            return new InstallResult(false, -1, $"오류 발생: {ex.Message}");
        }
    }
}
