using System.Drawing;
using System.Windows.Forms;

namespace NWatcher.App.Tray;

public sealed class TrayIconController : IDisposable
{
    private readonly NotifyIcon _notifyIcon;

    public TrayIconController(Action onOpenStatus, Action onExit)
    {
        ArgumentNullException.ThrowIfNull(onOpenStatus);
        ArgumentNullException.ThrowIfNull(onExit);

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add("状態表示", null, (_, _) => onOpenStatus());
        contextMenu.Items.Add("アプリケーション終了", null, (_, _) => onExit());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "NWatcher",
            Visible = true,
            ContextMenuStrip = contextMenu,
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
    }

}
