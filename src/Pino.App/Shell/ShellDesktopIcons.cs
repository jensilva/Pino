using System.Runtime.InteropServices;
using System.Text;
using Pino.Core;

namespace Pino.App.Shell;

/// <summary>
/// Lê e posiciona os ícones da área de trabalho pela interface oficial do Explorer
/// (IShellWindows → IShellBrowser → IFolderView2). Precisa rodar numa thread STA.
/// Se o Explorer reiniciar, a view é descartada e reaberta na próxima chamada.
/// </summary>
internal sealed class ShellDesktopIcons : IDesktopIcons
{
    private IFolderView2? _view;
    private IShellFolder? _folder;
    private readonly DiagnosticLog? _log;
    private string? _lastError;

    public ShellDesktopIcons(DiagnosticLog? log = null) => _log = log;

    /// <summary>Registra a falha (sem repetir a mesma mensagem a cada 2 s) e descarta a view.</summary>
    private void Fail(string stage, Exception ex)
    {
        var msg = $"{stage}: {ex.GetType().Name} 0x{ex.HResult:X8} {ex.Message}";
        if (msg != _lastError) _log?.Write("erro-com", msg);
        _lastError = msg;
        Reset();
    }

    public IReadOnlyList<IconPosition> Read()
    {
        try
        {
            if (!EnsureView()) return Array.Empty<IconPosition>();
            var result = new List<IconPosition>();
            ForEachItem((pidl, id, name) =>
            {
                if (_view!.GetItemPosition(pidl, out var pt) == 0)
                    result.Add(new IconPosition(id, name, pt.X, pt.Y));
            });
            return result;
        }
        catch (Exception ex) when (IsStale(ex))
        {
            Fail("ler", ex);
            return Array.Empty<IconPosition>();
        }
    }

    public void Apply(IReadOnlyList<IconMove> moves)
    {
        if (moves.Count == 0) return;
        var wanted = moves.ToDictionary(m => m.Id, StringComparer.OrdinalIgnoreCase);
        var pidls = new List<IntPtr>();
        var points = new List<POINT>();
        try
        {
            if (!EnsureView()) return;
            ForEachItem((pidl, id, _) =>
            {
                if (wanted.TryGetValue(id, out var m))
                {
                    pidls.Add(pidl);
                    points.Add(new POINT(m.X, m.Y));
                }
            }, keep: p => pidls.Contains(p));
            if (pidls.Count > 0)
            {
                var hr = _view!.SelectAndPositionItems((uint)pidls.Count, pidls.ToArray(), points.ToArray(), ShellConst.SVSI_POSITIONITEM);
                if (hr != 0) _log?.Write("erro-com", $"SelectAndPositionItems 0x{hr:X8}");
            }
        }
        catch (Exception ex) when (IsStale(ex))
        {
            Fail("posicionar", ex);
        }
        finally
        {
            foreach (var p in pidls) Marshal.FreeCoTaskMem(p);
        }
    }

    public void DisableAutoArrange()
    {
        try
        {
            if (EnsureView()) _view!.SetCurrentFolderFlags(ShellConst.FWF_AUTOARRANGE, 0);
        }
        catch (Exception ex) when (IsStale(ex))
        {
            Fail("auto-organizar", ex);
        }
    }

    /// <summary>Percorre os itens; o PIDL é liberado depois do callback, a menos que <paramref name="keep"/> diga para manter.</summary>
    private void ForEachItem(Action<IntPtr, string, string> visit, Func<IntPtr, bool>? keep = null)
    {
        Check(_view!.ItemCount(ShellConst.SVGIO_ALLVIEW, out var count));
        for (var i = 0; i < count; i++)
        {
            if (_view.Item(i, out var pidl) != 0 || pidl == IntPtr.Zero) continue;
            try
            {
                var id = NameOf(pidl, ShellConst.SHGDN_FORPARSING);
                if (id.Length == 0) continue;
                visit(pidl, id, NameOf(pidl, ShellConst.SHGDN_NORMAL));
            }
            finally
            {
                if (keep is null || !keep(pidl)) Marshal.FreeCoTaskMem(pidl);
            }
        }
    }

    private string NameOf(IntPtr pidl, uint flags)
    {
        if (_folder!.GetDisplayNameOf(pidl, flags, out var strret) != 0) return string.Empty;
        var sb = new StringBuilder(1024);
        return ShellConst.StrRetToBufW(ref strret, pidl, sb, (uint)sb.Capacity) == 0 ? sb.ToString() : string.Empty;
    }

    private bool EnsureView()
    {
        if (_view is not null && _folder is not null) return true;

        var type = Type.GetTypeFromCLSID(ShellConst.CLSID_ShellWindows, throwOnError: true)!;
        var windows = (IShellWindows)Activator.CreateInstance(type)!;
        object loc = ShellConst.CSIDL_DESKTOP;
        object root = null!; // VT_EMPTY, como no exemplo oficial em C++
        var found = windows.FindWindowSW(ref loc, ref root, ShellConst.SWC_DESKTOP, out _, ShellConst.SWFO_NEEDDISPATCH, out var disp);
        if (found != 0 || disp is null)
        {
            var msg = $"FindWindowSW 0x{found:X8} (área de trabalho não encontrada)";
            if (msg != _lastError) _log?.Write("erro-com", msg);
            _lastError = msg;
            return false;
        }

        var sid = ShellConst.SID_STopLevelBrowser;
        var iid = ShellConst.IID_IShellBrowser;
        Check(((IServiceProvider)disp).QueryService(ref sid, ref iid, out var browserObj));
        Check(((IShellBrowser)browserObj).QueryActiveShellView(out var viewObj));
        var view = (IFolderView2)viewObj;

        var iidFolder = ShellConst.IID_IShellFolder;
        Check(view.GetFolder(ref iidFolder, out var folderObj));

        _view = view;
        _folder = (IShellFolder)folderObj;
        _lastError = null;
        _log?.Write("com", "área de trabalho conectada");
        return true;
    }

    private void Reset()
    {
        _view = null;
        _folder = null;
    }

    private static void Check(int hr)
    {
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
    }

    // Qualquer falha de COM/Explorer (inclusive HRESULTs mapeados para outras exceções) = view inválida.
    private static bool IsStale(Exception ex) => ex is not OutOfMemoryException;
}
