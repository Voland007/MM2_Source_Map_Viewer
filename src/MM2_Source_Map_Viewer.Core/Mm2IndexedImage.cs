// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

namespace MM2SourceMapViewer.Core;

public sealed class Mm2IndexedImage
{
    private readonly byte[] _pixels;

    public Mm2IndexedImage(int width, int height, ReadOnlySpan<byte> pixels)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Image width must be positive.");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "Image height must be positive.");
        }

        int expectedLength = checked(width * height);
        if (pixels.Length != expectedLength)
        {
            throw new ArgumentException(
                $"A {width}x{height} indexed image requires {expectedLength} pixels; received {pixels.Length}.",
                nameof(pixels));
        }

        foreach (byte pixel in pixels)
        {
            if (pixel > 15)
            {
                throw new ArgumentException(
                    "MM2 indexed image pixels must be EGA color indexes from 0 through 15.",
                    nameof(pixels));
            }
        }

        Width = width;
        Height = height;
        _pixels = pixels.ToArray();
    }

    public int Width { get; }

    public int Height { get; }

    public ReadOnlyMemory<byte> Pixels => _pixels;

    public byte GetPixel(int x, int y)
    {
        if (x is < 0 || x >= Width)
        {
            throw new ArgumentOutOfRangeException(nameof(x));
        }

        if (y is < 0 || y >= Height)
        {
            throw new ArgumentOutOfRangeException(nameof(y));
        }

        return _pixels[checked((y * Width) + x)];
    }
}
