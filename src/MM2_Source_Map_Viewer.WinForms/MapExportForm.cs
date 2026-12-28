// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using System.Runtime.InteropServices;
using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.WinForms;

internal sealed class MapExportForm : Form
{
    private const int EmptyMapIndex = -1;
    private const int MaximumGridDimension = 12;

    private readonly Mm2GameMapSource _source;
    private readonly IReadOnlyDictionary<int, Mm2ViewerMapDefinition> _mapsByIndex;
    private readonly IReadOnlyList<MapSelectionChoice> _mapChoices;
    private readonly Dictionary<int, Mm2IndexedImage> _renderedMaps = new();
    private readonly NumericUpDown _columnCountUpDown = new();
    private readonly NumericUpDown _rowCountUpDown = new();
    private readonly DataGridView _layoutGrid = new();
    private readonly Label _summaryLabel = new();
    private readonly TextBox _fileNameTextBox = new();
    private readonly Button _exportButton = new();
    private readonly Button _cancelButton = new();

    private bool _rebuildingGrid;
    private bool _changingDimensions;

    public MapExportForm(Mm2GameMapSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
        _mapsByIndex = source.Maps.ToDictionary(map => map.MapIndex);
        _mapChoices = new[]
            {
                new MapSelectionChoice(EmptyMapIndex, "— пусто —")
            }
            .Concat(source.Maps.Select(map =>
                new MapSelectionChoice(map.MapIndex, $"{map.DisplayName}  [#{map.MapIndex}]")))
            .ToArray();

        Text = "Экспорт карт в PNG";
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(640, 440);
        ClientSize = new Size(1080, 680);
        BackColor = Color.FromArgb(244, 244, 246);
        ShowIcon = false;

        ConfigureControls();
        Controls.Add(CreateRootLayout());
        RebuildGrid(preserveValues: false);
        ApplyDefaultOutdoorLayout();

        AcceptButton = _exportButton;
        CancelButton = _cancelButton;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        FitToWorkingArea();
    }

