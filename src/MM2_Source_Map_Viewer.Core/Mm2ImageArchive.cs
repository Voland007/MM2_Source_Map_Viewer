// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using System.Buffers.Binary;
using MM2Decoder;

namespace MM2SourceMapViewer.Core;

/// <summary>
/// Decodes an MM2 .16 image archive after the common MM2 LZW layer is removed.
/// Each archive record stores a 4-bpp color-image offset and an optional
/// 1-bpp transparency-mask offset. Masks inherit the color-image dimensions
/// and therefore do not have their own width/height header.
/// </summary>
public sealed class Mm2ImageArchive
{
    private readonly IReadOnlyList<Mm2IndexedImage> _images;

    private Mm2ImageArchive(IEnumerable<Mm2IndexedImage> images)
    {
        _images = Array.AsReadOnly(images.ToArray());
    }

    public IReadOnlyList<Mm2IndexedImage> Images => _images;

    public int Count => _images.Count;

    public Mm2IndexedImage this[int index] => _images[index];

    public static Mm2ImageArchive Load(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("MM2 image archive path cannot be empty.", nameof(path));
        }

        Mm2BlockFile file = Mm2BlockFile.Load(path, Mm2BlockFileKind.SingleBlock);
        return Parse(file.UnpackBlock(0));
    }

    public static Mm2ImageArchive Parse(ReadOnlySpan<byte> unpackedBytes)
    {
        if (unpackedBytes.Length < 2)
        {
            throw new InvalidDataException("An MM2 image archive is too short to contain an image count.");
        }

        int imageCount = BinaryPrimitives.ReadUInt16LittleEndian(unpackedBytes);
        if (imageCount <= 0)
        {
            throw new InvalidDataException("An MM2 image archive must contain at least one image.");
        }

        int headerLength = checked(2 + (imageCount * 4));
        if (unpackedBytes.Length < headerLength)
        {
            throw new InvalidDataException(
                $"MM2 image archive header requires {headerLength} bytes; received {unpackedBytes.Length}.");
        }

        var images = new Mm2IndexedImage[imageCount];
        for (int index = 0; index < imageCount; index++)
        {
            int recordOffset = 2 + (index * 4);
            int colorOffset = BinaryPrimitives.ReadUInt16LittleEndian(unpackedBytes.Slice(recordOffset, 2));
            int maskOffset = BinaryPrimitives.ReadUInt16LittleEndian(unpackedBytes.Slice(recordOffset + 2, 2));
            images[index] = DecodeColorImage(unpackedBytes, colorOffset, index);

            if (maskOffset != 0)
            {
                ValidateMask(unpackedBytes, maskOffset, images[index], index);
            }
        }

        return new Mm2ImageArchive(images);
    }

    private static Mm2IndexedImage DecodeColorImage(ReadOnlySpan<byte> bytes, int offset, int imageIndex)
    {
        (int width, int height, int pixelCount) = ReadDimensions(bytes, offset, imageIndex, "color image");
        int packedLength = checked((pixelCount + 1) / 2);
        int dataOffset = checked(offset + 4);
        EnsureRange(bytes, dataOffset, packedLength, imageIndex, "color data");

        byte[] pixels = new byte[pixelCount];
        ReadOnlySpan<byte> packed = bytes.Slice(dataOffset, packedLength);
        int pixelOffset = 0;
        foreach (byte value in packed)
        {
            pixels[pixelOffset++] = (byte)(value >> 4);
            if (pixelOffset < pixelCount)
            {
                pixels[pixelOffset++] = (byte)(value & 0x0F);
            }
        }

        return new Mm2IndexedImage(width, height, pixels);
    }

    private static void ValidateMask(
        ReadOnlySpan<byte> bytes,
        int offset,
        Mm2IndexedImage colorImage,
        int imageIndex)
    {
        int bytesPerRow = checked((colorImage.Width + 7) / 8);
        int maskLength = checked(bytesPerRow * colorImage.Height);
        EnsureRange(bytes, offset, maskLength, imageIndex, "mask data");
    }

    private static (int Width, int Height, int PixelCount) ReadDimensions(
        ReadOnlySpan<byte> bytes,
        int offset,
        int imageIndex,
        string partName)
    {
        EnsureRange(bytes, offset, 4, imageIndex, $"{partName} header");
        int width = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(offset, 2));
        int height = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(offset + 2, 2));
        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException($"MM2 image {imageIndex} {partName} has invalid dimensions {width}x{height}.");
        }

        int pixelCount;
        try
        {
            pixelCount = checked(width * height);
        }
        catch (OverflowException error)
        {
            throw new InvalidDataException($"MM2 image {imageIndex} {partName} dimensions overflow.", error);
        }

        return (width, height, pixelCount);
    }

    private static void EnsureRange(
        ReadOnlySpan<byte> bytes,
        int offset,
        int length,
        int imageIndex,
        string partName)
    {
        if (offset < 0 || length < 0 || offset > bytes.Length - length)
        {
            throw new InvalidDataException(
                $"MM2 image {imageIndex} {partName} range 0x{offset:X}..0x{checked(offset + length):X} is outside the {bytes.Length}-byte archive.");
        }
    }
}
