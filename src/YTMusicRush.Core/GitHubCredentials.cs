using System.Runtime.InteropServices;
using System.Text;

namespace YTMusicRush.Core;

public sealed class GitHubCredentials(string directory, IProcessRunner? processRunner = null)
{
    private readonly IProcessRunner _runner = processRunner ?? new ProcessRunner();
    private string FilePath => Path.Combine(directory, "github-access.bin");
    public bool HasStoredToken => File.Exists(FilePath);
    public static string? CliPath => new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "GitHub CLI", "gh.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "GitHub CLI", "gh.exe") }.FirstOrDefault(File.Exists);
    public async Task<string?> GetAsync(bool useCli, CancellationToken token)
    {
        if (HasStoredToken)
        {
            if (!OperatingSystem.IsWindows()) throw new UnauthorizedAccessException("A proteção de credenciais requer Windows.");
            try { return Encoding.UTF8.GetString(Protect(await File.ReadAllBytesAsync(FilePath, token), false)); }
            catch (System.ComponentModel.Win32Exception) { throw new UnauthorizedAccessException("Não foi possível abrir a credencial protegida. Salve o token novamente."); }
        }
        if (!useCli || CliPath is not { } cli) return null;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var result = await _runner.RunAsync(cli, ["auth", "token", "--hostname", "github.com"], null, timeout.Token);
        // Never include CLI output in errors or diagnostics.
        return result.ExitCode == 0 ? result.Output.Trim() : null;
    }
    public async Task StoreAsync(string token, CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        var clean = token.Trim(); if (clean.Length is < 10 or > 512 || clean.Any(char.IsWhiteSpace)) throw new ArgumentException("Token inválido.");
        Directory.CreateDirectory(directory); await File.WriteAllBytesAsync(FilePath + ".tmp", Protect(Encoding.UTF8.GetBytes(clean), true), cancellationToken); File.Move(FilePath + ".tmp", FilePath, true);
    }
    public void Clear() { if (File.Exists(FilePath)) File.Delete(FilePath); }
    [StructLayout(LayoutKind.Sequential)] private struct Blob { public int Length; public IntPtr Data; }
    private static byte[] Protect(byte[] bytes, bool encrypt)
    {
        var input = new Blob { Length = bytes.Length, Data = Marshal.AllocHGlobal(bytes.Length) }; Marshal.Copy(bytes, 0, input.Data, bytes.Length); Blob output = default;
        try
        {
            var ok = encrypt ? CryptProtectData(ref input, "YTMusicRush GitHub", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out output) : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out output);
            if (!ok) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()); var result = new byte[output.Length]; Marshal.Copy(output.Data, result, 0, result.Length); return result;
        }
        finally { for (var i = 0; i < input.Length; i++) Marshal.WriteByte(input.Data, i, 0); Marshal.FreeHGlobal(input.Data); if (output.Data != IntPtr.Zero) { for (var i = 0; i < output.Length; i++) Marshal.WriteByte(output.Data, i, 0); LocalFree(output.Data); } Array.Clear(bytes); }
    }
    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool CryptProtectData(ref Blob input, string description, IntPtr entropy, IntPtr reserved, IntPtr prompt, uint flags, out Blob output);
    [DllImport("crypt32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, uint flags, out Blob output);
    [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr pointer);
}
