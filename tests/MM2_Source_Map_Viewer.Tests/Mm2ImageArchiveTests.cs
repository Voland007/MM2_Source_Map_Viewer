// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using System.Buffers.Binary;
using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.Tests;

public sealed class Mm2ImageArchiveTests
{
    [Fact]
    public void Parse_DecodesHighNibbleBeforeLowNibble()
    {
        byte[] bytes = new byte[12];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(2, 2), 6);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(4, 2), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(6, 2), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(8, 2), 2);
        bytes[10] = 0x12;
        bytes[11] = 0xEF;

        Mm2ImageArchive archive = Mm2ImageArchive.Parse(bytes);

        Assert.Equal(1, archive.Count);
        Assert.Equal(2, archive[0].Width);
        Assert.Equal(2, archive[0].Height);
        Assert.Equal(new byte[] { 1, 2, 14, 15 }, archive[0].Pixels.ToArray());
    }

    [Fact]
    public void Parse_RejectsTruncatedMaskData()
    {
        byte[] bytes = new byte[11];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(2, 2), 6);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(4, 2), 11);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(6, 2), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(8, 2), 1);
        bytes[10] = 0x12;

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => Mm2ImageArchive.Parse(bytes));

        Assert.Contains("mask data range", error.Message);
    }
}
