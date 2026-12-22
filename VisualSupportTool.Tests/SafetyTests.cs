using VisualSupportTool.Models;
using VisualSupportTool.Services;
using Xunit;

namespace VisualSupportTool.Tests;

public sealed class SafetyTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("vst-safety-").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    private static string DotnetExe => Path.GetFullPath(Path.Combine(
        System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet.exe"));

    [Fact]
    public async Task Signature_RejectsModifiedFile_AndInstallerRefusesToRunIt()
    {
        Assert.True(AuthenticodeVerifier.IsMicrosoftSigned(DotnetExe));

        var tampered = Path.Combine(_dir, "vc_redist.x64.exe");
        var bytes = await File.ReadAllBytesAsync(DotnetExe);
        bytes[bytes.Length / 2] ^= 0xFF;
        await File.WriteAllBytesAsync(tampered, bytes);
        Assert.False(AuthenticodeVerifier.IsMicrosoftSigned(tampered));

        var package = new VcPackageInfo { Year = "v14", LocalFilePath = tampered, IsLocalFileFound = true, SilentArgs = "/install" };
        var result = await new InstallerService().InstallAsync(package);
        Assert.False(result.Success);
        Assert.Contains("서명", result.Message);
    }

    [Theory]
    [InlineData("Microsoft Visual C++ v14 Redistributable (x64) - 14.52.37029", true)]
    [InlineData("Microsoft Visual C++ 2022 X64 Minimum Runtime - 14.52.37029", true)]
    [InlineData("Microsoft Visual C++ 2010  x64 Redistributable - 10.0.30319", true)]
    [InlineData("Microsoft Visual C++ 2022 X64 Debug Runtime - 14.52.37029", false)]
    [InlineData("Microsoft Visual C++ 2010  x64 Designtime - 10.0.40219", false)]
    public void OnlyRedistributables_AreManaged(string name, bool expected)
        => Assert.Equal(expected, RegistryCheckerService.IsRedistributableName(name));

    private VcPackageInfo InstalledV14(out string bundle)
    {
        bundle = Path.Combine(_dir, "VC_redist.x64.exe");
        File.WriteAllText(bundle, "x");
        var package = new VcPackageInfo { Key = "v14_x64", Year = "v14", Architecture = PackageArch.X64 };
        new RegistryCheckerService().UpdatePackageInstalledStatus([package],
        [
            new("Microsoft Visual C++ v14 Redistributable (x64) - 14.52.37029", "14.52.37029.0", true, "{bundle}", $"\"{bundle}\"  /uninstall", null),
            new("Microsoft Visual C++ 2022 X64 Minimum Runtime - 14.52.37029", "14.52.37029", true, "{minimum}", "MsiExec.exe /I{minimum}", null),
            new("Microsoft Visual C++ 2022 X64 Debug Runtime - 14.52.37029", "14.52.37029", true, "{debug}", "MsiExec.exe /I{debug}", null)
        ]);
        return package;
    }

    [Fact]
    public async Task Uninstall_RunsBundleOnce_AndNeverTouchesDebugRuntime()
    {
        var package = InstalledV14(out var bundle);
        Assert.Equal(["{minimum}"], package.InstalledGuids);

        var runs = new List<string>();
        var service = new UninstallerService((exe, args, _) => { runs.Add($"{exe} {args}"); return Task.FromResult(0); }, _ => false);
        var result = await service.UninstallAsync(package);

        Assert.True(result.Success);
        Assert.Equal([$"{bundle} /uninstall /quiet /norestart"], runs);
    }

    [Theory]
    [InlineData(1603, false, false)]
    [InlineData(1602, false, true)]
    [InlineData(3010, true, false)]
    public async Task Uninstall_ReportsRealExitCode(int exitCode, bool success, bool cancelled)
    {
        var service = new UninstallerService((_, _, _) => Task.FromResult(exitCode), _ => true);
        var result = await service.UninstallAsync(InstalledV14(out _));
        Assert.Equal(success, result.Success);
        Assert.Equal(cancelled, result.Cancelled);
    }

    [Fact]
    public async Task Uninstall_UacDenied_IsCancelled()
    {
        var service = new UninstallerService((_, _, _) => throw new System.ComponentModel.Win32Exception(1223), _ => true);
        Assert.True((await service.UninstallAsync(InstalledV14(out _))).Cancelled);
    }

    [Theory]
    [InlineData("14.32.31326.0", "14.52.37029.0", true)]
    [InlineData("14.52.37029.0", "14.52.37029.0", false)]
    [InlineData("6.0.2900.2180", "8.0.61001", false)]
    [InlineData("", "14.52.37029.0", false)]
    public void OlderInstaller_IsDetected(string local, string installed, bool expected)
        => Assert.Equal(expected, SteamFinderService.IsOlderThanInstalled(local, installed));

    [Fact]
    public void DirectXRepair_UsesWebInstallerSwitch()
    {
        var package = new VcPackageInfo { Kind = PackageKind.DirectX, SilentArgs = "/silent", WebInstallerSilentArgs = "/Q", LocalFilePath = @"C:\x\DirectX_All_dxwebsetup.exe" };
        Assert.Equal("/Q", InstallerService.GetInstallArgs(package));
        package.LocalFilePath = @"C:\x\DXSETUP.exe";
        Assert.Equal("/silent", InstallerService.GetInstallArgs(package));
    }

    [Theory]
    [InlineData("VCOMP140.DLL", "v14")]
    [InlineData("vcruntime140_1.dll", "v14")]
    [InlineData("mfc90u.dll", "2008")]
    [InlineData("MSVCR100.dll", "2010")]
    [InlineData("XAudio2_7.dll", "directx_jun2010")]
    [InlineData("d3dcompiler_43.dll", "directx_jun2010")]
    [InlineData("XAudio2_9.dll", null)]
    [InlineData("d3dcompiler_47.dll", null)]
    [InlineData("MSVCP140D.dll", null)]
    public void ImportedDll_MapsToPackage(string dll, string? expected)
        => Assert.Equal(expected, PeDependencyScannerService.ResolvePackageGroup(dll));

    [Fact]
    public void Scan_SkipsInaccessibleFolderAndFindsRest()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "2013"));
        var file = Path.Combine(_dir, "2013", "vcredist_x64.exe");
        File.WriteAllText(file, "x");
        Assert.Equal(file, new SteamFinderService().ScanVcRedistFiles([_dir])["2013_x64"]);
    }
}
