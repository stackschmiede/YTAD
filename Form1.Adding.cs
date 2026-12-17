using System.Text.RegularExpressions;
using YTPD.Properties;

namespace YTPD
{
    // "+ Add": reads what is behind the link (a thin bar under the link shows that), then the window frmAdd shows it to tick.
    // The ticked songs come into the list album by album, in the order of the window. Albums of an artist that were ticked
    // as a whole are read only then, one after the other, and the bar counts them.
    public partial class Form1
    {
        private const string Singles = "Singles"; // the album of a song whose album isn't known: <artist>\Singles

        private bool adding;          // "+ Add" is busy: reading, its window is open, or songs are being added
        private bool updatingYtDlp;   // "yt-dlp -U" replaces yt-dlp.exe: no album may be read at that moment

        private bool CanAdd => !adding && !updatingYtDlp;

        // button off, bar on; the status stays until the end (the counts would replace it after 10 s)
        private void BeginAdding(string status)
        {
            adding = true;
            btn_Add.Enabled = false;
            timer_count.Stop();
            lbl_status.Text = status;
            bar_adding.Running = true;
            bar_adding.Visible = true;
        }

        private void ShowAddingStep(int done, int total, string status)
        {
            lbl_status.Text = status;
            bar_adding.ShowSteps(done, total);
        }

        private void EndAdding()
        {
            adding = false;
            bar_adding.Visible = false;
            bar_adding.Running = false;
            if (!updatingYtDlp) btn_Add.Enabled = true;
            timer_count_Tick(this, EventArgs.Empty);
            timer_count.Start();
        }

        // the first "Start" updates yt-dlp; reading a link waits for it, and it waits until "+ Add" is done (window included)
        private async Task WaitUntilNotAdding()
        {
            while (adding && !IsDisposed) await Task.Delay(200);
        }

        private async void btn_Add_Click(object sender, EventArgs e)
        {
            await AddFromLink();
        }

        private async Task AddFromLink()
        {
            if (!CanAdd) return; // the button is off then, but Enter could still get here
            string url = txt_URL.Text.Trim();
            if (SongList.PathOf(url) is string file)
            {
                await AddFromFile(file); // a song list (Form1.Import.cs)
                return;
            }
            if (CheckLink(url) is not Uri uri) return; // says what is wrong (Form1.Errors.cs)
            PastedLink link = MusicLinks.Read(uri, url);

            BeginAdding(link.Kind switch { LinkKind.Artist => "Reading the artist...", LinkKind.Song => "Looking up the song...", _ => "Reading the songs..." });
            string problem = "";
            Added? added = null;
            try
            {
                frmAdd? window;
                (window, problem) = await OpenWindow(link);
                if (IsDisposed) return; // closed in the meantime
                if (window != null)
                {
                    using (window)
                    {
                        bar_adding.Visible = false; // "+ Add" stays busy while the window is open
                        lbl_status.Text = "Choose what to add...";
                        DialogResult result = window.ShowDialog(this);
                        await window.ReadsDone(); // "+ Add" stays busy until no yt-dlp of the window runs any more
                        if (result == DialogResult.OK && !IsDisposed)
                        {
                            txt_URL.Text = "";
                            added = await AddJobs(window.Jobs);
                        }
                    }
                }
            }
            finally
            {
                if (!IsDisposed) EndAdding();
            }
            if (IsDisposed) return;

            // nothing added: the link stays in the field, so it can be corrected
            if (problem.Length > 0) MessageBox.Show(this, problem, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else if (added != null) ReportAdded(added);
        }

        // reads the link for the window; or null and what went wrong
        private async Task<(frmAdd? Window, string Problem)> OpenWindow(PastedLink link)
        {
            var listed = ListedSongs();
            switch (link.Kind)
            {
                case LinkKind.Artist:
                {
                    const string hint = "\n\nIt has to be the link of an artist on music.youtube.com (it contains \"/channel/\").";
                    string artist;
                    List<Properties.AlbumInfo> found; // not the AlbumInfo of YouTubePlaylist.cs
                    try
                    {
                        (artist, found) = await ArtistPage.LoadAsync(link.Url);
                    }
                    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or UriFormatException or TaskCanceledException)
                    {
                        return (null, "The albums couldn't be loaded:\n" + ex.Message + hint);
                    }
                    if (found.Count == 0) return (null, "No albums found at this link." + hint);
                    return (new frmAdd(artist, found, listed, YtDlpPath, Reason), "");
                }
                case LinkKind.Song:
                {
                    var (album, artist, songs, pick) = await ReadSong(link.VideoId);
                    if (songs.Count == 0) return (null, NoSongs(YouTubeMusicExtractor.LastError));
                    return (new frmAdd(album, artist, songs, pick, listed), "");
                }
                default:
                {
                    var songs = await ReadList(link.Url);
                    if (songs.Count == 0) return (null, NoSongs(YouTubeMusicExtractor.LastError));
                    var artists = songs.Select(song => song.Artist).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct().ToList();
                    string title = string.IsNullOrWhiteSpace(songs[0].Album) ? "Songs" : songs[0].Album;
                    return (new frmAdd(title, artists.Count == 1 ? artists[0] : "Several artists", songs, link.VideoId, listed), "");
                }
            }
        }

