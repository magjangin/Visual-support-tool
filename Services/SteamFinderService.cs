using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace VisualSupportTool.Services;

public partial class SteamFinderService
{
    [GeneratedRegex(@"20[0-9]{2}", RegexOptions.CultureInvariant)]
    private static partial Regex YearRegex();

    [GeneratedRegex(@"""path""\s+""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex VdfPathRegex();
    private static readonly string[] KnownDefaultPaths =
    [
        @"H:\steam",
        @"C:\Program Files (x86)\Steam",
        @"C:\Steam",
        @"D:\Steam",
        @"D:\SteamLibrary",
        @"E:\Steam",
        @"E:\SteamLibrary",
        @"F:\Steam",
        @"F:\SteamLibrary",
        @"G:\Steam",
        @"G:\SteamLibrary",
        @"H:\SteamLibrary"
    ];

    public List<string> DetectSteamDirectories()
    {
        var steamDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. 레지스트리 탐색
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var path = key?.GetValue("SteamPath") as string;
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            {
                steamDirs.Add(Path.GetFullPath(path));
            }
        }
        catch { }

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
            var path = key?.GetValue("InstallPath") as string;
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            {
                steamDirs.Add(Path.GetFullPath(path));
            }
        }
        catch { }

        // 2. 알려진 기본 경로 탐색
        foreach (var path in KnownDefaultPaths)
        {
            if (Directory.Exists(path))
            {
                steamDirs.Add(Path.GetFullPath(path));
            }
        }

        // 3. 각 Steam 디렉토리의 libraryfolders.vdf 탐색하여 추가 라이브러리 폴더 수집
        var allLibraries = new HashSet<string>(steamDirs, StringComparer.OrdinalIgnoreCase);
        foreach (var steamDir in steamDirs)
        {
            var vdfPath = Path.Combine(steamDir, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdfPath))
            {
                var parsedPaths = ParseLibraryFoldersVdf(vdfPath);
                foreach (var p in parsedPaths)
                {
                    if (Directory.Exists(p))
                    {
                        allLibraries.Add(Path.GetFullPath(p));
                    }
                }
            }
        }

        return [.. allLibraries];
    }

    public List<string> FindCommonRedistPaths(string? customPath = null)
    {
        var redistPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(customPath) && Directory.Exists(customPath))
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(customPath));
            var folderName = Path.GetFileName(full);

            // 사용자가 vcredist 폴더 자체를 주었을 경우 (예: ...\vcredist 또는 ...\vcredist\)
            if (folderName.Equals("vcredist", StringComparison.OrdinalIgnoreCase))
            {
                redistPaths.Add(full);
            }
            else
            {
                var subRedist = Path.Combine(full, "steamapps", "common", "Steamworks Shared", "_CommonRedist", "vcredist");
                if (Directory.Exists(subRedist))
                {
                    redistPaths.Add(subRedist);
                }
                else
                {
                    redistPaths.Add(full);
                }
            }
        }

        var steamDirs = DetectSteamDirectories();
        foreach (var dir in steamDirs)
        {
            var target = Path.Combine(dir, "steamapps", "common", "Steamworks Shared", "_CommonRedist", "vcredist");
            if (Directory.Exists(target))
            {
                redistPaths.Add(Path.GetFullPath(target));
            }
        }

        return [.. redistPaths];
    }

    public List<string> FindCommonRedistRoots(string? customPath = null)
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(customPath) && Directory.Exists(customPath))
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(customPath));
            var folderName = Path.GetFileName(full);
            if (folderName.Equals("vcredist", StringComparison.OrdinalIgnoreCase))
            {
                var parent = Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                    roots.Add(parent);
            }
            else if (folderName.Equals("_CommonRedist", StringComparison.OrdinalIgnoreCase))
            {
                roots.Add(full);
            }
            else
            {
                var sub = Path.Combine(full, "steamapps", "common", "Steamworks Shared", "_CommonRedist");
                if (Directory.Exists(sub))
                    roots.Add(sub);
            }
        }

        foreach (var dir in DetectSteamDirectories())
        {
            var target = Path.Combine(dir, "steamapps", "common", "Steamworks Shared", "_CommonRedist");
            if (Directory.Exists(target))
                roots.Add(Path.GetFullPath(target));
        }

        return [.. roots];
    }

    public Dictionary<string, string> ScanExtraCommonRedistFiles(IEnumerable<string> commonRedistRoots)
    {
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var root in commonRedistRoots)
        {
            if (!Directory.Exists(root)) continue;

            // DirectX Jun2010
            var dxDir = Path.Combine(root, "DirectX");
            if (Directory.Exists(dxDir) && !found.ContainsKey("directx_jun2010"))
            {
                try
                {
                    var dxExe = Directory.EnumerateFiles(dxDir, "DXSETUP.exe", SearchOption.AllDirectories)
                        .FirstOrDefault();
                    if (!string.IsNullOrEmpty(dxExe))
                        found["directx_jun2010"] = dxExe;
                }
                catch { }
            }

            // OpenAL
            var oalDir = Path.Combine(root, "OpenAL");
            if (Directory.Exists(oalDir) && !found.ContainsKey("openal_2"))
            {
                try
                {
                    var oalExe = Directory.EnumerateFiles(oalDir, "oalinst.exe", SearchOption.AllDirectories)
                        .FirstOrDefault();
                    if (!string.IsNullOrEmpty(oalExe))
                        found["openal_2"] = oalExe;
                }
                catch { }
            }
        }

        return found;
    }

    public static Version? TryReadFileVersion(string filePath)
    {
        try
        {
            if (!File.Exists(filePath)) return null;
            var info = FileVersionInfo.GetVersionInfo(filePath);
            if (info.FileMajorPart > 0 || info.FileMinorPart > 0 || info.FileBuildPart > 0)
            {
                return new Version(
                    Math.Max(0, info.FileMajorPart),
                    Math.Max(0, info.FileMinorPart),
                    Math.Max(0, info.FileBuildPart),
                    Math.Max(0, info.FilePrivatePart));
            }
            if (!string.IsNullOrWhiteSpace(info.FileVersion))
            {
                var clean = info.FileVersion.Split(' ')[0].Replace(',', '.').Trim();
                if (Version.TryParse(clean, out var parsed))
                    return parsed;
            }
        }
        catch { }
        return null;
    }

    public static bool IsNewerCandidate(string candidatePath, string existingPath)
    {
        var candVer = TryReadFileVersion(candidatePath);
        var existVer = TryReadFileVersion(existingPath);

        if (candVer is not null && existVer is not null)
        {
            var cmp = candVer.CompareTo(existVer);
            if (cmp != 0) return cmp > 0;
        }
        else if (candVer is not null && existVer is null)
        {
            return true;
        }

        return File.GetLastWriteTimeUtc(candidatePath) > File.GetLastWriteTimeUtc(existingPath);
    }

    public Dictionary<string, string> ScanVcRedistFiles(IEnumerable<string> redistFolders)
    {
        // Key: "2005_x86", ..., "2013_x64", "v14_x86", "v14_x64", plus extra keys ("directx_jun2010", "openal_2")
        var foundFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var folder in redistFolders)
        {
            if (!Directory.Exists(folder)) continue;

            try
            {
                foreach (var file in Directory.EnumerateFiles(folder, "*.exe", RecursiveScan))
                {
                    var fileName = Path.GetFileName(file);
                    var parentDirName = Path.GetFileName(Path.GetDirectoryName(file) ?? string.Empty);

                    // DirectX / OpenAL 다운로드 캐시 파일 감지
                    if (fileName.Contains("dxwebsetup", StringComparison.OrdinalIgnoreCase) ||
                        fileName.Equals("DXSETUP.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        UpsertNewest(foundFiles, "directx_jun2010", file);
                        continue;
                    }
                    if (fileName.Contains("oalinst", StringComparison.OrdinalIgnoreCase))
                    {
                        UpsertNewest(foundFiles, "openal_2", file);
                        continue;
                    }

                    var isX64 = fileName.Contains("x64", StringComparison.OrdinalIgnoreCase);
                    var isX86 = fileName.Contains("x86", StringComparison.OrdinalIgnoreCase);
                    if (!isX64 && !isX86) continue;
                    var arch = isX64 ? "x64" : "x86";

                    // v14 (2015~2026+ 동적 연도 및 v14 폴더/파일명 통합)
                    string? normalizedGroup = ResolveVcVersionGroup(parentDirName, fileName);
                    if (string.IsNullOrEmpty(normalizedGroup)) continue;

                    var key = $"{normalizedGroup}_{arch}";
                    UpsertNewest(foundFiles, key, file);
                }
            }
            catch { }
        }

        return foundFiles;
    }

    // 접근할 수 없는 하위 폴더 하나 때문에 나머지 파일까지 놓치지 않게 한다.
    private static readonly EnumerationOptions RecursiveScan = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };

    /// <summary>
    /// 준비된 설치 파일이 이미 설치된 버전보다 오래됐는지. 2005처럼 자체 압축 파일의 버전이 붙은 경우는
    /// 주 버전이 달라 비교하지 않는다.
    /// </summary>
    public static bool IsOlderThanInstalled(string? localVersion, string? installedVersion)
        => Version.TryParse(localVersion, out var local) &&
           RegistryCheckerService.TryParseVersion(installedVersion) is { } installed &&
           local.Major == installed.Major && local < installed;

    public static string? ResolveVcVersionGroup(string parentDirName, string fileName)
    {
        if (parentDirName.Contains("v14", StringComparison.OrdinalIgnoreCase) ||
            fileName.StartsWith("v14_", StringComparison.OrdinalIgnoreCase))
        {
            return "v14";
        }

        var yearMatch = YearRegex().Match(parentDirName);
        if (!yearMatch.Success)
            yearMatch = YearRegex().Match(fileName);

        if (yearMatch.Success && int.TryParse(yearMatch.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int yearNum))
        {
            // 2015 이상(2015, 2017, 2019, 2022, 2026, 2027...)은 모두 ABI 호환 v14 런타임 계열로 통합
            return yearNum >= 2015 ? "v14" : yearMatch.Value;
        }

        // 연도 없는 순수 vc_redist.x64.exe / vc_redist.x86.exe 역시 v14 계열
        if (fileName.StartsWith("vc_redist.", StringComparison.OrdinalIgnoreCase))
            return "v14";

        return null;
    }

    private static void UpsertNewest(Dictionary<string, string> map, string key, string candidatePath)
    {
        if (!map.TryGetValue(key, out var existing) || IsNewerCandidate(candidatePath, existing))
        {
            map[key] = candidatePath;
        }
    }

    private static List<string> ParseLibraryFoldersVdf(string vdfPath)
    {
        var result = new List<string>();
        try
        {
            foreach (var line in File.ReadLines(vdfPath))
            {
                var match = VdfPathRegex().Match(line);
                if (match.Success)
                {
                    var raw = match.Groups[1].Value.Replace(@"\\", @"\");
                    if (Directory.Exists(raw))
                    {
                        result.Add(raw);
                    }
                }
            }
        }
        catch { }
        return result;
    }
}
