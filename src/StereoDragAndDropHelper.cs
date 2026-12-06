using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace StereoImageLayers.Cs;

public static class StereoDragAndDropHelper
{
    public static void Attach(UIElement element, StereoLayer targetLayer, Window ownerWindow, Action onUpdate)
    {
        element.AllowDrop = true;
        element.Drop += (_, e) =>
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;

            e.Handled = true;

            try
            {
                bool sizeMismatch = false;

                if (files.Length >= 2)
                {
                    var left = LoadBitmap(files[0]);
                    var right = LoadBitmap(files[1]);
                    if (left is not null && right is not null)
                    {
                        if (left.PixelWidth != right.PixelWidth || left.PixelHeight != right.PixelHeight)
                        {
                            sizeMismatch = true;
                        }
                        targetLayer.LeftImg = left;
                        targetLayer.RightImg = right;
                    }
                }
                else
                {
                    var img = LoadBitmap(files[0]);
                    if (img is not null)
                    {
                        var choice = AskAssignChoice(ownerWindow);
                        if (choice == AssignChoice.Left)
                        {
                            targetLayer.LeftImg = img;
                            if (targetLayer.RightImg is not null &&
                                (img.PixelWidth != targetLayer.RightImg.PixelWidth || img.PixelHeight != targetLayer.RightImg.PixelHeight))
                            {
                                sizeMismatch = true;
                            }
                        }
                        else if (choice == AssignChoice.Right)
                        {
                            targetLayer.RightImg = img;
                            if (targetLayer.LeftImg is not null &&
                                (img.PixelWidth != targetLayer.LeftImg.PixelWidth || img.PixelHeight != targetLayer.LeftImg.PixelHeight))
                            {
                                sizeMismatch = true;
                            }
                        }
                        else if (choice == AssignChoice.Both)
                        {
                            targetLayer.LeftImg = img;
                            targetLayer.RightImg = CloneBitmap(img);
                        }
                    }
                }

                targetLayer.CommitInitialImages();

                if (sizeMismatch)
                {
                    int lw = targetLayer.LeftImg?.PixelWidth ?? 0;
                    int lh = targetLayer.LeftImg?.PixelHeight ?? 0;
                    int rw = targetLayer.RightImg?.PixelWidth ?? 0;
                    int rh = targetLayer.RightImg?.PixelHeight ?? 0;
                    MessageBox.Show(
                        ownerWindow,
                        $"警告: 左右の画像の解像度が一致していません！\n\n左: {lw}x{lh} px\n右: {rw}x{rh} px",
                        "解像度不一致の警告",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }

                onUpdate();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ownerWindow,
                    $"画像の読み込み中にエラーが発生しました:\n{ex.Message}",
                    "読み込みエラー",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        };
    }

    public static BitmapSource? LoadBitmap(string filePath)
    {
        if (!File.Exists(filePath)) return null;

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(Path.GetFullPath(filePath), UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    public static WriteableBitmap CreateTransparentBitmap(int width, int height)
    {
        var wb = new WriteableBitmap(width, height, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null);
        wb.Freeze();
        return wb;
    }

    private static BitmapSource CloneBitmap(BitmapSource source)
    {
        var wb = new WriteableBitmap(source);
        wb.Freeze();
        return wb;
    }

    private enum AssignChoice
    {
        Cancel,
        Left,
        Right,
        Both
    }

    private static AssignChoice AskAssignChoice(Window owner)
    {
        var dialog = new Window
        {
            Title = "画像の割り当て確認",
            Width = 340,
            Height = 155,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = owner,
            ResizeMode = ResizeMode.NoResize
        };

        var result = AssignChoice.Cancel;
        var panel = new System.Windows.Controls.StackPanel { Margin = new Thickness(14) };
        panel.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = "ドロップされた画像をどちらに割り当てますか？",
            Margin = new Thickness(0, 0, 0, 14)
        });

        var btnRow = new System.Windows.Controls.StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var leftBtn = new System.Windows.Controls.Button { Content = "左画像", Width = 80, Margin = new Thickness(0, 0, 6, 0) };
        leftBtn.Click += (_, _) => { result = AssignChoice.Left; dialog.DialogResult = true; };

        var rightBtn = new System.Windows.Controls.Button { Content = "右画像", Width = 80, Margin = new Thickness(0, 0, 6, 0) };
        rightBtn.Click += (_, _) => { result = AssignChoice.Right; dialog.DialogResult = true; };

        var bothBtn = new System.Windows.Controls.Button { Content = "左右両方", Width = 85 };
        bothBtn.Click += (_, _) => { result = AssignChoice.Both; dialog.DialogResult = true; };

        btnRow.Children.Add(leftBtn);
        btnRow.Children.Add(rightBtn);
        btnRow.Children.Add(bothBtn);
        panel.Children.Add(btnRow);

        dialog.Content = panel;
        dialog.ShowDialog();
        return result;
    }
}
