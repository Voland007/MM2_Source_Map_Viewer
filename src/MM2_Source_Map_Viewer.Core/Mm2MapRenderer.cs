// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using MM2Decoder;

namespace MM2SourceMapViewer.Core;

public static class Mm2MapRenderer
{
    // MM2.EXE DS:1720. Each indoor cell stores four two-bit edge values.
    // The upper six bits select the base image; the low two bits describe
    // the west edge, which the game paints into the neighbouring hidden cell.
    private static readonly byte[] IndoorBaseTileLookup =
    {
        0x00, 0x05, 0x06, 0x05, 0x03, 0x0B, 0x0D, 0x0B,
        0x04, 0x0C, 0x0E, 0x0C, 0x03, 0x0B, 0x0D, 0x0B,
        0x01, 0x0F, 0x11, 0x0F, 0x07, 0x13, 0x16, 0x13,
        0x09, 0x15, 0x19, 0x15, 0x07, 0x13, 0x16, 0x13,
        0x02, 0x10, 0x12, 0x10, 0x08, 0x14, 0x18, 0x14,
        0x0A, 0x17, 0x1A, 0x17, 0x08, 0x14, 0x18, 0x14,
        0x01, 0x0F, 0x11, 0x0F, 0x07, 0x13, 0x16, 0x13,
        0x09, 0x15, 0x19, 0x15, 0x07, 0x13, 0x16, 0x13
    };

    public const int TileWidth = 16;
    public const int TileHeight = 11;
    public const int OutdoorTileIndexMask = 0x1F;
    public const int IndoorWallTileIndex = 27;
    public const int IndoorDoorTileIndex = 28;
    public const int Width = Mm2MapData.Width * TileWidth;
    public const int Height = Mm2MapData.Height * TileHeight;

    public static Mm2IndexedImage Render(
        Mm2MapData map,
        Mm2ImageArchive tileArchive,
        Mm2MapRenderMode renderMode)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(tileArchive);

        byte[] output = new byte[Width * Height];
        for (int mapY = 0; mapY < Mm2MapData.Height; mapY++)
        {
            int screenY = (Mm2MapData.Height - 1) - mapY;
            // The game traverses each row from east to west. Repeating that
            // order also reproduces how an indoor west-edge helper is covered
            // by the following fully revealed base tile.
            for (int mapX = Mm2MapData.Width - 1; mapX >= 0; mapX--)
            {
                Mm2MapCell cell = map.GetCell(mapX, mapY);
                int tileIndex = GetBaseTileIndex(cell, renderMode);
                BlitTile(tileArchive, tileIndex, output, mapX * TileWidth, screenY * TileHeight, mapX, mapY);

                if (renderMode == Mm2MapRenderMode.Indoor
                    && mapX > 0
                    && GetIndoorWestEdgeTileIndex(cell) is int westEdgeTileIndex)
                {
                    BlitTile(
                        tileArchive,
                        westEdgeTileIndex,
                        output,
                        (mapX - 1) * TileWidth,
                        screenY * TileHeight,
                        mapX,
                        mapY);
                }
            }
        }

        return new Mm2IndexedImage(Width, Height, output);
    }

    public static int GetBaseTileIndex(Mm2MapCell cell, Mm2MapRenderMode renderMode)
    {
        ArgumentNullException.ThrowIfNull(cell);
        return renderMode switch
        {
            Mm2MapRenderMode.Outdoor => cell.Layer1Byte & OutdoorTileIndexMask,
            Mm2MapRenderMode.Indoor => IndoorBaseTileLookup[cell.Layer1Byte >> 2],
            _ => throw new ArgumentOutOfRangeException(nameof(renderMode), renderMode, "Unknown MM2 map render mode.")
        };
    }

    public static int? GetIndoorWestEdgeTileIndex(Mm2MapCell cell)
    {
        ArgumentNullException.ThrowIfNull(cell);
        return (cell.Layer1Byte & 0x03) switch
        {
            0 => null,
            2 => IndoorDoorTileIndex,
            _ => IndoorWallTileIndex
        };
    }

    private static void BlitTile(
        Mm2ImageArchive tileArchive,
        int tileIndex,
        byte[] output,
        int destinationX,
        int destinationY,
        int mapX,
        int mapY)
    {
        if (tileIndex >= tileArchive.Count)
        {
            throw new InvalidDataException(
                $"Cell ({mapX},{mapY}) selects tile {tileIndex}, but the archive contains {tileArchive.Count} images.");
        }

        Mm2IndexedImage tile = tileArchive[tileIndex];
        if (tile.Width != TileWidth || tile.Height != TileHeight)
        {
            throw new InvalidDataException(
                $"Map tile {tileIndex} is {tile.Width}x{tile.Height}; MM2 bird's-eye tiles must be {TileWidth}x{TileHeight}.");
        }

        Blit(tile, output, destinationX, destinationY);
    }

    private static void Blit(Mm2IndexedImage tile, byte[] output, int destinationX, int destinationY)
    {
        ReadOnlySpan<byte> source = tile.Pixels.Span;
        for (int row = 0; row < TileHeight; row++)
        {
            source.Slice(row * TileWidth, TileWidth).CopyTo(
                output.AsSpan(((destinationY + row) * Width) + destinationX, TileWidth));
        }
    }
}
