// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

namespace MM2SourceMapViewer.Core;

public sealed record Mm2ViewerMapDefinition(
    int MapIndex,
    string StableName,
    string DisplayName,
    Mm2MapKind Kind,
    string TileArchiveFileName,
    Mm2MapRenderMode RenderMode,
    int DisplayOrder)
{
    public string CategoryDisplayName => Kind switch
    {
        Mm2MapKind.Town => "Города",
        Mm2MapKind.Cavern => "Пещеры",
        Mm2MapKind.Castle => "Замки",
        Mm2MapKind.Dungeon => "Подземелья",
        Mm2MapKind.Special => "Особые локации",
        Mm2MapKind.OutdoorRegion => "Регионы Крона",
        Mm2MapKind.ElementalPlane => "Стихийные планы",
        _ => "Неизвестные карты"
    };

    public string KindDisplayName => Kind switch
    {
        Mm2MapKind.Town => "город",
        Mm2MapKind.Cavern => "пещера",
        Mm2MapKind.Castle => "замок",
        Mm2MapKind.Dungeon => "подземелье",
        Mm2MapKind.Special => "особая",
        Mm2MapKind.OutdoorRegion => "регион",
        Mm2MapKind.ElementalPlane => "стихийный план",
        _ => "неизвестно"
    };
}
