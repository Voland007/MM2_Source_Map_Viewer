// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.Tests;

public sealed class Mm2MapComposerTests
{
    [Fact]
    public void Compose_PlacesImagesAtRequestedGridCoordinates()
    {
        Mm2IndexedImage composite = Mm2MapComposer.Compose(
            2,
            2,
            new[]
            {
                new Mm2MapCompositeItem(CreateSolidImage(1), 0, 0),
                new Mm2MapCompositeItem(CreateSolidImage(2), 1, 0),
                new Mm2MapCompositeItem(CreateSolidImage(3), 0, 1),
                new Mm2MapCompositeItem(CreateSolidImage(4), 1, 1)
            });

        Assert.Equal(4, composite.Width);
        Assert.Equal(4, composite.Height);
        Assert.Equal(1, composite.GetPixel(1, 1));
        Assert.Equal(2, composite.GetPixel(2, 1));
        Assert.Equal(3, composite.GetPixel(1, 2));
        Assert.Equal(4, composite.GetPixel(2, 2));
        Assert.Equal(4, composite.GetPixel(3, 3));
    }

    [Fact]
    public void Compose_SparseGridUsesBlackForEmptyCells()
    {
        Mm2IndexedImage composite = Mm2MapComposer.Compose(
            2,
            2,
            new[] { new Mm2MapCompositeItem(CreateSolidImage(7), 1, 0) });

        Assert.Equal(0, composite.GetPixel(0, 0));
        Assert.Equal(7, composite.GetPixel(2, 0));
        Assert.Equal(0, composite.GetPixel(3, 3));
    }

    [Fact]
    public void Compose_PreservesPixelOrderAndUsesRequestedBackground()
    {
        var patternedImage = new Mm2IndexedImage(2, 2, new byte[] { 1, 2, 3, 4 });

        Mm2IndexedImage composite = Mm2MapComposer.Compose(
            2,
            2,
            new[] { new Mm2MapCompositeItem(patternedImage, 1, 1) },
            backgroundColorIndex: 15);

        byte[] expected =
        {
            15, 15, 15, 15,
            15, 15, 15, 15,
            15, 15, 1, 2,
            15, 15, 3, 4
        };
        Assert.Equal(expected, composite.Pixels.ToArray());
    }

    [Fact]
    public void Compose_DefaultGridHasNativeGlobalMapSize()
    {
        var map = new Mm2IndexedImage(
            Mm2MapRenderer.Width,
            Mm2MapRenderer.Height,
            new byte[Mm2MapRenderer.Width * Mm2MapRenderer.Height]);

        Mm2IndexedImage composite = Mm2MapComposer.Compose(
            Mm2MapExportLayout.DefaultColumnCount,
            Mm2MapExportLayout.DefaultRowCount,
            new[] { new Mm2MapCompositeItem(map, 0, 0) });

        Assert.Equal(1280, composite.Width);
        Assert.Equal(704, composite.Height);
    }

    [Fact]
    public void Compose_RejectsDuplicateGridPositions()
    {
        var items = new[]
        {
            new Mm2MapCompositeItem(CreateSolidImage(1), 0, 0),
            new Mm2MapCompositeItem(CreateSolidImage(2), 0, 0)
        };

        Assert.Throws<ArgumentException>(() => Mm2MapComposer.Compose(2, 2, items));
    }

    [Fact]
    public void Compose_RejectsImagesWithDifferentSizes()
    {
        var items = new[]
        {
            new Mm2MapCompositeItem(CreateSolidImage(1), 0, 0),
            new Mm2MapCompositeItem(new Mm2IndexedImage(1, 1, new byte[] { 2 }), 1, 0)
        };

        Assert.Throws<ArgumentException>(() => Mm2MapComposer.Compose(2, 1, items));
    }

    [Fact]
    public void Compose_RejectsEmptySelectionAndNullItems()
    {
        Assert.Throws<ArgumentNullException>(() =>
            Mm2MapComposer.Compose(1, 1, null!));
        Assert.Throws<ArgumentException>(() =>
            Mm2MapComposer.Compose(1, 1, Array.Empty<Mm2MapCompositeItem>()));
        Assert.Throws<ArgumentException>(() =>
            Mm2MapComposer.Compose(1, 1, new Mm2MapCompositeItem[] { null! }));
        Assert.Throws<ArgumentException>(() =>
            Mm2MapComposer.Compose(
                1,
                1,
                new[] { new Mm2MapCompositeItem(null!, 0, 0) }));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public void Compose_RejectsPositionsOutsideGrid(int column, int row)
    {
        var items = new[] { new Mm2MapCompositeItem(CreateSolidImage(1), column, row) };

        Assert.Throws<ArgumentException>(() => Mm2MapComposer.Compose(1, 1, items));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void Compose_RejectsNonPositiveGridDimensions(int columnCount, int rowCount)
    {
        var items = new[] { new Mm2MapCompositeItem(CreateSolidImage(1), 0, 0) };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Mm2MapComposer.Compose(columnCount, rowCount, items));
    }

    [Fact]
    public void Compose_RejectsInvalidBackgroundAndOverflowingCanvas()
    {
        var items = new[] { new Mm2MapCompositeItem(CreateSolidImage(1), 0, 0) };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Mm2MapComposer.Compose(1, 1, items, backgroundColorIndex: 16));
        Assert.Throws<OverflowException>(() =>
            Mm2MapComposer.Compose(int.MaxValue, 1, items));
        Assert.Throws<OverflowException>(() =>
            Mm2MapComposer.Compose(50_000, 50_000, items));
    }

    private static Mm2IndexedImage CreateSolidImage(byte colorIndex) =>
        new(2, 2, new[] { colorIndex, colorIndex, colorIndex, colorIndex });
}
