using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;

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
public class PeDependencyScannerService
{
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
            var upper = dll.ToUpperInvariant();

            // VC++ v14 (2015-2026+)
            if (upper.StartsWith("VCRUNTIME140", StringComparison.Ordinal) ||
                upper.StartsWith("MSVCP140", StringComparison.Ordinal) ||
                upper.StartsWith("CONCRT140", StringComparison.Ordinal) ||
                upper.StartsWith("MFC140", StringComparison.Ordinal) ||
                upper == "ATL140.DLL" ||
                upper == "VCCORLIB140.DLL")
            {
                requiredVcKeys.Add($"v14_{archSuffix}");
            }
            // VC++ 2013 (v120)
            else if (upper.StartsWith("MSVCR120", StringComparison.Ordinal) ||
                     upper.StartsWith("MSVCP120", StringComparison.Ordinal) ||
                     upper.StartsWith("MFC120", StringComparison.Ordinal))
            {
                requiredVcKeys.Add($"2013_{archSuffix}");
            }
            // VC++ 2012 (v110)
            else if (upper.StartsWith("MSVCR110", StringComparison.Ordinal) ||
                     upper.StartsWith("MSVCP110", StringComparison.Ordinal) ||
                     upper.StartsWith("MFC110", StringComparison.Ordinal))
            {
                requiredVcKeys.Add($"2012_{archSuffix}");
            }
            // VC++ 2010 (v100)
            else if (upper.StartsWith("MSVCR100", StringComparison.Ordinal) ||
                     upper.StartsWith("MSVCP100", StringComparison.Ordinal) ||
                     upper.StartsWith("MFC100", StringComparison.Ordinal))
            {
                requiredVcKeys.Add($"2010_{archSuffix}");
            }
            // VC++ 2008 (v90)
            else if (upper.StartsWith("MSVCR90", StringComparison.Ordinal) ||
                     upper.StartsWith("MSVCP90", StringComparison.Ordinal) ||
                     upper.StartsWith("MFC90", StringComparison.Ordinal))
            {
                requiredVcKeys.Add($"2008_{archSuffix}");
            }
            // VC++ 2005 (v80)
            else if (upper.StartsWith("MSVCR80", StringComparison.Ordinal) ||
                     upper.StartsWith("MSVCP80", StringComparison.Ordinal) ||
                     upper.StartsWith("MFC80", StringComparison.Ordinal))
            {
                requiredVcKeys.Add($"2005_{archSuffix}");
            }
            // DirectX End-User Runtime (June 2010)
            else if (upper.StartsWith("D3DX9_", StringComparison.Ordinal) ||
                     upper.StartsWith("D3DX10_", StringComparison.Ordinal) ||
                     upper.StartsWith("D3DX11_", StringComparison.Ordinal) ||
                     upper == "XINPUT1_3.DLL" ||
                     upper.StartsWith("XAUDIO2_", StringComparison.Ordinal))
            {
                requiredVcKeys.Add("directx_jun2010");
                extraHints.Add($"DirectX End-User Runtime ({dll})");
            }
            else if (upper == "OPENAL32.DLL")
            {
                requiredVcKeys.Add("openal_2");
                extraHints.Add("OpenAL (OpenAL32.dll)");
            }
        }

        return new PeScanResult(
            filePath,
            is64Bit,
            importedDlls.OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList(),
            requiredVcKeys.ToList(),
            extraHints.OrderBy(h => h, StringComparer.OrdinalIgnoreCase).ToList());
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
