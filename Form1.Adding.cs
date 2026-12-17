namespace YTPD
{
    // "+ Album" and "+ Artist": a thin bar under the link shows that songs are being added, the status bar says what.
    // The albums of an artist are read one after the other, so their songs come in album by album, in order.
    public partial class Form1
    {
        private bool adding;          // songs are being added
        private bool updatingYtDlp;   // "yt-dlp -U" replaces yt-dlp.exe: no album may be read at that moment

        private bool CanAdd => !adding && !updatingYtDlp;

        // both buttons off, bar on; the status stays until the end (the counts would replace it after 10 s)
        private void BeginAdding(string status)
        {
            adding = true;
            btn_GetAlbum.Enabled = false;
            btn_GetArtist.Enabled = false;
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
            btn_GetArtist.Enabled = true;
            if (!updatingYtDlp) btn_GetAlbum.Enabled = true;
            timer_count_Tick(this, EventArgs.Empty);
            timer_count.Start();
        }

        // the first "Start" updates yt-dlp; an album that is being read waits for it, so the update doesn't break it
        private async Task WaitUntilNotAdding()
        {
            while (adding && !IsDisposed) await Task.Delay(200);
        }

        // "+ Artist": the albums chosen in the discography window
        private async Task AddArtistAlbums(string[] albums)
        {
            int songs = 0, read = 0;
            BeginAdding(albums.Length == 1 ? "Reading the album..." : $"Reading album 1 of {albums.Length}...");
            try
            {
                for (int i = 0; i < albums.Length; i++)
                {
                    if (albums.Length > 1) ShowAddingStep(i, albums.Length, $"Reading album {i + 1} of {albums.Length}...");
                    // one album: the link goes straight to yt-dlp; several: the web view finds the playlist behind each one
                    string url = albums.Length == 1 ? albums[0] : await PlaylistBehind(albums[i]);
                    if (IsDisposed) return; // closed in the meantime
                    if (url.Length == 0) continue;
                    int added = await GetAlbumInfo2Async(url);
                    if (IsDisposed) return;
                    if (added > 0) { songs += added; read++; }
                }
                if (albums.Length > 1) ShowAddingStep(albums.Length, albums.Length, lbl_status.Text);
            }
            finally
            {
                if (!IsDisposed) EndAdding();
            }

            txt_URL.Text = "";
            string text = albums.Length == 1
                ? (read == 1 ? $"Added {songs} songs." : "No songs found in this album.")
                : $"Added {songs} songs from {read} of {albums.Length} albums."
                    + (read < albums.Length ? $"\n\n{albums.Length - read} of them couldn't be read. Try them again later with \"+ Album\"." : "");
            MessageBox.Show(this, text, "Bulk Album Additions", MessageBoxButtons.OK, read == albums.Length ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        // opens the album page in the web view and waits for the address it ends up at; "" if that takes longer than 30 s
        private async Task<string> PlaylistBehind(string album)
        {
            if (!Uri.TryCreate(album, UriKind.Absolute, out Uri? link)) return "";
            albumURL = "";
            webView21.Source = link;
            for (int waited = 0; albumURL.Length == 0 && waited < 30000 && !IsDisposed; waited += 50)
                await Task.Delay(50);
            string url = albumURL;
            albumURL = "";
            return url;
        }
    }
}
