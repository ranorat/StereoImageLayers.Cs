using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace StereoImageLayers.Cs;

public sealed class StereoControlWindow : Window
{
    private readonly Window _parentWindow;
    private readonly IList<StereoLayer> _layers;
    private readonly Action _onRepaintRequested;
    private readonly StackPanel _scrollContainer;
    private readonly StereoHistoryManager _historyManager = new();

    private Button? _globalUndoBtn;
    private Button? _globalRedoBtn;
    private static string? _lastDirectory;

    public StereoControlWindow(Window parent, IList<StereoLayer> layers, Action onRepaintRequested)
    {
        _parentWindow = parent;
        _layers = layers;
        _onRepaintRequested = onRepaintRequested;

        Title = "コントロールパネル (調整・順序・出力)";
        Width = 850;
        Height = 880;
        Left = 1260;
        Top = 50;
        Owner = parent;

        Closing += (_, e) =>
        {
            if (parent.IsVisible)
            {
                // 親ウィンドウが開いている間は閉じずに最小化/維持（終了は親ウィンドウで制御）
                e.Cancel = true;
                WindowState = WindowState.Minimized;
            }
        };

        var mainGrid = new Grid();
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // --- 上部グローバルツールバー ---
        var topGlobalPanel = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(8, 6, 8, 6)
        };

