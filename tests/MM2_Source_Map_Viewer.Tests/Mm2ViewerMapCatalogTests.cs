// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.Tests;

public sealed class Mm2ViewerMapCatalogTests
{
    [Fact]
    public void Catalog_CoversAllSixtyMapBlocksExactlyOnce()
    {
        Assert.Equal(60, Mm2ViewerMapCatalog.Entries.Count);
        Assert.Equal(Enumerable.Range(0, 60), Mm2ViewerMapCatalog.Entries.Select(map => map.MapIndex).OrderBy(index => index));
    }

    [Fact]
    public void Catalog_MapsReferenceRegionC3ToBlock14AndOutdoorTiles()
    {
        Mm2ViewerMapDefinition map = Mm2ViewerMapCatalog.GetByMapIndex(14);

        Assert.Equal("C-3", map.DisplayName);
        Assert.Equal(Mm2MapKind.OutdoorRegion, map.Kind);
        Assert.Equal("OUTB.16", map.TileArchiveFileName);
        Assert.Equal(Mm2MapRenderMode.Outdoor, map.RenderMode);
    }

    [Fact]
    public void Catalog_MapsLamandaLevel2ToBlock52()
    {
        Mm2ViewerMapDefinition map = Mm2ViewerMapCatalog.GetByMapIndex(52);

        Assert.Equal("Lamanda's Dungeon, Level 2", map.DisplayName);
        Assert.Equal(Mm2MapKind.Dungeon, map.Kind);
        Assert.Equal("CASTLEB.16", map.TileArchiveFileName);
        Assert.Equal(Mm2MapRenderMode.Indoor, map.RenderMode);
    }

    [Fact]
    public void Catalog_MapsLateBlocksToCastles()
    {
        Assert.Equal("Castle Hillstone", Mm2ViewerMapCatalog.GetByMapIndex(55).DisplayName);
        Assert.Equal("Castle Pinehurst", Mm2ViewerMapCatalog.GetByMapIndex(57).DisplayName);
        Assert.Equal("Castle Xabran", Mm2ViewerMapCatalog.GetByMapIndex(59).DisplayName);
    }

    [Fact]
    public void Catalog_UsesOutdoorDecoderOnlyForGameOutdoorRanges()
    {
        int[] actual = Mm2ViewerMapCatalog.Entries
            .Where(map => map.RenderMode == Mm2MapRenderMode.Outdoor)
            .Select(map => map.MapIndex)
            .OrderBy(index => index)
            .ToArray();
        int[] expected = Enumerable.Range(5, 12)
            .Concat(Enumerable.Range(33, 12))
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GetAvailableMaps_UsesOnlyPresentBlocksAndLabelsUnknownIndexes()
    {
        IReadOnlyList<Mm2ViewerMapDefinition> maps =
            Mm2ViewerMapCatalog.GetAvailableMaps(new[] { 59, 14, 70, 14 });

        Assert.Equal(3, maps.Count);
        Assert.Contains(maps, map => map.MapIndex == 14 && map.DisplayName == "C-3");
        Assert.Contains(maps, map => map.MapIndex == 59 && map.DisplayName == "Castle Xabran");
        Assert.Contains(maps, map => map.MapIndex == 70 && map.DisplayName == "MAP.DAT #70");
    }
}
