using System.IO;
using MediathequeMJ.Application.Filters;
using MediathequeMJ.Domain.Enums;
using MediathequeMJ.Presentation.ViewModels.Options;

namespace MediathequeMJ.Tests;

public sealed class FilterTests : IDisposable
{
    private readonly TemporaryLibrary _library = new();

    public void Dispose() => _library.Dispose();

    private async Task AddSamplesAsync()
    {
        _library.AddImage("bidonville.png", """{ "environnement": "extérieur", "moment": "nuit", "etiquettes": ["Bidonville", "pont"] }""");
        _library.AddImage("ruelle.png", """{ "environnement": "extérieur", "moment": "jour", "etiquettes": ["ruelle"] }""");
        _library.AddImage("vaisseau.png", """{ "environnement": "intérieur", "etiquettes": ["vaisseau", "pont"] }""");
        _library.AddImage("sans_fiche.png");
        _library.AddImage("invalide.png", "pas du json");
        await _library.ScanAsync();
    }

    [Fact]
    public async Task Un_filtre_reunit_plusieurs_etiquettes()
    {
        await AddSamplesAsync();
        var town = new TagFilter("Ville", ["bidonville", "RUELLE"]);

        Assert.Equal(["bidonville.png", "ruelle.png"], await _library.SearchAsync([town]));
        Assert.Equal(["bidonville.png"], await _library.SearchAsync([town], [new TagFilter("Pont", ["pont"])]));
    }

    [Fact]
    public async Task Une_exclusion_ignore_les_images_sans_fiche_valide()
    {
        await AddSamplesAsync();

        Assert.Equal(["bidonville.png", "ruelle.png"], await _library.SearchAsync([new TagFilter("Fantastique", ["vaisseau", "espace"], true)]));
    }

    [Fact]
    public async Task Environnement_et_moment_viennent_des_champs_de_la_fiche()
    {
        await AddSamplesAsync();
        FilterDefinition interior = new EnvironmentFilter("Intérieur", MapEnvironment.Interior);
        FilterDefinition exterior = new EnvironmentFilter("Extérieur", MapEnvironment.Exterior);

        Assert.Equal(["vaisseau.png"], await _library.SearchAsync([interior]));
        Assert.Equal(["bidonville.png", "ruelle.png", "vaisseau.png"], await _library.SearchAsync([interior, exterior]));
        Assert.Equal(["bidonville.png"], await _library.SearchAsync([exterior], [new MomentFilter("Nuit", MapMoment.Night)]));
    }

    [Fact]
    public async Task Le_panneau_compte_les_images_et_omet_les_filtres_vides()
    {
        await AddSamplesAsync();
        File.WriteAllText(_library.FiltersPath, "[Lieu]\nVille = bidonville, ruelle\nForêt = forêt\n[Vide]\nRien = rien");

        var panel = await _library.Maps.GetFiltersAsync();

        Assert.Null(panel.Error);
        Assert.Equal(["Environnement: Intérieur 1, Extérieur 2", "Moment: Jour 1, Nuit 1", "Lieu: Ville 2"],
            panel.Groups.Select(group => $"{group.Name}: {string.Join(", ", group.Filters.Select(filter => $"{filter.Filter.Name} {filter.Count}"))}"));
    }

    [Fact]
    public async Task Le_fichier_est_cree_puis_jamais_ecrase()
    {
        await _library.Maps.GetFiltersAsync();
        Assert.Equal(FilterCatalog.ReadDefault(), File.ReadAllText(_library.FiltersPath));

        File.WriteAllText(_library.FiltersPath, "# le mien");
        await _library.Maps.GetFiltersAsync();
        Assert.Equal("# le mien", File.ReadAllText(_library.FiltersPath));
    }

    [Fact]
    public async Task Un_fichier_incorrect_est_signale_et_laisse_les_autres_filtres()
    {
        await AddSamplesAsync();
        File.WriteAllText(_library.FiltersPath, "[Lieu]\nVille bidonville");

        var panel = await _library.Maps.GetFiltersAsync();

        Assert.Contains("Ligne 2", panel.Error);
        Assert.Equal(["Environnement", "Moment"], panel.Groups.Select(group => group.Name));
    }

    [Fact]
    public void La_liste_d_origine_est_correcte()
    {
        var groups = FilterFile.Parse(FilterCatalog.ReadDefault());

        Assert.Equal(["Univers", "Lieu", "Ambiance", "Éléments de jeu"], groups.Select(group => group.Name));
        Assert.True(groups[0].IsChoice);
        Assert.True(Assert.IsType<TagFilter>(groups[0].Filters[0]).Excluded);
        Assert.All(groups, group => Assert.NotEmpty(group.Filters));
    }

    [Theory]
    [InlineData("Ville = ville")]
    [InlineData("[Lieu")]
    [InlineData("[]")]
    [InlineData("[Lieu | autre]")]
    [InlineData("[Lieu]\nVille =")]
    [InlineData("[Lieu]\nVille = sauf ,")]
    [InlineData("[Lieu]\n= ville")]
    [InlineData("[Lieu]\nVille = a\nville = b")]
    [InlineData("[Lieu]\n[lieu]")]
    public void Une_ligne_incorrecte_est_refusee(string content) =>
        Assert.Throws<FilterFormatException>(() => FilterFile.Parse(content));

    [Fact]
    public void Un_groupe_au_choix_forme_une_seule_condition()
    {
        Assert.Equal([2], Conditions(isChoice: true));
        Assert.Equal([1, 1], Conditions(isChoice: false));

        static IEnumerable<int> Conditions(bool isChoice)
        {
            var group = CreateGroup(isChoice, null);
            Assert.Empty(group.ToConditions());
            group.Filters[0].IsChecked = group.Filters[1].IsChecked = true;
            Assert.Equal("Lieu · 2", group.Header);
            return group.ToConditions().Select(condition => condition.Count);
        }
    }

    [Fact]
    public void Une_actualisation_garde_les_filtres_coches_et_les_groupes_deplies()
    {
        var before = CreateGroup(false, null);
        before.IsExpanded = true;
        before.Filters[1].IsChecked = true;

        var after = CreateGroup(false, before);

        Assert.True(after.IsExpanded);
        Assert.Equal([false, true, false], after.Filters.Select(filter => filter.IsChecked));
    }

    private static FilterGroupViewModel CreateGroup(bool isChoice, FilterGroupViewModel? previous) => new(
        new FilterGroupDto("Lieu", isChoice, [.. new[] { "a", "b", "c" }.Select(name => new FilterCountDto(new TagFilter(name, [name]), 1))]), previous, () => { });
}
