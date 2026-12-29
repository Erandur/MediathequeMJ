using MediathequeMJ.Application.Maps;
using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Presentation.ViewModels.Display;

/// <summary>Fiche prête à afficher ; un texte vide est masqué par la vue.</summary>
public class SheetDisplay(SheetDto sheet)
{
    public string Description { get; } = sheet.Description;
    public string PlaceType { get; } = sheet.PlaceType;
    public string Environment { get; } = sheet.Environment.ToLabel();
    public string Moment { get; } = sheet.Moment.ToLabel();
    public string Usages { get; } = ToBullets(sheet.Usages);
    public string TacticalAssets { get; } = ToBullets(sheet.TacticalAssets);
    public string Tags { get; } = string.Join(", ", sheet.Tags);
    public string Uncertainties { get; } = ToBullets(sheet.Uncertainties);

    private static string ToBullets(IEnumerable<string> values) => string.Join('\n', values.Select(value => $"• {value}"));
}
