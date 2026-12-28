// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using MM2Decoder;
using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.WinForms;

internal sealed class MapInfoPanel : GroupBox
{
    private readonly Label _mapNameValue = ValueLabel();
    private readonly Label _indexValue = ValueLabel();
    private readonly Label _resourceValue = ValueLabel();
    private readonly Label _coordinatesValue = ValueLabel();
    private readonly Label _tileValue = ValueLabel();
    private readonly Label _layer1Value = ValueLabel();
    private readonly Label _layer2Value = ValueLabel();

    public MapInfoPanel()
    {
        Text = "Данные карты и клетки";
        Dock = DockStyle.Bottom;
        Height = 220;
        Padding = new Padding(10, 22, 10, 10);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            AutoSize = false,
            Margin = Padding.Empty
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddRow(table, 0, "Карта", _mapNameValue);
        AddRow(table, 1, "MAP.DAT", _indexValue);
        AddRow(table, 2, "Тайлы", _resourceValue);
        AddRow(table, 3, "Клетка", _coordinatesValue);
        AddRow(table, 4, "Тайл", _tileValue);
        AddRow(table, 5, "Слой 1", _layer1Value);
        AddRow(table, 6, "Слой 2", _layer2Value);

        Controls.Add(table);
        Clear();
    }

    public void SetMap(Mm2ViewerMapDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        _mapNameValue.Text = definition.DisplayName;
        _indexValue.Text = $"#{definition.MapIndex}";
        _resourceValue.Text = definition.TileArchiveFileName;
        ClearCell();
    }

    public void SetCell(Mm2MapData map, Mm2ViewerMapDefinition definition, int x, int y)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(definition);
        Mm2MapCell cell = map.GetCell(x, y);
        _coordinatesValue.Text = $"({x}, {y}), offset 0x{cell.LinearOffset:X2}";
        int baseTileIndex = Mm2MapRenderer.GetBaseTileIndex(cell, definition.RenderMode);
        int? westEdgeTileIndex = definition.RenderMode == Mm2MapRenderMode.Indoor
            ? Mm2MapRenderer.GetIndoorWestEdgeTileIndex(cell)
            : null;
        _tileValue.Text = westEdgeTileIndex is null
            ? $"#{baseTileIndex}"
            : $"#{baseTileIndex}, западная грань #{westEdgeTileIndex}";
        _layer1Value.Text = $"0x{cell.Layer1Byte:X2}  {cell.Layer1Bits}";
        _layer2Value.Text = $"0x{cell.Layer2Byte:X2}  {cell.Layer2Bits}";
    }

    public void Clear()
    {
        _mapNameValue.Text = "—";
        _indexValue.Text = "—";
        _resourceValue.Text = "—";
        ClearCell();
    }

    public void ClearCell()
    {
        _coordinatesValue.Text = "Наведите курсор";
        _tileValue.Text = "—";
        _layer1Value.Text = "—";
        _layer2Value.Text = "—";
    }

    private static void AddRow(TableLayoutPanel table, int row, string caption, Control value)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 7f));
        var captionLabel = new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.DimGray,
            AutoEllipsis = true
        };
        table.Controls.Add(captionLabel, 0, row);
        table.Controls.Add(value, 1, row);
    }

    private static Label ValueLabel() => new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true,
        Font = new Font("Consolas", 9F, FontStyle.Regular, GraphicsUnit.Point)
    };
}
