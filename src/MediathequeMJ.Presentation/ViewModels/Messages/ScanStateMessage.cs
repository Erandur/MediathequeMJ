namespace MediathequeMJ.Presentation.ViewModels.Messages;

/// <summary>Début ou fin d'un scan : une fiche modifiée pendant ce temps pourrait être réindexée avec son ancien contenu.</summary>
public sealed record ScanStateMessage(bool IsScanning);
