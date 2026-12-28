// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using MM2Decoder;

namespace MM2SourceMapViewer.Core;

public sealed class Mm2GameMapSource
{
    private static readonly string[] TileArchiveNames =
    {
        Mm2ViewerMapCatalog.TownTiles,
        Mm2ViewerMapCatalog.CavernTiles,
        Mm2ViewerMapCatalog.CastleTiles,
        Mm2ViewerMapCatalog.OutdoorTiles
    };

    private readonly Dictionary<string, Mm2ImageArchive> _archives =
        new(StringComparer.OrdinalIgnoreCase);

    public Mm2GameMapSource(string gameDirectoryPath)
    {
        GameDirectory = new Mm2GameDirectory(gameDirectoryPath);

        string[] missingArchives = TileArchiveNames
            .Where(fileName => !File.Exists(Path.Combine(GameDirectory.RootPath, fileName)))
            .ToArray();
        if (missingArchives.Length != 0)
        {
            throw new FileNotFoundException(
                $"MM2 game directory '{GameDirectory.RootPath}' is missing map tile archive(s): {string.Join(", ", missingArchives)}.");
        }

        Maps = Mm2ViewerMapCatalog.GetAvailableMaps(
            GameDirectory.MapFile.Blocks.Select(block => block.Index));
    }

    public Mm2GameDirectory GameDirectory { get; }

    public IReadOnlyList<Mm2ViewerMapDefinition> Maps { get; }

    public Mm2MapData LoadMapData(Mm2ViewerMapDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return Mm2MapData.Parse(GameDirectory.UnpackMap(definition.MapIndex));
    }

    public Mm2IndexedImage RenderMap(Mm2ViewerMapDefinition definition) =>
        Mm2MapRenderer.Render(
            LoadMapData(definition),
            GetArchive(definition.TileArchiveFileName),
            definition.RenderMode);

    public Mm2ImageArchive GetArchive(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("Tile archive file name cannot be empty.", nameof(fileName));
        }

        if (_archives.TryGetValue(fileName, out Mm2ImageArchive? cached))
        {
            return cached;
        }

        string path = Path.Combine(GameDirectory.RootPath, fileName);
        Mm2ImageArchive archive = Mm2ImageArchive.Load(path);
        _archives.Add(fileName, archive);
        return archive;
    }
}
