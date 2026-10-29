using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace YTMusicRush.App;

internal static class WindowsNotifications
{
    private static CancellationTokenSource? _lifetime;
    // Native Windows balloon notifications; other platforms keep Avalonia's in-app notice.
    public static void Show(Window window, string title, string message, bool error = false)
    {
        if (!OperatingSystem.IsWindows() || window.TryGetPlatformHandle() is not { } handle) return;
        var data = new NotifyIconData
        {
            Size = (uint)Marshal.SizeOf<NotifyIconData>(), Window = handle.Handle, Id = 23, Flags = 2 | 4 | 16,
            Icon = LoadIconW(IntPtr.Zero, (IntPtr)32516), Tip = "YTMusicRush", Info = message.Length > 240 ? message[..240] : message,
            InfoTitle = title, InfoFlags = error ? 2u : 1u
        };
        // Update an existing tray entry when another batch arrives before its timeout.
        if (!Shell_NotifyIconW(1, ref data) && !Shell_NotifyIconW(0, ref data)) return;
        _lifetime?.Cancel(); _lifetime?.Dispose(); _lifetime = new();
        _ = RemoveAsync(data, _lifetime.Token);
    }
    private static async Task RemoveAsync(NotifyIconData data, CancellationToken token) { try { await Task.Delay(10000, token); Shell_NotifyIconW(2, ref data); } catch (OperationCanceledException) { } }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint Size; public IntPtr Window; public uint Id; public uint Flags; public uint Callback; public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State; public uint StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint Timeout;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public uint InfoFlags; public Guid Guid; public IntPtr BalloonIcon;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool Shell_NotifyIconW(uint message, ref NotifyIconData data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadIconW(IntPtr instance, IntPtr icon);
}
