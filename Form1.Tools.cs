namespace YTPD
{
    // The programs the downloads need: yt-dlp.exe next to the app, and a JavaScript runtime for yt-dlp.
    public partial class Form1
    {
        // always the one next to the app, whatever folder the app was started from
        private static string YtDlpPath => Path.Combine(Application.StartupPath, "yt-dlp.exe");

        private static string BundledDeno => Path.Combine(Application.StartupPath, "deno.exe");

        // for tests: YTAD_JS_RUNTIME=none behaves like a computer without Deno and Node.js
        private static bool JsRuntimeOff => string.Equals(Environment.GetEnvironmentVariable("YTAD_JS_RUNTIME"), "none", StringComparison.OrdinalIgnoreCase);

        // YouTube hands out many formats only after a JavaScript challenge, and all of them for signed-in accounts.
        // yt-dlp solves it with Deno, which it finds by itself when installed, or with a runtime that has to be named.
        // The arguments end with a space. Only fixed names and the app's own folder, never text from outside.
        private static string JsRuntimeArgs()
        {
            if (JsRuntimeOff) return "--no-js-runtimes ";
            if (File.Exists(BundledDeno)) return $"--js-runtimes \"deno:{BundledDeno}\" ";
            return "--js-runtimes node "; // yt-dlp prefers an installed Deno; without Node.js this changes nothing
        }

        private static bool HasJsRuntime()
        {
            return !JsRuntimeOff && (File.Exists(BundledDeno) || FindOnPath("deno.exe") != null || FindOnPath("node.exe") != null);
        }

        // installed programs are found the way yt-dlp finds them: in the folders of PATH
        private static string? FindOnPath(string file)
        {
            string folders = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string folder in folders.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                try
                {
                    string path = Path.Combine(folder.Trim('"'), file);
                    if (File.Exists(path)) return path;
                }
                catch (ArgumentException)
                {
                    // a broken entry in PATH
                }
            }
            return null;
        }

        // What has to be there before anything can be downloaded. Says what is missing and returns false.
        private bool ReadyToDownload()
        {
            string? problem = null;
            if (!File.Exists(YtDlpPath))
            {
                problem = YtDlpMissing;
            }
            else if (string.IsNullOrWhiteSpace(txt_Dir.Text))
            {
                problem = "Choose a download folder first: \"Browse\" next to \"Folder\".";
            }
            else
            {
                try
                {
                    Directory.CreateDirectory(txt_Dir.Text); // the download would create it a moment later anyway
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                {
                    problem = $"The download folder can't be used:\n{txt_Dir.Text}\n\n{ex.Message}\n\nChoose another one with \"Browse\".";
                }
            }

            if (problem == null) return true;
            MessageBox.Show(this, problem, "YouTube Album Downloader", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        private static string YtDlpMissing => "yt-dlp.exe is missing. It has to be in the folder of the app:\n" + Application.StartupPath
            + "\n\nGet yt-dlp.exe from github.com/yt-dlp/yt-dlp/releases and put it there. A virus scanner may have removed it.";
    }
}
