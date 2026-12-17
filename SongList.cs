using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YTPD
{
    // A song somebody wants, as the list names it. Track 0, Length 0 (seconds) and Album or Link "" = not given.
    internal sealed record WantedSong(string Id, string Artist, string Title, string Album, int Track, int Length, string Link);

    // A list of wanted songs, made by another program: a .json file with "format": "ytad-songs". The songs are looked for on
    // YouTube Music (SongSearch.cs), and a second file next to the list tells what became of each of them (ListResult).
    // The file comes from outside: its texts only become names in the list, a search or a checked YouTube link.
    internal sealed class SongList
    {
        private const long MaxBytes = 5 * 1024 * 1024;
        private const int MaxSongs = 2000;
        private const int MaxName = 200;      // the names become folders and files
        private const int MaxOther = 1000;    // ID and link
        private const int MaxProblems = 5;    // that many are named in the message

        public required string FilePath { get; init; }
        public required string Name { get; init; }
        public required List<WantedSong> Songs { get; init; }

        // the path of a file, pasted (the Explorer copies it in quotes) or dropped; null if the text isn't one
        public static string? PathOf(string text)
        {
            string path = text.Trim().Trim('"');
            return Path.IsPathFullyQualified(path) ? path : null;
        }

        // FormatException: the file isn't such a list, the message says why
        public static SongList Read(string path)
        {
            if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) throw new FormatException("A song list has to be a .json file.");

            JObject root = ReadJson(path);
            string format = Text(root, "format", MaxName);
            if (format == ListResult.Format) throw new FormatException("This file is the result of a list. Take the list itself (without \".result\" in its name).");
            if (format != "ytad-songs") throw new FormatException("The file isn't a song list: \"format\" has to be \"ytad-songs\".");
            if (Text(root, "version", MaxName) != "1") throw new FormatException("This app only knows version 1 of song lists.");
            if (root["songs"] is not JArray entries || entries.Count == 0) throw new FormatException("The list has no songs.");
            if (entries.Count > MaxSongs) throw new FormatException($"The list has {entries.Count} songs, {MaxSongs} are the most the app takes at once.");

            var songs = new List<WantedSong>();
            var problems = new List<string>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (JToken entry in entries)
            {
                int number = songs.Count + problems.Count + 1;
                string problem = "";
                if (entry is not JObject song)
                {
                    problems.Add($"Song {number}: not an object");
                    continue;
                }
                string id = Text(song, "id", MaxOther, clean: false);
                if (id.Length == 0) id = number.ToString(CultureInfo.InvariantCulture);
                string artist = Text(song, "artist", MaxName), title = Text(song, "title", MaxName), album = Text(song, "album", MaxName);
                if (artist.Length == 0) problem = "\"artist\" is missing";
                else if (title.Length == 0) problem = "\"title\" is missing";
                else if (new[] { artist, title, album }.Any(name => name.Length > MaxName)) problem = $"a name is longer than {MaxName} characters";
                else if (!TryLength(song["length"], out int length)) problem = "\"length\" has to be the number of seconds";
                else if (id.Length > MaxOther || id != Whole(id)) problem = $"its \"id\" is longer than {MaxOther} characters or has broken ones"; // it has to come back as it is
                else if (!ids.Add(id)) problem = "its \"id\" is there twice";
                else
                {
                    if (!int.TryParse(Text(song, "track", MaxName), NumberStyles.None, CultureInfo.InvariantCulture, out int track) || track > ushort.MaxValue) track = 0;
                    songs.Add(new WantedSong(id, artist, title, album, track, length, Text(song, "link", MaxOther)));
                    continue;
                }
                problems.Add($"Song {number}: {problem}");
            }
            if (problems.Count > 0)
            {
                string more = problems.Count > MaxProblems ? $"\n... and {problems.Count - MaxProblems} more" : "";
                throw new FormatException("The list has to be corrected first:\n\n" + string.Join("\n", problems.Take(MaxProblems)) + more);
            }

            string name = Text(root, "name", MaxName);
            return new SongList { FilePath = path, Name = name.Length > 0 ? name : Path.GetFileNameWithoutExtension(path), Songs = songs };
        }

        // FormatException: no JSON
        public static JObject ReadJson(string path)
        {
            if (new FileInfo(path).Length > MaxBytes) throw new FormatException("The file is too big for a song list.");
            try
            {
                // without DateParseHandling.None a title like "2012-12-21" would be turned into a date
                using var reader = new JsonTextReader(new StreamReader(path, Encoding.UTF8)) { DateParseHandling = DateParseHandling.None };
                return JObject.Load(reader);
            }
            catch (JsonException ex)
            {
                throw new FormatException("The file can't be read as JSON:\n" + ex.Message);
            }
        }

        // a text or a number; "" if it isn't there. One character more than allowed is kept, so the caller notices.
        // clean: what can't be part of a name (line breaks, broken characters) becomes a space
        public static string Text(JObject from, string name, int max, bool clean = true)
        {
            if (from[name] is not JValue { Value: not null } value || value.Type is not (JTokenType.String or JTokenType.Integer or JTokenType.Float)) return "";
            string text = Convert.ToString(value.Value, CultureInfo.InvariantCulture) ?? "";
            if (clean) text = Clean(text);
            return text.Length > max + 1 ? text[..(max + 1)] : text;
        }

        public static string Clean(string text)
        {
            return new string(Whole(text).Select(c => char.IsControl(c) || c >= '\uFFFE' ? ' ' : c).ToArray()).Trim();
        }

        // half characters (one part of an emoji) would make text functions throw: they become a replacement character
        private static string Whole(string text) => Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text));

        // seconds as a number, or "4:12"; not there = 0
        private static bool TryLength(JToken? token, out int seconds)
        {
            seconds = 0;
            if (token == null || token.Type == JTokenType.Null) return true;
            if (token.Type == JTokenType.String && Seconds((string)token!) is int written and > 0)
            {
                seconds = written;
                return true;
            }
            if (token.Type is not (JTokenType.Integer or JTokenType.Float)) return false;
            if (!double.TryParse(Convert.ToString(((JValue)token).Value, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) return false;
            if (value is not (>= 0 and <= 86400)) return false;
            seconds = (int)Math.Round(value);
            return true;
        }

        // "4:12" or "1:02:33" in seconds, 0 if it is something else
        public static int Seconds(string text)
        {
            string[] parts = text.Trim().Split(':');
            if (parts.Length is not (2 or 3)) return 0;
            int seconds = 0;
            foreach (string part in parts)
            {
                if (part.Length is 0 or > 3 || !int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int value)) return 0;
                seconds = seconds * 60 + value;
            }
            return seconds;
        }

        public static string Minutes(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
    }

    // What became of the songs of a list: "<list>.result.json" next to it, for the program that made the list.
    internal sealed class ListResult
    {
        public const string Format = "ytad-result";
        public const string Done = "done", Waiting = "waiting", Failed = "failed", NotFound = "notFound", Skipped = "skipped";

        internal sealed class Entry
        {
            public required string Id { get; init; }
            public string Status = Waiting;
            public string Match = "";       // exact, checked (ticked by the user) or link (came with the list)
            public string Path = "";        // the whole path of the song, "" if there is none or it isn't in the download folder
            public string Written = "";     // "file" as it was read, for a song elsewhere: only handed on, never looked up
            public string Reason = "";
            public string Link = "";
            public JObject? Found;          // what YouTube calls the song
            public bool Open => Path.Length > 0 && Status is Waiting or Failed; // can still change
        }

        private string written = "";        // what is in the file, so it is only written when something changed

        public required string FilePath { get; init; }
        public required string ListName { get; init; }
        public List<Entry> Entries { get; init; } = new();

        public static string PathFor(string list) => Path.ChangeExtension(list, ".result.json");

        // the result of an earlier time; null if there is none or if the file is something else.
        // folder = the download folder: songs elsewhere keep what was written about them, but are never looked up there
        public static ListResult? Load(string path, string folder)
        {
            try
            {
                if (!File.Exists(path)) return null;
                JObject root = SongList.ReadJson(path);
                if (SongList.Text(root, "format", 50) != Format || root["songs"] is not JArray songs) return null;
                var result = new ListResult { FilePath = path, ListName = SongList.Text(root, "list", 1000) };
                foreach (JObject song in songs.OfType<JObject>())
                {
                    string file = SongList.Text(song, "file", 1000);
                    string full = file.Length == 0 || Path.IsPathRooted(file) ? "" : Path.GetFullPath(Path.Combine(folder, file));
                    result.Entries.Add(new Entry
                    {
                        Id = SongList.Text(song, "id", 1000, clean: false),
                        Status = SongList.Text(song, "status", 20),
                        Match = SongList.Text(song, "match", 20),
                        Path = full.Length > 0 && IsIn(full, folder) ? full : "",
                        Written = file,
                        Reason = SongList.Text(song, "reason", 500),
                        Link = SongList.Text(song, "link", 1000),
                        Found = song["found"] as JObject
                    });
                }
                return result;
            }
            catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }
        }

        private static bool IsIn(string path, string folder) => path.StartsWith(Path.TrimEndingDirectorySeparator(folder) + "\\", StringComparison.OrdinalIgnoreCase);

        // IOException or UnauthorizedAccessException if it can't be written
        public void Save(string folder)
        {
            var songs = new JArray();
            foreach (var entry in Entries)
            {
                var song = new JObject { ["id"] = entry.Id, ["status"] = entry.Status };
                if (entry.Match.Length > 0) song["match"] = entry.Match;
                // in the download folder: without it. Elsewhere (the folder was changed meanwhile): the whole path
                if (entry.Path.Length > 0) song["file"] = IsIn(entry.Path, folder) ? Path.GetRelativePath(folder, entry.Path) : entry.Path;
                else if (entry.Written.Length > 0) song["file"] = entry.Written;
                if (entry.Link.Length > 0) song["link"] = entry.Link;
                if (entry.Reason.Length > 0) song["reason"] = entry.Reason;
                if (entry.Found != null) song["found"] = entry.Found;
                songs.Add(song);
            }
            string text = new JObject { ["format"] = Format, ["version"] = 1, ["list"] = ListName, ["folder"] = folder, ["songs"] = songs }.ToString(Formatting.Indented);
            if (text == written) return;

            // first beside it, then in its place: the other program never sees half a file
            string unfinished = FilePath + ".tmp";
            File.WriteAllBytes(unfinished, Encoding.UTF8.GetBytes(text)); // unlike WriteAllText it never fails because of a broken character
            File.Move(unfinished, FilePath, overwrite: true);
            written = text;
        }
    }
}
