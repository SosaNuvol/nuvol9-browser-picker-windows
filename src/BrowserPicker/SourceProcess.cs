using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Nuvol9.BrowserPicker;

/// <summary>
/// Best-effort guess at which app opened the link: the process that started us.
/// Works for apps that launch links directly (Outlook, Teams, Slack, ...). When Windows
/// brokers the launch, the parent can be explorer or svchost instead.
/// </summary>
internal static class SourceProcess
{
    public static string? TryGetParentProcessName()
    {
        try
        {
            using var self = Process.GetCurrentProcess();
            var info = new NativeMethods.PROCESS_BASIC_INFORMATION();
            var status = NativeMethods.NtQueryInformationProcess(
                self.Handle, 0, ref info, Marshal.SizeOf(info), out _);
            if (status != 0)
            {
                return null;
            }

            var parentId = info.InheritedFromUniqueProcessId.ToInt32();
            using var parent = Process.GetProcessById(parentId);

            // Guard against process id reuse: a real parent started before we did.
            if (parent.StartTime > self.StartTime)
            {
                return null;
            }

            return parent.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return null;
        }
    }
}
