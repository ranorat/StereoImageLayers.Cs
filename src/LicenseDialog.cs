using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace StereoImageLayers.Cs;

public sealed class LicenseDialog : Window
{
    public LicenseDialog(Window owner)
    {
        Title = "著作表記・ライセンス情報";
        Width = 740;
        Height = 460;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Owner = owner;
        ResizeMode = ResizeMode.CanResizeWithGrip;
        Background = Brushes.White;

        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var headerText = new TextBlock
        {
            Text = $"ステレオ画像レイヤーズ ({StereoAdjusterWindow.Version}) - 著作表記・使用ライブラリ",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 10)
        };
        Grid.SetRow(headerText, 0);
        root.Children.Add(headerText);

        var licenseTextBox = new TextBox
        {
            Text = BuildLicenseText(),
            IsReadOnly = true,
            TextWrapping = TextWrapping.NoWrap, // 1行の途中で折り返さず元の改行を維持したい場合
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new FontFamily("Consolas, Meiryo UI"),
            FontSize = 11.5,
            Padding = new Thickness(10),
            Background = new SolidColorBrush(Color.FromRgb(250, 250, 250))
        };
        Grid.SetRow(licenseTextBox, 1);
        root.Children.Add(licenseTextBox);

        var closeButton = new Button
        {
            Content = "閉じる",
            Width = 96,
            Height = 30,
            HorizontalAlignment = HorizontalAlignment.Right,
            IsCancel = true,
            IsDefault = true,
            Margin = new Thickness(0, 12, 0, 0)
        };
        closeButton.Click += (_, _) => Close();
        Grid.SetRow(closeButton, 2);
        root.Children.Add(closeButton);

        Content = root;
    }

    private static string BuildLicenseText()
    {
        const string fallbackText = """
            【本ソフトウェア】
            StereoImageLayers.Cs
            Copyright (c) 2026 ranorat

            License: MIT License

            Permission is hereby granted, free of charge, to any person obtaining a copy
            of this software and associated documentation files (the "Software"), to deal
            in the Software without restriction, including without limitation the rights
            to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
            copies of the Software, and to permit persons to whom the Software is
            furnished to do so, subject to the following conditions:

            The above copyright notice and this permission notice shall be included in all
            copies or substantial portions of the Software.

            THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
            IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
            FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
            AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
            LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
            OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
            SOFTWARE.

            ------------------------------------------------------------

            【使用しているフレームワーク・ライブラリ】

            1. .NET / Windows Presentation Foundation (WPF)
               Copyright (c) .NET Foundation and Contributors
               License: MIT License
               https://github.com/dotnet/runtime
               https://github.com/dotnet/wpf
            """;

        return EmbeddedResourceHelper.LoadText("LICENSE.txt", fallbackText);
    }

}
