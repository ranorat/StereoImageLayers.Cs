using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace StereoImageLayers.Cs;

public sealed class LayerCountDialog : Window
{
    private readonly TextBox _inputBox;
    private readonly TextBlock _errorText;

    public int LayerCount { get; private set; } = 5;

    public LayerCountDialog(int defaultValue = 5, int minValue = 3, int maxValue = 20)
    {
        LayerCount = Math.Clamp(defaultValue, minValue, maxValue);

        Title = "レイヤー数の設定";
        Width = 380;
        Height = 200;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;
        Background = System.Windows.Media.Brushes.White;

        var root = new Grid { Margin = new Thickness(18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var titleLabel = new TextBlock
        {
            Text = $"作成するレイヤー数を入力してください（{minValue} ～ {maxValue}）",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 10)
        };
        Grid.SetRow(titleLabel, 0);
        root.Children.Add(titleLabel);

        _inputBox = new TextBox
        {
            Text = LayerCount.ToString(CultureInfo.InvariantCulture),
            FontSize = 14,
            Padding = new Thickness(8, 5, 8, 5),
            HorizontalContentAlignment = HorizontalAlignment.Right
        };
        _inputBox.SelectAll();
        Grid.SetRow(_inputBox, 1);
        root.Children.Add(_inputBox);

        _errorText = new TextBlock
        {
            Foreground = System.Windows.Media.Brushes.Crimson,
            FontSize = 11.5,
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(_errorText, 2);
        root.Children.Add(_errorText);

        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0)
        };

        var okButton = new Button
        {
            Content = "起動",
            Width = 90,
            Height = 30,
            IsDefault = true,
            Margin = new Thickness(0, 0, 8, 0)
        };
        okButton.Click += (_, _) =>
        {
            if (!int.TryParse(_inputBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ||
                value < minValue || value > maxValue)
            {
                _errorText.Text = $"{minValue} 以上 {maxValue} 以下の整数を入力してください。";
                _inputBox.Focus();
                _inputBox.SelectAll();
                return;
            }

            LayerCount = value;
            DialogResult = true;
        };

        var cancelButton = new Button
        {
            Content = "キャンセル",
            Width = 90,
            Height = 30,
            IsCancel = true
        };

        buttonPanel.Children.Add(okButton);
        buttonPanel.Children.Add(cancelButton);
        Grid.SetRow(buttonPanel, 4);
        root.Children.Add(buttonPanel);

        Content = root;
        Loaded += (_, _) => _inputBox.Focus();
    }
}
