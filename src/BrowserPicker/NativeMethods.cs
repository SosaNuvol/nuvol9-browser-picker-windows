using System.Runtime.InteropServices;
using System.Text;

namespace Nuvol9.BrowserPicker;

internal static class NativeMethods
{
    public const int SHCNE_ASSOCCHANGED = 0x08000000;
    public const int SHCNF_IDLIST = 0x0000;

    [DllImport("shell32.dll", ExactSpelling = true)]
    public static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    public static extern int SHLoadIndirectString(string pszSource, StringBuilder pszOutBuf, int cchOutBuf, IntPtr ppvReserved);

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_BASIC_INFORMATION
    {
        public IntPtr ExitStatus;
        public IntPtr PebBaseAddress;
        public IntPtr AffinityMask;
        public IntPtr BasePriority;
        public IntPtr UniqueProcessId;
        public IntPtr InheritedFromUniqueProcessId;
    }

    [DllImport("ntdll.dll", ExactSpelling = true)]
    public static extern int NtQueryInformationProcess(
        IntPtr processHandle, int processInformationClass, ref PROCESS_BASIC_INFORMATION processInformation,
        int processInformationLength, out int returnLength);

    /// <summary>Resolves "@C:\path\file.dll,-123" style strings found in the registry.</summary>
    public static string ResolveIndirectString(string value)
    {
        if (!value.StartsWith('@'))
        {
            return value;
        }

        var buffer = new StringBuilder(512);
        return SHLoadIndirectString(value, buffer, buffer.Capacity, IntPtr.Zero) == 0 ? buffer.ToString() : value;
    }
}
