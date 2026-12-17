namespace YTPD.Properties
{
    // what "Add to list" hands back: one per album, in the order of the window. Songs = null: the whole album,
    // read after the window has closed (its songs weren't needed for choosing).
    internal sealed record AddJob(string Album, string Url, List<Song>? Songs);

    // The window of "+ Add": what is behind the link, to tick.
    // An artist: albums, singles and EPs on the left (tick = the whole album), the songs of the clicked album on the right
    // (tick = single songs). An album, a playlist or a song: only the songs.
    // Songs that are in the list already are grayed out and can't be ticked, so nothing is added twice.
    internal sealed partial class frmAdd : Form
    {
        private sealed class Album
        {
            public required AlbumInfo Info;
            public List<Song>? Songs;                       // null = not read yet
            public readonly HashSet<string> Picked = new(); // video IDs of the ticked songs, once the songs are read
            public bool Whole;                              // ticked before its songs were read
            public bool Reading;
            public string Problem = "";                     // why its songs couldn't be read
        }

        private readonly List<Album> albums = new();
        private readonly ISet<string> listed;               // video IDs of the songs in the list
        private readonly string ytDlpPath;
        private readonly Func<string, string> reason;       // what yt-dlp's errors mean, in one sentence (Form1.Errors.cs)
        private readonly bool artist;
        private readonly SemaphoreSlim reading = new(1, 1); // one yt-dlp at a time, whose errors belong to that album
        private readonly System.Windows.Forms.Timer showLater = new() { Interval = 300 }; // arrow keys: only the album they stop at is read
        private Album? shown;                               // whose songs are on the right
        private readonly List<Task> reads = new();
        private bool closed;

        private frmAdd(ISet<string> listed, string ytDlpPath, Func<string, string> reason, bool artist)
        {
            InitializeComponent();
            this.listed = listed;
            this.ytDlpPath = ytDlpPath;
            this.reason = reason;
            this.artist = artist;

            Theme.Apply(this);
            lbl_Title.Font = Theme.Title;
            lbl_Hint.ForeColor = Theme.Colors.TextMuted;
            lbl_Selected.ForeColor = Theme.Colors.TextMuted;
            col_AlbumAdd.Width = col_SongAdd.Width = Theme.Px(this, 52);
            col_Kind.Width = Theme.Px(this, 64);
            col_Year.Width = Theme.Px(this, 56);
            col_Number.Width = Theme.Px(this, 48);
            col_Artist.Width = Theme.Px(this, 140);
            col_Duration.Width = Theme.Px(this, 80);
            foreach (var column in new DataGridViewColumn[] { col_Number, col_Duration })
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            grid_albums.CheckEnabled = row => grid_albums.Rows[row].Tag is Album album && CanTick(album);
            grid_songs.CheckEnabled = row => grid_songs.Rows[row].Tag is Song song && !listed.Contains(song.VideoId);
            grid_albums.CellMouseClick += (_, e) => { if (e.RowIndex >= 0 && e.Button == MouseButtons.Left) AlbumClicked(e.RowIndex, e.ColumnIndex); };
            grid_songs.CellMouseClick += (_, e) => { if (e.RowIndex >= 0 && e.Button == MouseButtons.Left && e.ColumnIndex == col_SongAdd.Index) ToggleSong(e.RowIndex); };
            grid_albums.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space) { ToggleAlbum(grid_albums.CurrentCellAddress.Y); e.Handled = e.SuppressKeyPress = true; } };
            grid_songs.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space) { ToggleSong(grid_songs.CurrentCellAddress.Y); e.Handled = e.SuppressKeyPress = true; } };
            grid_albums.CurrentCellChanged += (_, _) => { showLater.Stop(); showLater.Start(); };
            showLater.Tick += (_, _) => { showLater.Stop(); if (AlbumAt(grid_albums.CurrentCellAddress.Y) is Album album) ShowSongs(album, retry: false); };
            grid_albums.CellFormatting += (_, e) => { if (grid_albums.Rows[e.RowIndex].Tag is Album album && !CanTick(album)) Gray(e); };
            grid_songs.CellFormatting += (_, e) => { if (grid_songs.Rows[e.RowIndex].Tag is Song song && listed.Contains(song.VideoId)) Gray(e); };
            FormClosed += (_, _) => { closed = true; showLater.Dispose(); };
        }

        // a read that still runs when the window closes: "+ Add" waits for it, so the first "Start" can't replace
        // yt-dlp.exe meanwhile; reads that were still waiting don't start any more
        public Task ReadsDone() => Task.WhenAll(reads);

        // an artist: its albums, singles and EPs, albums first, the newest first
        public frmAdd(string artistName, IEnumerable<AlbumInfo> found, ISet<string> listed, string ytDlpPath, Func<string, string> reason)
            : this(listed, ytDlpPath, reason, artist: true)
        {
            Text = "Add albums or songs";
            lbl_Title.Text = artistName.Trim().Length > 0 ? artistName.Trim() : "Albums";
            lbl_Hint.Text = "Tick whole albums, or click an album and tick single songs on the right.";
            grid_songs.EmptyText = "Click an album to see its songs.";
            MinimumSize = new Size(Theme.Px(this, 720), Theme.Px(this, 420));

            foreach (var info in found.OrderBy(KindOrder).ThenByDescending(a => a.Year, StringComparer.Ordinal).ThenBy(a => a.AlbumName, StringComparer.CurrentCultureIgnoreCase))
            {
                var album = new Album { Info = info };
                albums.Add(album);
                int row = grid_albums.Rows.Add(CheckState.Unchecked, info.AlbumName, info.Kind, info.Year);
                grid_albums.Rows[row].Tag = album;
            }
            ActiveControl = grid_albums;
            UpdateTicks();
        }

        // an album, a playlist or a single song. pick = the song the link was about ("" = all songs)
        public frmAdd(string title, string artistName, List<Song> songs, string pick, ISet<string> listed)
            : this(listed, "", _ => "", artist: false)
        {
            var album = new Album { Info = new AlbumInfo { AlbumName = title, ArtistName = artistName, PlaylistUrl = "" }, Songs = songs };
            foreach (var song in songs)
                if (!listed.Contains(song.VideoId) && (pick.Length == 0 || song.VideoId == pick)) album.Picked.Add(song.VideoId);
            albums.Add(album);

            lbl_Title.Text = title;
            lbl_Hint.Text = artistName;
            chk_AllSongs.Text = "All songs";

            // only the songs: they take the place of the albums, the window gets narrower
            int moveBy = card_songs.Left - card_albums.Left;
            chk_AllAlbums.Visible = card_albums.Visible = false;
            foreach (Control control in new Control[] { chk_AllSongs, bar_songs, card_songs })
            {
                control.Left -= moveBy;
                control.Width += moveBy;
            }
            ClientSize = new Size(ClientSize.Width - Theme.Px(this, 300), ClientSize.Height);
            MinimumSize = new Size(Theme.Px(this, 480), Theme.Px(this, 420));

            ShowSongs(album, retry: false);
            ActiveControl = btn_AddToList.Enabled ? btn_AddToList : grid_songs;
        }

        public List<AddJob> Jobs { get; } = new();

        private static int KindOrder(AlbumInfo info) => info.Kind switch { "Album" => 0, "EP" or "Single" => 1, _ => 2 };

        private void Gray(DataGridViewCellFormattingEventArgs e)
        {
            if (e.CellStyle == null) return;
            e.CellStyle.ForeColor = Theme.Colors.TextDisabled;
            e.CellStyle.SelectionForeColor = Theme.Colors.TextDisabled;
        }

        private Album? AlbumAt(int row) => row >= 0 && row < grid_albums.Rows.Count ? grid_albums.Rows[row].Tag as Album : null;

        // an album can be ticked unless all its songs are in the list already
        private bool CanTick(Album album) => album.Songs == null || album.Songs.Any(song => !listed.Contains(song.VideoId));

        private CheckState StateOf(Album album)
        {
            if (album.Songs == null) return album.Whole ? CheckState.Checked : CheckState.Unchecked;
            int open = album.Songs.Count(song => !listed.Contains(song.VideoId));
            if (album.Picked.Count == 0 || open == 0) return CheckState.Unchecked;
            return album.Picked.Count >= open ? CheckState.Checked : CheckState.Indeterminate;
        }

        private void TickAlbum(Album album, bool on)
        {
            if (album.Songs == null)
            {
                album.Whole = on;
                return;
            }
            album.Picked.Clear();
            if (on) album.Picked.UnionWith(album.Songs.Where(song => !listed.Contains(song.VideoId)).Select(song => song.VideoId));
        }

        // a click on the box ticks the album, a click anywhere on the row shows its songs
        private void AlbumClicked(int row, int column)
        {
            if (AlbumAt(row) is not Album album) return;
            if (column == col_AlbumAdd.Index) ToggleAlbum(row);
            showLater.Stop();
            ShowSongs(album, retry: true);
        }

        private void ToggleAlbum(int row)
        {
            if (AlbumAt(row) is not Album album || !CanTick(album)) return;
            TickAlbum(album, StateOf(album) != CheckState.Checked); // partly ticked -> all
            UpdateTicks();
        }

        private void ToggleSong(int row)
        {
            if (shown?.Songs == null || row < 0 || row >= grid_songs.Rows.Count || grid_songs.Rows[row].Tag is not Song song) return;
            if (listed.Contains(song.VideoId)) return;
            if (!shown.Picked.Remove(song.VideoId)) shown.Picked.Add(song.VideoId);
            UpdateTicks();
        }

        private void chk_AllAlbums_Click(object? sender, EventArgs e)
        {
            bool on = chk_AllAlbums.CheckState != CheckState.Checked;
            foreach (var album in albums.Where(CanTick)) TickAlbum(album, on);
            UpdateTicks();
        }

        private void chk_AllSongs_Click(object? sender, EventArgs e)
        {
            if (shown?.Songs == null) return;
            TickAlbum(shown, StateOf(shown) != CheckState.Checked);
            UpdateTicks();
        }

        // the songs of an album on the right; read with yt-dlp the first time (retry: once more after it failed)
        private void ShowSongs(Album album, bool retry)
        {
            bool changed = shown != album;
            shown = album;
            if (album.Songs == null && !album.Reading && (album.Problem.Length == 0 || retry)) reads.Add(ReadSongs(album));

            if (artist) chk_AllSongs.Text = album.Info.AlbumName;
            bar_songs.Running = album.Reading;
            bar_songs.Visible = album.Reading;
            if (changed || grid_songs.Rows.Count != (album.Songs?.Count ?? 0))
            {
                grid_songs.Rows.Clear();
                if (album.Songs != null)
                {
                    col_Artist.Visible = album.Songs.Select(song => song.Artist).Distinct().Count() > 1; // a playlist of several artists
                    foreach (var song in album.Songs)
                    {
                        int row = grid_songs.Rows.Add(CheckState.Unchecked, song.Number, song.Name, song.Artist, song.Duration);
                        grid_songs.Rows[row].Tag = song;
                        if (listed.Contains(song.VideoId)) grid_songs.Rows[row].Cells[col_Song.Index].ToolTipText = "Already in the list";
                    }
                }
            }
            grid_songs.EmptyText = album.Reading ? "Reading the songs..."
                : album.Problem.Length > 0 ? album.Problem + "\n\nClick the album to try again."
                : album.Songs != null ? "This album has no songs." : "Click an album to see its songs.";
            grid_songs.Invalidate();
            UpdateTicks();
        }

        private async Task ReadSongs(Album album)
        {
            album.Reading = true;
            album.Problem = "";
            List<Song> songs = new();
            string error = "";
            await reading.WaitAsync();
            try
            {
                if (closed) return;
                songs = await YouTubeMusicExtractor.ExtractSongsAsync(album.Info.PlaylistUrl, ytDlpPath);
                error = YouTubeMusicExtractor.LastError;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                error = "ERROR: " + ex.Message; // yt-dlp.exe can't be started
            }
            finally
            {
                reading.Release();
            }
            if (closed || IsDisposed) return; // closed in the meantime

            album.Reading = false;
            if (songs.Count == 0)
            {
                string why = reason(error);
                album.Problem = "The songs couldn't be read." + (why.Length > 0 ? "\n" + why : "");
            }
            else
            {
                album.Songs = songs;
                TickAlbum(album, album.Whole); // ticked as a whole before: all its songs
                album.Whole = false;
            }
            if (shown == album) ShowSongs(album, retry: false);
            else UpdateTicks();
        }

        // the boxes, the counts at the bottom and "Add to list" follow what is ticked
        private void UpdateTicks()
        {
            foreach (DataGridViewRow row in grid_albums.Rows)
                if (row.Tag is Album album) row.Cells[col_AlbumAdd.Index].Value = StateOf(album);
            if (shown?.Songs != null)
                foreach (DataGridViewRow row in grid_songs.Rows)
                    if (row.Tag is Song song) row.Cells[col_SongAdd.Index].Value = shown.Picked.Contains(song.VideoId) ? CheckState.Checked : CheckState.Unchecked;

            var tickable = albums.Where(CanTick).ToList();
            chk_AllAlbums.Enabled = tickable.Count > 0;
            chk_AllAlbums.CheckState = tickable.Count > 0 && tickable.All(album => StateOf(album) == CheckState.Checked) ? CheckState.Checked
                : albums.Any(album => StateOf(album) != CheckState.Unchecked) ? CheckState.Indeterminate : CheckState.Unchecked;
            chk_AllSongs.Enabled = shown?.Songs != null && CanTick(shown);
            chk_AllSongs.CheckState = shown != null ? StateOf(shown) : CheckState.Unchecked;

            int wholeAlbums = albums.Count(album => StateOf(album) == CheckState.Checked);
            int songs = albums.Where(album => StateOf(album) == CheckState.Indeterminate).Sum(album => album.Picked.Count);
            btn_AddToList.Enabled = wholeAlbums + songs > 0;
            lbl_Selected.Text = artist ? ArtistSummary(wholeAlbums, songs) : SongsSummary();
        }

        private static string ArtistSummary(int wholeAlbums, int songs)
        {
            string a = wholeAlbums == 1 ? "1 album" : $"{wholeAlbums} albums";
            string s = songs == 1 ? "1 song" : $"{songs} songs";
            if (wholeAlbums == 0 && songs == 0) return "Nothing ticked yet";
            return (wholeAlbums == 0 ? s : songs == 0 ? a : a + " and " + s) + " ticked";
        }

        private string SongsSummary()
        {
            var album = albums[0];
            int inList = album.Songs!.Count(song => listed.Contains(song.VideoId));
            if (inList == album.Songs!.Count) return album.Songs.Count == 1 ? "This song is in the list already." : "All these songs are in the list already.";
            int open = album.Songs.Count - inList;
            string text = album.Picked.Count == 0 ? "Nothing ticked yet" : open == 1 ? "1 song ticked" : $"{album.Picked.Count} of {open} songs ticked";
            return text + (inList > 0 ? $" · {inList} already in the list" : "");
        }

        private void btn_AddToList_Click(object? sender, EventArgs e)
        {
            foreach (var album in albums)
            {
                if (album.Songs == null)
                {
                    if (album.Whole) Jobs.Add(new AddJob(album.Info.AlbumName, album.Info.PlaylistUrl, null));
                }
                else if (album.Picked.Count > 0)
                {
                    Jobs.Add(new AddJob(album.Info.AlbumName, album.Info.PlaylistUrl, album.Songs.Where(song => album.Picked.Contains(song.VideoId)).ToList()));
                }
            }
            if (Jobs.Count == 0) return;
            DialogResult = DialogResult.OK;
        }
    }
}
