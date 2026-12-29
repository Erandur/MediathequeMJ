namespace MediathequeMJ.Presentation.ViewModels.Options;

/// <summary>Valeur proposée dans une liste déroulante, avec son libellé.</summary>
public sealed record Choice<T>(T Value, string Label)
{
    public override string ToString() => Label;
}
