using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

namespace VisualSupportTool.Services;

public class DownloaderService
{
    private static readonly HttpClient HttpClient = new(new HttpClientHandler
    {
        AllowAutoRedirect = true
    })
    {
        Timeout = TimeSpan.FromMinutes(10)
    };

    public string DefaultDownloadDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads",
        "VCRedist_Packages"
    );

    public async Task<string> DownloadPackageAsync(
        Models.VcPackageInfo package,
        string? targetDirectory = null,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default,
        bool forceRedownload = false)
    {
        if (string.IsNullOrWhiteSpace(package.DownloadUrl))
        {
            throw new InvalidOperationException($"{package.ShortTitle}은(는) 온라인 다운로드 URL이 없어 Steam 캐시 파일이 필요합니다.");
        }

        var destDir = string.IsNullOrWhiteSpace(targetDirectory) ? DefaultDownloadDirectory : targetDirectory;
        Directory.CreateDirectory(destDir);

        var destinationFile = Path.Combine(destDir, $"{package.Year}_{package.Architecture}_{package.DefaultFileName}");

        // forceRedownload가 아닐 때만 기존 유효 파일 재사용
        if (!forceRedownload && await Task.Run(() =>
            File.Exists(destinationFile) &&
            new FileInfo(destinationFile).Length > 1024 * 100 &&
            (!package.RequiresMicrosoftSignature || IsMicrosoftSigned(destinationFile)), cancellationToken))
        {
            progress?.Report(100.0);
            return destinationFile;
        }

        var partFile = destinationFile + ".part";
        try
        {
            using var response = await HttpClient.GetAsync(package.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1L;

            await using (var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var fileStream = new FileStream(partFile, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
            {
                var buffer = new byte[81920];
                long totalRead = 0;
                double lastReported = -1.0;
                int bytesRead;

                while ((bytesRead = await contentStream.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                    totalRead += bytesRead;

                    if (totalBytes > 0)
                    {
                        var percentage = (double)totalRead / totalBytes * 100.0;
                        if (percentage - lastReported >= 1.0 || totalRead == totalBytes)
                        {
                            lastReported = percentage;
                            progress?.Report(percentage);
                        }
                    }
                }
            }

            if (package.RequiresMicrosoftSignature && !IsMicrosoftSigned(partFile))
            {
                throw new CryptographicException("다운로드된 파일의 Microsoft 디지털 서명 검증에 실패했습니다.");
            }

            File.Move(partFile, destinationFile, overwrite: true);
            progress?.Report(100.0);
            return destinationFile;
        }
        catch
        {
            TryDeleteFile(partFile);
            throw;
        }
    }

    public static bool IsMicrosoftSigned(string filePath)
    {
        try
        {
#pragma warning disable SYSLIB0057 // CreateFromSignedFile is the standard Authenticode signer check on Windows
            using var signedCert = X509Certificate.CreateFromSignedFile(filePath);
            using var cert = new X509Certificate2(signedCert);
#pragma warning restore SYSLIB0057
            return cert.Subject.Contains("Microsoft", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // 임시 파일 정리 실패는 무시
        }
    }
}
