// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

namespace MM2SourceMapViewer.Core;

/// <summary>
/// Palette used by the DOS bird's-eye map view. The values intentionally
/// match the captured game output rather than the generic 0xAA EGA palette.
/// </summary>
public static class Mm2MapPalette
{
    public static IReadOnlyList<Mm2RgbColor> Colors { get; } = Array.AsReadOnly(new[]
    {
        new Mm2RgbColor(0x00, 0x00, 0x00),
        new Mm2RgbColor(0x00, 0x00, 0x80),
        new Mm2RgbColor(0x00, 0xA0, 0x00),
        new Mm2RgbColor(0x00, 0xA0, 0x80),
        new Mm2RgbColor(0xA0, 0x00, 0x00),
        new Mm2RgbColor(0xA0, 0x00, 0x80),
        new Mm2RgbColor(0xA0, 0x40, 0x00),
        new Mm2RgbColor(0xA0, 0xA0, 0xA0),
        new Mm2RgbColor(0x40, 0x40, 0x40),
        new Mm2RgbColor(0x40, 0x40, 0xFF),
        new Mm2RgbColor(0x40, 0xFF, 0x40),
        new Mm2RgbColor(0x40, 0xFF, 0xFF),
        new Mm2RgbColor(0xFF, 0x40, 0x40),
        new Mm2RgbColor(0xFF, 0x40, 0xFF),
        new Mm2RgbColor(0xFF, 0xFF, 0x40),
        new Mm2RgbColor(0xFF, 0xFF, 0xFF)
    });
}
