// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

namespace MM2SourceMapViewer.Core;

public sealed record Mm2MapCompositeItem(
    Mm2IndexedImage Image,
    int Column,
    int Row);

public static class Mm2MapComposer
{
    public static Mm2IndexedImage Compose(
        int columnCount,
        int rowCount,
        IEnumerable<Mm2MapCompositeItem> items,
        byte backgroundColorIndex = 0)
    {
        if (columnCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(columnCount), columnCount, "Column count must be positive.");
        }

        if (rowCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rowCount), rowCount, "Row count must be positive.");
        }

        if (backgroundColorIndex > 15)
        {
            throw new ArgumentOutOfRangeException(
                nameof(backgroundColorIndex),
                backgroundColorIndex,
                "Background must be an EGA color index from 0 through 15.");
        }

        ArgumentNullException.ThrowIfNull(items);
        Mm2MapCompositeItem[] positionedImages = items.ToArray();
        if (positionedImages.Length == 0)
        {
            throw new ArgumentException("At least one map image must be selected.", nameof(items));
        }

        Mm2MapCompositeItem firstItem = positionedImages[0]
            ?? throw new ArgumentException("A positioned map item cannot be null.", nameof(items));
        Mm2IndexedImage firstImage = firstItem.Image
            ?? throw new ArgumentException("A positioned map image cannot be null.", nameof(items));
        int cellWidth = firstImage.Width;
        int cellHeight = firstImage.Height;
        var occupiedCells = new HashSet<(int Column, int Row)>();

        foreach (Mm2MapCompositeItem item in positionedImages)
        {
            if (item is null)
            {
                throw new ArgumentException("A positioned map item cannot be null.", nameof(items));
            }

            if (item.Image is null)
            {
                throw new ArgumentException("A positioned map image cannot be null.", nameof(items));
            }

            if (item.Column < 0 || item.Column >= columnCount || item.Row < 0 || item.Row >= rowCount)
            {
                throw new ArgumentException(
                    $"Map position ({item.Column}, {item.Row}) lies outside the {columnCount}x{rowCount} grid.",
                    nameof(items));
            }

            if (item.Image.Width != cellWidth || item.Image.Height != cellHeight)
            {
                throw new ArgumentException(
                    $"Every map image must be {cellWidth}x{cellHeight}; received {item.Image.Width}x{item.Image.Height}.",
                    nameof(items));
            }

            if (!occupiedCells.Add((item.Column, item.Row)))
            {
                throw new ArgumentException(
                    $"More than one map image occupies grid position ({item.Column}, {item.Row}).",
                    nameof(items));
            }
        }

        int outputWidth = checked(columnCount * cellWidth);
        int outputHeight = checked(rowCount * cellHeight);
        byte[] output = new byte[checked(outputWidth * outputHeight)];
        if (backgroundColorIndex != 0)
        {
            Array.Fill(output, backgroundColorIndex);
        }

        foreach (Mm2MapCompositeItem item in positionedImages)
        {
            ReadOnlySpan<byte> source = item.Image.Pixels.Span;
            int destinationX = checked(item.Column * cellWidth);
            int destinationY = checked(item.Row * cellHeight);
            for (int sourceY = 0; sourceY < cellHeight; sourceY++)
            {
                int destinationOffset = checked(((destinationY + sourceY) * outputWidth) + destinationX);
                source.Slice(sourceY * cellWidth, cellWidth).CopyTo(
                    output.AsSpan(destinationOffset, cellWidth));
            }
        }

        return new Mm2IndexedImage(outputWidth, outputHeight, output);
    }
}
