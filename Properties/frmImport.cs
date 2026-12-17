using System.Diagnostics;
using Newtonsoft.Json.Linq;

namespace YTPD.Properties
{
    // The window for a song list (SongList.cs): looks for its songs on YouTube Music, one after the other, and shows what it
    // found. Safe matches are ticked, for the others the user decides: listen to the song, tick it or paste another link.
    internal sealed partial class frmImport : Form
    {
        private sealed class Item
        {
            public required WantedSong Wanted;
            public required string Path;     // where the song will be
            public string Blocked = "";      // why it isn't looked for: it is downloaded or in the list already, or twice in the file
            public FoundSong? Known;         // what was found the last time this list was used
            public bool Searched;
            public SongMatch? Match;         // null after the search: YouTube Music couldn't be asked
            public bool Ticked;
            public bool CanTick => Blocked.Length == 0 && Match?.Song != null;
        }

        private const string Twice = "Twice in the file";
        private const int MaxFailures = 3; // that many songs in a row couldn't be looked for: no connection

        private readonly List<Item> items = new();
        private readonly ListResult? earlier;
        private readonly CancellationTokenSource cancel = new();
        private Task search = Task.CompletedTask;
        private bool searching = true;

        // earlier = the result of the last time; pathOf = where a song will be; blocked = "" or why the song at this place isn't needed
        public frmImport(SongList list, ListResult? earlier, Func<WantedSong, string> pathOf, Func<string, string> blocked)
        {
            this.earlier = earlier;
            InitializeComponent();
            Theme.Apply(this);
            lbl_Title.Font = Theme.Title;
            lbl_Hint.ForeColor = lbl_Selected.ForeColor = Theme.Colors.TextMuted;
            lbl_Title.Text = list.Name;
            col_Add.Width = Theme.Px(this, 52);
            col_Artist.Width = Theme.Px(this, 150);
            col_Length.Width = Theme.Px(this, 72);
            col_Status.Width = Theme.Px(this, 150);
            col_Off.Width = Theme.Px(this, 72);
            foreach (var column in new DataGridViewColumn[] { col_Length, col_Off })
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            MinimumSize = new Size(Theme.Px(this, 760), Theme.Px(this, 420));

            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var wanted in list.Songs)
            {
                string path = pathOf(wanted);
                items.Add(new Item
                {
                    Wanted = wanted,
                    Path = path,
                    Blocked = paths.Add(path) ? blocked(path) : Twice,
                    Known = SongSearch.Known(earlier?.Entries.FirstOrDefault(entry => entry.Id == wanted.Id))
                });
            }

