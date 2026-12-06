using System.Windows;

namespace StereoImageLayers.Cs;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var dialog = new LayerCountDialog(defaultValue: 5, minValue: 3, maxValue: 20);
        bool? result = dialog.ShowDialog();
        if (result != true)
        {
            Shutdown(0);
            return;
        }

        var mainWindow = new StereoAdjusterWindow(dialog.LayerCount);
        MainWindow = mainWindow;
        mainWindow.Show();
    }
}
