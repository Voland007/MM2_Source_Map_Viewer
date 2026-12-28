// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.WinForms;

internal static class MapBitmapFactory
{
    public static void SavePng(Mm2IndexedImage image, string path)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("PNG output path cannot be empty.", nameof(path));
        }

        using Bitmap bitmap = CreateScaled(image, 1);
        bitmap.Save(path, ImageFormat.Png);
    }

    public static Bitmap CreateScaled(Mm2IndexedImage image, int scale)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (scale is < 1 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "Scale must be between 1 and 8.");
        }

        int width = checked(image.Width * scale);
        int height = checked(image.Height * scale);
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        try
        {
            BitmapData bitmapData = bitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);
            try
            {
                int stride = bitmapData.Stride;
                int absoluteStride = Math.Abs(stride);
                byte[] buffer = new byte[checked(absoluteStride * height)];
                ReadOnlySpan<byte> source = image.Pixels.Span;
                IReadOnlyList<Mm2RgbColor> palette = Mm2MapPalette.Colors;

                for (int destinationY = 0; destinationY < height; destinationY++)
                {
                    int sourceY = destinationY / scale;
                    int rowOffset = stride >= 0
                        ? destinationY * stride
                        : (height - 1 - destinationY) * absoluteStride;

                    for (int destinationX = 0; destinationX < width; destinationX++)
                    {
                        int sourceX = destinationX / scale;
                        byte colorIndex = source[(sourceY * image.Width) + sourceX];
                        Mm2RgbColor color = palette[colorIndex];
                        int pixelOffset = rowOffset + (destinationX * 4);
                        buffer[pixelOffset] = color.Blue;
                        buffer[pixelOffset + 1] = color.Green;
                        buffer[pixelOffset + 2] = color.Red;
                        buffer[pixelOffset + 3] = 0xFF;
                    }
                }

                Marshal.Copy(buffer, 0, bitmapData.Scan0, buffer.Length);
            }
            finally
            {
                bitmap.UnlockBits(bitmapData);
            }
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }

        return bitmap;
    }
}