            grid.CheckEnabled = row => ItemAt(row)?.CanTick == true;
            grid.CellMouseClick += (_, e) => { if (e.RowIndex >= 0 && e.Button == MouseButtons.Left && e.ColumnIndex == col_Add.Index) Toggle(e.RowIndex); };
            grid.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space) { Toggle(grid.CurrentCellAddress.Y); e.Handled = e.SuppressKeyPress = true; } };
            grid.CurrentCellChanged += (_, _) => UpdateButtons();
            grid.CellFormatting += Format;
            txt_Link.TextChanged += (_, _) => UpdateButtons();
            txt_Link.Enter += (_, _) => AcceptButton = btn_UseLink; // Enter takes the link
            txt_Link.Leave += (_, _) => AcceptButton = btn_AddToList;
            Shown += (_, _) => search = SearchAll();
            FormClosed += (_, _) => cancel.Cancel();

            FillGrid();
            ActiveControl = grid;
        }

        // a request that still runs when the window closes
        public Task SearchDone() => search;

        public IEnumerable<(WantedSong Wanted, FoundSong Song)> Picked => items.Where(item => item.Ticked && item.CanTick).Select(item => (item.Wanted, item.Match!.Song!));

        // what is written next to the list about every song, in the order of the list
        public List<ListResult.Entry> Outcome()
        {
            return items.Select(item =>
            {
                var before = earlier?.Entries.FirstOrDefault(entry => entry.Id == item.Wanted.Id && string.Equals(entry.Path, item.Path, StringComparison.OrdinalIgnoreCase));
                var song = item.Match?.Song;
                bool taken = item.Ticked && item.CanTick, isBlocked = item.Blocked.Length > 0;
                return new ListResult.Entry
                {
                    Id = item.Wanted.Id,
                    Path = taken || isBlocked && item.Blocked != Twice ? item.Path : "",
                    Status = taken ? ListResult.Waiting : item.Blocked switch
                    {
                        "Downloaded" => ListResult.Done,
                        Twice => ListResult.Failed,
                        "" => item.Match == null ? ListResult.Failed : song == null ? ListResult.NotFound : ListResult.Skipped,
                        _ => ListResult.Waiting
                    },
                    Reason = taken ? "" : item.Blocked switch
                    {
                        Twice => "another song of the list has the same artist, album, number and title",
                        "" => item.Match == null ? "YouTube Music couldn't be asked" : song == null ? item.Match.Reason : "not ticked",
                        _ => ""
                    },
                    Match = isBlocked ? before?.Match ?? "" : !taken ? "" : item.Match!.Kind == MatchKind.Exact ? "exact" : item.Match.Kind == MatchKind.Link && item.Match.Reason.Length == 0 ? "link" : "checked",
                    Link = isBlocked ? before?.Link ?? "" : song?.Url ?? "",
                    Found = isBlocked ? before?.Found : song == null ? null : new JObject
                    {
                        ["artist"] = song.Artist, ["title"] = song.Title, ["album"] = song.Album, ["length"] = song.Length, ["explicit"] = song.Explicit, ["video"] = song.Video
                    }
                };
            }).ToList();
        }

        private async Task SearchAll()
        {
            var open = items.Where(item => item.Blocked.Length == 0).ToList();
            int failures = 0;
            for (int i = 0; i < open.Count && failures < MaxFailures; i++)
            {
                lbl_Hint.Text = $"Looking for song {i + 1} of {open.Count} on YouTube Music...";
                bar_search.ShowSteps(i, open.Count);
                var item = open[i];
                SongMatch? match;
                if (item.Wanted.Link.Length > 0)
                {
                    match = await SongSearch.FromLinkAsync(item.Wanted.Link) ?? new SongMatch(MatchKind.None, null, "the link isn't the link of a song on YouTube");
                }
                else
                {
                    try
                    {
                        match = await SongSearch.FindAsync(item.Wanted, item.Known, cancel.Token);
                        failures = match == null ? failures + 1 : 0;
                    }
                    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Newtonsoft.Json.JsonException)
                    {
                        // an answer or a name nobody expected: it costs this song, not the rest of the list
                        match = new SongMatch(MatchKind.None, null, "the search failed: " + ex.Message);
                    }
                }
                if (cancel.IsCancellationRequested || IsDisposed) return;
                item.Match = match;
                item.Searched = true;
                item.Ticked = match?.Kind is MatchKind.Exact or MatchKind.Link;
                ShowItem(item);
                UpdateButtons();
            }
            searching = false;
            bar_search.Visible = false;
            lbl_Hint.Text = Summary(open);
            foreach (var item in open)
            {
                item.Searched = true;
                item.Match ??= SongSearch.FromKnown(item.Wanted, item.Known); // not asked: at least what was found the last time
            }
            FillGrid(); // now with the songs that need the user at the top
            UpdateButtons();
        }

        private static string Summary(List<Item> open)
        {
            int check = open.Count(item => item.Match?.Kind == MatchKind.Check), none = open.Count(item => item.Match?.Kind == MatchKind.None), unasked = open.Count(item => item.Match == null);
            int found = open.Count - check - none - unasked;
            if (unasked > 0) return $"YouTube Music couldn't be asked for {unasked} of {open.Count} songs. Check your internet connection and add the list again.";
            if (open.Count == 0) return "All songs of this list are downloaded or in the list already.";
            return $"{found} found" + (check > 0 ? $" · {check} to check: listen and tick what is right" : "") + (none > 0 ? $" · {none} not found: paste a link if you know one" : "");
        }

        // the order: first what needs the user, then the rest, each as in the file
        private void FillGrid()
        {
            grid.Rows.Clear();
            foreach (var item in searching ? items : items.OrderBy(Group).ToList())
            {
                int row = grid.Rows.Add();
                grid.Rows[row].Tag = item;
                ShowItem(item, grid.Rows[row]);
            }
        }

        private static int Group(Item item) => item.Blocked.Length > 0 ? 3 : item.Match?.Kind switch { MatchKind.Check => 0, null or MatchKind.None => 1, _ => 2 };

        private Item? ItemAt(int row) => row >= 0 && row < grid.Rows.Count ? grid.Rows[row].Tag as Item : null;

        private void ShowItem(Item item)
        {
            var row = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => row.Tag == item);
            if (row == null) return;
            ShowItem(item, row);
            if (searching && !row.Displayed) grid.FirstDisplayedScrollingRowIndex = row.Index; // follows the search
        }

        private void ShowItem(Item item, DataGridViewRow row)
        {
            var song = item.Match?.Song;
            string found = song == null ? "" : song.Title.Length == 0 ? song.Url
                : song.Video ? $"{song.Title} · video by {song.Artist}" : $"{song.Artist} - {song.Title}" + (song.Album.Length > 0 ? " · " + song.Album : "");
            int off = song == null || song.Length == 0 || item.Wanted.Length == 0 ? 0 : song.Length - item.Wanted.Length;
            row.SetValues(item.Ticked ? CheckState.Checked : CheckState.Unchecked, item.Wanted.Title, item.Wanted.Artist,
                item.Wanted.Length > 0 ? SongList.Minutes(item.Wanted.Length) : "", StatusOf(item), found,
                song == null || song.Length == 0 ? "" : item.Wanted.Length == 0 ? SongList.Minutes(song.Length) : $"{off:+0;-0;0} s");
            row.Cells[col_Song.Index].ToolTipText = item.Wanted.Album.Length > 0 ? $"{item.Wanted.Title}\n{item.Wanted.Album}" : "";
            row.Cells[col_Found.Index].ToolTipText = found;
        }

        private static string StatusOf(Item item)
        {
            if (item.Blocked.Length > 0) return item.Blocked;
            if (!item.Searched) return "";
            return item.Match?.Kind switch
            {
                null => "Not searched",
                MatchKind.Exact => "Found",
                MatchKind.Link => "Link",
                MatchKind.Check => "Check: " + item.Match.Reason,
                _ => "Not found"
            };
        }

        private void Format(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (ItemAt(e.RowIndex) is not Item item || e.CellStyle == null) return;
            if (item.Blocked.Length > 0)
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = Theme.Colors.TextDisabled;
            }
            else if (e.ColumnIndex == col_Status.Index && item.Searched && !Theme.HighContrast) // there the words have to do
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = item.Match?.Kind switch { MatchKind.Exact or MatchKind.Link => Theme.Colors.Ok, MatchKind.Check => Theme.Colors.Accent, _ => Theme.Colors.Error };
            }
        }

        private void Toggle(int row)
        {
            if (ItemAt(row) is not Item item || !item.CanTick) return;
            item.Ticked = !item.Ticked;
            ShowItem(item, grid.Rows[row]);
            UpdateButtons();
        }

        private void chk_All_Click(object? sender, EventArgs e)
        {
            bool on = chk_All.CheckState != CheckState.Checked;
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.Tag is not Item item || !item.CanTick) continue;
                item.Ticked = on;
                ShowItem(item, row);
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            var tickable = items.Where(item => item.CanTick).ToList();
            int ticked = tickable.Count(item => item.Ticked);
            chk_All.Enabled = !searching && tickable.Count > 0;
            chk_All.CheckState = ticked == 0 ? CheckState.Unchecked : ticked == tickable.Count ? CheckState.Checked : CheckState.Indeterminate;
            lbl_Selected.Text = searching ? "" : ticked == 0 ? "Nothing ticked yet" : $"{ticked} of {items.Count} songs ticked";
            btn_AddToList.Enabled = !searching && ticked > 0;

            var current = ItemAt(grid.CurrentCellAddress.Y);
            btn_Listen.Enabled = current?.Match?.Song != null;
            btn_UseLink.Enabled = !searching && current is { Blocked: "" } && txt_Link.Text.Trim().Length > 0;
        }

        // the found song in the browser; the address is put together from its checked ID
        private void btn_Listen_Click(object? sender, EventArgs e)
        {
            if (ItemAt(grid.CurrentCellAddress.Y)?.Match?.Song is not FoundSong song) return;
            try
            {
                using var browser = Process.Start(new ProcessStartInfo(song.Url) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                MessageBox.Show(this, "The browser can't be opened:\n" + ex.Message, "YouTube Album Downloader", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // another song for the selected row, from a link the user found
        private async void btn_UseLink_Click(object? sender, EventArgs e)
        {
            if (searching || ItemAt(grid.CurrentCellAddress.Y) is not Item item || item.Blocked.Length > 0) return;
            btn_UseLink.Enabled = false;
            var match = await SongSearch.FromLinkAsync(txt_Link.Text);
            if (IsDisposed || cancel.IsCancellationRequested) return;
            if (match == null)
            {
                MessageBox.Show(this, "This isn't the link of a song. Open the song on music.youtube.com and copy the address from your browser.", "YouTube Album Downloader", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                item.Match = match with { Reason = "pasted" }; // in the result: "checked", it didn't come with the list
                item.Ticked = true;
                txt_Link.Clear();
                ShowItem(item);
            }
            UpdateButtons();
        }

        private void btn_AddToList_Click(object? sender, EventArgs e)
        {
            if (!searching && Picked.Any()) DialogResult = DialogResult.OK;
        }
    }
}
