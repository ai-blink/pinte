using System.Runtime.InteropServices;

namespace Magnifier.Infrastructure;

// Diagnostic evidence only. The cause of the hook losses is not established. One candidate is a
// higher-integrity foreground window hiding input from our hook, so each loss records the comparison.
// No window title or executable name is written.
internal sealed record ForegroundPrivilege(uint ProcessId, string Relation, uint? Integrity, uint? OwnIntegrity, int? Win32Error)
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint TokenQuery = 0x8;
    private const int TokenIntegrityLevel = 25;
    private const int AccessDenied = 5;

    // A process we may not even query is reported as such, not as proof of elevation.
    internal static string Compare(uint? foreground, uint? own, int? error) =>
        foreground is { } other && own is { } mine ? other > mine ? "higher" : other < mine ? "lower" : "same"
        : error == AccessDenied ? "access-denied" : "unknown";

    public static ForegroundPrivilege Read()
    {
        try
        {
            var window = GetForegroundWindow();
            uint process = 0;
            if (window != 0) GetWindowThreadProcessId(window, out process);
            int? error = null;
            var foreground = process == 0 ? null : ReadIntegrity(process, out error);
            var own = ReadIntegrity((uint)Environment.ProcessId, out _);
            return new(process, Compare(foreground, own, error), foreground, own, error);
        }
        catch { return new(0, "unknown", null, null, null); } // Never affects recovery.
    }

    private static uint? ReadIntegrity(uint processId, out int? error)
    {
        error = null;
        nint token = 0, buffer = 0;
        var process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        try
        {
            if (process == 0 || !OpenProcessToken(process, TokenQuery, out token)) { error = Marshal.GetLastWin32Error(); return null; }
            GetTokenInformation(token, TokenIntegrityLevel, 0, 0, out var length);
            if (length <= 0) { error = Marshal.GetLastWin32Error(); return null; }
            buffer = Marshal.AllocHGlobal(length);
            if (!GetTokenInformation(token, TokenIntegrityLevel, buffer, length, out _)) { error = Marshal.GetLastWin32Error(); return null; }
            var sid = Marshal.ReadIntPtr(buffer);
            var count = Marshal.ReadByte(GetSidSubAuthorityCount(sid));
            return unchecked((uint)Marshal.ReadInt32(GetSidSubAuthority(sid, (uint)(count - 1))));
        }
        finally
        {
            if (buffer != 0) Marshal.FreeHGlobal(buffer);
            if (token != 0) CloseHandle(token);
            if (process != 0) CloseHandle(process);
        }
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern nint OpenProcess(uint access, bool inherit, uint process);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(nint handle);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(nint process, uint access, out nint token);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool GetTokenInformation(nint token, int kind, nint buffer, int length, out int needed);
    [DllImport("advapi32.dll")] private static extern nint GetSidSubAuthorityCount(nint sid);
    [DllImport("advapi32.dll")] private static extern nint GetSidSubAuthority(nint sid, uint index);
}
