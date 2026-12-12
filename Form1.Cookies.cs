namespace YTPD
{
    // Signing in for songs that YouTube only gives to signed-in accounts (age-restricted, "confirm you're not a bot").
    // A chosen cookie file is used for every download, as before. Without one, "Use Cookies" lets yt-dlp take the
    // YouTube login of an installed browser, and only for a song that failed without it. The app itself only checks
    // which browser folders exist, it never opens their cookies: yt-dlp does that.
    public partial class Form1
    {
        // yt-dlp's name, the name shown, where yt-dlp looks for it (environment variable + folder).
        // Firefox first: Chrome and Edge usually don't let other programs read their login on Windows.
        private static readonly (string Name, string Title, string Root, string Folder)[] browserCandidates =
        {
            ("firefox", "Firefox", "APPDATA", @"Mozilla\Firefox\Profiles"),
            ("chrome", "Chrome", "LOCALAPPDATA", @"Google\Chrome\User Data"),
            ("edge", "Edge", "LOCALAPPDATA", @"Microsoft\Edge\User Data"),
            ("brave", "Brave", "LOCALAPPDATA", @"BraveSoftware\Brave-Browser\User Data"),
            ("opera", "Opera", "APPDATA", @"Opera Software\Opera Stable"),
            ("vivaldi", "Vivaldi", "LOCALAPPDATA", @"Vivaldi\User Data"),
        };
        private const string DefaultCookieFile = "cookies.txt"; // the setting's default: a file next to the app, never chosen

        private readonly Dictionary<DataGridViewRow, bool> needsSignIn = new(); // failed without a login, the next try uses one (true: age-restricted)
        private readonly Dictionary<string, bool> unusableBrowsers = new(); // their login didn't help (true: read, but not enough; false: not readable)
        private string? workingBrowser; // its login got a song, so it is tried first
        private bool botCheck; // YouTube wants every song signed in: once a login works, don't ask without one first

        private void InitCookies()
        {
            btn_ForgetCookies.Click += (_, _) => ForgetCookieFile();
            Activated += (_, _) => UpdateCookieUi(); // a browser installed or the cookie file deleted in the meantime
            // the user may have signed in meanwhile
            btn_Resume.Click += (_, _) => ForgetBrowserFailures();
            chk_Cookies.CheckedChanged += (_, _) =>
            {
                if (chk_Cookies.Checked) ForgetBrowserFailures();
            };
        }

        // the browsers yt-dlp can take the login from: only checks whether their folder exists
        private static List<(string Name, string Title)> FindBrowsers()
        {
            // for tests: YTAD_COOKIE_BROWSERS=firefox,edge or =none
            string[]? only = Environment.GetEnvironmentVariable("YTAD_COOKIE_BROWSERS")?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var found = new List<(string Name, string Title)>();
            foreach (var browser in browserCandidates)
            {
                if (only != null && !only.Contains(browser.Name, StringComparer.OrdinalIgnoreCase)) continue;

                // the variable, not the system folder: yt-dlp reads the variable too
                string root = Environment.GetEnvironmentVariable(browser.Root) ?? "";
                if (root.Length == 0) continue;
                try
                {
                    bool exists = browser.Name == "firefox" ? FirefoxProfiles().Any(HasFirefoxCookies) : Directory.Exists(Path.Combine(root, browser.Folder));
                    if (exists) found.Add((browser.Name, browser.Title));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // can't look into it, so yt-dlp can't either
                }
            }
            return found;
        }

        // Firefox keeps its profiles in a different place when it comes from the Microsoft Store; yt-dlp looks in both
        private static IEnumerable<string> FirefoxProfiles()
        {
            string roaming = Environment.GetEnvironmentVariable("APPDATA") ?? "";
            string local = Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "";
            var folders = new List<string>();
            if (roaming.Length > 0) folders.Add(Path.Combine(roaming, @"Mozilla\Firefox\Profiles"));
            string packages = Path.Combine(local, "Packages");
            if (local.Length > 0 && Directory.Exists(packages))
                folders.AddRange(Directory.EnumerateDirectories(packages, "Mozilla.Firefox_*").Select(p => Path.Combine(p, @"LocalCache\Roaming\Mozilla\Firefox\Profiles")));
            return folders.Where(Directory.Exists);
        }

        private static bool HasFirefoxCookies(string profiles) => Directory.EnumerateDirectories(profiles).Any(profile => File.Exists(Path.Combine(profile, "cookies.sqlite")));

        private static string BrowserTitle(string name) => browserCandidates.FirstOrDefault(b => b.Name == name).Title ?? name;

        // the chosen cookie file with its full path, null if there is none or it is gone
        private static string? CookieFile()
        {
            string file = Properties.Settings.Default.CookieFile ?? "";
            if (file.Length == 0) return null;

            // older versions saved only the file name: look for it next to the app
            if (!Path.IsPathRooted(file)) file = Path.Combine(Application.StartupPath, file);
            return File.Exists(file) ? file : null;
        }

        // A cookie file was chosen, but it is gone (moved, USB drive unplugged ...). The browser login is NOT used
        // instead: the user agreed to the account in that file, not to the one in the browser. "×" forgets the file.
        private static bool CookieFileMissing()
        {
            string chosen = Properties.Settings.Default.CookieFile ?? "";
            return chosen.Length > 0 && !chosen.Equals(DefaultCookieFile, StringComparison.OrdinalIgnoreCase) && CookieFile() == null;
        }

        // the next browser to take the login from, null if none is left
        private string? NextBrowser()
        {
            if (workingBrowser != null && !unusableBrowsers.ContainsKey(workingBrowser)) return workingBrowser;
            return FindBrowsers().Select(b => b.Name).FirstOrDefault(name => !unusableBrowsers.ContainsKey(name));
        }

        // the cookie arguments for yt-dlp (empty or ending with a space); browser = whose login is used
        private string CookieArgs(DataGridViewRow row, out string? browser)
        {
            browser = null;
            if (!chk_Cookies.Checked) return "";

            // never together with --cookies-from-browser: yt-dlp would write all cookies of the browser into the file
            string? file = CookieFile();
            if (file != null) return $"--cookies \"{file}\" ";
            if (CookieFileMissing()) return "";

            // the first try is without a login: most songs don't need one, and YouTube may block accounts that download a lot
            if (!needsSignIn.ContainsKey(row) && !(botCheck && workingBrowser != null)) return "";
            browser = NextBrowser();
            return browser == null ? "" : $"--cookies-from-browser {browser} "; // a name from our own list, never text from outside
        }

        // why downloading with "Use Cookies" can't start, null if it can
        private string? CookieProblem()
        {
            if (!chk_Cookies.Checked || CookieFile() != null) return null;
            const string text = "Cookie file does not exist! Please select a valid cookie file or uncheck 'Use Cookies'.";
            var browsers = FindBrowsers();
            if (CookieFileMissing())
                return browsers.Count > 0
                    ? $"{text}\n\nTo use the YouTube login of your browser ({string.Join(", ", browsers.Select(b => b.Title))}) instead, click \"×\" next to the cookie file."
                    : text;
            return browsers.Count == 0 ? text : null;
        }

        // A song failed without a cookie file. If YouTube wants a signed-in account, or the login of the browser
        // couldn't be read, the song is queued again with the next browser. Returns false if it was about something else.
        // Only yt-dlp's error output counts: the normal output also contains the song's title, which is text from YouTube.
        private bool HandleSignIn(DataGridViewRow row, string? browser, string output, string errors)
        {
            bool signIn = errors.Contains("Sign in to confirm"); // "... your age" or "... you're not a bot"
            bool queued = needsSignIn.TryGetValue(row, out bool queuedForAge);
            bool age = errors.Contains("confirm your age") || queuedForAge;
            if (signIn && !age) botCheck = true;
            bool tryNext;

            if (browser == null)
            {
                if (!signIn) return false;
                tryNext = true;
            }
            else
            {
                // yt-dlp stops before asking YouTube if it can't read the browser's cookies
                bool readFailed = !(output + errors).Contains("[youtube");
                // behind the bot check, a login that doesn't get the song isn't enough, whatever the error says
                bool loginFailed = signIn || (queued && !queuedForAge);
                if (!loginFailed && !readFailed) return false; // something else went wrong, the login may be fine

                // a login that already got songs is fine, it just isn't enough for this one (e.g. age not confirmed)
                tryNext = readFailed || browser != workingBrowser;
                if (tryNext) unusableBrowsers[browser] = !readFailed;
            }

            if (tryNext && chk_Cookies.Checked && NextBrowser() != null)
            {
                needsSignIn[row] = age;
                row.Cells["DL"].Value = "0"; // queued again, the next round takes it with the login
                return true;
            }

            needsSignIn.Remove(row);
            if (age)
            {
                // only this song: go on with the others and name it at the end
                ageRestricted.Add(row);
                failures[row] = AgeRestricted;
                return true;
            }

            // "confirm you're not a bot" hits every song, so stop instead of trying them all
            row.Cells["DL"].Value = "0";
            PauseSystem();
            MessageBox.Show(this, "YouTube wants a signed-in account to confirm that you're not a bot. Downloads are paused.\n\n" + SignInHint(), "YouTube Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return true;
        }

        // what the user can do about songs that need a signed-in account
        private string SignInHint()
        {
            var browsers = FindBrowsers();
            string names = string.Join(", ", browsers.Select(b => b.Title));
            if (CookieFileMissing())
                return browsers.Count > 0
                    ? $"Your cookie file is gone: choose it again, or click \"×\" next to it to use the YouTube login of your browser ({names})."
                    : "Your cookie file is gone: choose it again.";
            if (!chk_Cookies.Checked && CookieFile() != null)
                return "Tick \"Use Cookies\" to use your cookie file.";
            if (browsers.Count == 0)
                return "Choose a cookie file of a signed-in YouTube account and tick \"Use Cookies\" (see \"?\" next to it).";
            if (!chk_Cookies.Checked)
                return $"Tick \"Use Cookies\" to use the YouTube login of your browser ({names}).";

            string BrowserList(bool readable) => string.Join(", ", unusableBrowsers.Where(u => u.Value == readable).Select(u => BrowserTitle(u.Key)));
            var reasons = new List<string>();
            if (BrowserList(true).Length > 0) reasons.Add($"{BrowserList(true)}: not signed in to YouTube, or the account hasn't confirmed its age");
            if (BrowserList(false).Length > 0) reasons.Add($"{BrowserList(false)}: its login can't be read (on Windows, Chrome and Edge don't allow it)");
            if (reasons.Count == 0 && workingBrowser != null) reasons.Add($"{BrowserTitle(workingBrowser)}: the login got other songs, but isn't enough for this one");
            if (reasons.Count == 0) return "\"Use Cookies\" is on now, so trying them again may help."; // ticked while the list was running

            return "No browser login worked:\n" + string.Join("\n", reasons)
                + "\n\nSign in to YouTube in Firefox (if you just did: close Firefox once) or choose a cookie file, then try again.";
        }

        // failed logins are tried again: the user may have signed in meanwhile
        private void ForgetBrowserFailures()
        {
            unusableBrowsers.Clear();
        }

        // a run is over: the next one starts without a login again
        private void ResetSignIn()
        {
            needsSignIn.Clear();
            ForgetBrowserFailures();
            botCheck = false;
        }

        // the cookie row shows the chosen file, otherwise which browser logins "Use Cookies" would take
        private void UpdateCookieUi()
        {
            string? file = CookieFile();
            bool missing = CookieFileMissing();
            var browsers = FindBrowsers();
            string names = string.Join(", ", browsers.Select(b => b.Title));

            string hint;
            if (missing)
                hint = browsers.Count > 0 ? $"Cookie file not found (\"×\" = browser login: {names})" : "Cookie file not found";
            else
                hint = browsers.Count > 0 ? $"Browser login: {names} (found automatically)" : "No cookie file selected";

            txt_Cookies.Text = file ?? "";
            txt_Cookies.PlaceholderText = hint;
            txt_Cookies.AccessibleName = file != null ? "Cookie file" : "Cookies: " + hint; // screen readers don't see the hint

            // the field takes the room of the hidden button
            btn_ForgetCookies.Visible = file != null || missing;
            int gap = button1.Left - btn_ForgetCookies.Right;
            txt_Cookies.Width = (btn_ForgetCookies.Visible ? btn_ForgetCookies.Left : button1.Left) - gap - txt_Cookies.Left;
        }

        private void ForgetCookieFile()
        {
            Properties.Settings.Default.CookieFile = "";
            Properties.Settings.Default.Save();
            UpdateCookieUi();
            button1.Focus(); // the focused button is gone
        }
    }
}