    private void ConfigureControls()
    {
        _columnCountUpDown.Minimum = 1;
        _columnCountUpDown.Maximum = MaximumGridDimension;
        _columnCountUpDown.Value = Mm2MapExportLayout.DefaultColumnCount;
        _columnCountUpDown.Width = 58;
        _columnCountUpDown.TextAlign = HorizontalAlignment.Right;
        _columnCountUpDown.AccessibleName = "Количество столбцов сетки";

        _rowCountUpDown.Minimum = 1;
        _rowCountUpDown.Maximum = MaximumGridDimension;
        _rowCountUpDown.Value = Mm2MapExportLayout.DefaultRowCount;
        _rowCountUpDown.Width = 58;
        _rowCountUpDown.TextAlign = HorizontalAlignment.Right;
        _rowCountUpDown.AccessibleName = "Количество строк сетки";

        _columnCountUpDown.ValueChanged += (_, _) => ResizeGridFromControls();
        _rowCountUpDown.ValueChanged += (_, _) => ResizeGridFromControls();

        _layoutGrid.Dock = DockStyle.Fill;
        _layoutGrid.AllowUserToAddRows = false;
        _layoutGrid.AllowUserToDeleteRows = false;
        _layoutGrid.AllowUserToResizeRows = false;
        _layoutGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _layoutGrid.BackgroundColor = Color.White;
        _layoutGrid.BorderStyle = BorderStyle.Fixed3D;
        _layoutGrid.CellBorderStyle = DataGridViewCellBorderStyle.Single;
        _layoutGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _layoutGrid.ColumnHeadersHeight = 36;
        _layoutGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _layoutGrid.EditMode = DataGridViewEditMode.EditOnEnter;
        _layoutGrid.EnableHeadersVisualStyles = false;
        _layoutGrid.GridColor = Color.FromArgb(210, 210, 214);
        _layoutGrid.MultiSelect = false;
        _layoutGrid.RowHeadersWidth = 76;
        _layoutGrid.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        _layoutGrid.RowTemplate.Height = 34;
        _layoutGrid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        _layoutGrid.ShowCellToolTips = true;
        _layoutGrid.AccessibleName = "Сетка экспортируемых карт";
        _layoutGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 236, 239);
        _layoutGrid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _layoutGrid.RowHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 236, 239);
        _layoutGrid.RowHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _layoutGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(68, 119, 176);
        _layoutGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        _layoutGrid.CurrentCellDirtyStateChanged += (_, _) => CommitCurrentCellEdit();
        _layoutGrid.CellValueChanged += (_, _) => UpdateSummary();
        _layoutGrid.CellFormatting += FormatGridCell;
        _layoutGrid.CellToolTipTextNeeded += SetGridCellToolTip;

        _summaryLabel.Dock = DockStyle.Fill;
        _summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
        _summaryLabel.ForeColor = Color.FromArgb(72, 75, 80);
        _summaryLabel.AutoEllipsis = true;

        _fileNameTextBox.Dock = DockStyle.Fill;
        _fileNameTextBox.Text = Mm2MapExportLayout.DefaultFileName;
        _fileNameTextBox.AccessibleName = "Имя экспортируемого PNG-файла";

        _exportButton.Text = "Экспорт";
        _exportButton.AutoSize = true;
        _exportButton.MinimumSize = new Size(112, 32);
        _exportButton.Click += (_, _) => ExportMaps();

        _cancelButton.Text = "Закрыть";
        _cancelButton.AutoSize = true;
        _cancelButton.MinimumSize = new Size(92, 32);
        _cancelButton.DialogResult = DialogResult.Cancel;
    }

    private Control CreateRootLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(14),
            ColumnCount = 1,
            RowCount = 6,
            BackColor = BackColor
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));

        root.Controls.Add(CreateHeader(), 0, 0);
        root.Controls.Add(CreateGridControls(), 0, 1);
        root.Controls.Add(_layoutGrid, 0, 2);
        root.Controls.Add(_summaryLabel, 0, 3);
        root.Controls.Add(CreateFileNameArea(), 0, 4);
        root.Controls.Add(CreateButtonArea(), 0, 5);
        return root;
    }

    private void FitToWorkingArea()
    {
        Screen screen = Owner is null ? Screen.FromControl(this) : Screen.FromControl(Owner);
        Rectangle workingArea = screen.WorkingArea;
        const int margin = 12;
        int availableWidth = Math.Max(1, workingArea.Width - (margin * 2));
        int availableHeight = Math.Max(1, workingArea.Height - (margin * 2));

        if (MinimumSize.Width > availableWidth || MinimumSize.Height > availableHeight)
        {
            MinimumSize = new Size(
                Math.Min(MinimumSize.Width, availableWidth),
                Math.Min(MinimumSize.Height, availableHeight));
        }

        int targetWidth = Math.Min(Width, availableWidth);
        int targetHeight = Math.Min(Height, availableHeight);
        Rectangle anchor = Owner?.Bounds ?? workingArea;
        int desiredX = anchor.Left + ((anchor.Width - targetWidth) / 2);
        int desiredY = anchor.Top + ((anchor.Height - targetHeight) / 2);
        int targetX = Math.Clamp(desiredX, workingArea.Left, workingArea.Right - targetWidth);
        int targetY = Math.Clamp(desiredY, workingArea.Top, workingArea.Bottom - targetHeight);
        Bounds = new Rectangle(targetX, targetY, targetWidth, targetHeight);
    }

    private Control CreateHeader()
    {
        var panel = new Panel { Dock = DockStyle.Fill };
        var title = new Label
        {
            Text = "Составная карта",
            Dock = DockStyle.Top,
            Height = 31,
            Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold, GraphicsUnit.Point),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var description = new Label
        {
            Text = "Выберите карту для каждой позиции. Ячейки соединяются без зазоров; пустые позиции будут чёрными.",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(80, 83, 88),
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true
        };
        panel.Controls.Add(description);
        panel.Controls.Add(title);
        return panel;
    }

    private Control CreateGridControls()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 7, 0, 4)
        };
        panel.Controls.Add(CreateInlineLabel("Столбцов:"));
        panel.Controls.Add(_columnCountUpDown);
        panel.Controls.Add(CreateInlineLabel("Строк:"));
        panel.Controls.Add(_rowCountUpDown);

        var defaultButton = new Button
        {
            Text = "A-1…E-4 по умолчанию",
            AutoSize = true,
            Height = 28,
            Margin = new Padding(18, 0, 3, 0)
        };
        defaultButton.Click += (_, _) => ApplyDefaultOutdoorLayout();
        panel.Controls.Add(defaultButton);

        var clearButton = new Button
        {
            Text = "Очистить",
            AutoSize = true,
            Height = 28,
            Margin = new Padding(8, 0, 3, 0)
        };
        clearButton.Click += (_, _) => ClearGrid();
        panel.Controls.Add(clearButton);
        return panel;
    }

    private Control CreateFileNameArea()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 6, 0, 5)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116F));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        panel.Controls.Add(new Label
        {
            Text = "Имя PNG-файла:",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        panel.Controls.Add(_fileNameTextBox, 1, 0);
        return panel;
    }

    private Control CreateButtonArea()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 7, 0, 0)
        };
        panel.Controls.Add(_exportButton);
        panel.Controls.Add(_cancelButton);
        return panel;
    }

    private static Label CreateInlineLabel(string text) =>
        new()
        {
            Text = text,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(4, 5, 3, 0)
        };

    private void ResizeGridFromControls()
    {
        if (!_changingDimensions)
        {
            RebuildGrid(preserveValues: true);
        }
    }

    private void RebuildGrid(bool preserveValues)
    {
        Dictionary<(int Column, int Row), int> savedValues = preserveValues
            ? CaptureGridValues()
            : new Dictionary<(int Column, int Row), int>();
        int columnCount = decimal.ToInt32(_columnCountUpDown.Value);
        int rowCount = decimal.ToInt32(_rowCountUpDown.Value);

        _rebuildingGrid = true;
        _layoutGrid.SuspendLayout();
        try
        {
            _layoutGrid.EndEdit();
            _layoutGrid.Rows.Clear();
            _layoutGrid.Columns.Clear();

            for (int column = 0; column < columnCount; column++)
            {
                var gridColumn = new DataGridViewComboBoxColumn
                {
                    Name = $"MapColumn{column + 1}",
                    HeaderText = $"Столбец {column + 1}",
                    DataSource = _mapChoices.ToArray(),
                    DisplayMember = nameof(MapSelectionChoice.DisplayText),
                    ValueMember = nameof(MapSelectionChoice.MapIndex),
                    ValueType = typeof(int),
                    DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
                    FlatStyle = FlatStyle.Flat,
                    MinimumWidth = 138,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    DropDownWidth = 310,
                    MaxDropDownItems = 20
                };
                _layoutGrid.Columns.Add(gridColumn);
            }

            _layoutGrid.RowCount = rowCount;
            for (int row = 0; row < rowCount; row++)
            {
                _layoutGrid.Rows[row].HeaderCell.Value = $"Строка {row + 1}";
                _layoutGrid.Rows[row].Height = 34;
                for (int column = 0; column < columnCount; column++)
                {
                    int mapIndex = savedValues.TryGetValue((column, row), out int savedMapIndex)
                        && _mapsByIndex.ContainsKey(savedMapIndex)
                            ? savedMapIndex
                            : EmptyMapIndex;
                    _layoutGrid[column, row].Value = mapIndex;
                }
            }
        }
        finally
        {
            _layoutGrid.ResumeLayout();
            _rebuildingGrid = false;
        }

        UpdateSummary();
    }

    private Dictionary<(int Column, int Row), int> CaptureGridValues()
    {
        var result = new Dictionary<(int Column, int Row), int>();
        for (int row = 0; row < _layoutGrid.RowCount; row++)
        {
            for (int column = 0; column < _layoutGrid.ColumnCount; column++)
            {
                int mapIndex = GetCellMapIndex(_layoutGrid[column, row]);
                if (mapIndex != EmptyMapIndex)
                {
                    result[(column, row)] = mapIndex;
                }
            }
        }

        return result;
    }

    private void ApplyDefaultOutdoorLayout()
    {
        _changingDimensions = true;
        try
        {
            _columnCountUpDown.Value = Mm2MapExportLayout.DefaultColumnCount;
            _rowCountUpDown.Value = Mm2MapExportLayout.DefaultRowCount;
        }
        finally
        {
            _changingDimensions = false;
        }

        RebuildGrid(preserveValues: false);
        _rebuildingGrid = true;
        try
        {
            foreach (Mm2MapLayoutEntry item in Mm2MapExportLayout.CreateDefaultOutdoorLayout(_source.Maps))
            {
                _layoutGrid[item.Column, item.Row].Value = item.Map.MapIndex;
            }
        }
        finally
        {
            _rebuildingGrid = false;
        }

        UpdateSummary();
    }

    private void ClearGrid()
    {
        _rebuildingGrid = true;
        try
        {
            foreach (DataGridViewCell cell in _layoutGrid.Rows
                         .Cast<DataGridViewRow>()
                         .SelectMany(row => row.Cells.Cast<DataGridViewCell>()))
            {
                cell.Value = EmptyMapIndex;
            }
        }
        finally
        {
            _rebuildingGrid = false;
        }

        UpdateSummary();
    }

    private void CommitCurrentCellEdit()
    {
        if (_layoutGrid.IsCurrentCellDirty)
        {
            _layoutGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }
    }

    private void FormatGridCell(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        int mapIndex = GetCellMapIndex(_layoutGrid[e.ColumnIndex, e.RowIndex]);
        e.CellStyle.BackColor = mapIndex == EmptyMapIndex
            ? Color.White
            : Color.FromArgb(235, 245, 255);
    }

    private void SetGridCellToolTip(object? sender, DataGridViewCellToolTipTextNeededEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        int mapIndex = GetCellMapIndex(_layoutGrid[e.ColumnIndex, e.RowIndex]);
        e.ToolTipText = _mapsByIndex.TryGetValue(mapIndex, out Mm2ViewerMapDefinition? map)
            ? $"{map.DisplayName} · MAP.DAT[{map.MapIndex}] · позиция ({e.ColumnIndex + 1}, {e.RowIndex + 1})"
            : $"Пустая позиция ({e.ColumnIndex + 1}, {e.RowIndex + 1})";
    }

    private void UpdateSummary()
    {
        if (_rebuildingGrid)
        {
            return;
        }

        int[] selectedMapIndexes = CaptureGridValues().Values.ToArray();
        int duplicateCount = selectedMapIndexes.Length - selectedMapIndexes.Distinct().Count();
        int outputWidth = decimal.ToInt32(_columnCountUpDown.Value) * Mm2MapRenderer.Width;
        int outputHeight = decimal.ToInt32(_rowCountUpDown.Value) * Mm2MapRenderer.Height;
        _summaryLabel.ForeColor = duplicateCount == 0
            ? Color.FromArgb(72, 75, 80)
            : Color.FromArgb(170, 45, 45);
        _summaryLabel.Text = duplicateCount == 0
            ? $"Выбрано карт: {selectedMapIndexes.Length} · размер PNG: {outputWidth}×{outputHeight} px"
            : $"Выбрано карт: {selectedMapIndexes.Length} · повторов: {duplicateCount} · каждая карта может встречаться только один раз";
    }

    private void ExportMaps()
    {
        _layoutGrid.EndEdit();
        IReadOnlyList<GridSelection>? selections = ValidateSelections();
        if (selections is null)
        {
            return;
        }

        string? outputPath = PromptForOutputPath();
        if (outputPath is null)
        {
            return;
        }

        UseWaitCursor = true;
        _exportButton.Enabled = false;
        _summaryLabel.ForeColor = Color.FromArgb(72, 75, 80);
        _summaryLabel.Text = $"Рендеринг и сохранение {selections.Count} карт…";
        _summaryLabel.Update();
        try
        {
            Mm2MapCompositeItem[] items = selections
                .Select(selection => new Mm2MapCompositeItem(
                    GetRenderedMap(selection.Map),
                    selection.Column,
                    selection.Row))
                .ToArray();
            Mm2IndexedImage composite = Mm2MapComposer.Compose(
                decimal.ToInt32(_columnCountUpDown.Value),
                decimal.ToInt32(_rowCountUpDown.Value),
                items);
            MapBitmapFactory.SavePng(composite, outputPath);
            _fileNameTextBox.Text = Path.GetFileName(outputPath);

            MessageBox.Show(
                this,
                $"Экспортировано карт: {selections.Count}\nРазмер: {composite.Width}×{composite.Height} px\n\n{outputPath}",
                "Экспорт PNG завершён",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception error) when (error is IOException
            or InvalidDataException
            or ArgumentException
            or UnauthorizedAccessException
            or System.Security.SecurityException
            or ExternalException
            or OverflowException)
        {
            MessageBox.Show(
                this,
                error.Message,
                "Не удалось экспортировать PNG",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _exportButton.Enabled = true;
            UseWaitCursor = false;
            UpdateSummary();
        }
    }

    private IReadOnlyList<GridSelection>? ValidateSelections()
    {
        var result = new List<GridSelection>();
        var firstPositionByMap = new Dictionary<int, (int Column, int Row)>();
        for (int row = 0; row < _layoutGrid.RowCount; row++)
        {
            for (int column = 0; column < _layoutGrid.ColumnCount; column++)
            {
                int mapIndex = GetCellMapIndex(_layoutGrid[column, row]);
                if (mapIndex == EmptyMapIndex)
                {
                    continue;
                }

                if (!_mapsByIndex.TryGetValue(mapIndex, out Mm2ViewerMapDefinition? map))
                {
                    MessageBox.Show(
                        this,
                        $"В позиции ({column + 1}, {row + 1}) выбрана недоступная карта.",
                        "Проверьте сетку",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    _layoutGrid.CurrentCell = _layoutGrid[column, row];
                    return null;
                }

                if (firstPositionByMap.TryGetValue(mapIndex, out (int Column, int Row) firstPosition))
                {
                    MessageBox.Show(
                        this,
                        $"Карта {map.DisplayName} выбрана дважды: "
                        + $"({firstPosition.Column + 1}, {firstPosition.Row + 1}) и ({column + 1}, {row + 1}).",
                        "Проверьте сетку",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    _layoutGrid.CurrentCell = _layoutGrid[column, row];
                    return null;
                }

                firstPositionByMap.Add(mapIndex, (column, row));
                result.Add(new GridSelection(map, column, row));
            }
        }

        if (result.Count == 0)
        {
            MessageBox.Show(
                this,
                "Выберите хотя бы одну карту для экспорта.",
                "Проверьте сетку",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return null;
        }

        return result;
    }

    private string? PromptForOutputPath()
    {
        string requestedName = _fileNameTextBox.Text.Trim();
        if (requestedName.Length == 0)
        {
            MessageBox.Show(
                this,
                "Введите имя PNG-файла.",
                "Не указано имя файла",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _fileNameTextBox.Focus();
            return null;
        }

        try
        {
            requestedName = Path.ChangeExtension(requestedName, ".PNG");
            using var dialog = new SaveFileDialog
            {
                Title = "Сохранить составную карту",
                Filter = "PNG-изображение (*.png)|*.png",
                DefaultExt = "png",
                AddExtension = true,
                OverwritePrompt = true,
                RestoreDirectory = true,
                FileName = requestedName
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return null;
            }

            string outputPath = dialog.FileName;
            if (!string.Equals(Path.GetExtension(outputPath), ".png", StringComparison.OrdinalIgnoreCase))
            {
                string normalizedPath = Path.ChangeExtension(outputPath, ".PNG");
                if (File.Exists(normalizedPath)
                    && MessageBox.Show(
                        this,
                        $"Файл уже существует:\n{normalizedPath}\n\nЗаменить его?",
                        "Подтверждение замены",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    return null;
                }

                outputPath = normalizedPath;
            }

            return outputPath;
        }
        catch (Exception error) when (error is ArgumentException
            or NotSupportedException
            or PathTooLongException)
        {
            MessageBox.Show(
                this,
                error.Message,
                "Некорректное имя файла",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _fileNameTextBox.Focus();
            return null;
        }
    }

    private Mm2IndexedImage GetRenderedMap(Mm2ViewerMapDefinition map)
    {
        if (_renderedMaps.TryGetValue(map.MapIndex, out Mm2IndexedImage? image))
        {
            return image;
        }

        image = _source.RenderMap(map);
        _renderedMaps.Add(map.MapIndex, image);
        return image;
    }

    private static int GetCellMapIndex(DataGridViewCell cell) =>
        cell.Value is int mapIndex ? mapIndex : EmptyMapIndex;

    private sealed record MapSelectionChoice(int MapIndex, string DisplayText);

    private sealed record GridSelection(
        Mm2ViewerMapDefinition Map,
        int Column,
        int Row);
}
