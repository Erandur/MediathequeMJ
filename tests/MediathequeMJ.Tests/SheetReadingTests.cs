using System.IO;
using System.Text;
using MediathequeMJ.Application.Sheets;
using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Tests;

public sealed class SheetReadingTests : IDisposable
{
    private const string Complete = """
        {
          "description": "Clairière brumeuse",
          "typeLieu": "forêt",
          "environnement": "extérieur",
          "moment": "nuit",
          "usages": ["embuscade", "campement", "rituel"],
          "atoutsTactiques": ["couvert dense"],
          "etiquettes": ["forêt", "brume"],
          "incertitudes": ["échelle"]
        }
        """;

    private readonly TemporaryLibrary _library = new();

    public void Dispose() => _library.Dispose();

    [Fact]
    public void Lit_tous_les_champs()
    {
        var result = _library.Store.Read(_library.AddImage("foret.png", Complete));

        Assert.Equal(SheetState.Valid, result.State);
        var sheet = result.Sheet!;
        Assert.Equal("Clairière brumeuse", sheet.Description);
        Assert.Equal("forêt", sheet.PlaceType);
        Assert.Equal(MapEnvironment.Exterior, sheet.Environment);
        Assert.Equal(MapMoment.Night, sheet.Moment);
        Assert.Equal(["embuscade", "campement", "rituel"], sheet.Usages);
        Assert.Equal(["couvert dense"], sheet.TacticalAssets);
        Assert.Equal(["forêt", "brume"], sheet.Tags);
        Assert.Equal(["échelle"], sheet.Uncertainties);
    }

    [Fact]
    public void Le_nom_de_la_fiche_garde_l_extension_de_l_image() =>
        Assert.Equal(@"C:\cartes\foret.png.fiche.json", SheetStore.GetSheetPath(@"C:\cartes\foret.png"));

    [Fact]
    public void Signale_une_fiche_absente()
    {
        var result = _library.Store.Read(_library.AddImage("foret.png"));

        Assert.Equal(SheetState.Missing, result.State);
        Assert.Null(result.Version);
    }

    [Fact]
    public void Accepte_un_BOM_et_des_champs_manquants()
    {
        var sheet = SheetSerializer.Parse([.. Encoding.UTF8.GetPreamble(), .. "{\"description\":\"été\",\"moment\":null}"u8]);

        Assert.Equal("été", sheet.Description);
        Assert.Equal(MapMoment.Uncertain, sheet.Moment);
        Assert.Empty(sheet.Tags);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"description\": ")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ \"description\": 3 }")]
    [InlineData("{ \"etiquettes\": \"forêt\" }")]
    [InlineData("{ \"etiquettes\": [\"forêt\", 2] }")]
    [InlineData("{ \"etiquettes\": [null] }")]
    [InlineData("{ \"environnement\": \"sous-marin\" }")]
    [InlineData("{ \"moment\": \"a\", \"moment\": \"b\" }")]
    [InlineData("{ \"description\": \"\\ud800\" }")]
    public void Signale_une_fiche_invalide_sans_exception(string content)
    {
        var result = _library.Store.Read(_library.AddImage("foret.png", content));

        Assert.Equal(SheetState.Invalid, result.State);
        Assert.StartsWith("Fiche invalide : ", result.Error);
        Assert.Null(result.Sheet);
    }

    [Fact]
    public void Signale_un_encodage_autre_que_UTF8()
    {
        var error = Assert.Throws<SheetFormatException>(() => SheetSerializer.Parse(Encoding.Latin1.GetBytes("{\"description\":\"forêt\"}")));
        Assert.Contains("UTF-8", error.Message);
    }

    [Fact]
    public void Signale_une_fiche_verrouillee_par_un_autre_programme()
    {
        var image = _library.AddImage("foret.png", Complete);
        using var locked = new FileStream(SheetStore.GetSheetPath(image), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var result = _library.Store.Read(image);

        Assert.Equal(SheetState.Invalid, result.State);
        Assert.Contains("inaccessible", result.Error);
    }
}
