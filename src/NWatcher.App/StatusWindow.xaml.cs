using System.ComponentModel;
using System.Windows;

namespace NWatcher.App;

public partial class StatusWindow : Window
{
    public StatusWindow()
    {
        InitializeComponent();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Keep running in tray when the status window is closed.
        e.Cancel = true;
        Hide();
    }
}
