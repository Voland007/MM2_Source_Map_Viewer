// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

namespace MM2SourceMapViewer.WinForms;

internal sealed class MapCellEventArgs : EventArgs
{
    public MapCellEventArgs(int x, int y)
    {
        X = x;
        Y = y;
    }

    public int X { get; }

    public int Y { get; }
}
