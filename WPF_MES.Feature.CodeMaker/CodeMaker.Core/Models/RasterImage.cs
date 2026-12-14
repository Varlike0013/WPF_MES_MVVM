namespace CodeMaker.Core.Models;

/// <summary>
/// 与 UI 框架无关的 BGRA32 位图数据，其他程序可直接转换为 BitmapSource / Bitmap。
/// </summary>
public sealed class RasterImage
{
    public RasterImage(byte[] pixels, int width, int height)
    {
        if (pixels is null) throw new ArgumentNullException(nameof(pixels));
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "宽高必须大于 0。");
        if (pixels.Length != width * height * 4)
            throw new ArgumentException("像素数据长度与宽高不匹配（BGRA32）。", nameof(pixels));

        Pixels = pixels;
        Width = width;
        Height = height;
    }

    public byte[] Pixels { get; }

    public int Width { get; }

    public int Height { get; }
}
