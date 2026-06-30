using System.Drawing;
using System.Windows.Forms;

namespace NWatcher.App.Tray;

public sealed class TrayIconController : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly Icon _applicationIcon;

    public TrayIconController(Action onOpenStatus, Action onExit)
    {
        ArgumentNullException.ThrowIfNull(onOpenStatus);
        ArgumentNullException.ThrowIfNull(onExit);

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.Add("状態表示", null, (_, _) => onOpenStatus());
        _contextMenu.Items.Add("アプリケーション終了", null, (_, _) => onExit());
        _applicationIcon = LoadApplicationIcon();

        _notifyIcon = new NotifyIcon
        {
            Icon = _applicationIcon,
            Text = "NWatcher",
            Visible = true,
            ContextMenuStrip = _contextMenu,
        };

        _notifyIcon.MouseClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
            {
                onOpenStatus();
            }
        };
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
        _applicationIcon.Dispose();
    }

    private static Icon LoadApplicationIcon()
    {
        using var stream = typeof(TrayIconController).Assembly.GetManifestResourceStream(
            "NWatcher.App.Assets.nwatcher.ico")
            ?? throw new InvalidOperationException("The application icon resource was not found.");
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }
}
