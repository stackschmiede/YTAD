using System.Text.RegularExpressions;

namespace YTPD
{
    // Telling the user what went wrong. A failed song keeps its reason (tooltip, message at the end). What would
    // make song after song fail (no ffmpeg, no connection, YouTube refusing ...) pauses the list and says so.
    // Songs that just aren't there don't: however many they are, one message at the end names them.
    // Only yt-dlp's error output is read, and only for known words: it is shown, never acted on in any other way.
    public partial class Form1
    {
        private enum FailKind { Other, SignIn, Unavailable, Refused, RateLimit, Network, JsRuntime, Ffmpeg, Disk, OldYtDlp }

        // Label: a few words, fits into brackets after the song. Advice: what the user can do about it, may be empty.
        private sealed record Failure(FailKind Kind, string Label, string Advice);

        private static readonly Failure AgeRestricted = new(FailKind.SignIn, "age-restricted",
            "YouTube only gives this song to a signed-in account that has confirmed its age: tick \"Use Cookies\".");

        private const string AppTitle = "YouTube Album Downloader";
        private const string LogHint = "Details are in error.log (right-click the list: \"Open Data Folder\").";
        private const int maxFailStreak = 3; // that many songs in a row failing the same way: it isn't about the songs
        private const int maxLabelLength = 100;
        private readonly Dictionary<DataGridViewRow, Failure> failures = new(); // why a song is "Failed", known until the app is closed
        private FailKind streakKind;
        private int failStreak;
        private readonly HashSet<FailKind> accepted = new(); // the user was told that these fail and went on: not again before the end

        private void InitErrors()
        {
            Application.ThreadException += (_, e) => ReportCrash(e.Exception);

            // why a song failed: in the status bar when it is clicked or reached with the keyboard
            lbl_status.AutoEllipsis = true; // too long for the bar: cut off, the whole text appears when the mouse rests on it
            dgv_downloads.CellClick += (_, e) => ShowFailureOf(e.RowIndex);
            dgv_downloads.KeyUp += (_, e) =>
            {
                if (e.KeyCode is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End)
                    ShowFailureOf(dgv_downloads.CurrentCell?.RowIndex ?? -1);
            };
        }

        private void ShowFailureOf(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= dgv_downloads.Rows.Count) return;
            DataGridViewRow row = dgv_downloads.Rows[rowIndex];
            if (GetSongState(row) == SongState.Failed) ShowStatus(FailureTip(row).ReplaceLineEndings(" - "));
        }

        // the download loop must never die silently: the list would just stand still
        private async void timer1_Tick(object sender, EventArgs e)
        {
            try
            {
                await DownloadNext();
            }
            catch (Exception ex)
            {
                WriteError(ex.ToString());
                StopDownloads("Something unexpected went wrong:\n" + ex.Message, LogHint);
            }
        }

