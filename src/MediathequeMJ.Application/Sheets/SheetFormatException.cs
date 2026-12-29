namespace MediathequeMJ.Application.Sheets;

/// <summary>Fiche non conforme ; le message, en français, est destiné à l'utilisateur.</summary>
public sealed class SheetFormatException(string message) : Exception(message);
