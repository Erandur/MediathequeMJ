using System.IO;
using System.Windows;
using System.Windows.Media;
using MediathequeMJ.Application.Filters;
using MediathequeMJ.Application.Maps;
using MediathequeMJ.Application.Scanning;
using MediathequeMJ.Application.Sheets;
using MediathequeMJ.Domain.Persistence;
using MediathequeMJ.Presentation.Services;
using MediathequeMJ.Presentation.ViewModels;
using MediathequeMJ.Presentation.Views;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace MediathequeMJ.Presentation;

/// <summary>Racine de composition : tous les objets sont créés ici avec <c>new</c>, une seule fois.</summary>
public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            System.Windows.MessageBox.Show($"Une erreur est survenue :\n\n{args.Exception.Message}", DialogService.Caption,
                System.Windows.MessageBoxButton.OK, MessageBoxImage.Error);

            // Sans fenêtre ouverte, continuer laisserait un processus invisible.
            if (MainWindow is not { IsLoaded: true })
                Shutdown(1);
            args.Handled = true;
        };

        ApplicationThemeManager.Apply(ApplicationTheme.Dark, WindowBackdropType.None, false);
        ApplicationAccentColorManager.Apply((Color)Resources["AccentColor"], ApplicationTheme.Dark);

        // Les données sont à côté de l'exécutable ; un chemin en argument permet d'ouvrir une autre base.
        var databasePath = Path.GetFullPath(e.Args.FirstOrDefault() ?? Path.Combine(AppContext.BaseDirectory, "mediatheque.db"));
        var dataDirectory = Path.GetDirectoryName(databasePath)!;
        EnsureWritable(dataDirectory);

        var database = new LibraryDatabase(databasePath);
        database.Initialize();

        var repository = new MapRepository(database);
        var sheetStore = new SheetStore();
        var libraryService = new LibraryService(repository, new ImageFinder(), sheetStore);
        var mapService = new MapService(repository, sheetStore, new FilterCatalog(Path.Combine(dataDirectory, "filtres.txt")));
        var imageLoader = new ImageLoader(Path.Combine(dataDirectory, "vignettes"));
        var dialogService = new DialogService();

        MainWindow = new MainWindow(new MainViewModel(
            new FoldersViewModel(libraryService, dialogService),
            new GalleryViewModel(mapService, imageLoader),
            new DetailsViewModel(mapService, imageLoader, dialogService)));
        MainWindow.Show();
    }

    /// <summary>Un dossier protégé (« Program Files », clé USB verrouillée) donnerait sinon une erreur SQLite incompréhensible.</summary>
    private static void EnsureWritable(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            using var probe = new FileStream(Path.Combine(directory, $"{Guid.NewGuid():N}.tmp"), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            throw new IOException(
                $"MediathequeMJ enregistre son index dans son propre dossier, mais Windows refuse d'écrire dans :\n{directory}\n\nDéplacez le dossier de l'application, par exemple dans « Documents ».",
                exception);
        }
    }
}
