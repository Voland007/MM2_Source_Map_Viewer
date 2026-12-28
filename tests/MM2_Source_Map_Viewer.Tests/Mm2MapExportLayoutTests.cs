// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.Tests;

public sealed class Mm2MapExportLayoutTests
{
    [Fact]
    public void DefaultOutdoorLayout_IsFiveByFourInRowMajorOrder()
    {
        IReadOnlyList<Mm2MapLayoutEntry> layout = Mm2MapExportLayout.CreateDefaultOutdoorLayout(
            Mm2ViewerMapCatalog.Entries.Reverse());

        (int Column, int Row, string Name, int MapIndex)[] actual = layout
            .Select(item => (item.Column, item.Row, item.Map.DisplayName, item.Map.MapIndex))
            .ToArray();
        (int Column, int Row, string Name, int MapIndex)[] expected =
        {
            (0, 0, "A-1", 5), (1, 0, "B-1", 6), (2, 0, "C-1", 7), (3, 0, "D-1", 8), (4, 0, "E-1", 33),
            (0, 1, "A-2", 9), (1, 1, "B-2", 10), (2, 1, "C-2", 11), (3, 1, "D-2", 34), (4, 1, "E-2", 35),
            (0, 2, "A-3", 12), (1, 2, "B-3", 13), (2, 2, "C-3", 14), (3, 2, "D-3", 36), (4, 2, "E-3", 37),
            (0, 3, "A-4", 15), (1, 3, "B-4", 16), (2, 3, "C-4", 38), (3, 3, "D-4", 39), (4, 3, "E-4", 40)
        };

        Assert.Equal(5, Mm2MapExportLayout.DefaultColumnCount);
        Assert.Equal(4, Mm2MapExportLayout.DefaultRowCount);
        Assert.Equal("Source_Global_Map.PNG", Mm2MapExportLayout.DefaultFileName);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void DefaultOutdoorLayout_OmitsUnavailableMapBlocks()
    {
        Mm2ViewerMapDefinition mapA1 = Mm2ViewerMapCatalog.GetOutdoorRegion('A', 1);
        Mm2ViewerMapDefinition mapE4 = Mm2ViewerMapCatalog.GetOutdoorRegion('E', 4);

        IReadOnlyList<Mm2MapLayoutEntry> layout =
            Mm2MapExportLayout.CreateDefaultOutdoorLayout(new[] { mapE4, mapA1 });

        Assert.Collection(
            layout,
            item =>
            {
                Assert.Same(mapA1, item.Map);
                Assert.Equal((0, 0), (item.Column, item.Row));
            },
            item =>
            {
                Assert.Same(mapE4, item.Map);
                Assert.Equal((4, 3), (item.Column, item.Row));
            });
    }

    [Fact]
    public void DefaultOutdoorLayout_RejectsDuplicateMapIndexes()
    {
        Mm2ViewerMapDefinition map = Mm2ViewerMapCatalog.GetOutdoorRegion('A', 1);

        Assert.Throws<ArgumentException>(() =>
            Mm2MapExportLayout.CreateDefaultOutdoorLayout(new[] { map, map }));
    }
}
