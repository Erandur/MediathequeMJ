namespace MediathequeMJ.Domain.Enums;

/// <summary>Libellés français : les mêmes à l'écran et dans les fichiers de fiche, dont ils font partie du format.</summary>
public static class EnumLabels
{
    public static string ToLabel(this MapEnvironment value) => value switch
    {
        MapEnvironment.Interior => "intérieur",
        MapEnvironment.Exterior => "extérieur",
        MapEnvironment.Mixed => "mixte",
        _ => "incertain",
    };

    public static string ToLabel(this MapMoment value) => value switch
    {
        MapMoment.Day => "jour",
        MapMoment.Night => "nuit",
        _ => "incertain",
    };
}
