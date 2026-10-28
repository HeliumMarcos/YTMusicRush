using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace YTMusicRush.App;

internal static class WindowsNotifications
{
    // Native Windows balloon notifications; other platforms keep Avalonia's in-app notice.
    public static void Show(Window window, string title, string message)
    {
        if (!OperatingSystem.IsWindows() || window.TryGetPlatformHandle() is not { } handle) return;
        var data = new NotifyIconData
        {
            Size = (uint)Marshal.SizeOf<NotifyIconData>(), Window = handle.Handle, Id = 23, Flags = 2 | 4 | 16,
            Icon = LoadIconW(IntPtr.Zero, (IntPtr)32516), Tip = "YTMusicRush", Info = message.Length > 240 ? message[..240] : message,
            InfoTitle = title, InfoFlags = 1
        };
        if (!Shell_NotifyIconW(0, ref data)) return;
        _ = RemoveAsync(data);
    }
    private static async Task RemoveAsync(NotifyIconData data) { await Task.Delay(10000); Shell_NotifyIconW(2, ref data); }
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
