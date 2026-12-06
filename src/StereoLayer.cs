using System.Windows.Media.Imaging;

namespace StereoImageLayers.Cs;

public sealed class StereoLayer
{
    public int OriginalId { get; }
    public BitmapSource? LeftImg { get; set; }
    public BitmapSource? RightImg { get; set; }

    private BitmapSource? _initialLeftImg;
    private BitmapSource? _initialRightImg;

    public int Parallax { get; set; }
    public int OffsetX { get; set; }
    public int OffsetY { get; set; }
    public bool Visible { get; set; } = true;
    public bool IsSwapped { get; set; }

    public StereoLayer(int id)
    {
        OriginalId = id;
    }

    public StereoLayer(int id, BitmapSource? left, BitmapSource? right)
    {
        OriginalId = id;
        LeftImg = left;
        RightImg = right;
        _initialLeftImg = left;
        _initialRightImg = right;
    }

    public void CommitInitialImages()
    {
        _initialLeftImg = LeftImg;
        _initialRightImg = RightImg;
    }

    public void ResetToInitial()
    {
        LeftImg = _initialLeftImg;
        RightImg = _initialRightImg;
        Parallax = 0;
        OffsetX = 0;
        OffsetY = 0;
        Visible = true;
        IsSwapped = false;
    }

    public StereoLayer Copy()
    {
        return new StereoLayer(OriginalId)
        {
            _initialLeftImg = _initialLeftImg,
            _initialRightImg = _initialRightImg,
            LeftImg = LeftImg,
            RightImg = RightImg,
            Parallax = Parallax,
            OffsetX = OffsetX,
            OffsetY = OffsetY,
            Visible = Visible,
            IsSwapped = IsSwapped
        };
    }
}
