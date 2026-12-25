using Fastenshtein;
using Microsoft.VisualBasic;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Wpf;
using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Windows.Forms;
using TagLib;
using YTPD.Properties;
using static System.Windows.Forms.LinkLabel;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Rebar;
using File = System.IO.File;

namespace YTPD
{
    public partial class Form1 : Form
    {
        public double prog = 0;
        public static bool isConverting = false;
        public static bool isPaused = false;
        public static bool isSaving = false;
        public string albumURL = "";
        private bool ytDlpUpdated = false;

        public record SongDef
        {
            public int Number { get; init; }
            public string Name { get; init; }
            public string VideoId { get; init; }
            public string Album { get; init; }
            public string Artist { get; init; }
            public string Duration { get; init; }
            public string Url => $"https://music.youtube.com/watch?v={VideoId}";
        }
        public Form1()
        {
            InitializeComponent();
            InitTheme();
            InitList();
            InitCookies();
            InitErrors();
            InitImport();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // set up saved data
            txt_Dir.Text = Properties.Settings.Default.Directory;
            chk_Cookies.Checked = Properties.Settings.Default.UseCookies;
            UpdateCookieUi();
            string problem = LoadCSVIntoDataGridView();
            if (problem.Length == 0) ListLoaded(true);
            else Shown += (_, _) => AskForSavedList(problem); // not yet: the window isn't there
        }

