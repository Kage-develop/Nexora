using System.IO;
using ImageMagick;

namespace Nexora;

record Options(string? Format = null, uint Width = 0, uint Height = 0, bool KeepRatio = true,
    uint Quality = 0, uint Scale = 0, string? Action = null, bool Compress = false, bool RemoveGps = false);

static class Converter
{
    static readonly string[] Allowed = ["jpg", "jpeg", "png", "webp", "avif", "tif", "tiff", "bmp", "heic"];

    public static void Run(string input, Options o)
    {
        var source = Path.GetExtension(input).TrimStart('.').ToLowerInvariant();
        if (!Allowed.Contains(source))
            throw new NotSupportedException("This file type is not supported.");

        var extension = o.Format ?? (source == "heic" ? "jpg" : source);
        var format = extension switch
        {
            "png" => MagickFormat.Png,
            "webp" => MagickFormat.WebP,
            "avif" => MagickFormat.Avif,
            "tif" or "tiff" => MagickFormat.Tiff,
            "bmp" => MagickFormat.Bmp,
            "ico" => MagickFormat.Ico,
            _ => MagickFormat.Jpeg
        };

        using var image = new MagickImage(input);
        image.AutoOrient();

        if (o.Scale > 0) image.Resize(new Percentage(o.Scale));
        switch (o.Action)
        {
            case "rotl": image.Rotate(270); break;
            case "rotr": image.Rotate(90); break;
            case "mirror": image.Flop(); break;
            case "gray": image.Grayscale(); break;
            case "noexif":
                image.RemoveProfile("exif");
                image.RemoveProfile("xmp");
                image.RemoveProfile("iptc");
                break;
        }
        // ICO en fazla 256 piksel olabilir
        if (format == MagickFormat.Ico) image.Resize(new MagickGeometry(256, 256) { Greater = true });
        if (o.Width > 0 && o.Height > 0)
        {
            // Oran kilitliyse resim bu kutunun içine sığdırılır
            image.Resize(new MagickGeometry(o.Width, o.Height) { IgnoreAspectRatio = !o.KeepRatio });
        }

        if (o.RemoveGps)
        {
            var exif = image.GetExifProfile();
            if (exif is not null)
            {
                foreach (var value in exif.Values.Where(v => v.Tag.ToString().StartsWith("GPS")).ToList())
                    exif.RemoveValue(value.Tag);
                image.SetProfile(exif);
            }
            image.RemoveProfile("xmp"); // XMP içinde de konum olabilir
        }

        if (format == MagickFormat.Jpeg && image.HasAlpha)
        {
            image.BackgroundColor = MagickColors.White;
            image.Alpha(AlphaOption.Remove);
        }
        if (o.Quality > 0) image.Quality = o.Quality;
        else if (o.Format is not null && format != MagickFormat.Png) image.Quality = 90;

        if (o.Compress && format != MagickFormat.Png) image.Quality = 75;

        var suffix = o.Compress ? "small" : o.RemoveGps ? "nogps" : o.Action is not null ? "edited" : o.Scale > 0 || o.Width > 0 ? "resized" : "converted";
        var (path, stream) = CreateOutput(input, suffix, extension);
        try
        {
            using (stream) image.Write(stream, format);
            if (o.Compress)
            {
                if (format == MagickFormat.Png) new ImageOptimizer().LosslessCompress(path);
                if (new FileInfo(path).Length >= new FileInfo(input).Length)
                    throw new InvalidOperationException("This file cannot be made any smaller.");
            }
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    // Seçilen resimleri (ada göre sıralı) tek PDF yapar
    public static void ToPdf(List<string> files)
    {
        using var pages = new MagickImageCollection();
        foreach (var file in files.OrderBy(f => f))
        {
            var page = new MagickImage(file);
            page.AutoOrient();
            pages.Add(page);
        }
        var (path, stream) = CreateOutput(files.OrderBy(f => f).First(), "merged", "pdf");
        try { using (stream) pages.Write(stream, MagickFormat.Pdf); }
        catch { File.Delete(path); throw; }
    }

    public static (string, FileStream) CreateOutput(string input, string suffix, string extension)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(input))!;
        var name = Path.GetFileNameWithoutExtension(input);
        for (var i = 1; ; i++)
        {
            var number = i == 1 ? "" : $"_{i}";
            var path = Path.Combine(folder, $"{name}_{suffix}{number}.{extension}");
            try { return (path, new FileStream(path, FileMode.CreateNew)); }
            catch (IOException) when (File.Exists(path)) { }
        }
    }
}
