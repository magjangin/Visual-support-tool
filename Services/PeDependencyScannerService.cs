using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;

namespace VisualSupportTool.Services;

public sealed record PeScanResult(
    string FilePath,
    bool Is64Bit,
    IReadOnlyList<string> ImportedDlls,
    IReadOnlyList<string> RequiredVcKeys,
    IReadOnlyList<string> ExtraRuntimeHints);

/// <summary>
/// PE(.exe/.dll) 파일의 헤더와 Import Table을 파싱하여 필요한 Visual C++ 및 게임 런타임 종속성을 진단합니다.
/// </summary>
public partial class PeDependencyScannerService
{
    private static readonly Dictionary<string, string> VcGroupByToolset = new()
    {
        ["140"] = "v14", ["120"] = "2013", ["110"] = "2012", ["100"] = "2010", ["90"] = "2008", ["80"] = "2005"
    };

    // 재배포 패키지에 들어 있는 DLL. 디버그판(…D.dll)은 재배포 패키지로 해결되지 않으므로 잡지 않는다.
    [GeneratedRegex(@"^(?:VCRUNTIME|MSVCR|MSVCP|MSVCM|CONCRT|VCCORLIB|VCOMP|VCAMP|ATL|MFCM?)(140|120|110|100|90|80)(?:U|_\w+)?\.DLL$", RegexOptions.CultureInvariant)]
    private static partial Regex VcRuntimeRegex();

    [GeneratedRegex(@"^(?:VCRUNTIME|MSVCR|MSVCP|CONCRT|VCOMP|MFC)(?:140|120|110|100|90|80)(?:_\w+?)?U?D\.DLL$", RegexOptions.CultureInvariant)]
    private static partial Regex DebugVcRuntimeRegex();

    // XAUDIO2_8/2_9, D3DCOMPILER_46/47, XINPUT1_4는 Windows에 들어 있어 이 패키지가 필요 없다.
    [GeneratedRegex(@"^(?:D3DX(?:9|10|11)_[0-9]+|D3DCSX_[0-9]+|D3DCOMPILER_(?:3[3-9]|4[0-3])|XINPUT1_[1-3]|XAUDIO2_[0-7]|X3DAUDIO1_[0-9]|XACTENGINE[0-9]_[0-9]+|XAPOFX1_[0-9])\.DLL$", RegexOptions.CultureInvariant)]
    private static partial Regex DirectXJun2010Regex();

    public PeScanResult ScanFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            throw new FileNotFoundException("검사할 파일을 찾을 수 없습니다.", filePath);
        }

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var peReader = new PEReader(stream);

        if (peReader.PEHeaders.PEHeader is null)
        {
            throw new BadImageFormatException("유효한 Windows PE(.exe/.dll) 파일이 아닙니다.");
        }

        var peHeader = peReader.PEHeaders.PEHeader;
        bool is64Bit = peHeader.Magic == PEMagic.PE32Plus;
        string archSuffix = is64Bit ? "x64" : "x86";

        var importedDlls = ReadImportedDllNames(peReader, peHeader.ImportTableDirectory);

        var requiredVcKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var extraHints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var dll in importedDlls)
        {
            switch (ResolvePackageGroup(dll))
            {
                case "directx_jun2010":
                    requiredVcKeys.Add("directx_jun2010");
                    extraHints.Add($"DirectX End-User Runtime ({dll})");
                    break;
                case "openal_2":
                    requiredVcKeys.Add("openal_2");
                    extraHints.Add("OpenAL (OpenAL32.dll)");
                    break;
                case { } group:
                    requiredVcKeys.Add($"{group}_{archSuffix}");
                    break;
                case null when DebugVcRuntimeRegex().IsMatch(dll.ToUpperInvariant()):
                    extraHints.Add($"디버그 런타임 {dll} (개발용 빌드라 재배포 패키지로는 해결되지 않음)");
                    break;
            }
        }

        return new PeScanResult(
            filePath,
            is64Bit,
            importedDlls.OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList(),
            requiredVcKeys.ToList(),
            extraHints.OrderBy(h => h, StringComparer.OrdinalIgnoreCase).ToList());
    }

    /// <summary>DLL 이름이 속한 패키지(v14, 2013 …, directx_jun2010, openal_2). 해당 없으면 null.</summary>
    public static string? ResolvePackageGroup(string dllName)
    {
        var upper = dllName.ToUpperInvariant();
        var vc = VcRuntimeRegex().Match(upper);
        if (vc.Success) return VcGroupByToolset[vc.Groups[1].Value];
        if (DirectXJun2010Regex().IsMatch(upper)) return "directx_jun2010";
        return upper == "OPENAL32.DLL" ? "openal_2" : null;
    }

    private static List<string> ReadImportedDllNames(PEReader peReader, DirectoryEntry importDirectory)
    {
        var result = new List<string>();
        if (importDirectory.RelativeVirtualAddress == 0)
        {
            return result;
        }

        var block = peReader.GetSectionData(importDirectory.RelativeVirtualAddress);
        if (block.Length < 20)
        {
            return result;
        }

        var reader = block.GetReader();
        while (reader.RemainingBytes >= 20)
        {
            int originalFirstThunk = reader.ReadInt32();
            int timeDateStamp = reader.ReadInt32();
            int forwarderChain = reader.ReadInt32();
            int nameRva = reader.ReadInt32();
            int firstThunk = reader.ReadInt32();

            if (originalFirstThunk == 0 && timeDateStamp == 0 && forwarderChain == 0 && nameRva == 0 && firstThunk == 0)
            {
                break;
            }

            if (nameRva <= 0)
            {
                continue;
            }

            var nameBlock = peReader.GetSectionData(nameRva);
            if (nameBlock.Length <= 0)
            {
                continue;
            }

            var dllName = ReadNullTerminatedAscii(nameBlock.GetReader());
            if (!string.IsNullOrWhiteSpace(dllName))
            {
                result.Add(dllName);
            }
        }

        return result;
    }

    private static string ReadNullTerminatedAscii(System.Reflection.Metadata.BlobReader reader)
    {
        Span<byte> buffer = stackalloc byte[260];
        int length = 0;
        while (reader.RemainingBytes > 0 && length < buffer.Length)
        {
            byte b = reader.ReadByte();
            if (b == 0)
            {
                break;
            }

            buffer[length++] = b;
        }

        return Encoding.ASCII.GetString(buffer[..length]);
    }
}