        // called by timer1_Tick (Form1.Errors.cs), which reports what goes wrong in here
        private async Task DownloadNext()
        {
            // ensure a directory exists
            if (!Directory.Exists(txt_Dir.Text))
            {
                Directory.CreateDirectory(txt_Dir.Text);
                //timer1.Enabled = false;
                //MessageBox.Show("Directory does not exist! Please browse for a new directory.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // turn it off while it's running
            timer1.Enabled = false;

            // clear up variables
            string artist = "";
            string album = "";
            string songnum = "";
            string song = "";
            string duration = "";
            string link = "";

            foreach (DataGridViewRow row in dgv_downloads.Rows)
            {
                // if the user paused downloading, then go away
                if (isPaused) return;

                // the last row is the placeholder for new entries, it is always empty and can't be deleted
                if (row.IsNewRow) continue;

                // delete empty rows
                if (row.Cells[3].Value == null || row.Cells[3].Value.ToString().Length < 1)
                {
                    try
                    {
                        dgv_downloads.Rows.RemoveAt(row.Index);
                    }
                    catch (Exception ex)
                    {
                        WriteError(ex.ToString());
                        break;
                    }

                    continue;
                }

                // converting download percentage to an integer
                Int16 dlpercent = Convert.ToInt16(row.Cells["DL"].Value);

                // if it's between 0 and 100, then it's already downloading, so skip it
                if (dlpercent > 0 && dlpercent < 100) return;

                // if the next item hasn't been downloaded yet, then process it
                if (dlpercent == 0)
                {
                    // prepare variables
                    artist = row.Cells["Artist"].Value.ToString();
                    album = row.Cells["Album"].Value.ToString();
                    songnum = row.Cells["SongNum"].Value.ToString();
                    song = row.Cells["Song"].Value.ToString();
                    if (row.Cells["Duration"].Value.ToString() == null)
                    {
                        duration = "0:00";
                    }
                    else
                    {
                        duration = row.Cells["Duration"].Value.ToString();
                    }
                    link = row.Cells["Link"].Value.ToString();
                    link = System.Text.RegularExpressions.Regex.Replace(link, @"&list=[^&]*", "");
                    link = link.Replace("\"", ""); // it becomes an argument of yt-dlp: a quote would let the rest be read as options

                    row.Cells["DL"].Value = "1";
                    currentRun.Add(row);

                    // show the row being used (its color comes from the state, see Form1.Ui.cs)
                    dgv_downloads.FirstDisplayedScrollingRowIndex = row.Index;

                    // get the manifest information
                    string fullpath = "";
                    try
                    {
                        // old code here
                        //var youtube = new YoutubeClient();
                        //var streamManifest = await youtube.Videos.Streams.GetManifestAsync(link);
                        //var streamInfo = streamManifest.GetAudioOnlyStreams().GetWithHighestBitrate();

                        // set the path
                        //fullpath = Path.Combine(txt_Dir.Text + "\\" + GetValidFilename(artist) + "\\" + GetValidFilename(album), songnum + " - " + GetValidFilename(song) + "." + streamInfo.Container);
                        fullpath = SongPath(artist, album, songnum, song);

                        // create artist and album directory (does nothing if they are there)
                        Directory.CreateDirectory(Path.GetDirectoryName(fullpath)!);

                        // does the file already exist? If so, set it as downloaded and move on
                        if (System.IO.File.Exists(fullpath))
                        {
                            row.Cells["DL"].Value = "100";
                            timer_tag_Tick(this, EventArgs.Empty);
                            break;
                        }

                        // a cookie file, the login of a browser or nothing (see Form1.Cookies.cs)
                        string? cookieProblem = CookieProblem();
                        if (cookieProblem != null)
                        {
                            row.Cells["DL"].Value = "0"; // not started: 1 to 99 counts as running and would block the list after Resume
                            PauseSystem();
                            MessageBox.Show(cookieProblem, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                        string cookieArgs = CookieArgs(row, out string? browser);
                        bool cookieFile = cookieArgs.StartsWith("--cookies ");
                        // yt-dlp puts the unconverted download under the final name at first. If it is stopped there, the song would
                        // count as finished the next time, so it gets its name only when yt-dlp is done.
                        string loading = Path.ChangeExtension(fullpath, ".loading.mp3");
                        string strargument = $"-o \"{OutputTemplate(loading)}\" -i -t mp3 --audio-quality 0 {JsRuntimeArgs()}{cookieArgs}-- \"{link}\""; // after "--" nothing is an option

                    // setup process info
                    var processInfo = new ProcessStartInfo
                    {
                        FileName = Path.Combine(Application.StartupPath, "yt-dlp.exe"),
                        Arguments = strargument,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        RedirectStandardInput = false
                    };

                    using var process2 = Process.Start(processInfo);

                    // Simple regex to catch download percentage
                    var progressRegex = new System.Text.RegularExpressions.Regex(@"\[download\]\s+(\d+\.?\d*)%");

                    // Handle output line by line as it comes in
                    string allOutput = "";
                    string errorBuilder = "";
                    process2.OutputDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            allOutput += e.Data + "\n";
                            var match = progressRegex.Match(e.Data);
                            if (match.Success)
                            {
                                // yt-dlp always prints a '.' as decimal separator, so parse culture-independent
                                // (current culture crashes on e.g. pl-PL/fr-FR and misreads "45.3" as 453 on de-DE)
                                var percentage = Convert.ToDecimal(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                                // Update UI thread-safe
                                dgv_downloads.Invoke(new Action(() =>
                                {
                                    // 0 = not started and 100 = finished, so stay in between until yt-dlp has exited: after the
                                    // download it still converts to mp3, and tagging starts as soon as this shows 100
                                    row.Cells["DL"].Value = Math.Clamp(Math.Round(percentage, 0), 1, 99);
                                    if (percentage == 100) row.Cells["Converted"].Value = "Converting...";
                                }));
                            }
                        }
                    };

                    // handle error by line as it comes in
                    process2.ErrorDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            errorBuilder += e.Data + "\n";
                        }
                    };

                    // Start reading output
                    process2.BeginOutputReadLine();
                    process2.BeginErrorReadLine();

                    // Set initial status
                    row.Cells["DL"].Value = 1;

                    await process2.WaitForExitAsync();

                    // Final status update (same as your existing code)
                    if (process2.ExitCode == 0)
                    {
                        if (File.Exists(loading)) File.Move(loading, fullpath, overwrite: true); // if not, the tagging notices it
                        row.Cells["DL"].Value = "100";
                        if (browser != null) workingBrowser = browser;
                        needsSignIn.Remove(row);
                        DownloadSucceeded(row);
                    }
                    else
                    {
                        // 100 + not converted = failed. Anything between 0 and 100 counts as running and would block the queue
                        row.Cells["DL"].Value = "100";
                        row.Cells["Converted"].Value = "No";
                        WriteError(allOutput + "\n" + errorBuilder);
                        // YouTube wants a signed-in account (age-restricted, bot check): without a cookie file the
                        // next try takes the login of a browser, or the song fails and is named at the end
                        bool signInHandled = !cookieFile && HandleSignIn(row, browser, allOutput, errorBuilder);
                        if (cookieFile && errorBuilder.Contains("cookies"))
                        {
                            row.Cells["DL"].Value = "0";
                            PauseSystem();
                            MessageBox.Show("YouTube is requiring updated cookies to confirm your age and/or this not being a bot. Unfortunately, we have to pause downloads. Please visit youtube.com and save cookies again.", "YouTube Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                        else if (!signInHandled)
                        {
                            // remembers why (named at the end) and pauses if the next songs would fail the same way, see Form1.Errors.cs
                            HandleFailure(row, errorBuilder, process2.ExitCode);
                        }
                    }

                    //var youTube = YouTube.Default; // starting point for YouTube actions
                    //var video = youTube.GetVideo(link); // gets a Video object with info about the video
                    //fullpath += video.FileExtension;
                    //File.WriteAllBytes(fullpath, video.GetBytes());

                    // actual stream
                    //var stream = await youtube.Videos.Streams.GetAsync(streamInfo);
                    //await youtube.Videos.Streams.DownloadAsync(streamInfo, fullpath, progress);
                    }
                    catch (Exception ex)
                    {
                        // things broke here
                        WriteError(ex.ToString());
                        row.Cells["DL"].Value = "100";
                        HandleCrash(row, ex);
                    }
                    //finally
                    //{
                    //    // time to conver it to an mp3 if it's not already one
                    //    if (!isConverting && fullpath.Length > 1)
                    //    {
                    //        isConverting = true;
                    //        await ConvertFile(fullpath, fullpath.Substring(fullpath.LastIndexOf('.')));
                    //        Console.WriteLine(fullpath);
                    //        isConverting = false;
                    //    }
                    //}

                    // Tag it right away, not with the next round of the timer: a pause (by the user or after an error) stops the
                    // timer, and the song would stay without tags and count as unfinished until the next "Resume".
                    TagSongs();

                    // saving is good
                    SaveDataGridViewToCSV();
                    break;
                }
            }

            CheckFinished();

            // turn timer back on when done
            timer1.Enabled = true;
        }

        private async Task UpdateYtDlp()
        {
            try
            {
                // Start the process
                Process process = new Process();
                process.StartInfo.FileName = YtDlpPath; // the one next to the app, whatever folder the app was started from
                process.StartInfo.Arguments = "-U"; // Update command
                process.StartInfo.RedirectStandardOutput = true; // Capture output
                process.StartInfo.RedirectStandardError = true; // Capture errors
                process.StartInfo.UseShellExecute = false; // Required for redirection
                process.StartInfo.CreateNoWindow = true; // Hide the window

                // Start the process
                process.Start();

                // Read both streams while it's running, a full pipe would block yt-dlp and we'd wait forever
                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();

                // Wait for the process to complete asynchronously
                await process.WaitForExitAsync();

                // Read the output (optional)
                string output = await outputTask;
                string errors = await errorTask;

                // Display the output (optional)
                if (!string.IsNullOrEmpty(errors))
                {
                    WriteError(errors);
                }

            }
            catch (Exception ex)
            {
                WriteError($"An error occurred: {ex.Message}");
            }
        }
            static async Task ConvertFile(string inputFilePath, string fileExt)
        {
            // setup variables and output path 
            string outputFilePath = inputFilePath.Replace(fileExt, ".mp3");
            string ffmpegcom = $"-n -i \"{inputFilePath}\" \"{outputFilePath}\"";

            // wait for the file to be free
            int RetryCount = 0;
            int MaxRetries = 60;

            // this will force the conversion to give up after 60 seconds of trying
            while (RetryCount < MaxRetries)
            {
                try

                {
                    using (FileStream s = System.IO.File.Open(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.None))
                    {
                        s.Close();
                        break;
                    }
                }
                catch (IOException ex)
                {
                    System.Threading.Thread.Sleep(1000);
                    continue;
                }

            }

            // Setup parameters
            ProcessStartInfo psi = new ProcessStartInfo()
            {
                FileName = "ffmpeg",
                Arguments = ffmpegcom,
                CreateNoWindow = true,
                UseShellExecute = false
            };

            // Start the process
            using (Process process = new Process { StartInfo = psi })
            {
                process.Start();

                // Wait for the process to exit
                await Task.Run(() => process.WaitForExit());

                // Check the exit code
                int exitCode = process.ExitCode;

                // Handle the result based on the exit code
                if (exitCode == 0)
                {
                    Console.WriteLine("Conversion completed successfully.");
                    await Task.Run(() => System.IO.File.Delete(inputFilePath));
                }
                else
                {
                    Console.WriteLine($"Error: {exitCode}");
                }
            }
        }

        // Failed songs are retried automatically, but only after everything else is done. YouTube must not block us
        // for hammering it, so there are few songs, few rounds and long pauses.
        private static readonly TimeSpan[] retryWaits = { TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5) }; // one per round
        private static readonly TimeSpan retryGap = TimeSpan.FromSeconds(30); // between two songs of a round
        private const int maxRetrySongs = 5; // if more than that fail, it's not just a hiccup
        private readonly HashSet<DataGridViewRow> currentRun = new(); // songs started since the last "finished" message
        private readonly Queue<DataGridViewRow> retryQueue = new();
        private readonly HashSet<DataGridViewRow> ageRestricted = new(); // failed without cookies, trying again won't help
        private DateTime retryAt;
        private int retryRound = 0;

        // same definition as "Failed" in the status bar
        private static bool IsFailed(DataGridViewRow row)
        {
            return row.Cells["DL"].Value?.ToString() == "100" && row.Cells["Converted"].Value?.ToString() == "No";
        }

        // once the whole list is done: retry the failed songs, then tell the user about the result
        private void CheckFinished()
        {
            if (isPaused || currentRun.Count == 0) return;

            var songs = dgv_downloads.Rows.Cast<DataGridViewRow>().Where(row => !string.IsNullOrEmpty(row.Cells["Song"].Value?.ToString())).ToList();
            if (songs.Any(row => row.Cells["DL"].Value?.ToString() != "100")) return;

            // forget songs that were removed or restarted by the user in the meantime
            while (retryQueue.Count > 0 && !(songs.Contains(retryQueue.Peek()) && IsFailed(retryQueue.Peek()))) retryQueue.Dequeue();

            if (retryQueue.Count > 0)
            {
                if (DateTime.Now < retryAt) return;

                // put one song back into the list, the next timer tick downloads it
                DataGridViewRow next = retryQueue.Dequeue();
                next.Cells["DL"].Value = "0";
                next.Cells["Tagged"].Value = "0";
                retryAt = DateTime.Now + retryGap;
                return;
            }

            // don't wait for the timer: the last song has to be tagged before we call it finished
            TagSongs();
            SaveDataGridViewToCSV();

            var failed = songs.Where(IsFailed).ToList();
            var retry = failed.Where(row => currentRun.Contains(row) && !ageRestricted.Contains(row) && !NoRetry(row)).ToList();
            if (retry.Count > 0 && retry.Count <= maxRetrySongs && retryRound < retryWaits.Length)
            {
                retry.ForEach(retryQueue.Enqueue);
                retryAt = DateTime.Now + retryWaits[retryRound];
                retryRound++;
                timer_count_Tick(this, EventArgs.Empty); // shows the time of the next retry
                return;
            }

            var needCookies = failed.Where(ageRestricted.Contains).ToList();
            string signInHint = needCookies.Count > 0 ? SignInHint() : ""; // before the failed logins are forgotten
            var browsers = FindBrowsers();
            bool offerLogin = needCookies.Count > 0 && !chk_Cookies.Checked && CookieFile() == null && !CookieFileMissing() && browsers.Count > 0;
            currentRun.Clear();
            accepted.Clear();
            ageRestricted.Clear();
            ResetSignIn();
            retryRound = 0;
            timer_count_Tick(this, EventArgs.Empty); // the status bar has to match the message
            if (songs.Count == 0) return; // the list was cleared in the meantime

            if (failed.Count == 0)
            {
                MessageBox.Show(this, "All downloads are finished.", "YouTube Album Downloader", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            const int maxListed = 10;
            string list = string.Join("\n", failed.Take(maxListed).Select(row => row.Cells["Artist"].Value + " - " + row.Cells["Song"].Value
                + (needCookies.Contains(row) ? " (age-restricted)" : FailureNote(row))));
            if (failed.Count > maxListed) list += $"\n... and {failed.Count - maxListed} more";
            string finished = $"Downloads are finished, but {failed.Count} of {songs.Count} songs failed:\n\n{list}";
            string tryAgain = FailureAdvice(failed) + "\n\nYou can try again later: right-click the list and choose \"Restart Broken Downloads\". Details are in error.log.";

            // "Use Cookies" is off: offer the browser login once, only for these songs
            if (offerLogin)
            {
                string names = string.Join(", ", browsers.Select(b => b.Title));
                var answer = MessageBox.Show(this, $"{finished}{tryAgain}\n\nAge-restricted songs need a signed-in YouTube account. Download them now with the YouTube login of your browser ({names})? This ticks \"Use Cookies\".", "YouTube Album Downloader", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2); // reading the login needs a real "yes"
                if (answer != DialogResult.Yes) return;

                chk_Cookies.Checked = true;
                foreach (var row in needCookies.Where(songs.Contains))
                {
                    needsSignIn[row] = true; // straight to the login, without it they failed already
                    row.Cells["DL"].Value = "0";
                }
                timer_count_Tick(this, EventArgs.Empty);
                return;
            }

            string ageHint = needCookies.Count > 0 ? "\n\nAge-restricted songs need a signed-in YouTube account. " + signInHint : "";
            MessageBox.Show(this, finished + ageHint + tryAgain, "YouTube Album Downloader", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void timer_tag_Tick(object sender, EventArgs e)
        {
            if (TagSongs()) SaveDataGridViewToCSV();
        }

        // true: at least one song got its tags, so there is something to save
        private bool TagSongs()
        {
            bool tagged = false;

            // prepare variables
            string[] artist;
            string album = "";
            string songnum = "";
            string song = "";
            string duration = "";
            string link = "";

            // this will go ahead and tag each mp3 file so mp3 players will be able to identify the artist/album/song info
            foreach (DataGridViewRow row in dgv_downloads.Rows)
            {
                if (row.Cells[0].Value == null || row.Cells[0].Value == "") return tagged;

                Int16 dlpercent = Convert.ToInt16(row.Cells["DL"].Value);
                if (dlpercent == 100 && row.Cells["Tagged"].Value.ToString() == "0")
                {
                    row.Cells["Converted"].Value = "Tagging...";
                    artist = new[] { row.Cells["Artist"].Value.ToString() };
                    album = row.Cells["Album"].Value.ToString();
                    songnum = row.Cells["SongNum"].Value.ToString();
                    song = row.Cells["Song"].Value.ToString();
                    duration = row.Cells["Duration"].Value.ToString();
                    link = row.Cells["Link"].Value.ToString();

                    // actual stream
                    string fullpath = SongPath(row.Cells["Artist"].Value.ToString(), album, songnum, song);

                    //remove webm file if it exists
                    if (File.Exists(fullpath) && File.Exists(fullpath.Replace(".mp3", ".webm")))
                    {
                        try
                        {
                            File.Delete(fullpath.Replace(".mp3", ".webm"));
                            row.Cells["Converted"].Value = "Yes";
                        }
                        catch (Exception ex)
                        {
                            row.Cells["Converted"].Value = "No";
                            WriteError(ex.ToString());
                            break;
                        }
                    }

                    // does the file exist? If not, something went wrong so set it as not 
                    if (!System.IO.File.Exists(fullpath))
                    {
                        row.Cells["Tagged"].Value = "0";
                        row.Cells["Converted"].Value = "No";
                        continue; // a failed song must not keep the other ones from being tagged
                    }

                    // check if file is in use
                    bool fileInUse = true;
                    while (fileInUse)
                    {
                        try
                        {
                            // Attempt to open the file with FileShare.None to check if it's in use
                            using (var fileStream = new FileStream(fullpath, FileMode.Open, FileAccess.Read, FileShare.None))
                            {
                                // if the file can be opened, then let's write the mp3 tags
                                fileInUse = false;
                            }
                        }
                        catch (IOException ex)
                        {
                            // File is still in use, wait for a short duration before trying again
                            row.Cells["Converted"].Value = "No";
                            break;
                        }
                    }

                    // create the tag file and write the tags
                    try
                    {
                        var tagfile = TagLib.File.Create(fullpath);
                        tagfile.Tag.AlbumArtists = artist;
                        tagfile.Tag.Artists = artist;
                        tagfile.Tag.Album = album;
                        tagfile.Tag.Title = song;
                        tagfile.Tag.Comment = link;
                        tagfile.Tag.Track = Convert.ToUInt16(songnum);
                        tagfile.Save();
                    }
                    catch (Exception ex)
                    {
                        row.Cells["Converted"].Value = "No";
                        break;
                    }

                    // store the tagged status
                    row.Cells["Tagged"].Value = "1";
                    row.Cells["Converted"].Value = "Yes";
                    tagged = true;
                }
                else if (dlpercent == 100 && row.Cells["Tagged"].Value.ToString() == "1") // if it's already tagged, then ensure the full conversion is done
                {
                    row.Cells["Converted"].Value = "Yes";
                }
            }

            return tagged;
        }

        // false: it can't be written
        private bool SaveDataGridViewToCSV()
        {
            if (isSaving == true) return true; //no sense saving if it's already trying
            string filePath = Application.StartupPath + "\\grid.dat";
            isSaving = true;
            bool saved = false;

            try
            {
                if (keepSavedList) SetSavedListAside(filePath);

                // first beside it, then in its place: if the app or the computer stops meanwhile, the old list is still there
                string unfinished = filePath + ".tmp";

                // Create the CSV file and write the header
                using (var file = new FileStream(unfinished, FileMode.Create, FileAccess.Write))
                using (var streamWriter = new StreamWriter(file, Encoding.UTF8))
                {
                    // Write header
                    for (int i = 0; i < dgv_downloads.Columns.Count; i++)
                    {
                        streamWriter.Write(dgv_downloads.Columns[i].HeaderText);
                        if (i < dgv_downloads.Columns.Count - 1)
                            streamWriter.Write("|");
                    }
                    streamWriter.WriteLine(EscapedMark); // the cells are written with EscapeCell

                    // Write data
                    for (int i = 0; i < dgv_downloads.Rows.Count; i++)
                    {
                        for (int j = 0; j < dgv_downloads.Columns.Count; j++)
                        {
                            streamWriter.Write(EscapeCell(dgv_downloads.Rows[i].Cells[j].Value?.ToString() ?? ""));
                            if (j < dgv_downloads.Columns.Count - 1)
                                streamWriter.Write("|");
                        }
                        streamWriter.WriteLine();
                    }

                    streamWriter.Flush();
                    file.Flush(true); // really on the disk, before the old list goes
                }
                File.Move(unfinished, filePath, overwrite: true);

                saved = true;
                Console.WriteLine($"Data saved to {filePath}");
            }
            catch (Exception ex)
            {
                WriteError(ex.ToString());
                Console.WriteLine($"Error saving data: {ex.Message}");
            }
            finally
            {
                isSaving = false;
            }
            UpdateResults(); // of song lists, see Form1.Import.cs
            return saved;
        }

        // "" or why the saved list can't be read
        private string LoadCSVIntoDataGridView()
        {
            string filePath = Application.StartupPath + "\\grid.dat";
            dgv_downloads.Rows.Clear();
            keepSavedList = false;

            if (!System.IO.File.Exists(filePath)) return "";

            try
            {
                // Read all lines from the CSV file
                string[] lines = System.IO.File.ReadAllLines(filePath, Encoding.UTF8);

                bool escaped = lines.Length > 0 && lines[0].EndsWith(EscapedMark, StringComparison.Ordinal); // not if an older version saved it

                // Add rows to the DataGridView
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] values = lines[i].Split('|');

                    // an older version saved a title with a "|" in it: three cells before the title and five behind it are known
                    if (!escaped && values.Length > dgv_downloads.Columns.Count)
                        values = [.. values[..3], string.Join('|', values[3..^5]), .. values[^5..]];

                    // the list is saved with its empty last row: don't load one more of them every time
                    if (values.All(value => value.Length == 0)) continue;

                    // Create a new row
                    int rowIndex = dgv_downloads.Rows.Add();

                    // Set cell values for the row
                    for (int j = 0; j < Math.Min(values.Length, dgv_downloads.Columns.Count); j++)
                    {
                        dgv_downloads.Rows[rowIndex].Cells[j].Value = escaped ? UnescapeCell(values[j]) : values[j];
                    }

                    // if the DLPercent is not 100 or 0, then restart the download
                    // (the last line is empty, so it has no percentage)
                    if (int.TryParse(dgv_downloads.Rows[rowIndex].Cells["DL"].Value?.ToString(), out int dlpercent) && dlpercent != 0 && dlpercent != 100)
                    {
                        dgv_downloads.Rows[rowIndex].Cells["DL"].Value = "0";
                        dgv_downloads.Rows[rowIndex].Cells["Converted"].Value = "No";
                    }
                }

                dgv_downloads.Refresh();
                Console.WriteLine($"Data loaded from {filePath}");
                return "";
            }
            catch (Exception ex)
            {
                keepSavedList = true;
                WriteError(ex.ToString());
                Console.WriteLine($"Error loading data: {ex.Message}");
                return ex.Message;
            }
        }

        private void timer_save_Tick(object sender, EventArgs e)
        {
            SaveDataGridViewToCSV();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            using (var folderBrowserDialog = new FolderBrowserDialog())
            {
                // Set the initial folder if needed
                // folderBrowserDialog.SelectedPath = "C:\\";

                // Set the title of the dialog
                folderBrowserDialog.Description = "Select a download folder";

                // Show the dialog and get the result
                DialogResult result = folderBrowserDialog.ShowDialog();

                // Check if the user clicked OK
                if (result == DialogResult.OK)
                {
                    // Get the selected folder path
                    string selectedFolder = folderBrowserDialog.SelectedPath;
                    txt_Dir.Text = selectedFolder;
                    Properties.Settings.Default.Directory = selectedFolder;
                    Properties.Settings.Default.Save();
                    RemoveMissingSongs(); // the finished songs have to be in the new folder
                }
                else
                {
                    // Handle the case where the user canceled the dialog
                    Console.WriteLine("Folder selection canceled by the user.");
                }
            }

        }

        private void txt_URL_TextChanged(object sender, EventArgs e)
        {
        }

        private async void timer_convert_Tick(object sender, EventArgs e)
        {
            //if (!Directory.Exists(txt_Dir.Text)) return;

            //// Get subdirectories
            //string[] subdirectories = Directory.GetDirectories(txt_Dir.Text);

            //// Get all files with a ".webm" extension in subdirectories
            //string[] nonMp3Files = Directory.EnumerateFiles(txt_Dir.Text, "*", SearchOption.AllDirectories)
            //    .Where(file => !file.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
            //    .ToArray();

            //Console.WriteLine("\nNon-mp3 files files:" + nonMp3Files.Length);

            //// converts non-mp3 to mp3
            //foreach (string nonMp3File in nonMp3Files)
            //{
            //    foreach (DataGridViewRow row in dgv_downloads.Rows)
            //    {
            //        if (row.Cells[0].Value == null || row.Cells[0].Value.ToString().Length == 0 || row.Cells["DL"].Value.ToString() != "100") continue;
            //        // review levenshtein distance for mp3 file and song name so we only convert the mp3
            //        string foundsong = nonMp3File.Substring(nonMp3File.LastIndexOf('\\') + 2);
            //        foundsong = foundsong.Substring(foundsong.IndexOf('-') + 2, foundsong.LastIndexOf('.') - 4);
            //        string cellsong = row.Cells["Song"].Value.ToString();
            //        int lev = Levenshtein.Distance(foundsong, cellsong);

            //        // if threshold is met, then convert non-mp3 to mp3
            //        if (lev > 70)
            //        {
            //            await ConvertFile(nonMp3File, nonMp3File.Substring(nonMp3File.LastIndexOf('.')));
            //            Console.WriteLine(nonMp3File);
            //        }
            //    }
            //}
        }

        private string GetValidFilename(string inputFilename)
        {
            char[] invalidChars = Path.GetInvalidFileNameChars();
            // Remove invalid characters entirely
            string validFilename = new string(inputFilename.Where(c => !invalidChars.Contains(c)).ToArray());
            return validFilename;
        }

        // A path as the output template of yt-dlp: there "%" starts a placeholder and "$" a variable of Windows.
        // "%%" is the character itself; for "$" it is a placeholder that doesn't exist and has "$" as its replacement.
        private static string OutputTemplate(string path) => path.Replace("%", "%%").Replace("$", "%(_|$)s");

        // The name of an artist or album as a folder. Windows drops dots and spaces at the end of a folder name, but yt-dlp
        // replaces them ("R.E.M." -> "R.E.M#"), and the song would be missing where the app looks for it. Without them ".." is
        // no way out of the download folder either.
        private string GetValidFolder(string name)
        {
            string folder = GetValidFilename(name);
            while (folder.Length > 0 && (folder[^1] == '.' || char.IsWhiteSpace(folder[^1]))) folder = folder[..^1]; // also the no-break space before a "?"
            if (folder.Length == 0) return name.Length == 0 ? "" : "_";
            // names of devices, also with an extension: no folder can have them
            return Regex.IsMatch(folder, @"^(CON|PRN|AUX|NUL|COM[\d¹²³]|LPT[\d¹²³])(\.|$)", RegexOptions.IgnoreCase) ? "_" + folder : folder;
        }

        private void btn_Pause_Click(object sender, EventArgs e)
        {
            PauseSystem();
        }

        private void PauseSystem()
        {
            isPaused = true;
            timer1.Enabled = false;
            //timer_convert.Enabled = false;
            timer_tag.Enabled = false;
            btn_Pause.Visible = false;
            btn_Resume.Text = "Resume"; // "Start" until the downloads were paused once
            btn_Resume.Visible = true;
        }

        private async void btn_Resume_Click(object sender, EventArgs e)
        {
            // "yt-dlp -U" replaces yt-dlp.exe, which crashes every yt-dlp that is running at that moment.
            // So update only once, before the first download, and don't start anything until it's done.
            if (!ReadyToDownload()) return; // says what is missing

            if (!ytDlpUpdated)
            {
                ytDlpUpdated = true;
                btn_Resume.Enabled = false;
                await WaitUntilNotAdding(); // an album being read would break, too (Form1.Adding.cs)
                if (IsDisposed) return;
                updatingYtDlp = true;
                btn_Add.Enabled = false;
                lbl_status.Text = "Updating yt-dlp...";

                await UpdateYtDlp();
                if (IsDisposed) return; // closed in the meantime

                updatingYtDlp = false;
                lbl_status.Text = "";
                btn_Resume.Enabled = true;
                btn_Add.Enabled = true;
            }

            RetryFailedIfIdle(); // no song waiting: the failed ones are tried again
            isPaused = false;
            timer1.Enabled = true;
            //timer_convert.Enabled = true;
            timer_tag.Enabled = true;
            btn_Pause.Visible = true;
            btn_Resume.Visible = false;
        }

        private async void button3_Click(object sender, EventArgs e)
        {
        }

        private async void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (isSaving != false)
            {
                e.Cancel = true;
                isPaused = true;
                timer1.Enabled = false;
                btn_Pause.Visible = false;
                btn_Resume.Text = "Resume";
                btn_Resume.Visible = true;

                MessageBox.Show("Your progress is saving. I will pause progress and attempt to close again in [5] seconds.", "Close Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                // Use Task.Run to avoid marking the FormClosing event handler as async
                await Task.Run(async () =>
                {
                    // Introduce a CancellationToken for cleanup
                    using (var cancellationTokenSource = new CancellationTokenSource())
                    {
                        // Allow cancellation after 5 seconds
                        await Task.Delay(5000, cancellationTokenSource.Token);

                        // Ensure the cancellation is not already requested before closing
                        if (!cancellationTokenSource.Token.IsCancellationRequested)
                        {
                            // Close the form
                            BeginInvoke(new Action(() => Close()));
                        }
                    }
                });
            }
        }

        private void dgv_downloads_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void btn_secret_MouseDoubleClick(object sender, MouseEventArgs e)
        {

        }

        private void dgv_downloads_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                contextMenuStrip1.Show(MousePosition.X, MousePosition.Y);
            }
        }

        private void menu_cleardata_Click(object sender, EventArgs e)
        {
            DialogResult dr = MessageBox.Show("Are you sure want to delete your data?", "YouTube Album Downloader", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (dr == DialogResult.Yes)
            {
                dgv_downloads.Rows.Clear();
                SaveDataGridViewToCSV();
            }
        }

        private void btn_secret_Click(object sender, EventArgs e)
        {

        }

        private void openDataFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Process.Start("explorer.exe", Application.StartupPath);
        }

        private void RestartBadItems_Click(object sender, EventArgs e)
        {
            foreach (DataGridViewRow row in dgv_downloads.Rows)
            {
                if (row.Cells[0].Value == null || row.Cells[0].Value.ToString().Length == 0) continue;

                if (row.Cells["Converted"].Value.ToString() != "Yes" && row.Cells["DL"].Value.ToString() != "0")
                {
                    row.Cells["DL"].Value = "0";
                    row.Cells["Tagged"].Value = 0;
                    row.Cells["Converted"].Value = "No";
                }

                if (row.Cells["Converted"].Value.ToString() != "Yes")
                {
                    row.Cells["Converted"].Value = "No";
                }
            }
        }

        private void timer_count_Tick(object sender, EventArgs e)
        {
            Int32 NotStarted = 0;
            Int32 Downloaded = 0;
            Int32 Failed = 0;
            Int32 Completed = 0;

            foreach (DataGridViewRow row in dgv_downloads.Rows)
            {
                if (row.Cells[0].Value != null && row.Cells[0].Value.ToString().Length > 1)
                {
                    try
                    {
                        if (row.Cells["DL"].Value.ToString() == "0") NotStarted++;
                        if (row.Cells["DL"].Value.ToString() == "100") Downloaded++;
                        if (row.Cells["DL"].Value.ToString() == "100" && row.Cells["Converted"].Value.ToString() == "No") Failed++;
                        if (row.Cells["DL"].Value.ToString() == "100" && row.Cells["Tagged"].Value.ToString() == "1") Completed++;
                    }
                    catch (Exception ex)
                    {
                        WriteError(ex.ToString());
                        break;
                    }

                    continue;
                }
            }

            lbl_status.Text = "Not Started: " + NotStarted.ToString() + " · Downloaded: " + Downloaded.ToString() + " · Failed: " + Failed.ToString() + " · Completed: " + Completed.ToString();
            if (retryQueue.Count > 0) lbl_status.Text += " · Next retry: " + retryAt.ToString("HH:mm:ss");
        }

        private void saveTableToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (SaveDataGridViewToCSV()) MessageBox.Show("Your data has been saved!", "YouTube Album Downloader", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else MessageBox.Show("Your data couldn't be saved. The reason is in error.log.", "YouTube Album Downloader", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void WriteError(string msg)
        {
            string strFile = Application.StartupPath + "\\error.log";
            // StreamWriter in append mode creates the file itself; File.Create() left its handle open and locked the log
            using (var sr = new StreamWriter(strFile, true, Encoding.UTF8))
            {
                sr.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " - " + msg);
            }
        }

        private void button3_Click_1(object sender, EventArgs e)
        {

        }

        private void webView21_NavigationCompleted(object sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs e)
        {
            // this is the final URL after all redirects
            albumURL = webView21.Source.ToString();
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            using (var fileBrowserDialog = new OpenFileDialog())
            {
                // Set the initial folder if needed
                // folderBrowserDialog.SelectedPath = "C:\\";

                // Set the title of the dialog
                fileBrowserDialog.Title = "Select a cookie file";
                fileBrowserDialog.Filter = "Text Files (*.txt)|*.txt";
                fileBrowserDialog.InitialDirectory = Application.StartupPath;

                // Show the dialog and get the result
                DialogResult result = fileBrowserDialog.ShowDialog();

                // Check if the user clicked OK
                if (result == DialogResult.OK)
                {
                    // full path: the file name alone is only found as long as the app's current folder is the file's folder
                    string selectedFile = fileBrowserDialog.FileName;
                    Properties.Settings.Default.CookieFile = selectedFile;
                    Properties.Settings.Default.Save();
                    UpdateCookieUi();
                }
                else
                {
                    // Handle the case where the user canceled the dialog
                    Console.WriteLine("File selection canceled by the user.");
                }
            }
        }

        private void chk_Cookies_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.UseCookies = chk_Cookies.Checked;
            Properties.Settings.Default.Save();
        }

        private void lbl_CookieHelp_Click(object sender, EventArgs e)
        {
            Form frm = new frmCookies();
            frm.Show();
        }

        private void label4_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Paste the address of an artist, an album, a playlist or a song from music.youtube.com, copied from your browser, and click \"+ Add\".\n\nA window shows what is behind the link: tick whole albums or single songs, then click \"Add to list\". Songs that are in the list already are grayed out.\n\nA song list made by another program (a .json file): drop it anywhere on this window, or click \"Load list\". The songs are looked for on YouTube Music.", "YouTube Album Downloader", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void correctArtistToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dgv_downloads.SelectedRows.Count == 0) return;

