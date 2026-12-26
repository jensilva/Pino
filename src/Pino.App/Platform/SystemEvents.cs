using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Pino.App.Platform;

/// <summary>Janela oculta que avisa mudanças de tela, DPI, retomada, reinício do Explorer e papel de parede.</summary>
internal sealed class SystemEvents : IDisposable
{
    private const int WM_DISPLAYCHANGE = 0x007E;
    private const int WM_SETTINGCHANGE = 0x001A;
    private const int WM_DPICHANGED = 0x02E0;
    private const int WM_POWERBROADCAST = 0x0218;
    private const int PBT_APMRESUMEAUTOMATIC = 0x0012;
    private const int PBT_APMRESUMESUSPEND = 0x0007;
    private const int SPI_SETDESKWALLPAPER = 0x0014;

    private readonly HwndSource _source;
    private readonly int _taskbarCreated;

    public event Action<string>? Changed;

    public SystemEvents()
    {
        _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        // Janela top-level invisível (não message-only) para receber broadcasts.
        var p = new HwndSourceParameters("PinoEvents") { Width = 0, Height = 0, WindowStyle = 0 };
        _source = new HwndSource(p);
        _source.AddHook(Hook);
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_DISPLAYCHANGE) Raise("display");
        else if (msg == WM_DPICHANGED) Raise("dpi");
        else if (msg == WM_SETTINGCHANGE)
            Raise(wParam.ToInt32() == SPI_SETDESKWALLPAPER ? "wallpaper" : "settings");
        else if (msg == WM_POWERBROADCAST && (wParam.ToInt32() is PBT_APMRESUMEAUTOMATIC or PBT_APMRESUMESUSPEND))
            Raise("resume");
        else if (_taskbarCreated != 0 && msg == _taskbarCreated) Raise("explorer");
        return IntPtr.Zero;
    }

    /// <summary>
    /// Estas mensagens chegam por SendMessage: chamar o Explorer (COM) aqui dentro dá
    /// RPC_E_CANTCALLOUT_ININPUTSYNCCALL. Avisa depois que a mensagem foi respondida.
    /// </summary>
    private void Raise(string kind) =>
        _source.Dispatcher.BeginInvoke(() => Changed?.Invoke(kind));

    public void Dispose() => _source.Dispose();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegisterWindowMessage(string lpString);
}
