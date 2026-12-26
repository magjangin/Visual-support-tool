using VisualSupportTool.Models;
using VisualSupportTool.Services;
using Xunit;

namespace VisualSupportTool.Tests;

public sealed class FutureProofRuntimeTests
{
    [Theory]
    [InlineData("2022", "VC_redist.x64.exe", "v14")]
    [InlineData("2026", "VC_redist.x64.exe", "v14")]
    [InlineData("2027", "vc_redist.x86.exe", "v14")]
    [InlineData("v14", "vc_redist.x64.exe", "v14")]
    [InlineData("Downloads", "v14_X64_vc_redist.x64.exe", "v14")]
    [InlineData("Downloads", "vc_redist.x64.exe", "v14")]
    [InlineData("2013", "vcredist_x64.exe", "2013")]
    [InlineData("2010", "vcredist_x86.exe", "2010")]
    [InlineData("2005", "vcredist_x64.exe", "2005")]
    public void ResolveVcVersionGroup_HandlesV14AndFutureYears(string parentDir, string fileName, string expected)
    {
        Assert.Equal(expected, SteamFinderService.ResolveVcVersionGroup(parentDir, fileName));
    }

    [Theory]
    [InlineData("Microsoft Visual C++ v14 Redistributable (x64) - 14.52.37029", true)]
    [InlineData("Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.44.35211", true)]
    [InlineData("Microsoft Visual C++ 2026 Redistributable (x64) - 14.52.37029", true)]
    [InlineData("Microsoft Visual C++ 2027 Redistributable (x86) - 14.60.10000", true)]
    [InlineData("Microsoft Visual C++ 2013 Redistributable (x64) - 12.0.40664", false)]
    [InlineData("Microsoft Visual C++ 2010 x64 Redistributable - 10.0.30319", false)]
    public void IsV14DisplayName_MatchesFutureVcReleases(string displayName, bool expected)
    {
        Assert.Equal(expected, RegistryCheckerService.IsV14DisplayName(displayName));
    }

    [Fact]
    public void UpdatePackageInstalledStatus_SelectsHighestVersionForV14()
    {
        var checker = new RegistryCheckerService();
        var pkg = new VcPackageInfo
        {
            Key = "v14_x64",
            Year = "v14",
            Architecture = PackageArch.X64
        };
        var entries = new List<RegistryCheckerService.InstalledVcEntry>
        {
            new("Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.40.33810", "14.40.33810.0", true, "{old}", null, null),
            new("Microsoft Visual C++ v14 Redistributable (x64) - 14.52.37029", "14.52.37029.0", true, "{new}", null, null)
        };

        checker.UpdatePackageInstalledStatus([pkg], entries);

        Assert.True(pkg.IsSystemInstalled);
        Assert.Equal("14.52.37029.0", pkg.InstalledVersion);
    }

    [Fact]
    public void ScanExtraCommonRedistFiles_DetectsDirectXAndOpenAl()
    {
        var tmp = Path.Combine(Path.GetTempPath(), $"vst_test_{Guid.NewGuid():N}");
        try
        {
            var dxDir = Path.Combine(tmp, "DirectX", "Jun2010");
            var oalDir = Path.Combine(tmp, "OpenAL", "2.0.7.0");
            Directory.CreateDirectory(dxDir);
            Directory.CreateDirectory(oalDir);
            var dxExe = Path.Combine(dxDir, "DXSETUP.exe");
            var oalExe = Path.Combine(oalDir, "oalinst.exe");
            File.WriteAllText(dxExe, "dummy");
            File.WriteAllText(oalExe, "dummy");

            var finder = new SteamFinderService();
            var found = finder.ScanExtraCommonRedistFiles([tmp]);

            Assert.Equal(dxExe, found["directx_jun2010"]);
            Assert.Equal(oalExe, found["openal_2"]);
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void FindCommonRedistPaths_NormalizesTrailingSeparator()
    {
        var tmp = Directory.CreateTempSubdirectory("vst-redist-").FullName;
        try
        {
            var vcredist = Path.Combine(tmp, "vcredist");
            Directory.CreateDirectory(vcredist);

            var finder = new SteamFinderService();
            var withTrailing = vcredist + Path.DirectorySeparatorChar;
            var paths = finder.FindCommonRedistPaths(withTrailing);

            Assert.Contains(vcredist, paths, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain(paths, p => p.EndsWith(Path.DirectorySeparatorChar) || p.EndsWith(Path.AltDirectorySeparatorChar));
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }

    [Fact]
    public void FindCommonRedistRoots_MatchesExactFolderNamesOnly()
    {
        var tmp = Directory.CreateTempSubdirectory("vst-roots-").FullName;
        try
        {
            var commonRoot = Path.Combine(tmp, "_CommonRedist");
            var vcredist = Path.Combine(commonRoot, "vcredist");
            var decoyVc = Path.Combine(tmp, "backup_vcredist");
            var decoyCommon = Path.Combine(tmp, "old_CommonRedist");
            Directory.CreateDirectory(vcredist);
            Directory.CreateDirectory(decoyVc);
            Directory.CreateDirectory(decoyCommon);

            var finder = new SteamFinderService();
            Assert.Contains(commonRoot, finder.FindCommonRedistRoots(vcredist + Path.DirectorySeparatorChar), StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain(tmp, finder.FindCommonRedistRoots(decoyVc), StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain(decoyCommon, finder.FindCommonRedistRoots(decoyCommon), StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
    }
}
