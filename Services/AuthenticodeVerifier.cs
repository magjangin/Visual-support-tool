using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace VisualSupportTool.Services;

/// <summary>
/// 관리자 권한으로 실행할 설치 파일의 서명을 Windows(WinVerifyTrust)로 확인한다.
/// 서명자 이름만 읽으면 내용이 바뀐 파일도 통과하므로, 해시·인증서 체인까지 맞는지 본다.
/// </summary>
public static class AuthenticodeVerifier
{
    public static bool IsMicrosoftSigned(string filePath)
    {
        try
        {
            if (!HasValidSignature(filePath)) return false;
#pragma warning disable SYSLIB0057 // 서명 파일에서 서명자를 읽는 대체 API가 아직 없다
            using var signer = X509Certificate.CreateFromSignedFile(filePath);
#pragma warning restore SYSLIB0057
            return signer.Subject.Contains("O=Microsoft Corporation", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool HasValidSignature(string filePath)
    {
        var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); // WINTRUST_ACTION_GENERIC_VERIFY_V2
        var file = new WinTrustFileInfo { Size = (uint)Marshal.SizeOf<WinTrustFileInfo>(), FilePath = filePath };
        var filePtr = Marshal.AllocHGlobal(Marshal.SizeOf<WinTrustFileInfo>());
        try
        {
            Marshal.StructureToPtr(file, filePtr, false);
            var data = new WinTrustData
            {
                Size = (uint)Marshal.SizeOf<WinTrustData>(),
                UiChoice = 2,        // WTD_UI_NONE
                UnionChoice = 1,     // WTD_CHOICE_FILE
                File = filePtr,
                StateAction = 1,     // WTD_STATEACTION_VERIFY
                ProviderFlags = 0x10 // WTD_REVOCATION_CHECK_NONE (오프라인에서도 확인되게)
            };
            var result = WinVerifyTrust(new IntPtr(-1), ref action, ref data);
            data.StateAction = 2;    // WTD_STATEACTION_CLOSE
            _ = WinVerifyTrust(new IntPtr(-1), ref action, ref data);
            return result == 0;
        }
        finally
        {
            Marshal.DestroyStructure<WinTrustFileInfo>(filePtr);
            Marshal.FreeHGlobal(filePtr);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WinTrustFileInfo
    {
        public uint Size;
        [MarshalAs(UnmanagedType.LPWStr)] public string FilePath;
        public IntPtr FileHandle;
        public IntPtr KnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WinTrustData
    {
        public uint Size;
        public IntPtr PolicyCallbackData;
        public IntPtr SipClientData;
        public uint UiChoice;
        public uint RevocationChecks;
        public uint UnionChoice;
        public IntPtr File;
        public uint StateAction;
        public IntPtr StateData;
        public IntPtr UrlReference;
        public uint ProviderFlags;
        public uint UiContext;
        public IntPtr SignatureSettings;
    }

    [DllImport("wintrust.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref WinTrustData data);
}
