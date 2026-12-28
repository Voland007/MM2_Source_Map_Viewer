// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using MM2Decoder;
using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.WinForms;

internal sealed class MainForm : Form
{
    private const string DefaultGameDirectory = @"C:\GOG Games\Might and Magic 2";

    private readonly string? _requestedGameDirectory;
    private readonly ToolStripButton _exportMapsButton = new();
    private readonly ToolStripTextBox _gameDirectoryTextBox = new();
    private readonly ToolStripComboBox _zoomComboBox = new();
    private readonly TextBox _searchTextBox = new();
    private readonly ListView _mapListView = new();
    private readonly MapInfoPanel _mapInfoPanel = new();
    private readonly Panel _mapScrollPanel = new();
    private readonly Panel _mapHostPanel = new();
    private readonly MapViewControl _mapView = new();
    private readonly Label _emptyMapLabel = new();
    private readonly Label _mapTitleLabel = new();
    private readonly Label _mapSubtitleLabel = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly ToolStripStatusLabel _cellStatusLabel = new();

    private Mm2GameMapSource? _source;
    private Mm2MapData? _currentMap;
    private Mm2ViewerMapDefinition? _currentDefinition;
    private bool _initialLoadAttempted;

    public MainForm(string? requestedGameDirectory)
    {
        _requestedGameDirectory = requestedGameDirectory;

        Text = "Might and Magic II — просмотрщик карт";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 680);
        ClientSize = new Size(1240, 790);
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        BackColor = Color.FromArgb(244, 244, 246);

        Controls.Add(CreateMainSplitContainer());
        Controls.Add(CreateStatusStrip());
        Controls.Add(CreateToolStrip());

