using System.Text.RegularExpressions;

namespace YTPD
{
    // Tidying up the list: "Clear finished" and songs whose file is gone from the download folder.
    // Only list entries are removed, never files.
    public partial class Form1
    {
        private FileSystemWatcher? folderWatcher;
        private string watchFailedFor = ""; // creating a watcher failed for this folder, don't try (and log) again
        private readonly System.Windows.Forms.Timer missingCheck = new() { Interval = 1000 }; // bundles the events of e.g. a deleted album folder

        private void InitList()
        {
            btn_ClearFinished.Click += (_, _) => ClearFinished();
            Activated += (_, _) => RemoveMissingSongs(); // files deleted while the window was in the background
            missingCheck.Tick += (_, _) =>
            {
                missingCheck.Stop();
                RemoveMissingSongs();
            };
            FormClosed += (_, _) =>
            {
                StopWatching();
                missingCheck.Dispose();
            };
        }

        // where a song is downloaded to; the download, the tagging and the check for missing files must agree on it
        private string SongPath(string artist, string album, string songnum, string song)
        {
            return Path.Combine(txt_Dir.Text + "\\" + GetValidFolder(artist) + "\\" + GetValidFolder(album), songnum + " - " + GetValidFilename(song) + ".mp3");
        }

        // grid.dat has one line per song with "|" between the cells, so a "|" or a line break in a title is written as "\p", "\n"
        // or "\r" and a "\" as "\\". The mark at the end of the first line says that the cells are written that way.
        private const string EscapedMark = "|\\";

        private static string EscapeCell(string value)
        {
            return value.Replace("\\", "\\\\").Replace("|", "\\p").Replace("\r", "\\r").Replace("\n", "\\n");
        }

        private static string UnescapeCell(string value)
        {
            return Regex.Replace(value, @"\\(.)", match => match.Groups[1].Value switch { "p" => "|", "r" => "\r", "n" => "\n", var other => other });
        }

        private bool keepSavedList; // grid.dat couldn't be read: the next save must not overwrite it

        // The list of the last time is there, but it can't be read, e.g. because another program has it open.
        private void AskForSavedList(string problem)
        {
            while (problem.Length > 0)
            {
                DialogResult answer = MessageBox.Show(this, "The saved list can't be read:\n" + problem + "\n\nTry again? Otherwise the list starts empty, and the saved one is kept next to the app as \"grid-<date>.dat\".", AppTitle, MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
                if (answer != DialogResult.Retry) break;
                problem = LoadCSVIntoDataGridView();
            }
            ListLoaded(problem.Length == 0);
        }

        private void ListLoaded(bool loaded)
        {
            RemoveMissingSongs();
            LoadOpenLists(loaded);
            UpdateResults();
        }

        // renames it; if that fails too (still in use), the exception keeps the caller from writing a new one
        private void SetSavedListAside(string filePath)
        {
            if (File.Exists(filePath)) File.Move(filePath, Path.Combine(Application.StartupPath, $"grid-{DateTime.Now:yyyy-MM-dd-HHmmss}.dat"));
            keepSavedList = false;
        }

        // removes the matching songs from the list (the files stay) and saves the list if anything changed
        private void RemoveSongs(Func<DataGridViewRow, bool> match)
        {
            int removed = 0;
            try
            {
                for (int i = dgv_downloads.Rows.Count - 1; i >= 0; i--)
                {
                    DataGridViewRow row = dgv_downloads.Rows[i];
                    if (row.IsNewRow || !match(row)) continue;
                    dgv_downloads.Rows.RemoveAt(i);
                    removed++;
                }
            }
            catch (Exception ex)
            {
                WriteError(ex.ToString());
            }

            if (removed == 0) return;
            SaveDataGridViewToCSV();
            timer_count_Tick(this, EventArgs.Empty);
        }

        // open, running and failed songs stay: failed ones can be tried again
        private void ClearFinished()
        {
            RemoveSongs(row => GetSongState(row) == SongState.Done);
        }

        // finished songs whose file is no longer in the download folder (deleted, moved or renamed)
        private void RemoveMissingSongs()
        {
            string dir = txt_Dir.Text;

            // drive unplugged, network drive gone or folder never created: we can't tell which files are really missing
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir)) return;

            RemoveSongs(row => GetSongState(row) == SongState.Done && !File.Exists(SongPath(
                row.Cells["Artist"].Value?.ToString() ?? "",
                row.Cells["Album"].Value?.ToString() ?? "",
                row.Cells["SongNum"].Value?.ToString() ?? "",
                row.Cells["Song"].Value?.ToString() ?? "")));

            WatchFolder(dir);
        }

        // notices deleted files right away, even while the window is in the background
        private void WatchFolder(string dir)
        {
            if (folderWatcher != null && string.Equals(folderWatcher.Path, dir, StringComparison.OrdinalIgnoreCase)) return;
            StopWatching();
            if (string.Equals(dir, watchFailedFor, StringComparison.OrdinalIgnoreCase)) return;

            try
            {
                folderWatcher = new FileSystemWatcher(dir)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
                    SynchronizingObject = this, // events on the UI thread
                };
                folderWatcher.Deleted += (_, _) => ScheduleMissingCheck();
                folderWatcher.Renamed += (_, _) => ScheduleMissingCheck();
                // too many changes at once or the folder went away: check everything, then watch anew
                folderWatcher.Error += (sender, _) =>
                {
                    if (sender != folderWatcher) return; // a late event of a watcher that is already gone
                    StopWatching();
                    ScheduleMissingCheck();
                };
                folderWatcher.EnableRaisingEvents = true;
            }
            catch (Exception ex)
            {
                StopWatching();
                watchFailedFor = dir;
                WriteError("Can't watch the download folder, missing files are only noticed when the window gets the focus: " + ex.Message);
            }
        }

        private void ScheduleMissingCheck()
        {
            // not restarted by every event, so a steady stream of downloads can't put the check off
            if (!missingCheck.Enabled) missingCheck.Start();
        }

        private void StopWatching()
        {
            if (folderWatcher == null) return;
            folderWatcher.Dispose();
            folderWatcher = null;
        }
    }
}
