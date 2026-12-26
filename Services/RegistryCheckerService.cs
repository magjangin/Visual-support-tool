using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using VisualSupportTool.Models;

namespace VisualSupportTool.Services;

[SupportedOSPlatform("windows")]
public partial class RegistryCheckerService
{
    [GeneratedRegex(@"20[0-9]{2}", RegexOptions.CultureInvariant)]
    private static partial Regex YearRegex();
    public record InstalledVcEntry(
        string DisplayName,
        string DisplayVersion,
        bool IsX64,
        string KeyName,
        string? UninstallString,
        string? QuietUninstallString
    );

    public List<InstalledVcEntry> GetInstalledVcList()
    {
        var result = new List<InstalledVcEntry>();
        var views = new[] { RegistryView.Registry64, RegistryView.Registry32 };

        foreach (var view in views)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var uninstallKey = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                if (uninstallKey == null) continue;

                foreach (var subKeyName in uninstallKey.GetSubKeyNames())
                {
                    try
                    {
                        using var subKey = uninstallKey.OpenSubKey(subKeyName);
                        if (subKey == null) continue;

                        var displayName = subKey.GetValue("DisplayName") as string;
                        if (string.IsNullOrWhiteSpace(displayName)) continue;

                        if (IsRedistributableName(displayName))
                        {
                            var version = subKey.GetValue("DisplayVersion") as string ?? string.Empty;
                            var uninstallString = subKey.GetValue("UninstallString") as string;
                            var quietUninstallString = subKey.GetValue("QuietUninstallString") as string;

                            bool isX64 = displayName.Contains("x64", StringComparison.OrdinalIgnoreCase) ||
                                         displayName.Contains("64-bit", StringComparison.OrdinalIgnoreCase);

                            if (!isX64 && !displayName.Contains("x86", StringComparison.OrdinalIgnoreCase))
                            {
                                isX64 = (view == RegistryView.Registry64);
                            }

                            result.Add(new InstalledVcEntry(displayName, version, isX64, subKeyName, uninstallString, quietUninstallString));
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        return result;
    }

    /// <summary>
    /// 재배포 패키지와 그 구성 요소만 고른다. Visual Studio가 까는 Debug Runtime·Designtime 등을 섞으면
    /// 재배포 패키지가 없는데 있다고 보이고, "제거"가 개발 도구까지 지운다.
    /// </summary>
    public static bool IsRedistributableName(string displayName)
        => displayName.Contains("Visual C++", StringComparison.OrdinalIgnoreCase) &&
           !NonRedistributableMarkers.Any(m => displayName.Contains(m, StringComparison.OrdinalIgnoreCase));

    private static readonly string[] NonRedistributableMarkers =
        ["Debug", "Designtime", "IntelliSense", "Compiler", "Build Tools", "Cross", "SDK", "Express"];

    public void UpdatePackageInstalledStatus(IEnumerable<Models.VcPackageInfo> packages)
    {
        var installedList = GetInstalledVcList();
        UpdatePackageInstalledStatus(packages, installedList);
    }

    public void UpdatePackageInstalledStatus(IEnumerable<Models.VcPackageInfo> packages, List<InstalledVcEntry> installedList)
    {
        foreach (var pkg in packages)
        {
            pkg.UninstallCommands.Clear();
            pkg.InstalledGuids.Clear();

            if (pkg.Kind == PackageKind.DirectX)
            {
                var dxInstalled = IsDirectXJun2010Installed();
                pkg.IsSystemInstalled = dxInstalled;
                pkg.InstalledVersion = dxInstalled ? "Jun 2010 (d3dx9_43)" : "미설치";
                continue;
            }

            if (pkg.Kind == PackageKind.OpenAl)
            {
                var oalInstalled = IsOpenAlInstalled();
                pkg.IsSystemInstalled = oalInstalled;
                pkg.InstalledVersion = oalInstalled ? "OpenAL32.dll 확인됨" : "미설치";
                continue;
            }

            var matches = FindMatchingInstalls(pkg, installedList).Where(m => IsRedistributableName(m.DisplayName)).ToList();

            if (matches.Count > 0)
            {
                pkg.IsSystemInstalled = true;

                // 가장 높은 실제 버전(Version.TryParse)을 우선 표시
                var bestMatch = matches
                    .OrderByDescending(m => TryParseVersion(m.DisplayVersion) ?? new Version(0, 0))
                    .First();
                pkg.InstalledVersion = string.IsNullOrWhiteSpace(bestMatch.DisplayVersion)
                    ? "설치됨"
                    : bestMatch.DisplayVersion;

                var seenCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var seenGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var m in matches)
                {
                    var cmd = !string.IsNullOrWhiteSpace(m.QuietUninstallString)
                        ? m.QuietUninstallString
                        : m.UninstallString;

                    if (!string.IsNullOrWhiteSpace(cmd) && seenCommands.Add(cmd))
                        pkg.UninstallCommands.Add(cmd);

                    // 번들(exe) 항목의 GUID는 MSI 제품 코드가 아니라 msiexec로 지울 수 없다.
                    if (UninstallerService.GetBundleExePath(cmd) is null &&
                        m.KeyName.StartsWith('{') && m.KeyName.EndsWith('}') && seenGuids.Add(m.KeyName))
                    {
                        pkg.InstalledGuids.Add(m.KeyName);
                    }
                }
            }
            else
            {
                pkg.IsSystemInstalled = false;
                pkg.InstalledVersion = "미설치";
            }
        }
    }

    private static List<InstalledVcEntry> FindMatchingInstalls(Models.VcPackageInfo pkg, List<InstalledVcEntry> installedList)
    {
        bool targetIsX64 = pkg.Architecture == Models.PackageArch.X64;
        var matched = new List<InstalledVcEntry>();

        foreach (var item in installedList)
        {
            bool itemIsX64 = item.IsX64 || item.DisplayName.Contains("x64", StringComparison.OrdinalIgnoreCase);
            bool itemIsX86 = !item.IsX64 || item.DisplayName.Contains("x86", StringComparison.OrdinalIgnoreCase);

            if (targetIsX64 && !itemIsX64) continue;
            if (!targetIsX64 && !itemIsX86) continue;

            // v14 (2015-2026+ 동적 연도 및 v14 표기 통합)
            if (IsV14PackageYear(pkg.Year))
            {
                if (IsV14DisplayName(item.DisplayName))
                {
                    matched.Add(item);
                }
            }
            else
            {
                if (item.DisplayName.Contains(pkg.Year, StringComparison.OrdinalIgnoreCase))
                {
                    matched.Add(item);
                }
            }
        }

        return matched;
    }

    public static bool IsV14PackageYear(string year)
        => year.Equals("v14", StringComparison.OrdinalIgnoreCase) ||
           year.StartsWith("2015", StringComparison.OrdinalIgnoreCase) ||
           (int.TryParse(year, NumberStyles.Integer, CultureInfo.InvariantCulture, out int y) && y >= 2015);

    public static bool IsV14DisplayName(string displayName)
    {
        if (displayName.Contains("v14", StringComparison.OrdinalIgnoreCase))
            return true;

        foreach (Match m in YearRegex().Matches(displayName))
        {
            if (int.TryParse(m.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int y) && y >= 2015)
                return true;
        }

        return false;
    }

    public static Version? TryParseVersion(string? versionText)
    {
        if (string.IsNullOrWhiteSpace(versionText)) return null;
        var token = versionText.Split(' ')[0].Trim();
        return Version.TryParse(token, out var v) ? v : null;
    }

    public static bool IsDirectXJun2010Installed()
    {
        var sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
        var sysWow = Environment.GetFolderPath(Environment.SpecialFolder.SystemX86);
        bool has32 = !string.IsNullOrEmpty(sys32) && File.Exists(Path.Combine(sys32, "d3dx9_43.dll"));
        bool hasWow = string.IsNullOrEmpty(sysWow) || File.Exists(Path.Combine(sysWow, "d3dx9_43.dll"));
        return has32 && hasWow;
    }

    public static bool IsOpenAlInstalled()
    {
        var sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
        var sysWow = Environment.GetFolderPath(Environment.SpecialFolder.SystemX86);
        return (!string.IsNullOrEmpty(sys32) && File.Exists(Path.Combine(sys32, "OpenAL32.dll"))) ||
               (!string.IsNullOrEmpty(sysWow) && File.Exists(Path.Combine(sysWow, "OpenAL32.dll")));
    }
}