        // anything else that goes wrong after a click: say it instead of the .NET crash window
        private void ReportCrash(Exception ex)
        {
            try
            {
                WriteError(ex.ToString());
            }
            catch (Exception)
            {
                // the log can't be written either, the message below still appears
            }
            if (IsDisposed) return;
            MessageBox.Show(this, "Something unexpected went wrong:\n" + ex.Message + "\n\n" + LogHint, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // what yt-dlp's error output says about a failed download
        private static Failure Classify(string errors, int exitCode)
        {
            // the verdict is in the ERROR lines; warnings mention e.g. "HTTP Error 403" for things that were only skipped
            string verdict = string.Join("\n", errors.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith("ERROR:", StringComparison.Ordinal)));
            bool Has(params string[] words) => words.Any(word => verdict.Contains(word, StringComparison.OrdinalIgnoreCase));

            // these two put the song back into the queue, so only whole lines of yt-dlp count: a song's title
            // (it is part of the file name, which yt-dlp quotes in some errors) must not be able to cause that
            if (Regex.IsMatch(errors, @"^\S+: error: no such option", RegexOptions.Multiline))
                return new(FailKind.OldYtDlp, "yt-dlp.exe is too old",
                    "The yt-dlp.exe next to the app is too old and could not update itself. Replace it with the current one from github.com/yt-dlp/yt-dlp/releases.");

            if (Regex.IsMatch(verdict, @"^ERROR: (Postprocessing: )?(ffprobe and )?ffmpeg not found", RegexOptions.Multiline))
                return new(FailKind.Ffmpeg, "ffmpeg is missing",
                    "yt-dlp needs ffmpeg to turn a download into an mp3. Install it (in a terminal: winget install Gyan.FFmpeg) or put ffmpeg.exe next to the app, then start the app again.");

            if (Has("[Errno 28]", "[WinError 112]", "No space left"))
                return new(FailKind.Disk, "the disk is full", "Free some space or choose another download folder with \"Browse\".");

            if (Has("[Errno 13]", "[WinError 5]", "unable to open for writing", "Permission denied"))
                return new(FailKind.Disk, "can't write into the download folder",
                    "Check that the download folder is there and that you may write into it (a virus scanner can block it, too), or choose another one with \"Browse\".");

            if (Has("TransportError", "ProxyError", "SSLError", "getaddrinfo failed", "Failed to resolve", "timed out", "[WinError 100", "Giving up after"))
                return new(FailKind.Network, "no connection to YouTube",
                    "Check your internet connection (and the VPN or proxy, if you use one), then click \"Resume\".");

            // signed in, YouTube only gives formats that need the challenge solved
            if (Has("Requested format is not available") && errors.Contains("solving failed", StringComparison.OrdinalIgnoreCase))
                return new(FailKind.JsRuntime, "YouTube's JavaScript challenge wasn't solved", JsRuntimeAdvice());

            // YouTube words it like a missing video ("This content isn't available, try again later"), but it means every song
            if (Has("HTTP Error 429", "try again later", "rate-limit", "rate limit"))
                return new(FailKind.RateLimit, "YouTube asks to try again later",
                    "YouTube has had enough downloads from you for now, and every further try makes it worse. Wait an hour or more, then click \"Resume\".");

            if (Has("HTTP Error 403"))
                return new(FailKind.Refused, "refused by YouTube, HTTP 403",
                    "YouTube is turning the downloads away. That usually passes: wait a while (an hour or more), then click \"Resume\"."
                    + (HasJsRuntime() ? "" : " Installing Deno (deno.com) or Node.js helps, too: yt-dlp then gets the songs the way YouTube expects it."));

            // "HTTP Error 503: Service Unavailable" is YouTube itself, not the song
            if (Has("unavailable", "Private video", "not available in your country") && !Has("HTTP Error 5"))
                return new(FailKind.Unavailable, "not available on YouTube", "");

            // unknown: yt-dlp's own words, without its prefixes and its advice for the command line
            string last = verdict.Split('\n').LastOrDefault() ?? "";
            last = Regex.Replace(last, @"^ERROR:\s*(\[[^\]]+\]\s+\S+:\s+)?", "");
            last = Regex.Replace(last, @"\s*\(caused by .*", ""); // says the same once more, in Python
            int sentence = last.IndexOf(". ", StringComparison.Ordinal);
            if (sentence > 0) last = last[..sentence];
            last = last.TrimEnd('.', ' ');
            if (last.Length > maxLabelLength) last = last[..maxLabelLength] + "...";
            if (last.Length == 0) last = "yt-dlp stopped with exit code " + exitCode;
            return new(FailKind.Other, last, LogHint + " If it keeps happening, start the app again: it updates yt-dlp at the first \"Start\".");
        }

        private static string JsRuntimeAdvice()
        {
            return HasJsRuntime()
                ? "yt-dlp could not solve the JavaScript challenge YouTube asks for. Start the app again (it updates yt-dlp at the first \"Start\"); if that doesn't help, install Deno (deno.com) or update Node.js."
                : "YouTube hands out these downloads only after a JavaScript challenge, and yt-dlp needs Deno or Node.js to solve it. Install one of them (in a terminal: winget install DenoLand.Deno), then start the app again.";
        }

        // A song failed and it wasn't about signing in: remember why, and stop if the next ones would fail the same way.
        private void HandleFailure(DataGridViewRow row, string errors, int exitCode)
        {
            Failure failure = Classify(errors, exitCode);
            failures[row] = failure;

            switch (failure.Kind)
            {
                case FailKind.Ffmpeg:
                case FailKind.OldYtDlp:
                    Requeue(row); // nothing is wrong with the song: the next "Resume" takes it again
                    StopDownloads(Sentence(failure.Label), failure.Advice);
                    return;

                case FailKind.Disk:
                case FailKind.RateLimit:
                    StopDownloads(Sentence(failure.Label), failure.Advice);
                    return;

                case FailKind.Unavailable:
                    failStreak = 0; // YouTube answered, so the next songs may be fine
                    return;
            }

            failStreak = failure.Kind == streakKind ? failStreak + 1 : 1;
            streakKind = failure.Kind;
            if (failStreak < maxFailStreak) return;

            // the failed songs stay failed: "Resume" goes on with the next ones, so a song that always fails can't hold up the list
            failStreak = 0;
            // these can be about the songs after all. Without a connection or when YouTube refuses, going on is no use, a second time neither
            bool once = failure.Kind is FailKind.Other or FailKind.JsRuntime;
            if (once && !accepted.Add(failure.Kind)) return;
            StopDownloads($"{maxFailStreak} songs in a row failed: {failure.Label}.", failure.Advice
                + (once ? "\n\n\"Resume\" goes on with the other songs. If more of them fail like this, one message at the end names them all." : ""));
        }

        // yt-dlp could not even be started
        private void HandleCrash(DataGridViewRow row, Exception ex)
        {
            row.Cells["Converted"].Value = "No";
            if (!File.Exists(YtDlpPath))
            {
                Requeue(row);
                StopDownloads(YtDlpMissing, "");
                return;
            }
            HandleFailure(row, "ERROR: " + ex.Message.ReplaceLineEndings(" "), -1);
        }

        private void DownloadSucceeded(DataGridViewRow row)
        {
            failures.Remove(row);
            failStreak = 0;
        }

        private void Requeue(DataGridViewRow row)
        {
            row.Cells["DL"].Value = "0";
            failures.Remove(row);
        }

        private static string Sentence(string label) => char.ToUpperInvariant(label[0]) + label[1..] + ".";

        private void StopDownloads(string what, string advice)
        {
            PauseSystem();
            timer_count_Tick(this, EventArgs.Empty);
            string text = what + (advice.Length > 0 ? "\n\n" + advice : "") + "\n\nDownloads are paused.";
            MessageBox.Show(this, text, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // the songs of the list, without empty rows
        private List<DataGridViewRow> Songs()
        {
            return dgv_downloads.Rows.Cast<DataGridViewRow>().Where(row => GetSongState(row) != SongState.None).ToList();
        }

        // "Resume" with no song waiting: the failed ones are tried again, instead of nothing happening at all
        private void RetryFailedIfIdle()
        {
            var songs = Songs();
            foreach (var gone in failures.Keys.Where(row => !songs.Contains(row)).ToList()) failures.Remove(gone); // removed from the list
            failStreak = 0;
            if (songs.Any(row => GetSongState(row) is not (SongState.Done or SongState.Failed))) return;

            var failed = songs.Where(IsFailed).ToList();
            if (failed.Count == 0)
            {
                ShowStatus(songs.Count == 0
                    ? "The list is empty: paste a link above and click \"+ Add\"."
                    : "Everything is downloaded. Paste the next link above and click \"+ Add\".");
                return;
            }

            foreach (var row in failed)
            {
                row.Cells["DL"].Value = "0";
                row.Cells["Tagged"].Value = "0";
                failures.Remove(row);
            }
            ShowStatus(failed.Count == 1 ? "Trying the failed song again..." : $"Trying the {failed.Count} failed songs again...");
        }

        // a hint in the status bar, until the counts come back
        private void ShowStatus(string text)
        {
            timer_count.Stop();
            lbl_status.Text = text;
            timer_count.Start();
        }

        // shown when the mouse rests on the status of a failed song
        private string FailureTip(DataGridViewRow row)
        {
            if (!failures.TryGetValue(row, out Failure? failure))
                return $"Failed earlier, the reason isn't known anymore. \"{btn_Resume.Text}\" tries it again when no other song is waiting.";
            return "Failed: " + failure.Label + (failure.Advice.Length > 0 ? "\n" + failure.Advice : "");
        }

        // the reason in brackets, for the list in the message at the end
        private string FailureNote(DataGridViewRow row)
        {
            return failures.TryGetValue(row, out Failure? failure) ? $" ({failure.Label})" : "";
        }

        // what to do about the failed songs, each advice once (signing in has its own text)
        private string FailureAdvice(List<DataGridViewRow> failed)
        {
            var advice = failed.Select(row => failures.TryGetValue(row, out Failure? failure) ? failure : null)
                .Where(failure => failure != null && failure.Kind != FailKind.SignIn && failure.Kind != FailKind.Other && failure.Advice.Length > 0)
                .Select(failure => failure!.Advice).Distinct().ToList();
            if (failed.Count(row => failures.TryGetValue(row, out Failure? failure) && failure.Kind == FailKind.Unavailable) >= maxFailStreak)
                advice.Add("If the songs that are \"not available\" do exist, YouTube may be turning the downloads away for a while: wait an hour or more before you try again.");
            return advice.Count > 0 ? "\n\n" + string.Join("\n\n", advice) : "";
        }

        // trying again by itself is pointless: the song is gone, or the user has to do something first
        private bool NoRetry(DataGridViewRow row)
        {
            return failures.TryGetValue(row, out Failure? failure) && failure.Kind is FailKind.Unavailable or FailKind.JsRuntime or FailKind.Disk;
        }

        private const string LinkHint = "It has to be the link of an artist, an album, a playlist or a song on music.youtube.com.";

        // "+ Add": the link, or null after saying what is wrong with it (instead of doing nothing)
        private Uri? CheckLink(string url)
        {
            if (url.Length == 0)
            {
                MessageBox.Show(this, "Paste a link first: open an artist, an album, a playlist or a song on music.youtube.com and copy the address from your browser.", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            // the link becomes an argument of yt-dlp: a quote would let the rest of it be read as options
            if (url.Contains('"') || !Uri.TryCreate(url, UriKind.Absolute, out Uri? link) || (link.Scheme != Uri.UriSchemeHttps && link.Scheme != Uri.UriSchemeHttp))
            {
                MessageBox.Show(this, "This doesn't look like a link. It has to start with https:// - copy the address from your browser.", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            if (!File.Exists(YtDlpPath))
            {
                MessageBox.Show(this, YtDlpMissing, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            return link;
        }

        // what the errors of yt-dlp mean, and what to do about it; "" if it wrote none
        private static string Reason(string error)
        {
            if (error.Trim().Length == 0) return "";
            Failure failure = Classify(error, 1);
            // the advice is written for downloads ("then click Resume"); here nothing was started yet
            string advice = failure.Advice.Replace("then click \"Resume\"", "then try again");
            return Sentence(failure.Label) + (failure.Kind != FailKind.Other && advice.Length > 0 ? "\n" + advice : "");
        }

        private static string NoSongs(string error)
        {
            string why = Reason(error);
            return "No songs found at this link." + (why.Length > 0 ? "\n\n" + why : "") + "\n\n" + LinkHint;
        }
    }
}
