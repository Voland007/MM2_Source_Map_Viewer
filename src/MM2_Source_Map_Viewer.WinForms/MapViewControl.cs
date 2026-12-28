// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

using MM2SourceMapViewer.Core;

namespace MM2SourceMapViewer.WinForms;

internal sealed class MapViewControl : Control
{
    private Mm2IndexedImage? _image;
    private Bitmap? _scaledBitmap;
    private int _zoom = 2;

    public MapViewControl()
    {
        BackColor = Color.Black;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
        TabStop = true;
        AccessibleRole = AccessibleRole.Graphic;
        AccessibleName = "Карта Might and Magic II";
        Size = new Size(Mm2MapRenderer.Width * _zoom, Mm2MapRenderer.Height * _zoom);
    }

    public event EventHandler<MapCellEventArgs>? CellHovered;

    public event EventHandler? MapMouseLeft;

    public int Zoom
    {
        get => _zoom;
        set
        {
            if (value is < 1 or > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Map zoom must be between 1 and 4.");
            }

            if (_zoom == value)
            {
                return;
            }

            _zoom = value;
            RebuildBitmap();
        }
    }

    public bool HasImage => _image is not null;

    public void SetImage(Mm2IndexedImage? image)
    {
        _image = image;
        RebuildBitmap();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(BackColor);
        if (_scaledBitmap is not null)
        {
            e.Graphics.DrawImageUnscaled(_scaledBitmap, Point.Empty);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_image is null)
        {
            return;
        }

        int cellWidth = Mm2MapRenderer.TileWidth * _zoom;
        int cellHeight = Mm2MapRenderer.TileHeight * _zoom;
        int x = e.X / cellWidth;
        int screenY = e.Y / cellHeight;
        if (x is >= 0 and < 16 && screenY is >= 0 and < 16)
        {
            int mapY = 15 - screenY;
            CellHovered?.Invoke(this, new MapCellEventArgs(x, mapY));
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        MapMouseLeft?.Invoke(this, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _scaledBitmap?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void RebuildBitmap()
    {
        _scaledBitmap?.Dispose();
        _scaledBitmap = _image is null ? null : MapBitmapFactory.CreateScaled(_image, _zoom);
        Size = _image is null
            ? new Size(Mm2MapRenderer.Width * _zoom, Mm2MapRenderer.Height * _zoom)
            : new Size(_scaledBitmap!.Width, _scaledBitmap.Height);
        Invalidate();
    }
}
