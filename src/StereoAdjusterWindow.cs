using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StereoImageLayers.Cs;

public sealed class StereoAdjusterWindow : Window
{
    public const string Version = "v1.0.8";

    private readonly int _layerCount;
    private readonly List<StereoLayer> _layers = new();
    private readonly StereoCanvasElement _displayElement;
    private StereoControlWindow? _controlWindow;

    public StereoAdjusterWindow(int numSets)
    {
        _layerCount = Math.Clamp(numSets, 3, 20);

        Title = $"ステレオ画像レイヤーズ (表示ウィンドウ) - セット数: {_layerCount}";
        Width = 1200;
        Height = 800;
        Left = 50;
        Top = 50;

        for (int i = 0; i < _layerCount; i++)
        {
            var layer = new StereoLayer(i);
            CreateDefaultPlaceholder(layer, i);
            _layers.Add(layer);
        }

        // 上部メニューバー領域 + 描画キャンバス
        var rootDock = new DockPanel
        {
            LastChildFill = true
        };

        var menuBar = new Menu
        {
            Background = new SolidColorBrush(Color.FromRgb(240, 240, 240)),
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(4, 2, 4, 2)
        };
        DockPanel.SetDock(menuBar, Dock.Top);

        var reopenControlPanelItem = new MenuItem
        {
            Header = "コントロールパネルを表示",
            FontWeight = FontWeights.SemiBold,
            Padding = new Thickness(8, 3, 8, 3)
        };
        reopenControlPanelItem.Click += (_, _) => ShowControlPanel();

        var licenseItem = new MenuItem
        {
            Header = "ライセンス・著作表記",
            Padding = new Thickness(8, 3, 8, 3)
        };
        licenseItem.Click += (_, _) => ShowLicenseDialog(this);

        menuBar.Items.Add(reopenControlPanelItem);
        menuBar.Items.Add(licenseItem);

        rootDock.Children.Add(menuBar);

        _displayElement = new StereoCanvasElement(_layers);
        rootDock.Children.Add(_displayElement);

        Content = rootDock;

        StereoDragAndDropHelper.Attach(_displayElement, _layers[0], this, () =>
        {
            _displayElement.InvalidateVisual();
            _controlWindow?.RefreshControlPanel();
        });

        Loaded += (_, _) =>
        {
            ShowControlPanel();
        };

        Closed += (_, _) =>
        {
            Application.Current.Shutdown();
        };
    }

    public void ShowControlPanel()
    {
        if (!IsLoaded) return;

        if (_controlWindow is null)
        {
            _controlWindow = new StereoControlWindow(this, _layers, () => _displayElement.InvalidateVisual());
        }

        if (!_controlWindow.IsVisible)
        {
            _controlWindow.Show();
        }

        if (_controlWindow.WindowState == WindowState.Minimized)
        {
            _controlWindow.WindowState = WindowState.Normal;
        }

        _controlWindow.Activate();
        _controlWindow.RefreshControlPanel();
    }
    private static void CreateDefaultPlaceholder(StereoLayer layer, int index)
    {
        const int defaultW = 480;
        const int defaultH = 480;

        if (index == 0)
        {
            BitmapSource? imgL = EmbeddedResourceHelper.LoadBitmap("Resources/Images/image1.png");
            BitmapSource? imgR = EmbeddedResourceHelper.LoadBitmap("Resources/Images/image2.png");

            imgL ??= StereoDragAndDropHelper.CreateTransparentBitmap(defaultW, defaultH);
            imgR ??= StereoDragAndDropHelper.CreateTransparentBitmap(defaultW, defaultH);

            layer.LeftImg = imgL;
            layer.RightImg = imgR;
            layer.CommitInitialImages();
        }
        else
        {
            layer.LeftImg = StereoDragAndDropHelper.CreateTransparentBitmap(defaultW, defaultH);
            layer.RightImg = StereoDragAndDropHelper.CreateTransparentBitmap(defaultW, defaultH);
            layer.CommitInitialImages();
        }
    }
    private static BitmapSource? TryLoadPackResource(string relativePath)
    {
        try
        {
            var uri = new Uri($"pack://application:,,,{relativePath}", UriKind.Absolute);
            var streamInfo = Application.GetResourceStream(uri);
            if (streamInfo is null) return null;

            using var stream = streamInfo.Stream;
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    public static void ShowLicenseDialog(Window owner)
    {
        var dialog = new LicenseDialog(owner);
        dialog.ShowDialog();
    }
}
