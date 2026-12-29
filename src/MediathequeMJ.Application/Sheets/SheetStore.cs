using System.Security.Cryptography;
using MediathequeMJ.Domain.Entities;
using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Application.Sheets;

/// <summary>Résultat de la lecture d'une fiche. <c>Version</c> est l'empreinte du fichier, <c>null</c> s'il n'existe pas.</summary>
public sealed record SheetReadResult(SheetState State, MapSheet? Sheet, string? Error, string? Version);

/// <summary>Lit et écrit les fiches sur le disque. Seul endroit de l'application qui écrit dans les dossiers d'images.</summary>
public sealed class SheetStore
{
    public const string Suffix = ".fiche.json";

    public static string GetSheetPath(string imagePath) => imagePath + Suffix;

    /// <summary>Ne lève pas d'exception pour une fiche absente, invalide ou illisible : l'état le signale.</summary>
    public SheetReadResult Read(string imagePath)
    {
        byte[] content;
        try
        {
            content = ReadBytes(GetSheetPath(imagePath));
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new SheetReadResult(SheetState.Missing, null, null, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new SheetReadResult(SheetState.Invalid, null, "Fiche inaccessible : fichier verrouillé ou accès refusé.", "inaccessible");
        }

        var version = Convert.ToHexString(SHA256.HashData(content));
        try
        {
            return new SheetReadResult(SheetState.Valid, SheetSerializer.Parse(content), null, version);
        }
        catch (SheetFormatException exception)
        {
            return new SheetReadResult(SheetState.Invalid, null, $"Fiche invalide : {exception.Message}", version);
        }
    }

    /// <summary>Passe par un fichier temporaire : une coupure pendant l'écriture ne peut pas tronquer la fiche existante.</summary>
    public void Write(string imagePath, MapSheet sheet)
    {
        var sheetPath = GetSheetPath(imagePath);
        var exists = File.Exists(sheetPath);
        var content = SheetSerializer.Serialize(sheet, exists ? ReadBytes(sheetPath) : null);
        var temporaryPath = $"{sheetPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            if (exists)
                File.Replace(temporaryPath, sheetPath, null, ignoreMetadataErrors: true);
            else
                File.Move(temporaryPath, sheetPath);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static byte[] ReadBytes(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
