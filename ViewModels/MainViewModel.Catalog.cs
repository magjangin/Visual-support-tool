using System.Collections.ObjectModel;
using VisualSupportTool.Models;

namespace VisualSupportTool.ViewModels;

public partial class MainViewModel
{
    private void InitializePackages()
    {
        Packages.Clear();

        Packages.Add(new VcPackageInfo
        {
            Key = "v14_x64",
            Year = "v14",
            DisplayName = "Visual C++ v14 (2015-2026+) 64-bit",
            ShortTitle = "Visual C++ v14 (2015+)",
            Architecture = PackageArch.X64,
            DefaultFileName = "vc_redist.x64.exe",
            DownloadUrl = "https://aka.ms/vc14/vc_redist.x64.exe",
            SilentArgs = "/install /quiet /norestart"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "v14_x86",
            Year = "v14",
            DisplayName = "Visual C++ v14 (2015-2026+) 32-bit",
            ShortTitle = "Visual C++ v14 (2015+)",
            Architecture = PackageArch.X86,
            DefaultFileName = "vc_redist.x86.exe",
            DownloadUrl = "https://aka.ms/vc14/vc_redist.x86.exe",
            SilentArgs = "/install /quiet /norestart"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2013_x64",
            Year = "2013",
            DisplayName = "Visual C++ 2013 (v120) 64-bit",
            ShortTitle = "Visual C++ 2013",
            Architecture = PackageArch.X64,
            DefaultFileName = "vcredist_x64.exe",
            DownloadUrl = "https://download.microsoft.com/download/2/E/6/2E61CFA4-993B-4DD4-91DA-3737CD5CD6E3/vcredist_x64.exe",
            SilentArgs = "/install /quiet /norestart"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2013_x86",
            Year = "2013",
            DisplayName = "Visual C++ 2013 (v120) 32-bit",
            ShortTitle = "Visual C++ 2013",
            Architecture = PackageArch.X86,
            DefaultFileName = "vcredist_x86.exe",
            DownloadUrl = "https://download.microsoft.com/download/2/E/6/2E61CFA4-993B-4DD4-91DA-3737CD5CD6E3/vcredist_x86.exe",
            SilentArgs = "/install /quiet /norestart"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2012_x64",
            Year = "2012",
            DisplayName = "Visual C++ 2012 Update 4 (v110) 64-bit",
            ShortTitle = "Visual C++ 2012",
            Architecture = PackageArch.X64,
            DefaultFileName = "vcredist_x64.exe",
            DownloadUrl = "https://download.microsoft.com/download/1/6/B/16B06F60-3B20-4FF2-B699-5E9B7962F9AE/VSU_4/vcredist_x64.exe",
            SilentArgs = "/install /quiet /norestart"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2012_x86",
            Year = "2012",
            DisplayName = "Visual C++ 2012 Update 4 (v110) 32-bit",
            ShortTitle = "Visual C++ 2012",
            Architecture = PackageArch.X86,
            DefaultFileName = "vcredist_x86.exe",
            DownloadUrl = "https://download.microsoft.com/download/1/6/B/16B06F60-3B20-4FF2-B699-5E9B7962F9AE/VSU_4/vcredist_x86.exe",
            SilentArgs = "/install /quiet /norestart"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2010_x64",
            Year = "2010",
            DisplayName = "Visual C++ 2010 SP1 (v100) 64-bit",
            ShortTitle = "Visual C++ 2010",
            Architecture = PackageArch.X64,
            DefaultFileName = "vcredist_x64.exe",
            DownloadUrl = "https://download.microsoft.com/download/1/6/5/165255E7-1014-4D0A-B094-B6A430A6BFFC/vcredist_x64.exe",
            SilentArgs = "/q /norestart"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2010_x86",
            Year = "2010",
            DisplayName = "Visual C++ 2010 SP1 (v100) 32-bit",
            ShortTitle = "Visual C++ 2010",
            Architecture = PackageArch.X86,
            DefaultFileName = "vcredist_x86.exe",
            DownloadUrl = "https://download.microsoft.com/download/1/6/5/165255E7-1014-4D0A-B094-B6A430A6BFFC/vcredist_x86.exe",
            SilentArgs = "/q /norestart"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2008_x64",
            Year = "2008",
            DisplayName = "Visual C++ 2008 SP1 (v90) 64-bit",
            ShortTitle = "Visual C++ 2008",
            Architecture = PackageArch.X64,
            DefaultFileName = "vcredist_x64.exe",
            DownloadUrl = "https://download.microsoft.com/download/d/d/9/dd9a82d0-52ef-42db-a182-798699683b16/vcredist_x64.exe",
            SilentArgs = "/q"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2008_x86",
            Year = "2008",
            DisplayName = "Visual C++ 2008 SP1 (v90) 32-bit",
            ShortTitle = "Visual C++ 2008",
            Architecture = PackageArch.X86,
            DefaultFileName = "vcredist_x86.exe",
            DownloadUrl = "https://download.microsoft.com/download/d/d/9/dd9a82d0-52ef-42db-a182-798699683b16/vcredist_x86.exe",
            SilentArgs = "/q"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2005_x64",
            Year = "2005",
            DisplayName = "Visual C++ 2005 SP1 (v80) 64-bit",
            ShortTitle = "Visual C++ 2005",
            Architecture = PackageArch.X64,
            DefaultFileName = "vcredist_x64.exe",
            DownloadUrl = "https://download.microsoft.com/download/8/B/4/8B42259F-5D70-43F4-AC2E-4B208FD8D66A/vcredist_x64.EXE",
            SilentArgs = "/q"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "2005_x86",
            Year = "2005",
            DisplayName = "Visual C++ 2005 SP1 (v80) 32-bit",
            ShortTitle = "Visual C++ 2005",
            Architecture = PackageArch.X86,
            DefaultFileName = "vcredist_x86.exe",
            DownloadUrl = "https://download.microsoft.com/download/8/B/4/8B42259F-5D70-43F4-AC2E-4B208FD8D66A/vcredist_x86.EXE",
            SilentArgs = "/q"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "directx_jun2010",
            Year = "DirectX",
            Kind = PackageKind.DirectX,
            DisplayName = "DirectX End-User Runtime (Jun 2010)",
            ShortTitle = "DirectX Jun 2010",
            Architecture = PackageArch.All,
            DefaultFileName = "dxwebsetup.exe",
            DownloadUrl = "https://download.microsoft.com/download/1/7/1/1718CCC4-6315-4D8E-9543-8E28A4E18C4C/dxwebsetup.exe",
            SilentArgs = "/silent",
            WebInstallerSilentArgs = "/Q"
        });

        Packages.Add(new VcPackageInfo
        {
            Key = "openal_2",
            Year = "OpenAL",
            Kind = PackageKind.OpenAl,
            RequiresMicrosoftSignature = false,
            DisplayName = "OpenAL 2.0.7.0 (Audio Runtime)",
            ShortTitle = "OpenAL 2.0",
            Architecture = PackageArch.All,
            DefaultFileName = "oalinst.exe",
            DownloadUrl = string.Empty,
            SilentArgs = "/s"
        });

        TotalCount = Packages.Count;
    }
}
