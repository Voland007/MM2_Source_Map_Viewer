// SPDX-FileCopyrightText: 2026 Voland007
// SPDX-License-Identifier: GPL-3.0-or-later
// See NOTICE.md and LICENSE in the project root.

namespace MM2SourceMapViewer.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(args.FirstOrDefault()));
    }
}
