// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using System.Security.Cryptography;
using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.Tests;

public sealed class ReferenceGameIntegrationTests
{
    private const string DefaultGameDirectory = @"C:\GOG Games\Might and Magic 2";

    [Theory]
    [InlineData(0, "4b7d63b0658e6cbd91bb8d09011fa7369d3bed251e3a12e437e0d06bada59d7a")]
    [InlineData(14, "55b173b45db721ce9426127cd08f293ab655f8fd05a72d43e51d4301d0a31a71")]
    [InlineData(17, "c56f1d8f36619e52b6ae5c8be17a47436a63b5c54d0e1e7a15ea861de038bb5c")]
    [InlineData(55, "8d1dad04303f2bfc6f5813c814543f83ff8ddc16e63c7a912ead8d6c5651cdf6")]
    public void FullyRevealedMaps_MatchIndependentlyDecodedGameRasters(
        int mapIndex,
        string expectedHash)
    {
        string gameDirectory = Environment.GetEnvironmentVariable("MM2_GAME_DIR") ?? DefaultGameDirectory;
        if (!File.Exists(Path.Combine(gameDirectory, "MAP.DAT"))
            || !File.Exists(Path.Combine(gameDirectory, "TOWNB.16"))
            || !File.Exists(Path.Combine(gameDirectory, "CAVEB.16"))
            || !File.Exists(Path.Combine(gameDirectory, "CASTLEB.16"))
            || !File.Exists(Path.Combine(gameDirectory, "OUTB.16")))
        {
            return;
        }

        var source = new Mm2GameMapSource(gameDirectory);
        Mm2ViewerMapDefinition map = Mm2ViewerMapCatalog.GetByMapIndex(mapIndex);
        Mm2IndexedImage rendered = source.RenderMap(map);

        string hash = Convert.ToHexString(SHA256.HashData(rendered.Pixels.Span)).ToLowerInvariant();
        Assert.Equal(expectedHash, hash);
    }
}