            int rowIndex = dgv_downloads.CurrentCell?.RowIndex ?? -1;

            // get the selected band name
            string bandname = dgv_downloads.Rows[rowIndex].Cells[0].Value.ToString();

            // correct the band name
            string userInput = Interaction.InputBox("If the band name is incorrect, this is your chance to update it:", "YTAD", bandname);

            // if null then ignore
            if (userInput != null && userInput.Length > 1)
            {
                // update band name for each row with the wrong band name
                foreach (DataGridViewRow row in dgv_downloads.Rows)
                {
                    // no null cells!
                    if (row.Cells[0].Value != null && row.Cells[0].Value.ToString().Length > 1)
                    {
                        // if the band name is the same as the one that needs correcting then correct it
                        if (row.Cells[0].Value.ToString() == bandname)
                        {
                            row.Cells[0].Value = userInput;
                        }
                    }
                }

                // refresh table
                dgv_downloads.Refresh();

                // save
                SaveDataGridViewToCSV();
            }
        }

        private void dgv_downloads_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            int rowIndex = dgv_downloads.CurrentCell?.RowIndex ?? -1;
            dgv_downloads.Rows[rowIndex].Selected = true;
        }

        private void correctAlbumToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dgv_downloads.SelectedRows.Count == 0) return;

            int rowIndex = dgv_downloads.CurrentCell?.RowIndex ?? -1;

            // get the selected band name
            string albumname = dgv_downloads.Rows[rowIndex].Cells["Album"].Value.ToString();

            // correct the band name
            string userInput = Interaction.InputBox("If the album name is incorrect, this is your chance to update it:", "YTAD", albumname);

            // if null then ignore
            if (userInput != null && userInput.Length > 1)
            {
                // update band name for each row with the wrong band name
                foreach (DataGridViewRow row in dgv_downloads.Rows)
                {
                    // no null cells!
                    if (row.Cells["Album"].Value != null && row.Cells["Album"].Value.ToString().Length > 1)
                    {
                        // if the album name is the same as the one that needs correcting then correct it
                        if (row.Cells["Album"].Value.ToString() == albumname)
                        {
                            row.Cells["Album"].Value = userInput;
                        }
                    }
                }

                // refresh table
                dgv_downloads.Refresh();

                // save
                SaveDataGridViewToCSV();
            }
        }

        private void correctSongToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dgv_downloads.SelectedRows.Count == 0) return;

            int rowIndex = dgv_downloads.CurrentCell?.RowIndex ?? -1;

            // get the selected band name
            string songname = dgv_downloads.Rows[rowIndex].Cells["Song"].Value.ToString();

            // correct the band name
            string userInput = Interaction.InputBox("If the song name is incorrect, this is your chance to update it:", "YTAD", songname);

            // if null then ignore
            if (userInput != null && userInput.Length > 1)
            {
                // update song name
                dgv_downloads.Rows[rowIndex].Cells["Song"].Value = userInput;

                // refresh table
                dgv_downloads.Refresh();

                // save
                SaveDataGridViewToCSV();
            }
        }

        private void removeSongToolMenuItem1_Click(object sender, EventArgs e)
        {
            if (dgv_downloads.SelectedRows.Count == 0) return;

            int rowIndex = dgv_downloads.CurrentCell?.RowIndex ?? -1;

            // remove the selected row
            dgv_downloads.Rows.RemoveAt(rowIndex);

            // refresh table
            dgv_downloads.Refresh();

            // save
            SaveDataGridViewToCSV();
        }
    }
}
