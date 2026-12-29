using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media.Imaging;

namespace MediathequeMJ.Presentation.Services;

/// <summary>
/// Décode les images hors du fil de l'interface et garde les vignettes sur le disque, dans les données de l'application.
/// Les images d'origine sont ouvertes en lecture seule. Le WEBP dépend de l'extension « WebP Image Extension » de Windows.
/// </summary>
public sealed class ImageLoader(string cacheDirectory)
{
    private const int ThumbnailSize = 320;

    // Décoder beaucoup de très grandes cartes à la fois saturerait la mémoire.
    private readonly SemaphoreSlim _slots = new(Math.Clamp(Environment.ProcessorCount / 2, 1, 4));

    /// <summary>Renvoie <c>null</c> si l'image ne peut pas être lue.</summary>
    public Task<BitmapSource?> LoadThumbnailAsync(string path) => RunAsync(() => LoadThumbnail(path));

    /// <summary>Renvoie <c>null</c> si l'image ne peut pas être lue.</summary>
    public Task<BitmapSource?> LoadAsync(string path, int maxSize) => RunAsync(() => Decode(path, maxSize));

    private async Task<BitmapSource?> RunAsync(Func<BitmapSource> load)
    {
        await _slots.WaitAsync();
        try
        {
            return await Task.Run(load);
        }
        catch (Exception)
        {
            // Les codecs lèvent des exceptions très variées (fichier tronqué, codec absent, mémoire) :
            // aucune ne doit arrêter l'application, l'écran affiche « Aperçu indisponible ».
            return null;
        }
        finally
        {
            _slots.Release();
        }
    }

    private BitmapSource LoadThumbnail(string path)
    {
        var file = new FileInfo(path);
        var key = SHA256.HashData(Encoding.UTF8.GetBytes($"{path.ToUpperInvariant()}|{file.Length}|{file.LastWriteTimeUtc.Ticks}"));
        var cachePath = Path.Combine(cacheDirectory, Convert.ToHexString(key) + ".jpg");
        if (File.Exists(cachePath))
        {
            try
            {
                return Decode(cachePath, ThumbnailSize);
            }
            catch (Exception)
            {
                // Vignette endommagée : elle est recréée ci-dessous.
            }
        }

        var thumbnail = Decode(path, ThumbnailSize);
        TrySave(thumbnail, cachePath);
        return thumbnail;
    }

    private static BitmapSource Decode(string path, int maxSize)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
        var (width, height) = (frame.PixelWidth, frame.PixelHeight);
        stream.Position = 0;

        var image = new BitmapImage();
        image.BeginInit();
        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        image.CacheOption = BitmapCacheOption.OnLoad;
        if (width >= height && width > maxSize)
            image.DecodePixelWidth = maxSize;
        else if (height > width && height > maxSize)
            image.DecodePixelHeight = maxSize;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private void TrySave(BitmapSource thumbnail, string cachePath)
    {
        var temporaryPath = $"{cachePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(cacheDirectory);
            var encoder = new JpegBitmapEncoder { QualityLevel = 85 };
            encoder.Frames.Add(BitmapFrame.Create(thumbnail));
            using (var stream = File.Create(temporaryPath))
                encoder.Save(stream);
            File.Move(temporaryPath, cachePath, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Le cache n'est qu'un gain de temps : sans lui, la vignette est recalculée.
        }
    }
}
