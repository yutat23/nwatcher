using System.ComponentModel;
using System.Windows;

namespace NWatcher.App;

public partial class PersistentAlertWindow : Window
{
    private bool _allowClose;

    public PersistentAlertWindow()
    {
        InitializeComponent();
    }

    public event EventHandler? AcknowledgeAllRequested;

    public event EventHandler? OpenStatusRequested;

    public void CloseForShutdown()
    {
        _allowClose = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            AcknowledgeAllRequested?.Invoke(this, EventArgs.Empty);
            Hide();
        }

        base.OnClosing(e);
    }

    private void AcknowledgeAll_Click(object sender, RoutedEventArgs e)
    {
        AcknowledgeAllRequested?.Invoke(this, EventArgs.Empty);
        Hide();
    }

    private void OpenStatus_Click(object sender, RoutedEventArgs e)
    {
        OpenStatusRequested?.Invoke(this, EventArgs.Empty);
    }
}
