using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace StereoImageLayers.Cs;

internal static class EmbeddedResourceHelper
{
    public static Stream? OpenStream(string relativePathOrName)
    {
        string normalizedSuffix = "." + relativePathOrName
            .Replace('\\', '.')
            .Replace('/', '.')
            .TrimStart('.');

        var assembly = Assembly.GetExecutingAssembly();
        string? resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name =>
                name.EndsWith(normalizedSuffix, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, relativePathOrName, StringComparison.OrdinalIgnoreCase));

        return resourceName is null ? null : assembly.GetManifestResourceStream(resourceName);
    }

    public static string LoadText(string fileName, string fallbackText)
    {
        using Stream? stream = OpenStream(fileName);
        if (stream is null) return fallbackText;

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public static BitmapImage? LoadBitmap(string relativePath)
    {
        using Stream? stream = OpenStream(relativePath);
        if (stream is null) return null;

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}
