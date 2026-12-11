using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace Pino.App.Ui;

/// <summary>
/// Mantém a janela no nível da área de trabalho: logo acima dela e atrás de todas as outras janelas, fora da barra
/// de tarefas e do Alt+Tab. Quando a própria área de trabalho ganha foco (ex.: Win+D),
/// sobe para continuar visível.
/// </summary>
internal sealed class DesktopLevelWindow
{
    private readonly Window _window;
    private IntPtr _hwnd;
    private bool _desktopFocused;
    private WinEventDelegate? _callback;
    private IntPtr _hook;

    private DesktopLevelWindow(Window window) => _window = window;

    public static void Attach(Window window)
    {
        var helper = new DesktopLevelWindow(window);
        window.SourceInitialized += (_, _) => helper.Init();
        window.Closed += (_, _) => helper.Detach();
    }

    private void Init()
    {
        _hwnd = new WindowInteropHelper(_window).Handle;
        var ex = GetWindowLongPtr(_hwnd, GWL_EXSTYLE).ToInt64();
        ex = (ex | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW;
        SetWindowLongPtr(_hwnd, GWL_EXSTYLE, new IntPtr(ex));
        HwndSource.FromHwnd(_hwnd)!.AddHook(Hook);

        _callback = OnForeground;
        _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _callback, 0, 0, WINEVENT_OUTOFCONTEXT);
        SendToBottom();
    }

    private void Detach()
    {
        if (_hook != IntPtr.Zero) UnhookWinEvent(_hook);
    }

    private void OnForeground(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (hwnd == _hwnd) return;
        var cls = new StringBuilder(64);
        GetClassName(hwnd, cls, cls.Capacity);
        var name = cls.ToString();
        _desktopFocused = name is "WorkerW" or "Progman";
        if (_desktopFocused)
            SetWindowPos(_hwnd, HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        else
            SendToBottom();
    }

    private void SendToBottom()
    {
        var after = SlotAboveDesktop();
        if (after != _hwnd)
            SetWindowPos(_hwnd, after, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    /// <summary>
    /// Janela logo acima da janela que hospeda os ícones (Progman ou WorkerW com SHELLDLL_DefView).
    /// Ficar ali (e não em HWND_BOTTOM) evita o botão sumir atrás da própria área de trabalho.
    /// </summary>
    private IntPtr SlotAboveDesktop()
    {
        var host = IntPtr.Zero;
        EnumWindows((w, _) =>
        {
            if (FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { host = w; return false; }
            return true;
        }, IntPtr.Zero);
        if (host == IntPtr.Zero) return HWND_BOTTOM;
        var prev = GetWindow(host, GW_HWNDPREV);
        return prev == IntPtr.Zero ? HWND_TOP : prev;
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_WINDOWPOSCHANGING && !_desktopFocused)
        {
            var pos = Marshal.PtrToStructure<WINDOWPOS>(lParam);
            var after = SlotAboveDesktop();
            if (after == _hwnd) pos.flags |= SWP_NOZORDER;
            else { pos.hwndInsertAfter = after; pos.flags &= ~SWP_NOZORDER; }
            Marshal.StructureToPtr(pos, lParam, false);
        }
        return IntPtr.Zero;
    }

    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TOOLWINDOW = 0x00000080;
    private const long WS_EX_APPWINDOW = 0x00040000;
    private const int WM_WINDOWPOSCHANGING = 0x0046;
    private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010;
    private const uint EVENT_SYSTEM_FOREGROUND = 0x0003, WINEVENT_OUTOFCONTEXT = 0;
    private static readonly IntPtr HWND_BOTTOM = new(1);
    private static readonly IntPtr HWND_TOP = IntPtr.Zero;

    [StructLayout(LayoutKind.Sequential)]
    private struct WINDOWPOS
    {
        public IntPtr hwnd, hwndInsertAfter;
        public int x, y, cx, cy;
        public uint flags;
    }

    private const uint GW_HWNDPREV = 3;
    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string? title);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);

    private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    [DllImport("user32.dll")] private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr hmod, WinEventDelegate cb, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int max);
}