        _searchTextBox.TextChanged += (_, _) => PopulateMapList(_currentDefinition?.MapIndex);
        _mapListView.SelectedIndexChanged += (_, _) => LoadSelectedMap();
        _zoomComboBox.SelectedIndexChanged += (_, _) => ChangeZoom();
        _mapView.CellHovered += (_, eventArgs) => ShowCell(eventArgs.X, eventArgs.Y);
        _mapView.MapMouseLeft += (_, _) => ClearCellDisplay();
        _mapView.SizeChanged += (_, _) => UpdateMapHostLayout();
        _mapScrollPanel.Resize += (_, _) => UpdateMapHostLayout();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_initialLoadAttempted)
        {
            return;
        }

        _initialLoadAttempted = true;
        string? initialDirectory = ResolveInitialGameDirectory();
        if (initialDirectory is not null)
        {
            LoadGameDirectory(initialDirectory, showErrors: true);
        }
        else
        {
            ShowEmptyState("Выберите папку установленной DOS/GOG-версии Might and Magic II.");
        }
    }

    private ToolStrip CreateToolStrip()
    {
        var toolStrip = new ToolStrip
        {
            GripStyle = ToolStripGripStyle.Hidden,
            Dock = DockStyle.Top,
            Padding = new Padding(8, 5, 8, 5),
            AutoSize = true,
            BackColor = Color.White
        };

        var openButton = new ToolStripButton("Папка игры…")
        {
            ToolTipText = "Выбрать каталог с MAP.DAT и графическими ресурсами MM2",
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            AutoSize = true
        };
        openButton.Click += (_, _) => ChooseGameDirectory();

        _exportMapsButton.Text = "Экспорт PNG…";
        _exportMapsButton.ToolTipText = "Собрать несколько карт в одно PNG-изображение";
        _exportMapsButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        _exportMapsButton.AutoSize = true;
        _exportMapsButton.Enabled = false;
        _exportMapsButton.Click += (_, _) => OpenMapExport();

        _gameDirectoryTextBox.ReadOnly = true;
        _gameDirectoryTextBox.AutoSize = false;
        _gameDirectoryTextBox.Width = 500;
        _gameDirectoryTextBox.ToolTipText = "Текущий каталог игры";

        _zoomComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _zoomComboBox.AutoSize = false;
        _zoomComboBox.Width = 66;
        _zoomComboBox.Items.AddRange(new object[] { "×1", "×2", "×3", "×4" });
        _zoomComboBox.SelectedIndex = 1;
        _zoomComboBox.ToolTipText = "Целочисленный масштаб без сглаживания";

        toolStrip.Items.Add(openButton);
        toolStrip.Items.Add(_exportMapsButton);
        toolStrip.Items.Add(new ToolStripSeparator());
        toolStrip.Items.Add(new ToolStripLabel("Каталог:"));
        toolStrip.Items.Add(_gameDirectoryTextBox);
        toolStrip.Items.Add(new ToolStripSeparator());
        toolStrip.Items.Add(new ToolStripLabel("Масштаб:"));
        toolStrip.Items.Add(_zoomComboBox);
        return toolStrip;
    }

    private StatusStrip CreateStatusStrip()
    {
        var statusStrip = new StatusStrip
        {
            SizingGrip = false,
            BackColor = Color.White
        };
        _statusLabel.Spring = true;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.Text = "Каталог игры не открыт";
        _cellStatusLabel.BorderSides = ToolStripStatusLabelBorderSides.Left;
        _cellStatusLabel.Text = "Клетка: —";
        statusStrip.Items.Add(_statusLabel);
        statusStrip.Items.Add(_cellStatusLabel);
        return statusStrip;
    }

    private Control CreateMainSplitContainer()
    {
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Size = ClientSize,
            Orientation = Orientation.Vertical,
            SplitterDistance = 355,
            FixedPanel = FixedPanel.Panel1,
            Panel1MinSize = 300,
            Panel2MinSize = 500,
            BackColor = Color.FromArgb(210, 210, 214)
        };
        split.Panel1.BackColor = Color.White;
        split.Panel2.BackColor = Color.FromArgb(20, 22, 24);
        split.Panel1.Padding = new Padding(10);

        split.Panel1.Controls.Add(CreateMapListArea());
        split.Panel1.Controls.Add(_mapInfoPanel);
        split.Panel2.Controls.Add(CreateMapArea());
        return split;
    }

    private Control CreateMapListArea()
    {
        var listArea = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 0, 0, 10)
        };

        var searchPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(0, 0, 0, 8)
        };
        var heading = new Label
        {
            Text = "Карты",
            Dock = DockStyle.Top,
            Height = 25,
            Font = new Font(Font, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        _searchTextBox.Dock = DockStyle.Bottom;
        _searchTextBox.Height = 28;
        _searchTextBox.PlaceholderText = "Поиск по имени или индексу";
        _searchTextBox.AccessibleName = "Поиск карты";
        searchPanel.Controls.Add(_searchTextBox);
        searchPanel.Controls.Add(heading);

        _mapListView.Dock = DockStyle.Fill;
        _mapListView.View = View.Details;
        _mapListView.FullRowSelect = true;
        _mapListView.HideSelection = false;
        _mapListView.MultiSelect = false;
        _mapListView.ShowGroups = true;
        _mapListView.ShowItemToolTips = true;
        _mapListView.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _mapListView.Columns.Add("#", 42, HorizontalAlignment.Right);
        _mapListView.Columns.Add("Название", 170, HorizontalAlignment.Left);
        _mapListView.Columns.Add("Тип", 92, HorizontalAlignment.Left);
        _mapListView.AccessibleName = "Список карт MM2";

        listArea.Controls.Add(_mapListView);
        listArea.Controls.Add(searchPanel);
        return listArea;
    }

    private Control CreateMapArea()
    {
        var mapArea = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(20, 22, 24)
        };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            Padding = new Padding(18, 10, 18, 8),
            BackColor = Color.FromArgb(35, 38, 42)
        };
        _mapTitleLabel.Dock = DockStyle.Top;
        _mapTitleLabel.Height = 29;
        _mapTitleLabel.Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold, GraphicsUnit.Point);
        _mapTitleLabel.ForeColor = Color.White;
        _mapTitleLabel.Text = "Карта не выбрана";
        _mapTitleLabel.AutoEllipsis = true;
        _mapSubtitleLabel.Dock = DockStyle.Fill;
        _mapSubtitleLabel.ForeColor = Color.FromArgb(184, 188, 194);
        _mapSubtitleLabel.TextAlign = ContentAlignment.MiddleLeft;
        _mapSubtitleLabel.Text = "16×16 клеток · игровой тайловый рендер";
        header.Controls.Add(_mapSubtitleLabel);
        header.Controls.Add(_mapTitleLabel);

        _mapScrollPanel.Dock = DockStyle.Fill;
        _mapScrollPanel.AutoScroll = true;
        _mapScrollPanel.BackColor = Color.FromArgb(20, 22, 24);

        _mapHostPanel.BackColor = Color.FromArgb(20, 22, 24);
        _mapHostPanel.Controls.Add(_mapView);
        _mapHostPanel.Controls.Add(_emptyMapLabel);
        _mapScrollPanel.Controls.Add(_mapHostPanel);

        _emptyMapLabel.AutoSize = false;
        _emptyMapLabel.ForeColor = Color.FromArgb(190, 194, 200);
        _emptyMapLabel.TextAlign = ContentAlignment.MiddleCenter;
        _emptyMapLabel.Font = new Font("Segoe UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
        _emptyMapLabel.Text = "Откройте каталог игры, чтобы увидеть карты.";
        _emptyMapLabel.BringToFront();

        mapArea.Controls.Add(_mapScrollPanel);
        mapArea.Controls.Add(header);
        return mapArea;
    }

    private void ChooseGameDirectory()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Выберите папку установленной DOS/GOG-версии Might and Magic II",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
            SelectedPath = _source?.GameDirectory.RootPath
                ?? (Directory.Exists(DefaultGameDirectory) ? DefaultGameDirectory : string.Empty)
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadGameDirectory(dialog.SelectedPath, showErrors: true);
        }
    }

    private void OpenMapExport()
    {
        if (_source is null)
        {
            return;
        }

        using var exportForm = new MapExportForm(_source);
        exportForm.ShowDialog(this);
    }

    private void LoadGameDirectory(string path, bool showErrors)
    {
        UseWaitCursor = true;
        Enabled = false;
        try
        {
            var source = new Mm2GameMapSource(path);
            _source = source;
            _exportMapsButton.Enabled = true;
            _currentMap = null;
            _currentDefinition = null;
            _gameDirectoryTextBox.Text = source.GameDirectory.RootPath;
            _searchTextBox.Clear();
            _statusLabel.Text = $"Открыто карт: {source.Maps.Count} · профиль {source.GameDirectory.RuntimeProfile.Kind}";
            PopulateMapList(preferredMapIndex: 14);
        }
        catch (Exception error) when (error is IOException
            or InvalidDataException
            or ArgumentException
            or UnauthorizedAccessException
            or System.Security.SecurityException)
        {
            if (_source is null)
            {
                ShowEmptyState("Не удалось открыть каталог игры. Нажмите «Папка игры…» и выберите другую папку.");
            }

            if (showErrors)
            {
                MessageBox.Show(
                    this,
                    error.Message,
                    "Не удалось открыть Might and Magic II",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        finally
        {
            Enabled = true;
            UseWaitCursor = false;
        }
    }

    private void PopulateMapList(int? preferredMapIndex)
    {
        if (_source is null)
        {
            _mapListView.Items.Clear();
            _mapListView.Groups.Clear();
            return;
        }

        string filter = _searchTextBox.Text.Trim();
        IReadOnlyList<Mm2ViewerMapDefinition> filtered = _source.Maps
            .Where(definition => MatchesFilter(definition, filter))
            .ToArray();

        ListViewItem? itemToSelect = null;
        _mapListView.BeginUpdate();
        try
        {
            _mapListView.Items.Clear();
            _mapListView.Groups.Clear();

            var groups = new Dictionary<string, ListViewGroup>(StringComparer.Ordinal);
            foreach (Mm2ViewerMapDefinition definition in filtered)
            {
                if (!groups.TryGetValue(definition.CategoryDisplayName, out ListViewGroup? group))
                {
                    group = new ListViewGroup(definition.CategoryDisplayName, HorizontalAlignment.Left);
                    groups.Add(definition.CategoryDisplayName, group);
                    _mapListView.Groups.Add(group);
                }

                var item = new ListViewItem(definition.MapIndex.ToString(), group)
                {
                    Tag = definition,
                    ToolTipText =
                        $"{definition.DisplayName} · MAP.DAT[{definition.MapIndex}] · {definition.TileArchiveFileName}"
                };
                item.SubItems.Add(definition.DisplayName);
                item.SubItems.Add(definition.KindDisplayName);
                _mapListView.Items.Add(item);
            }

            itemToSelect = _mapListView.Items
                .Cast<ListViewItem>()
                .FirstOrDefault(item => ((Mm2ViewerMapDefinition)item.Tag!).MapIndex == preferredMapIndex);
            itemToSelect ??= _mapListView.Items.Count == 0 ? null : _mapListView.Items[0];
        }
        finally
        {
            _mapListView.EndUpdate();
        }

        if (itemToSelect is not null)
        {
            itemToSelect.Selected = true;
            itemToSelect.Focused = true;
            itemToSelect.EnsureVisible();
        }
        else
        {
            ShowEmptyState("По заданному фильтру карты не найдены.");
            _statusLabel.Text = $"Карты не найдены · открыто блоков: {_source.Maps.Count}";
        }
    }

    private void LoadSelectedMap()
    {
        if (_source is null || _mapListView.SelectedItems.Count != 1)
        {
            return;
        }

        var definition = (Mm2ViewerMapDefinition)_mapListView.SelectedItems[0].Tag!;
        try
        {
            Mm2MapData map = _source.LoadMapData(definition);
            Mm2IndexedImage image = Mm2MapRenderer.Render(
                map,
                _source.GetArchive(definition.TileArchiveFileName),
                definition.RenderMode);
            _currentDefinition = definition;
            _currentMap = map;
            _mapView.SetImage(image);
            _mapInfoPanel.SetMap(definition);
            _mapTitleLabel.Text = definition.DisplayName;
            _mapSubtitleLabel.Text =
                $"MAP.DAT[{definition.MapIndex}] · {definition.TileArchiveFileName} · 256×176 px · 16×16 клеток";
            _emptyMapLabel.Visible = false;
            _statusLabel.Text =
                $"{definition.DisplayName} · {definition.KindDisplayName} · игровой масштаб ×{_mapView.Zoom}";
            ClearCellDisplay();
            UpdateMapHostLayout();
        }
        catch (Exception error) when (error is IOException
            or InvalidDataException
            or ArgumentException
            or UnauthorizedAccessException
            or System.Security.SecurityException)
        {
            MessageBox.Show(
                this,
                error.Message,
                $"Не удалось отобразить {definition.DisplayName}",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ChangeZoom()
    {
        int zoom = _zoomComboBox.SelectedIndex + 1;
        if (zoom is < 1 or > 4)
        {
            return;
        }

        _mapView.Zoom = zoom;
        if (_currentDefinition is not null)
        {
            _statusLabel.Text =
                $"{_currentDefinition.DisplayName} · {_currentDefinition.KindDisplayName} · игровой масштаб ×{zoom}";
        }
        UpdateMapHostLayout();
    }

    private void ShowCell(int x, int y)
    {
        if (_currentMap is null || _currentDefinition is null)
        {
            return;
        }

        Mm2MapCell cell = _currentMap.GetCell(x, y);
        int tileIndex = Mm2MapRenderer.GetBaseTileIndex(cell, _currentDefinition.RenderMode);
        _mapInfoPanel.SetCell(_currentMap, _currentDefinition, x, y);
        _cellStatusLabel.Text =
            $"Клетка ({x}, {y}) · тайл #{tileIndex} · L1 0x{cell.Layer1Byte:X2} · L2 0x{cell.Layer2Byte:X2}";
    }

    private void ClearCellDisplay()
    {
        _mapInfoPanel.ClearCell();
        _cellStatusLabel.Text = "Клетка: —";
    }

    private void ShowEmptyState(string message)
    {
        _currentMap = null;
        _currentDefinition = null;
        _mapView.SetImage(null);
        _mapInfoPanel.Clear();
        _mapTitleLabel.Text = "Карта не выбрана";
        _mapSubtitleLabel.Text = "16×16 клеток · игровой тайловый рендер";
        _emptyMapLabel.Text = message;
        _emptyMapLabel.Visible = true;
        _statusLabel.Text = "Каталог игры не открыт";
        ClearCellDisplay();
        UpdateMapHostLayout();
    }

    private void UpdateMapHostLayout()
    {
        const int margin = 36;
        int viewportWidth = Math.Max(0, _mapScrollPanel.ClientSize.Width);
        int viewportHeight = Math.Max(0, _mapScrollPanel.ClientSize.Height);
        int hostWidth = Math.Max(viewportWidth, _mapView.Width + (margin * 2));
        int hostHeight = Math.Max(viewportHeight, _mapView.Height + (margin * 2));
        _mapHostPanel.Size = new Size(hostWidth, hostHeight);
        _mapView.Location = new Point(
            Math.Max(margin, (hostWidth - _mapView.Width) / 2),
            Math.Max(margin, (hostHeight - _mapView.Height) / 2));
        _emptyMapLabel.Bounds = new Rectangle(
            Math.Max(20, (hostWidth - 520) / 2),
            Math.Max(20, (hostHeight - 90) / 2),
            Math.Min(520, Math.Max(200, hostWidth - 40)),
            90);
    }

    private string? ResolveInitialGameDirectory()
    {
        if (!string.IsNullOrWhiteSpace(_requestedGameDirectory))
        {
            return _requestedGameDirectory;
        }

        string? environmentDirectory = Environment.GetEnvironmentVariable("MM2_GAME_DIR");
        if (!string.IsNullOrWhiteSpace(environmentDirectory) && Directory.Exists(environmentDirectory))
        {
            return environmentDirectory;
        }

        return Directory.Exists(DefaultGameDirectory) ? DefaultGameDirectory : null;
    }

    private static bool MatchesFilter(Mm2ViewerMapDefinition definition, string filter)
    {
        if (filter.Length == 0)
        {
            return true;
        }

        return definition.DisplayName.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
            || definition.StableName.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || definition.CategoryDisplayName.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
            || definition.MapIndex.ToString().Contains(filter, StringComparison.OrdinalIgnoreCase);
    }
}
