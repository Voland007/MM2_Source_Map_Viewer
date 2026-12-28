// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

namespace MM2SourceMapViewer.Core;

public sealed record Mm2MapLayoutEntry(
    Mm2ViewerMapDefinition Map,
    int Column,
    int Row);

public static class Mm2MapExportLayout
{
    public const int DefaultColumnCount = 5;
    public const int DefaultRowCount = 4;
    public const string DefaultFileName = "Source_Global_Map.PNG";

    public static IReadOnlyList<Mm2MapLayoutEntry> CreateDefaultOutdoorLayout(
        IEnumerable<Mm2ViewerMapDefinition> availableMaps)
    {
        ArgumentNullException.ThrowIfNull(availableMaps);

        Mm2ViewerMapDefinition[] availableMapArray = availableMaps.ToArray();
        if (availableMapArray.Any(map => map is null))
        {
            throw new ArgumentException("An available map definition cannot be null.", nameof(availableMaps));
        }

        IReadOnlyDictionary<int, Mm2ViewerMapDefinition> availableByIndex =
            availableMapArray.ToDictionary(map => map.MapIndex);
        var result = new List<Mm2MapLayoutEntry>(DefaultColumnCount * DefaultRowCount);

        for (int row = 1; row <= DefaultRowCount; row++)
        {
            for (char column = 'A'; column < 'A' + DefaultColumnCount; column++)
            {
                Mm2ViewerMapDefinition catalogMap = Mm2ViewerMapCatalog.GetOutdoorRegion(column, row);
                if (availableByIndex.TryGetValue(catalogMap.MapIndex, out Mm2ViewerMapDefinition? availableMap))
                {
                    result.Add(new Mm2MapLayoutEntry(availableMap, column - 'A', row - 1));
                }
            }
        }

        return result.AsReadOnly();
    }
}
