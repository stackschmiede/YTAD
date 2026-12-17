using System.Drawing.Drawing2D;
using System.Globalization;

namespace YTPD
{
    // Look of the main window: colors, progress bars and the status of each song.
    // Only reads the cells, the download logic in Form1.cs decides what they contain.
    public partial class Form1
    {
        private enum SongState { None, Queued, Downloading, Converting, Tagging, Done, Failed }

        private void InitTheme()
        {
            Theme.Apply(this);
            Theme.StyleMenu(contextMenuStrip1);
            lbl_status.ForeColor = Theme.Colors.TextMuted;

            // release builds get their tag (e.g. 3.0-fork.1) as version, local builds keep the title from the designer
            string version = Application.ProductVersion.Split('+')[0];
            if (version.Contains('-')) Text = "YouTube Album Downloader v" + version;

            var tip = Theme.CreateToolTip(components);
            tip.SetToolTip(btn_LoadList, "Add the songs of a list made by another program (a .json file). You can also drop the file on this window.");
            tip.SetToolTip(btn_URLHelp, "What to paste here");
            tip.SetToolTip(btn_CookieHelp, "How cookies work");
            tip.SetToolTip(btn_ForgetCookies, "Forget the cookie file. Without one, \"Use Cookies\" takes the YouTube login of your browser.");
            tip.SetToolTip(btn_ClearFinished, "Remove finished songs from the list. The files stay in the folder.");

            // fixed widths for the drawn columns, everything else as before
            DL.Width = Theme.Px(this, 140);
            Converted.Width = Theme.Px(this, 130);
            SongNum.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            SongNum.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            Duration.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            Duration.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgv_downloads.CellFormatting += dgv_downloads_CellFormatting;
            dgv_downloads.CellPainting += dgv_downloads_CellPainting;

            // the counts in the status bar, right away instead of after the first 10 seconds
            Load += (_, _) => timer_count_Tick(this, EventArgs.Empty);
        }

        // derived from the cells, the same way the download logic reads them
        private static SongState GetSongState(DataGridViewRow row)
        {
            if (row.IsNewRow || string.IsNullOrEmpty(row.Cells["Song"].Value?.ToString())) return SongState.None;
            if (IsFailed(row)) return SongState.Failed;

            int percent = GetPercent(row);
            string converted = row.Cells["Converted"].Value?.ToString() ?? "";
            if (percent <= 0) return SongState.Queued;
            if (converted == "Tagging...") return SongState.Tagging;
            if (converted == "Converting...") return SongState.Converting;
            if (percent < 100) return SongState.Downloading;
            if (converted == "Yes") return SongState.Done;
            return SongState.Tagging; // downloaded, waiting for the next tagging round
        }

        private static int GetPercent(DataGridViewRow row)
        {
            string text = Convert.ToString(row.Cells["DL"].Value, CultureInfo.InvariantCulture) ?? "";
            if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal percent)) return 0;
            return (int)Math.Clamp(Math.Round(percent), 0, 100);
        }

        private static string GetStateText(SongState state) => state switch
        {
            SongState.Queued => "Queued",
            SongState.Downloading => "Downloading",
            SongState.Converting => "Converting",
            SongState.Tagging => "Tagging",
            SongState.Done => "Done",
            SongState.Failed => "Failed",
            _ => ""
        };

        private static Color GetStateColor(SongState state) => state switch
        {
            SongState.Done => Theme.Colors.Ok,
            SongState.Failed => Theme.Colors.Error,
            SongState.Queued => Theme.Colors.TextMuted,
            _ => Theme.Colors.Accent
        };

        private static bool IsRunning(SongState state) => state is SongState.Downloading or SongState.Converting or SongState.Tagging;

        private void dgv_downloads_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.CellStyle == null) return;
            var state = GetSongState(dgv_downloads.Rows[e.RowIndex]);
            if (IsRunning(state)) e.CellStyle.BackColor = Theme.Colors.RowRunning;

            // why a song failed: shown when the mouse rests on its bar or status
            if (e.ColumnIndex == Converted.Index || e.ColumnIndex == DL.Index)
            {
                var cell = dgv_downloads.Rows[e.RowIndex].Cells[e.ColumnIndex];
                string tip = state == SongState.Failed ? FailureTip(dgv_downloads.Rows[e.RowIndex]) : "";
                if (cell.ToolTipText != tip) cell.ToolTipText = tip;
            }

            // the status column shows a word instead of the stored value (Yes/No/...), which stays unchanged in grid.dat
            if (e.ColumnIndex == Converted.Index && state != SongState.None)
            {
                e.Value = GetStateText(state);
                e.FormattingApplied = true;
            }
        }

        private void dgv_downloads_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.Graphics == null || e.CellStyle == null) return;
            bool isPercent = e.ColumnIndex == DL.Index;
            bool isStatus = e.ColumnIndex == Converted.Index;
            if (!isPercent && !isStatus) return;

            var row = dgv_downloads.Rows[e.RowIndex];
            var state = GetSongState(row);
            if (state == SongState.None) return; // empty row: drawn as usual

            e.Paint(e.ClipBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border | DataGridViewPaintParts.SelectionBackground);
            var g = e.Graphics;
            var cell = e.CellBounds;
            var font = e.CellStyle.Font ?? Font;
            bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
            Color text = selected ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor;
            int pad = Theme.Px(this, 8);
            var oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (isPercent)
            {
                // bar + number, the number is left out for failed songs (100 would be misleading)
                int percent = state == SongState.Failed ? 100 : GetPercent(row);
                int numberWidth = TextRenderer.MeasureText(g, "100 %", font, Size.Empty, TextFormatFlags.NoPadding).Width;
                var number = new Rectangle(cell.Right - pad - numberWidth, cell.Y, numberWidth, cell.Height);
                if (state != SongState.Failed)
                {
                    TextRenderer.DrawText(g, percent + " %", font, number, text,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                }

                float height = Theme.Px(this, 4f);
                float width = number.X - Theme.Px(this, 8) - (cell.X + pad);
                if (width > height * 2)
                {
                    var track = new RectangleF(cell.X + pad, cell.Y + (cell.Height - height) / 2, width, height);
                    Theme.FillRound(g, track, height / 2, Theme.Colors.Track);
                    if (percent > 0)
                    {
                        var done = new RectangleF(track.X, track.Y, Math.Max(height, track.Width * percent / 100f), height);
                        Theme.FillRound(g, done, height / 2, GetStateColor(state));
                    }
                }
            }
            else
            {
                float size = Theme.Px(this, 8f);
                using (var brush = new SolidBrush(GetStateColor(state)))
                {
                    g.FillEllipse(brush, cell.X + pad, cell.Y + (cell.Height - size) / 2, size, size);
                }
                int x = cell.X + pad + (int)size + Theme.Px(this, 8);
                var words = new Rectangle(x, cell.Y, Math.Max(0, cell.Right - pad - x), cell.Height);
                TextRenderer.DrawText(g, GetStateText(state), font, words, text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }

            g.SmoothingMode = oldMode;
            e.Handled = true;
        }
    }
}
