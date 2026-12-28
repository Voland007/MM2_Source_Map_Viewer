// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

namespace MM2SourceMapViewer.Core;

public static class Mm2ViewerMapCatalog
{
    public const string TownTiles = "TOWNB.16";
    public const string CavernTiles = "CAVEB.16";
    public const string CastleTiles = "CASTLEB.16";
    public const string OutdoorTiles = "OUTB.16";

    private static readonly IReadOnlyList<Mm2ViewerMapDefinition> EntriesValue = CreateEntries();
    private static readonly IReadOnlyDictionary<int, Mm2ViewerMapDefinition> ByIndexValue =
        EntriesValue.ToDictionary(entry => entry.MapIndex);

    public static IReadOnlyList<Mm2ViewerMapDefinition> Entries => EntriesValue;

    public static IReadOnlyList<Mm2ViewerMapDefinition> GetAvailableMaps(IEnumerable<int> mapIndexes)
    {
        ArgumentNullException.ThrowIfNull(mapIndexes);

        return mapIndexes
            .Distinct()
            .Select(index => ByIndexValue.TryGetValue(index, out Mm2ViewerMapDefinition? known)
                ? known
                : Unknown(index))
            .OrderBy(entry => entry.DisplayOrder)
            .ThenBy(entry => entry.MapIndex)
            .ToArray();
    }

    public static bool TryGetByMapIndex(int mapIndex, out Mm2ViewerMapDefinition? definition) =>
        ByIndexValue.TryGetValue(mapIndex, out definition);

    public static Mm2ViewerMapDefinition GetByMapIndex(int mapIndex) =>
        TryGetByMapIndex(mapIndex, out Mm2ViewerMapDefinition? definition)
            ? definition!
            : throw new KeyNotFoundException($"No viewer definition exists for MAP.DAT index {mapIndex}.");

    public static Mm2ViewerMapDefinition GetOutdoorRegion(char column, int row) =>
        GetByMapIndex(GetOutdoorMapIndex(char.ToUpperInvariant(column), row));

    private static IReadOnlyList<Mm2ViewerMapDefinition> CreateEntries()
    {
        var result = new List<Mm2ViewerMapDefinition>(60);
        int order = 0;

        Add(result, 0, "town-of-middlegate", "Town of Middlegate", Mm2MapKind.Town, TownTiles, ref order);
        Add(result, 1, "town-of-atlantium", "Town of Atlantium", Mm2MapKind.Town, TownTiles, ref order);
        Add(result, 2, "town-of-tundara", "Town of Tundara", Mm2MapKind.Town, TownTiles, ref order);
        Add(result, 3, "town-of-vulcania", "Town of Vulcania", Mm2MapKind.Town, TownTiles, ref order);
        Add(result, 4, "town-of-sandsobar", "Town of Sandsobar", Mm2MapKind.Town, TownTiles, ref order);

        string[] cavernNames =
        {
            "Cavern below Middlegate",
            "Cavern below Atlantium",
            "Cavern below Tundara",
            "Cavern below Vulcania",
            "Cavern below Sandsobar",
            "Corak's Cavern",
            "Square Lake Cavern",
            "Ice Cavern",
            "Sarakin's Mine",
            "Murray's Cavern",
            "Druid's Point Cavern",
            "Forbidden Forest Cavern",
            "Dragon's Dominion",
            "Dawn's Mist Cavern",
            "Gemmaker Volcano",
            "Nomadic Rift Cavern"
        };
        for (int offset = 0; offset < cavernNames.Length; offset++)
        {
            string displayName = cavernNames[offset];
            Add(result, 17 + offset, Slug(displayName), displayName, Mm2MapKind.Cavern, CavernTiles, ref order);
        }

        string[] dungeonNames =
        {
            "Slayer's Dungeon, Level 1",
            "Slayer's Dungeon, Level 2",
            "Hoardall's Dungeon, Level 1",
            "Hoardall's Dungeon, Level 2",
            "Peabody's Dungeon, Level 1",
            "Peabody's Dungeon, Level 2",
            "Lamanda's Dungeon, Level 1",
            "Lamanda's Dungeon, Level 2"
        };
        for (int offset = 0; offset < dungeonNames.Length; offset++)
        {
            string displayName = dungeonNames[offset];
            Add(result, 45 + offset, Slug(displayName), displayName, Mm2MapKind.Dungeon, CastleTiles, ref order);
        }

        Add(result, 53, "dark-keep", "Dark Keep", Mm2MapKind.Special, CastleTiles, ref order);
        Add(result, 54, "tower-of-mercy", "Tower of Mercy", Mm2MapKind.Special, CastleTiles, ref order);

        string[] castleNames =
        {
            "Castle Hillstone",
            "Castle Woodhaven",
            "Castle Pinehurst",
            "Luxus Palace Royale",
            "Castle Xabran"
        };
        for (int offset = 0; offset < castleNames.Length; offset++)
        {
            string displayName = castleNames[offset];
            Add(result, 55 + offset, Slug(displayName), displayName, Mm2MapKind.Castle, CastleTiles, ref order);
        }

        for (char column = 'A'; column <= 'E'; column++)
        {
            for (int row = 1; row <= 4; row++)
            {
                int mapIndex = GetOutdoorMapIndex(column, row);
                string displayName = $"{column}-{row}";
                Add(
                    result,
                    mapIndex,
                    $"region-{char.ToLowerInvariant(column)}-{row}",
                    displayName,
                    Mm2MapKind.OutdoorRegion,
                    OutdoorTiles,
                    ref order);
            }
        }

        Add(result, 41, "elemental-plane-of-air", "Elemental Plane of Air", Mm2MapKind.ElementalPlane, OutdoorTiles, ref order);
        Add(result, 42, "elemental-plane-of-fire", "Elemental Plane of Fire", Mm2MapKind.ElementalPlane, OutdoorTiles, ref order);
        Add(result, 43, "elemental-plane-of-earth", "Elemental Plane of Earth", Mm2MapKind.ElementalPlane, OutdoorTiles, ref order);
        Add(result, 44, "elemental-plane-of-water", "Elemental Plane of Water", Mm2MapKind.ElementalPlane, OutdoorTiles, ref order);

        if (result.Count != 60 || result.Select(entry => entry.MapIndex).Distinct().Count() != 60)
        {
            throw new InvalidOperationException("The MM2 viewer catalog must contain every MAP.DAT index from 0 through 59 exactly once.");
        }

        return result.AsReadOnly();
    }

