// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using System.Buffers.Binary;
using MM2Decoder;
using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.Tests;

public sealed class Mm2MapRendererTests
{
    [Fact]
    public void Render_UsesLowFiveBitsAndFlipsMapY()
    {
        byte[] mapBytes = new byte[Mm2MapData.UnpackedLength];
        mapBytes[Mm2MapData.GetLinearOffset(0, 15)] = 0xA5;
        mapBytes[Mm2MapData.GetLinearOffset(15, 0)] = 0xE7;
        Mm2MapData map = Mm2MapData.Parse(mapBytes);
        Mm2ImageArchive tiles = CreateSolidTileArchive();

        Mm2IndexedImage rendered = Mm2MapRenderer.Render(map, tiles, Mm2MapRenderMode.Outdoor);

        Assert.Equal(256, rendered.Width);
        Assert.Equal(176, rendered.Height);
        Assert.Equal(5, rendered.GetPixel(0, 0));
        Assert.Equal(7, rendered.GetPixel(255, 175));
        Assert.Equal(0, rendered.GetPixel(16, 0));
    }

    [Fact]
    public void Render_IndoorUsesOriginalLookupAndFullyRevealedOverwriteOrder()
    {
        byte[] mapBytes = new byte[Mm2MapData.UnpackedLength];
        mapBytes[Mm2MapData.GetLinearOffset(0, 15)] = 0xA8;
        mapBytes[Mm2MapData.GetLinearOffset(15, 0)] = 0x44;
        mapBytes[Mm2MapData.GetLinearOffset(1, 15)] = 0x02;
        Mm2MapData map = Mm2MapData.Parse(mapBytes);
        Mm2ImageArchive tiles = CreateSolidTileArchive();

        Mm2IndexedImage rendered = Mm2MapRenderer.Render(map, tiles, Mm2MapRenderMode.Indoor);

        Assert.Equal(26, Mm2MapRenderer.GetBaseTileIndex(map.GetCell(0, 15), Mm2MapRenderMode.Indoor));
        Assert.Equal(28, Mm2MapRenderer.GetIndoorWestEdgeTileIndex(map.GetCell(1, 15)));
        Assert.Equal(10, rendered.GetPixel(0, 0));
        Assert.Equal(15, rendered.GetPixel(255, 175));
    }

    private static Mm2ImageArchive CreateSolidTileArchive()
    {
        const int imageCount = 32;
        const int headerLength = 2 + (imageCount * 4);
        const int packedLength = (Mm2MapRenderer.TileWidth * Mm2MapRenderer.TileHeight) / 2;
        const int recordLength = 4 + packedLength;
        byte[] archive = new byte[headerLength + (imageCount * recordLength)];
        BinaryPrimitives.WriteUInt16LittleEndian(archive.AsSpan(0, 2), imageCount);

        for (int index = 0; index < imageCount; index++)
        {
            int imageOffset = headerLength + (index * recordLength);
            BinaryPrimitives.WriteUInt16LittleEndian(archive.AsSpan(2 + (index * 4), 2), (ushort)imageOffset);
            BinaryPrimitives.WriteUInt16LittleEndian(archive.AsSpan(imageOffset, 2), Mm2MapRenderer.TileWidth);
            BinaryPrimitives.WriteUInt16LittleEndian(archive.AsSpan(imageOffset + 2, 2), Mm2MapRenderer.TileHeight);
            byte colorIndex = (byte)(index & 0x0F);
            archive.AsSpan(imageOffset + 4, packedLength).Fill((byte)((colorIndex << 4) | colorIndex));
        }

        return Mm2ImageArchive.Parse(archive);
    }
}