        // a single song: the songs of its album, this one ticked. Without an album, or if it can't be read: the song alone,
        // in "Singles". No songs = not found (YouTubeMusicExtractor.LastError says why).
        private async Task<(string Album, string Artist, List<Song> Songs, string Pick)> ReadSong(string videoId)
        {
            SongInfo? info = await MusicLinks.FindSongAsync(videoId);
            string albumLink = info == null ? "" : MusicLinks.AlbumLink(info.AlbumId);
            if (info != null && albumLink.Length > 0)
            {
                var songs = await ReadList(albumLink);
                // the album may have the song under another ID (album track instead of music video): then by its title
                var match = songs.FirstOrDefault(song => song.VideoId == videoId)
                    ?? songs.FirstOrDefault(song => string.Equals(song.Name?.Trim(), info.Title, StringComparison.OrdinalIgnoreCase));
                if (match != null) return (match.Album ?? Singles, match.Artist ?? info.Artist, songs, match.VideoId);
            }

            string title = info?.Title ?? "", artist = info?.Artist ?? "", duration = info?.Duration ?? "Unknown";
            if (info == null)
            {
                // YouTube Music couldn't be asked: yt-dlp knows title, channel and length from the first song of its mix
                var mix = await ReadList($"https://music.youtube.com/watch?v={videoId}&list=RDAMVM{videoId}", firstOnly: true);
                var song = mix.FirstOrDefault(entry => entry.VideoId == videoId);
                if (song == null || string.IsNullOrWhiteSpace(song.Name)) return ("", "", new List<Song>(), "");
                (title, artist, duration) = (song.Name, song.Artist ?? "", song.Duration);
            }
            if (artist.Trim().Length == 0) artist = "Unknown Artist";
            var single = new Song { Number = 1, Name = title, VideoId = videoId, Album = Singles, Artist = artist, Duration = duration };
            return (Singles, artist, new List<Song> { single }, videoId);
        }

        // video IDs of the songs in the list: the window grays them out, and they are never added twice
        private HashSet<string> ListedSongs()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (DataGridViewRow row in dgv_downloads.Rows)
            {
                if (row.IsNewRow) continue;
                // the whole ID as in Song.Url: links that aren't YouTube's have IDs of other lengths
                var match = Regex.Match(row.Cells["Link"].Value?.ToString() ?? "", @"[?&]v=([^&#]+)");
                if (match.Success) ids.Add(match.Groups[1].Value);
            }
            return ids;
        }

        // the songs behind a link; none if yt-dlp.exe can't be started or answers with something unexpected
        private static async Task<List<Song>> ReadList(string url, bool firstOnly = false)
        {
            try
            {
                return await YouTubeMusicExtractor.ExtractSongsAsync(url, YtDlpPath, firstOnly);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                return new List<Song>();
            }
        }

        private sealed record Added(int Songs, int Skipped, int Albums, int Failed, bool Read);

        // the ticked songs into the list, in the order of the window; whole albums are read now, one after the other
        private async Task<Added> AddJobs(List<AddJob> jobs)
        {
            var listed = ListedSongs();
            int toRead = jobs.Count(job => job.Songs == null), read = 0, songs = 0, skipped = 0, failed = 0;
            bar_adding.Visible = toRead > 0;
            bar_adding.Running = toRead == 1;
            foreach (var job in jobs)
            {
                List<Song> found = job.Songs ?? new List<Song>();
                if (job.Songs == null)
                {
                    if (toRead == 1) lbl_status.Text = "Reading the album...";
                    else ShowAddingStep(read, toRead, $"Reading album {read + 1} of {toRead}...");
                    found = await ReadList(job.Url);
                    if (IsDisposed) return new Added(songs, skipped, jobs.Count, failed, true); // closed in the meantime
                    read++;
                    if (found.Count == 0)
                    {
                        failed++;
                        continue;
                    }
                }
                foreach (var song in found)
                {
                    if (!listed.Add(song.VideoId))
                    {
                        skipped++;
                        continue;
                    }
                    dgv_downloads.Rows.Add(song.Artist, song.Album, song.Number, song.Name, song.Duration, song.Url, "0", "0", "No");
                    songs++;
                }
                SaveDataGridViewToCSV(); // after each album, so a crash loses at most one
            }
            if (toRead > 1) ShowAddingStep(toRead, toRead, lbl_status.Text);
            return new Added(songs, skipped, jobs.Count, failed, toRead > 0);
        }

        // songs of the window only: the status bar says it. Albums were read: a message, because that took a while.
        private void ReportAdded(Added added)
        {
            string count = added.Songs == 1 ? "1 song" : $"{added.Songs} songs";
            string twice = added.Skipped == 0 ? "" : added.Skipped == 1 ? " 1 song was in the list already." : $" {added.Skipped} songs were in the list already.";
            if (!added.Read)
            {
                ShowStatus($"Added {count}.");
                return;
            }
            string text = added.Albums == 1
                ? (added.Failed == 0 ? $"Added {count}." : "No songs found in this album.")
                : $"Added {count} from {added.Albums - added.Failed} of {added.Albums} albums."
                    + (added.Failed > 0 ? $"\n\n{added.Failed} of them couldn't be read. Try them again later with \"+ Add\"." : "");
            if (twice.Length > 0) text += "\n\n" + twice.Trim();
            MessageBox.Show(this, text, "Bulk Album Additions", MessageBoxButtons.OK, added.Failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}