    private static int GetOutdoorMapIndex(char column, int row) => (column, row) switch
    {
        ('A', 1) => 5,
        ('B', 1) => 6,
        ('C', 1) => 7,
        ('D', 1) => 8,
        ('E', 1) => 33,
        ('A', 2) => 9,
        ('B', 2) => 10,
        ('C', 2) => 11,
        ('D', 2) => 34,
        ('E', 2) => 35,
        ('A', 3) => 12,
        ('B', 3) => 13,
        ('C', 3) => 14,
        ('D', 3) => 36,
        ('E', 3) => 37,
        ('A', 4) => 15,
        ('B', 4) => 16,
        ('C', 4) => 38,
        ('D', 4) => 39,
        ('E', 4) => 40,
        _ => throw new ArgumentOutOfRangeException(nameof(column), column, $"Unknown outdoor region {column}-{row}.")
    };

    private static void Add(
        ICollection<Mm2ViewerMapDefinition> target,
        int mapIndex,
        string stableName,
        string displayName,
        Mm2MapKind kind,
        string tileArchiveFileName,
        ref int displayOrder)
    {
        target.Add(new Mm2ViewerMapDefinition(
            mapIndex,
            stableName,
            displayName,
            kind,
            tileArchiveFileName,
            string.Equals(tileArchiveFileName, OutdoorTiles, StringComparison.OrdinalIgnoreCase)
                ? Mm2MapRenderMode.Outdoor
                : Mm2MapRenderMode.Indoor,
            displayOrder++));
    }

    private static Mm2ViewerMapDefinition Unknown(int mapIndex) =>
        new(
            mapIndex,
            $"map-index-{mapIndex}",
            $"MAP.DAT #{mapIndex}",
            Mm2MapKind.Unknown,
            OutdoorTiles,
            Mm2MapRenderMode.Outdoor,
            10000 + mapIndex);

    private static string Slug(string value)
    {
        char[] chars = value
            .ToLowerInvariant()
            .Select(character => char.IsLetterOrDigit(character) ? character : '-')
            .ToArray();
        return string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
    }
}
