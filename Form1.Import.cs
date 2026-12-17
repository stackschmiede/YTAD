using YTPD.Properties;

namespace YTPD
{
    // A song list (SongList.cs) dropped on the window, chosen with "Load list", or its path in the link field and "+ Add": the
    // window frmImport looks for the songs on YouTube Music, the ticked ones come into the list under the names of the song list.
    // What became of every song is written next to it ("<list>.result.json") and kept up to date while the songs are downloaded,
    // also after a restart.
    public partial class Form1
    {
        private readonly List<ListResult> results = new(); // lists with songs that aren't finished
        private readonly List<string> unread = new(); // results that couldn't be read at the start (drive not there): not forgotten
        private static string OpenListsFile => Path.Combine(Application.StartupPath, "lists.dat"); // their files, one per line

        private void InitImport()
        {
            AllowDrop = true; // also for everything in the window
            DragEnter += (_, e) =>
            {
                bool usable = CanAdd && DroppedFile(e) != null;
                e.Effect = usable ? DragDropEffects.Copy : DragDropEffects.None;
                ShowDropHint(usable);
            };
            DragLeave += (_, _) => ShowDropHint(false);
            DragDrop += (_, e) =>
            {
                ShowDropHint(false);
                if (DroppedFile(e) is string file) BeginInvoke(() => OpenList(file)); // not in here: the Explorer waits until this is over
            };
            btn_LoadList.Click += (_, _) => ChooseList();
            btn_Add.EnabledChanged += (_, _) => btn_LoadList.Enabled = btn_Add.Enabled;
            FormClosed += (_, _) => UpdateResults();
        }

        // while a file is held over the window: a frame around the list, and what happens if it is dropped
        private void ShowDropHint(bool on)
        {
            if (card_downloads.Highlight == on) return;
            card_downloads.Highlight = on;
            if (on) ShowStatus("Drop the song list to look for its songs on YouTube Music.");
            else timer_count_Tick(this, EventArgs.Empty);
        }

        private void ChooseList()
        {
            using var dialog = new OpenFileDialog { Title = "Choose a song list", Filter = "Song lists (*.json)|*.json|All files (*.*)|*.*" };
            if (dialog.ShowDialog(this) == DialogResult.OK) OpenList(dialog.FileName);
        }

        // the path stays in the link field until the songs are added: "+ Add" tries it again
        private void OpenList(string file)
        {
            if (!CanAdd) return;
            txt_URL.Text = file;
            btn_Add.PerformClick();
        }

        private static string? DroppedFile(DragEventArgs e) => e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files ? files[0] : null;