        var globalSwapBtn = new Button
        {
            Content = "【一括】左右を入れ替える",
            FontWeight = FontWeights.Bold,
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 8, 4)
        };
        globalSwapBtn.Click += (_, _) =>
        {
            SaveToUndoStack();
            foreach (var layer in _layers)
            {
                ApplySwapToLayer(layer);
            }
            _onRepaintRequested();
            RefreshControlPanel();
            UpdateButtonStates();
        };
        topGlobalPanel.Children.Add(globalSwapBtn);

        var globalResetBtn = new Button
        {
            Content = "【一括】すべて数値を0へ",
            FontWeight = FontWeights.Bold,
            Background = new SolidColorBrush(Color.FromRgb(180, 50, 50)),
            Foreground = Brushes.White,
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 8, 4)
        };
        globalResetBtn.Click += (_, _) =>
        {
            SaveToUndoStack();
            foreach (var layer in _layers)
            {
                layer.Parallax = 0;
                layer.OffsetX = 0;
                layer.OffsetY = 0;
                layer.Visible = true;
            }
            _onRepaintRequested();
            RefreshControlPanel();
            UpdateButtonStates();
        };
        topGlobalPanel.Children.Add(globalResetBtn);

        _globalUndoBtn = new Button
        {
            Content = "Undo [0]",
            IsEnabled = false,
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 8, 4)
        };
        _globalUndoBtn.Click += (_, _) =>
        {
            _historyManager.Undo(_layers, () =>
            {
                RefreshControlPanel();
                _onRepaintRequested();
                UpdateButtonStates();
            });
        };
        topGlobalPanel.Children.Add(_globalUndoBtn);

        _globalRedoBtn = new Button
        {
            Content = "Redo [0]",
            IsEnabled = false,
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 8, 4)
        };
        _globalRedoBtn.Click += (_, _) =>
        {
            _historyManager.Redo(_layers, () =>
            {
                RefreshControlPanel();
                _onRepaintRequested();
                UpdateButtonStates();
            });
        };
        topGlobalPanel.Children.Add(_globalRedoBtn);

        var topBorder = new Border
        {
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = topGlobalPanel
        };
        Grid.SetRow(topBorder, 0);
        mainGrid.Children.Add(topBorder);

        // --- 中央スクロール領域 ---
        _scrollContainer = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Margin = new Thickness(10)
        };

        var scrollViewer = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _scrollContainer
        };
        Grid.SetRow(scrollViewer, 1);
        mainGrid.Children.Add(scrollViewer);

        // --- 下部出力バー ---
        var exportGrid = new Grid { Margin = new Thickness(12, 8, 12, 8) };
        exportGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        exportGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        exportGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var versionLabel = new TextBlock
        {
            Text = $"StereoImageLayers.Cs {StereoAdjusterWindow.Version}  [ライセンス]",
            FontSize = 11,
            Foreground = Brushes.DimGray,
            Cursor = Cursors.Hand,
            TextDecorations = TextDecorations.Underline,
            ToolTip = "クリックして著作表記・ライセンスを表示",
            VerticalAlignment = VerticalAlignment.Center
        };
        versionLabel.MouseLeftButtonDown += (_, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                StereoAdjusterWindow.ShowLicenseDialog(this);
                e.Handled = true;
            }
        };
        Grid.SetColumn(versionLabel, 0);
        exportGrid.Children.Add(versionLabel);

        var exportBtn = new Button
        {
            Content = "編集後の画像を出力 (3ファイル一括保存)",
            FontWeight = FontWeights.Bold,
            Background = new SolidColorBrush(Color.FromRgb(40, 120, 40)),
            Foreground = Brushes.White,
            Padding = new Thickness(14, 7, 14, 7)
        };
        exportBtn.Click += (_, _) => ExportCombinedImages();
        Grid.SetColumn(exportBtn, 2);
        exportGrid.Children.Add(exportBtn);

        var bottomBorder = new Border
        {
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = exportGrid
        };
        Grid.SetRow(bottomBorder, 2);
        mainGrid.Children.Add(bottomBorder);

        Content = mainGrid;
        RefreshControlPanel();
    }

    public void SaveToUndoStack()
    {
        _historyManager.PushState(_layers);
        UpdateButtonStates();
    }

    private void UpdateButtonStates()
    {
        if (_globalUndoBtn is not null)
        {
            _globalUndoBtn.Content = $"Undo [{_historyManager.UndoSize}]";
            _globalUndoBtn.IsEnabled = _historyManager.CanUndo;
        }
        if (_globalRedoBtn is not null)
        {
            _globalRedoBtn.Content = $"Redo [{_historyManager.RedoSize}]";
            _globalRedoBtn.IsEnabled = _historyManager.CanRedo;
        }
    }

    public void RefreshControlPanel()
    {
        _scrollContainer.Children.Clear();

        int absoluteMaxImgW = 480;
        int absoluteMaxImgH = 480;
        foreach (var layer in _layers)
        {
            if (layer.LeftImg is not null)
            {
                absoluteMaxImgW = Math.Max(absoluteMaxImgW, layer.LeftImg.PixelWidth);
                absoluteMaxImgH = Math.Max(absoluteMaxImgH, layer.LeftImg.PixelHeight);
            }
            if (layer.RightImg is not null)
            {
                absoluteMaxImgW = Math.Max(absoluteMaxImgW, layer.RightImg.PixelWidth);
                absoluteMaxImgH = Math.Max(absoluteMaxImgH, layer.RightImg.PixelHeight);
            }
        }

        int maxParallax = absoluteMaxImgW / 2;
        int minParallax = -maxParallax;
        int maxOffsetX = absoluteMaxImgW / 2;
        int minOffsetX = -maxOffsetX;
        int maxOffsetY = absoluteMaxImgH / 2;
        int minOffsetY = -maxOffsetY;

        for (int i = 0; i < _layers.Count; i++)
        {
            int index = i;
            var layer = _layers[i];

            layer.Parallax = Math.Clamp(layer.Parallax, minParallax, maxParallax);
            layer.OffsetX = Math.Clamp(layer.OffsetX, minOffsetX, maxOffsetX);
            layer.OffsetY = Math.Clamp(layer.OffsetY, minOffsetY, maxOffsetY);

            var cardGrid = new Grid { Margin = new Thickness(4) };
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) });
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(126) });

            // 1. 左側: ミニプレビュー + 表示チェックボックス
            var leftStack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var previewGrid = new Grid { Width = 98, Height = 48 };
            previewGrid.ColumnDefinitions.Add(new ColumnDefinition());
            previewGrid.ColumnDefinitions.Add(new ColumnDefinition());

            var leftThumb = new Border
            {
                BorderBrush = Brushes.DimGray,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(2),
                Child = new Image { Source = layer.LeftImg, Stretch = Stretch.Fill }
            };
            var rightThumb = new Border
            {
                BorderBrush = Brushes.DimGray,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(2),
                Child = new Image { Source = layer.RightImg, Stretch = Stretch.Fill }
            };
            Grid.SetColumn(leftThumb, 0);
            Grid.SetColumn(rightThumb, 1);
            previewGrid.Children.Add(leftThumb);
            previewGrid.Children.Add(rightThumb);

            var lrLabelGrid = new Grid { Width = 98 };
            lrLabelGrid.ColumnDefinitions.Add(new ColumnDefinition());
            lrLabelGrid.ColumnDefinitions.Add(new ColumnDefinition());
            var lText = new TextBlock { Text = "L", FontSize = 9, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            var rText = new TextBlock { Text = "R", FontSize = 9, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            Grid.SetColumn(lText, 0);
            Grid.SetColumn(rText, 1);
            lrLabelGrid.Children.Add(lText);
            lrLabelGrid.Children.Add(rText);

            var visibleCheck = new CheckBox
            {
                Content = "表示",
                IsChecked = layer.Visible,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };
            visibleCheck.Click += (_, _) =>
            {
                SaveToUndoStack();
                layer.Visible = visibleCheck.IsChecked == true;
                _onRepaintRequested();
            };

            leftStack.Children.Add(previewGrid);
            leftStack.Children.Add(lrLabelGrid);
            leftStack.Children.Add(visibleCheck);
            Grid.SetColumn(leftStack, 0);
            cardGrid.Children.Add(leftStack);

            // 2. 中央: 視差調整 + 位置移動 (X / Y)
            var centerStack = new StackPanel { Margin = new Thickness(8, 0, 8, 0) };

            centerStack.Children.Add(CreateAxisControl(
                title: "視差調整",
                prefix: null,
                min: minParallax,
                max: maxParallax,
                initialValue: layer.Parallax,
                onCommitBeforeChange: SaveToUndoStack,
                onValueChanged: val =>
                {
                    layer.Parallax = val;
                    _onRepaintRequested();
                }));

            centerStack.Children.Add(new TextBlock
            {
                Text = "位置移動 (X / Y)",
                FontSize = 10,
                Margin = new Thickness(0, 4, 0, 1)
            });

            centerStack.Children.Add(CreateAxisControl(
                title: null,
                prefix: "X:",
                min: minOffsetX,
                max: maxOffsetX,
                initialValue: layer.OffsetX,
                onCommitBeforeChange: SaveToUndoStack,
                onValueChanged: val =>
                {
                    layer.OffsetX = val;
                    _onRepaintRequested();
                }));

            centerStack.Children.Add(CreateAxisControl(
                title: null,
                prefix: "Y:",
                min: minOffsetY,
                max: maxOffsetY,
                initialValue: layer.OffsetY,
                onCommitBeforeChange: SaveToUndoStack,
                onValueChanged: val =>
                {
                    layer.OffsetY = val;
                    _onRepaintRequested();
                }));

            Grid.SetColumn(centerStack, 1);
            cardGrid.Children.Add(centerStack);

            // 3. 右側: 2x2 操作ボタン
            var btnGrid = new Grid { VerticalAlignment = VerticalAlignment.Center };
            btnGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
            btnGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition());
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition());

            var upBtn = new Button { Content = "↑", IsEnabled = index > 0, Margin = new Thickness(2) };
            upBtn.Click += (_, _) =>
            {
                SaveToUndoStack();
                var target = _layers[index];
                _layers.RemoveAt(index);
                _layers.Insert(index - 1, target);
                RefreshControlPanel();
                _onRepaintRequested();
            };

            var downBtn = new Button { Content = "↓", IsEnabled = index < _layers.Count - 1, Margin = new Thickness(2) };
            downBtn.Click += (_, _) =>
            {
                SaveToUndoStack();
                var target = _layers[index];
                _layers.RemoveAt(index);
                _layers.Insert(index + 1, target);
                RefreshControlPanel();
                _onRepaintRequested();
            };

            var swapBtn = new Button { Content = "左右入替", FontSize = 11, Margin = new Thickness(2) };
            swapBtn.Click += (_, _) =>
            {
                SaveToUndoStack();
                ApplySwapToLayer(layer);
                RefreshControlPanel();
                _onRepaintRequested();
            };

            var localResetBtn = new Button
            {
                Content = "クリア",
                FontSize = 11,
                Background = new SolidColorBrush(Color.FromRgb(230, 230, 230)),
                Margin = new Thickness(2)
            };
            localResetBtn.Click += (_, _) =>
            {
                SaveToUndoStack();
                layer.ResetToInitial();
                RefreshControlPanel();
                _onRepaintRequested();
            };

            Grid.SetRow(upBtn, 0); Grid.SetColumn(upBtn, 0);
            Grid.SetRow(swapBtn, 0); Grid.SetColumn(swapBtn, 1);
            Grid.SetRow(downBtn, 1); Grid.SetColumn(downBtn, 0);
            Grid.SetRow(localResetBtn, 1); Grid.SetColumn(localResetBtn, 1);

            btnGrid.Children.Add(upBtn);
            btnGrid.Children.Add(swapBtn);
            btnGrid.Children.Add(downBtn);
            btnGrid.Children.Add(localResetBtn);

            Grid.SetColumn(btnGrid, 2);
            cardGrid.Children.Add(btnGrid);

            var groupBox = new GroupBox
            {
                Header = $"【レイヤー順 {i + 1}】 元のセット番号: {layer.OriginalId + 1}",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6),
                Content = cardGrid
            };

            StereoDragAndDropHelper.Attach(groupBox, layer, _parentWindow, () =>
            {
                SaveToUndoStack();
                _onRepaintRequested();
                RefreshControlPanel();
            });

            _scrollContainer.Children.Add(groupBox);
        }
    }

    private static void ApplySwapToLayer(StereoLayer layer)
    {
        int oldParallax = layer.Parallax;
        int oldOffsetX = layer.OffsetX;

        (layer.LeftImg, layer.RightImg) = (layer.RightImg, layer.LeftImg);

        layer.OffsetX = oldOffsetX + oldParallax;
        layer.Parallax = -oldParallax;
    }
    private static UIElement CreateAxisControl(
        string? title,
        string? prefix,
        int min,
        int max,
        int initialValue,
        Action onCommitBeforeChange,
        Action<int> onValueChanged)
    {
        var outer = new StackPanel { Margin = new Thickness(0, 1, 0, 2) };

        if (!string.IsNullOrEmpty(title))
        {
            outer.Children.Add(new TextBlock { Text = title, FontSize = 10, Margin = new Thickness(0, 0, 0, 1) });
        }

        // 0列目: プレフィックス固定幅（prefixなしでも同じ幅を確保して左端を揃える）
        // 1列目: スライダー＋スケール（3本すべて同一幅になる）
        // 2列目: 数値入力ボックス固定幅
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        if (!string.IsNullOrEmpty(prefix))
        {
            var prefixText = new TextBlock
            {
                Text = prefix,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 2, 0, 0)
            };
            Grid.SetColumn(prefixText, 0);
            row.Children.Add(prefixText);
        }

        var sliderColumn = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };

        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = initialValue,
            IsSnapToTickEnabled = false,
            TickFrequency = 1,
            TickPlacement = System.Windows.Controls.Primitives.TickPlacement.BottomRight,
            Ticks = new DoubleCollection { min, 0, max },
            VerticalAlignment = VerticalAlignment.Center
        };

        // 左右端ラベルの幅を揃えて中央「0」を垂直に一致させる
        const double edgeLabelWidth = 42;
        var scaleGrid = new Grid { Margin = new Thickness(2, 0, 2, 0) };
        scaleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(edgeLabelWidth) });
        scaleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        scaleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        scaleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        scaleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(edgeLabelWidth) });

        var minLabel = new TextBlock
        {
            Text = min.ToString(CultureInfo.InvariantCulture),
            FontSize = 9,
            Foreground = Brushes.DimGray,
            HorizontalAlignment = HorizontalAlignment.Left,
            TextAlignment = TextAlignment.Left
        };
        var zeroLabel = new TextBlock
        {
            Text = "0",
            FontSize = 9,
            Foreground = Brushes.DimGray,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };
        var maxLabel = new TextBlock
        {
            Text = max.ToString(CultureInfo.InvariantCulture),
            FontSize = 9,
            Foreground = Brushes.DimGray,
            HorizontalAlignment = HorizontalAlignment.Right,
            TextAlignment = TextAlignment.Right
        };

        Grid.SetColumn(minLabel, 0);
        Grid.SetColumn(zeroLabel, 2);
        Grid.SetColumn(maxLabel, 4);
        scaleGrid.Children.Add(minLabel);
        scaleGrid.Children.Add(zeroLabel);
        scaleGrid.Children.Add(maxLabel);

        sliderColumn.Children.Add(slider);
        sliderColumn.Children.Add(scaleGrid);

        var textBox = new TextBox
        {
            Text = initialValue.ToString(CultureInfo.InvariantCulture),
            Width = 54,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Padding = new Thickness(2, 1, 2, 1)
        };

        bool isUpdating = false;
        bool capturedDragStart = false;

        slider.PreviewMouseLeftButtonDown += (_, _) =>
        {
            capturedDragStart = false;
        };
        slider.PreviewMouseLeftButtonUp += (_, _) =>
        {
            capturedDragStart = false;
        };
        slider.ValueChanged += (_, e) =>
        {
            if (isUpdating) return;
            isUpdating = true;

            if (!capturedDragStart)
            {
                onCommitBeforeChange();
                capturedDragStart = true;
            }

            int val = (int)Math.Round(e.NewValue);
            textBox.Text = val.ToString(CultureInfo.InvariantCulture);
            onValueChanged(val);

            isUpdating = false;
        };

        void ApplyText()
        {
            if (isUpdating) return;
            isUpdating = true;

            if (int.TryParse(textBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                int clamped = Math.Clamp(parsed, min, max);
                onCommitBeforeChange();
                slider.Value = clamped;
                textBox.Text = clamped.ToString(CultureInfo.InvariantCulture);
                onValueChanged(clamped);
            }
            else
            {
                textBox.Text = ((int)Math.Round(slider.Value)).ToString(CultureInfo.InvariantCulture);
            }

            isUpdating = false;
        }

        textBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                ApplyText();
                e.Handled = true;
            }
        };
        textBox.LostKeyboardFocus += (_, _) => ApplyText();

        Grid.SetColumn(sliderColumn, 1);
        Grid.SetColumn(textBox, 2);
        row.Children.Add(sliderColumn);
        row.Children.Add(textBox);

        outer.Children.Add(row);
        return outer;
    }

    private void ExportCombinedImages()
    {
        int maxW = 1, maxH = 1;
        foreach (var layer in _layers)
        {
            if (!layer.Visible) continue;
            if (layer.LeftImg is not null)
            {
                maxW = Math.Max(maxW, layer.LeftImg.PixelWidth);
                maxH = Math.Max(maxH, layer.LeftImg.PixelHeight);
            }
            if (layer.RightImg is not null)
            {
                maxW = Math.Max(maxW, layer.RightImg.PixelWidth);
                maxH = Math.Max(maxH, layer.RightImg.PixelHeight);
            }
        }

        int cx = maxW / 2;
        int cy = maxH / 2;

        int minWorkX = 0, maxWorkX = maxW;
        int minWorkY = 0, maxWorkY = maxH;

        foreach (var layer in _layers)
        {
            if (!layer.Visible) continue;
            if (layer.LeftImg is not null)
            {
                int iw = layer.LeftImg.PixelWidth;
                int ih = layer.LeftImg.PixelHeight;
                minWorkX = Math.Min(minWorkX, cx - (iw / 2) + layer.OffsetX);
                maxWorkX = Math.Max(maxWorkX, cx - (iw / 2) + layer.OffsetX + iw);
                minWorkY = Math.Min(minWorkY, cy - (ih / 2) + layer.OffsetY);
                maxWorkY = Math.Max(maxWorkY, cy - (ih / 2) + layer.OffsetY + ih);
            }
            if (layer.RightImg is not null)
            {
                int iw = layer.RightImg.PixelWidth;
                int ih = layer.RightImg.PixelHeight;
                minWorkX = Math.Min(minWorkX, cx - (iw / 2) + layer.Parallax + layer.OffsetX);
                maxWorkX = Math.Max(maxWorkX, cx - (iw / 2) + layer.Parallax + layer.OffsetX + iw);
                minWorkY = Math.Min(minWorkY, cy - (ih / 2) + layer.OffsetY);
                maxWorkY = Math.Max(maxWorkY, cy - (ih / 2) + layer.OffsetY + ih);
            }
        }

        int workW = Math.Max(1, maxWorkX - minWorkX);
        int workH = Math.Max(1, maxWorkY - minWorkY);

        var leftVisual = new DrawingVisual();
        using (var dc = leftVisual.RenderOpen())
        {
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                var layer = _layers[i];
                if (!layer.Visible || layer.LeftImg is null) continue;
                int iw = layer.LeftImg.PixelWidth;
                int ih = layer.LeftImg.PixelHeight;
                dc.DrawImage(layer.LeftImg, new Rect(cx - (iw / 2) + layer.OffsetX - minWorkX, cy - (ih / 2) + layer.OffsetY - minWorkY, iw, ih));
            }
        }
        var finalLeft = RenderToBitmap(leftVisual, workW, workH);

        var rightVisual = new DrawingVisual();
        using (var dc = rightVisual.RenderOpen())
        {
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                var layer = _layers[i];
                if (!layer.Visible || layer.RightImg is null) continue;
                int iw = layer.RightImg.PixelWidth;
                int ih = layer.RightImg.PixelHeight;
                dc.DrawImage(layer.RightImg, new Rect(cx - (iw / 2) + layer.Parallax + layer.OffsetX - minWorkX, cy - (ih / 2) + layer.OffsetY - minWorkY, iw, ih));
            }
        }
        var finalRight = RenderToBitmap(rightVisual, workW, workH);

        bool? includeDots = AskIncludeStereoDots();
        if (includeDots is null) return;

        int padTop = includeDots == true ? 24 : 0;
        var combinedVisual = new DrawingVisual();
        using (var dc = combinedVisual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(25, 25, 25)), null, new Rect(0, 0, workW * 2.0, workH + padTop));
            dc.DrawImage(finalLeft, new Rect(0, padTop, workW, workH));
            dc.DrawImage(finalRight, new Rect(workW, padTop, workW, workH));

            if (includeDots == true)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(200, 200, 200)), null, new Rect(0, 0, workW * 2.0, padTop));
                StereoCanvasElement.DrawStereoDot(dc, workW / 2.0, padTop / 2.0);
                StereoCanvasElement.DrawStereoDot(dc, workW + workW / 2.0, padTop / 2.0);
            }
        }
        var combined = RenderToBitmap(combinedVisual, workW * 2, workH + padTop);

        string timestamp = DateTime.Now.ToString("_yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var dialog = new SaveFileDialog
        {
            Title = "保存先フォルダを選択してファイル名を入力してください",
            Filter = "PNG 画像 (*.png)|*.png",
            FileName = $"stereo_result{timestamp}.png",
            OverwritePrompt = true
        };
        if (!string.IsNullOrEmpty(_lastDirectory) && Directory.Exists(_lastDirectory))
        {
            dialog.InitialDirectory = _lastDirectory;
        }

        if (dialog.ShowDialog(this) == true)
        {
            string fullPath = dialog.FileName;
            _lastDirectory = Path.GetDirectoryName(fullPath);

            string basePath = fullPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                ? fullPath[..^4]
                : fullPath;

            SavePng(finalLeft, $"{basePath}_left.png");
            SavePng(finalRight, $"{basePath}_right.png");
            SavePng(combined, $"{basePath}_combined.png");

            MessageBox.Show(this, "画像を保存しました！", "出力完了", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private bool? AskIncludeStereoDots()
    {
        var dialog = new Window
        {
            Title = "補助点の選択",
            Width = 360,
            Height = 155,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            ResizeMode = ResizeMode.NoResize
        };

        bool? choice = null;
        var panel = new StackPanel { Margin = new Thickness(14) };
        panel.Children.Add(new TextBlock
        {
            Text = "左右結合画像に立体視用の補助点を含めますか？",
            Margin = new Thickness(0, 0, 0, 14)
        });

        var btnRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var withDotsBtn = new Button { Content = "補助点あり (With Dots)", Width = 135, Margin = new Thickness(0, 0, 8, 0) };
        withDotsBtn.Click += (_, _) => { choice = true; dialog.DialogResult = true; };

        var noDotsBtn = new Button { Content = "補助点なし (No Dots)", Width = 135 };
        noDotsBtn.Click += (_, _) => { choice = false; dialog.DialogResult = true; };

        btnRow.Children.Add(withDotsBtn);
        btnRow.Children.Add(noDotsBtn);
        panel.Children.Add(btnRow);

        dialog.Content = panel;
        dialog.ShowDialog();
        return choice;
    }

    private static RenderTargetBitmap RenderToBitmap(DrawingVisual visual, int pixelWidth, int pixelHeight)
    {
        var rtb = new RenderTargetBitmap(pixelWidth, pixelHeight, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();
        return rtb;
    }

    private static void SavePng(BitmapSource source, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write);
        encoder.Save(stream);
    }
}
