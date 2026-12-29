# MediathequeMJ

Application Windows pour retrouver ses battlemaps (PNG, JPG, WEBP) à partir de fiches descriptives.
Elle fonctionne entièrement hors ligne et n'écrit jamais dans les images.

## Utilisation

1. **Ajouter des dossiers…** : les sous-dossiers sont inclus.
2. **Actualiser** : à utiliser après avoir ajouté des images ou des fiches en dehors de l'application.
3. **Rechercher** : tous les mots saisis sont exigés ; accents et majuscules sont ignorés, un début de mot suffit.
4. **Filtres** : chaque filtre réunit plusieurs étiquettes proches (l'infobulle les montre). Les filtres cochés se
   cumulent, sauf dans « Univers », « Environnement » et « Moment », où l'un ou l'autre suffit.
   Une étiquette absente des filtres reste trouvable par la recherche.
5. **Sans fiche** : images dont la fiche est absente ou invalide.

## Fiches

La fiche de `foret.png` est `foret.png.fiche.json`, dans le même dossier, en UTF-8 :

```json
{
  "description": "texte",
  "typeLieu": "texte",
  "environnement": "intérieur | extérieur | mixte | incertain",
  "moment": "jour | nuit | incertain",
  "usages": ["texte"],
  "atoutsTactiques": ["texte"],
  "etiquettes": ["texte"],
  "incertitudes": ["texte"]
}
```

- Un champ absent est toléré (vide ou « incertain »). Un mauvais type ou une valeur hors liste rend la fiche invalide.
- Les champs inconnus sont conservés lors d'une modification.
- Une fiche invalide, ou modifiée ailleurs depuis le dernier scan, n'est remplacée qu'après confirmation.

## Filtres

« Environnement » et « Moment » viennent des champs des fiches. Les autres groupes sont définis dans `filtres.txt`, à
côté de la base : son en-tête explique le format. Après une modification, cliquer sur **Actualiser**. S'il est
supprimé, la liste d'origine est recréée ; s'il est incorrect, l'application indique la ligne en cause.

## Données

À côté de l'exécutable : `mediatheque.db` (index et liste des dossiers), `filtres.txt` (filtres) et `vignettes/` (cache, supprimable sans risque).
Les fichiers JSON font foi : l'index se reconstruit avec **Actualiser**.
Un chemin de base passé en argument permet d'utiliser une autre base.

Le WEBP utilise l'extension Windows « WebP Image Extension » (Microsoft Store). Sans elle, ces images restent
indexées et trouvables, mais sans aperçu.

## Développement

.NET 10 (SDK 10.0.x) ; Visual Studio 18 ou plus récent pour l'IDE.

- `src/MediathequeMJ.Domain` : entités, enums, accès SQLite (FTS5)
- `src/MediathequeMJ.Application` : scan, lecture et écriture des fiches, recherche, DTO
- `src/MediathequeMJ.Presentation` : interface WPF
- `tests/MediathequeMJ.Tests`

```
dotnet test
dotnet run --project src/MediathequeMJ.Presentation
```

## Version

Numéro unique dans `Directory.Build.props`.

## Version portable

```
dotnet publish src/MediathequeMJ.Presentation -p:PublishProfile=Portable
```

Produit `publish/MediathequeMJ/MediathequeMJ.exe`, autonome (.NET inclus). Publier de nouveau n'efface pas les données.