        private async Task AddFromFile(string file)
        {
            if (string.IsNullOrWhiteSpace(txt_Dir.Text))
            {
                // which songs are there already depends on it
                MessageBox.Show(this, "Choose a download folder first: \"Browse\" next to \"Folder\".", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SongList list;
            string resultFile = ListResult.PathFor(file);
            ListResult? earlier;
            try
            {
                list = SongList.Read(file);
                earlier = ListResult.Load(resultFile, txt_Dir.Text);
                if (earlier == null && File.Exists(resultFile)) throw new FormatException($"The result would be written to this file, but it is something else:\n{resultFile}\n\nRename it first.");
            }
            catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                MessageBox.Show(this, "The song list can't be used:\n" + file + "\n\n" + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            BeginAdding("Choose what to add...");
            bar_adding.Visible = false; // the window has its own
            int added = 0;
            bool done = false;
            string problem = "";
            try
            {
                var listed = Songs().Select(PathOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
                using var window = new frmImport(list, earlier, PathOf, path => File.Exists(path) ? "Downloaded" : listed.Contains(path) ? "In the list" : "");
                DialogResult answer = window.ShowDialog(this);
                await window.SearchDone();
                if (answer == DialogResult.OK && !IsDisposed)
                {
                    txt_URL.Text = "";
                    foreach (var (wanted, song) in window.Picked)
                    {
                        var (album, number) = PlaceOf(wanted);
                        // the names of the list, not those of YouTube: so the songs end up where the list wants them
                        dgv_downloads.Rows.Add(wanted.Artist, album, number, wanted.Title, SongList.Minutes(song.Length), song.Url, "0", "0", "No");
                        added++;
                    }
                    done = true;
                    problem = StartResult(new ListResult { FilePath = resultFile, ListName = Path.GetFileName(file), Entries = window.Outcome() });
                    SaveDataGridViewToCSV();
                }
            }
            finally
            {
                if (!IsDisposed) EndAdding();
            }
            if (IsDisposed || !done) return;
            ShowStatus(added == 1 ? "Added 1 song." : $"Added {added} songs.");
            if (problem.Length > 0) MessageBox.Show(this, "The songs are in the list, but the result can't be written:\n" + problem, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // without an album the same place as a single song of "+ Add"; a missing number is 0
        private static (string Album, int Number) PlaceOf(WantedSong wanted)
        {
            return wanted.Album.Length > 0 ? (wanted.Album, wanted.Track) : (Singles, Math.Max(1, wanted.Track));
        }

        private string PathOf(WantedSong wanted)
        {
            var (album, number) = PlaceOf(wanted);
            return Path.GetFullPath(SongPath(wanted.Artist, album, number.ToString(), wanted.Title));
        }

        private string PathOf(DataGridViewRow row)
        {
            string Cell(string name) => row.Cells[name].Value?.ToString() ?? "";
            string path = SongPath(Cell("Artist"), Cell("Album"), Cell("SongNum"), Cell("Song"));
            return path.Length > 0 && Path.IsPathFullyQualified(path) ? Path.GetFullPath(path) : path;
        }

        // "" or why the file can't be written
        private string StartResult(ListResult result)
        {
            results.RemoveAll(other => string.Equals(other.FilePath, result.FilePath, StringComparison.OrdinalIgnoreCase)); // the same list again
            unread.RemoveAll(path => string.Equals(path, result.FilePath, StringComparison.OrdinalIgnoreCase));
            results.Add(result);
            try
            {
                result.Save(txt_Dir.Text);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                results.Remove(result);
                return ex.Message;
            }
            finally
            {
                SaveOpenLists();
            }
            return "";
        }

        // at the start of the app: the lists whose songs weren't finished. Without the saved download list (loaded = false) nobody
        // can tell what became of them: they wait for the next start
        private void LoadOpenLists(bool loaded)
        {
            try
            {
                if (!File.Exists(OpenListsFile)) return;
                foreach (string path in File.ReadAllLines(OpenListsFile).Where(path => path.Length > 0))
                {
                    if (loaded && ListResult.Load(path, txt_Dir.Text) is ListResult result) results.Add(result);
                    else if (File.Exists(path) || !Directory.Exists(Path.GetDirectoryName(path))) unread.Add(path); // else it was deleted
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                WriteError(ex.ToString());
            }
        }

        private void SaveOpenLists()
        {
            try
            {
                if (results.Count > 0 || File.Exists(OpenListsFile)) File.WriteAllLines(OpenListsFile, results.Select(result => result.FilePath).Concat(unread));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                WriteError(ex.ToString());
            }
        }

        // called whenever the list is saved: what became of the songs since then
        private void UpdateResults()
        {
            if (results.Count == 0) return;
            var rows = Songs().Select(row => (Row: row, Path: PathOf(row), Link: row.Cells["Link"].Value?.ToString() ?? "")).ToList();
            var byPath = rows.GroupBy(row => row.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.First().Row, StringComparer.OrdinalIgnoreCase);
            var byLink = rows.ToLookup(row => row.Link);
            var taken = results.SelectMany(result => result.Entries).Select(entry => entry.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var result in results)
            {
                foreach (var entry in result.Entries.Where(entry => entry.Open))
                {
                    if (!byPath.TryGetValue(entry.Path, out DataGridViewRow? row) && entry.Link.Length > 0 && !File.Exists(entry.Path))
                    {
                        // the user corrected a name meanwhile: the row with its link, unless that is another song of a list
                        var moved = byLink[entry.Link].FirstOrDefault(other => !taken.Contains(other.Path));
                        if (moved.Row != null)
                        {
                            row = moved.Row;
                            entry.Path = moved.Path;
                            taken.Add(moved.Path);
                        }
                    }
                    if (row != null && entry.Link.Length == 0) entry.Link = row.Cells["Link"].Value?.ToString() ?? "";

                    SongState state = row != null ? GetSongState(row) : File.Exists(entry.Path) ? SongState.Done : SongState.None; // "Clear finished"
                    (entry.Status, entry.Reason) = state switch
                    {
                        SongState.Done => File.Exists(entry.Path) ? (ListResult.Done, "") : (ListResult.Failed, "the file is gone"),
                        SongState.Failed => (ListResult.Failed, failures.TryGetValue(row!, out Failure? failure) ? failure.Label : entry.Reason),
                        SongState.None => (ListResult.Skipped, "removed from the list"),
                        _ => (ListResult.Waiting, "")
                    };
                }
                try
                {
                    result.Save(txt_Dir.Text);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    WriteError("The result of a song list can't be written: " + ex.Message); // tried again next time
                }
            }
            if (results.RemoveAll(result => !result.Entries.Any(entry => entry.Open)) > 0) SaveOpenLists();
        }
    }
}
