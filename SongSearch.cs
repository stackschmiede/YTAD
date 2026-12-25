using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace YTPD
{
    // a song or a video as YouTube Music lists it; for a video Artist is the user who uploaded it
    internal sealed record FoundSong(string VideoId, string Title, string Artist, string Album, int Length, bool Explicit, bool Video)
    {
        public string Url => "https://music.youtube.com/watch?v=" + VideoId;
    }

    // Exact: safe enough to be ticked. Check: the user has to decide, Reason says why. Link: the link of the list or of the user.
    internal enum MatchKind { None, Check, Exact, Link }

    internal sealed record SongMatch(MatchKind Kind, FoundSong? Song, string Reason);

    // Looks for a wanted song (SongList.cs) on YouTube Music: the same title, artist and length, better from the same album.
    // The length alone means little and the title alone even less, so only a song that has all three is Exact. With one more
    // artist it is another recording most of the time ("Demo (Letzter Tag)" of 2002 and the one with LEA), unless the album is the same.
    internal static class SongSearch
    {
        private const int Close = 3;  // seconds: the same recording
        private const int Far = 10;   // seconds: more than that isn't even shown

        // the filters "Songs" and "Videos" of the search page
        private const string OnlySongs = "EgWKAQIIAWoKEAkQBRAKEAMQBA==", OnlyVideos = "EgWKAQIQAWoKEAkQBRAKEAMQBA==";

        // null: YouTube Music couldn't be asked. known = what was found the last time: the results differ from request to request,
        // so it competes with those of today (and loses if one of them fits as well)
        public static async Task<SongMatch?> FindAsync(WantedSong wanted, FoundSong? known, CancellationToken cancel)
        {
            var found = new List<FoundSong>();
            SongMatch BestNow() => Best(wanted, known == null ? found : [.. found, known]);
            string query = wanted.Artist + " " + wanted.Title;
            if (!await Ask(query, OnlySongs, found, cancel)) return null;
            SongMatch best = BestNow();
            if (best.Kind == MatchKind.Exact && (wanted.Album.Length == 0 || SameAlbum(wanted.Album, best.Song!.Album))) return best;

            if (wanted.Album.Length > 0)
            {
                if (!await Ask(query + " " + wanted.Album, OnlySongs, found, cancel)) return null;
                best = BestNow();
            }
            if (best.Kind == MatchKind.Exact) return best;

            if (!await Ask(query, OnlyVideos, found, cancel)) return null;
            best = BestNow();
            if (wanted.Album.Length == 0 || wanted.Length == 0 || best.Song != null && Math.Abs(best.Song.Length - wanted.Length) <= Close) return best;

            // the results differ from request to request: other words may bring up one with the right length
            if (!await Ask(query + " " + wanted.Album, OnlyVideos, found, cancel)) return null;
            return BestNow();
        }

        // what was found the last time, from the result of the list; null if there is nothing or if it couldn't be downloaded
        public static FoundSong? Known(ListResult.Entry? before)
        {
            if (before?.Found is not JObject found || before.Status == ListResult.Failed || !Uri.TryCreate(before.Link, UriKind.Absolute, out Uri? uri)) return null;
            string id = MusicLinks.Read(uri, before.Link).VideoId;
            if (id.Length == 0) return null;
            string Text(string name) => SongList.Text(found, name, 200);
            bool Is(string name) => found[name] is JValue { Value: true };
            int length = int.TryParse(Text("length"), NumberStyles.None, CultureInfo.InvariantCulture, out int seconds) ? seconds : 0;
            return new FoundSong(id, Text("title"), Text("artist"), Text("album"), length, Is("explicit"), Is("video"));
        }

        // without asking YouTube Music: what was found the last time, if it fits this song
        public static SongMatch? FromKnown(WantedSong wanted, FoundSong? known)
        {
            return known != null && Best(wanted, [known]) is { Song: not null } match ? match : null;
        }

        // a link that came with the list or was pasted for the song; null if it isn't the link of a song on YouTube
        public static async Task<SongMatch?> FromLinkAsync(string link)
        {
            if (!Uri.TryCreate(link.Trim(), UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)) return null;
            string id = MusicLinks.Read(uri, link).VideoId;
            if (id.Length == 0) return null;
            SongInfo? info = await MusicLinks.FindSongAsync(id);
            return new SongMatch(MatchKind.Link, new FoundSong(id, info?.Title ?? "", info?.Artist ?? "", "", SongList.Seconds(info?.Duration ?? ""), false, false), "");
        }

        private static async Task<bool> Ask(string query, string filter, List<FoundSong> found, CancellationToken cancel)
        {
            JObject? json = await MusicLinks.AskAsync("search", new JObject { ["query"] = query, ["params"] = filter }, cancel);
            if (json == null) return false;
            foreach (JToken item in json.SelectTokens("$..musicResponsiveListItemRenderer"))
            {
                string id = (item["playlistItemData"] as JObject)?["videoId"]?.ToString() ?? "";
                if (!MusicLinks.IsVideoId(id) || found.Any(song => song.VideoId == id)) continue;
                // "Title" and "Artist • Album • 4:12", for videos "User • 12K views • 4:12"
                string title = Column(item, 0);
                string[] parts = Column(item, 1).Split('•', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                int length = parts.Length > 0 ? SongList.Seconds(parts[^1]) : 0;
                if (title.Length == 0 || length == 0) continue;
                bool video = filter == OnlyVideos;
                bool isExplicit = item["badges"]?.ToString().Contains("MUSIC_EXPLICIT_BADGE") == true;
                found.Add(new FoundSong(id, title, parts.Length > 1 ? parts[0] : "", !video && parts.Length > 2 ? parts[1] : "", length, isExplicit, video));
            }
            return true;
        }

        private static string Column(JToken item, int index)
        {
            var runs = (item["flexColumns"] as JArray)?.ElementAtOrDefault(index)?["musicResponsiveListItemFlexColumnRenderer"]?["text"]?["runs"] as JArray;
            return runs == null ? "" : SongList.Clean(string.Concat(runs.Select(run => run["text"]?.ToString())));
        }

        // how well a title fits; the order is the order of preference
        private enum TitleFit { Same, Version, Similar, Part, No }

        private static SongMatch Best(WantedSong wanted, List<FoundSong> found)
        {
            var names = Names(wanted.Artist);
            var fitting = found
                .Select(song => (Song: song, Title: Fit(wanted.Title, song), Off: wanted.Length == 0 ? 0 : Math.Abs(song.Length - wanted.Length)))
                .Where(hit => hit.Title != TitleFit.No && hit.Off <= Far && !IsOtherKind(wanted, hit.Song) && (names.Count == 0 || HasArtist(names, hit.Song)))
                .ToList();

            var exact = fitting.Where(hit => !hit.Song.Video && hit.Title == TitleFit.Same && hit.Off <= Close && wanted.Length > 0 && names.Count > 0
                    && (SameAlbum(wanted.Album, hit.Song.Album) || !HasOthers(wanted, hit.Song)))
                .OrderByDescending(hit => SameAlbum(wanted.Album, hit.Song.Album))
                .ThenByDescending(hit => hit.Song.Explicit) // a clean version has the same title and length
                .ThenBy(hit => hit.Off).ToList();
            if (exact.Count > 0) return new SongMatch(MatchKind.Exact, exact[0].Song, "");

            var check = fitting.Where(hit => wanted.Length > 0 || !hit.Song.Video)
                .OrderBy(hit => hit.Off > Close).ThenBy(hit => hit.Song.Video).ThenBy(hit => hit.Title)
                .ThenByDescending(hit => SameAlbum(wanted.Album, hit.Song.Album)).ThenBy(hit => hit.Off).ToList();
            if (check.Count == 0) return new SongMatch(MatchKind.None, null, "nothing with this title, artist and length");

            var best = check[0];
            string reason = best.Song.Video ? "video" : best.Title == TitleFit.Version ? "version" : best.Title == TitleFit.Similar ? "title" : "";
            if (best.Off > Close) reason += (reason.Length > 0 ? ", " : "") + "length";
            if (reason.Length == 0) reason = wanted.Length == 0 ? "no length" : "artist"; // no length in the list; "Various Artists" there, or one more artist here
            return new SongMatch(MatchKind.Check, best.Song, reason);
        }

        private static readonly Regex Brackets = new(@"[\(\[\{]([^\(\)\[\]\{\}]*)[\)\]\}]");
        private static readonly Regex Guests = new(@"(?<!\w)(feat|ft|featuring)(?!\w).*", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex GuestsInBrackets = new(@"^\s*(feat|ft|featuring|with|prod)(?!\w)", RegexOptions.IgnoreCase);
        private static readonly HashSet<string> SameVersion = new() { "remaster", "remastered", "album", "version", "explicit", "lp", "digital" };

        private static TitleFit Fit(string wanted, FoundSong song)
        {
            if (song.Video)
            {
                // "Artist - Title (whatever)": the title has to be in there word by word
                return Contains(Words(song.Title), Words(Guests.Replace(WithoutGuests(wanted), ""))) ? TitleFit.Part : TitleFit.No;
            }

            string a = WithoutGuests(wanted), b = WithoutGuests(song.Title);
            string wholeA = Joined(Guests.Replace(a, "")), wholeB = Joined(Guests.Replace(b, ""));
            if (wholeA.Length == 0 || wholeB.Length == 0) return TitleFit.No;
            if (wholeA == wholeB) return TitleFit.Same;

            // the same without what is in brackets: then the brackets tell which version it is
            string baseA = Joined(Guests.Replace(Brackets.Replace(a, " "), "")), baseB = Joined(Guests.Replace(Brackets.Replace(b, " "), ""));
            if (baseA.Length > 0 && baseA == baseB) return VersionOf(a).SetEquals(VersionOf(b)) ? TitleFit.Same : TitleFit.Version;

            // other spellings ("Jesus", "Jesuz"), but never another number ("Part 1", "Part 2")
            string numbersA = string.Concat(wholeA.Where(char.IsDigit)), numbersB = string.Concat(wholeB.Where(char.IsDigit));
            int longer = Math.Max(wholeA.Length, wholeB.Length);
            return numbersA == numbersB && longer >= 5 && Fastenshtein.Levenshtein.Distance(wholeA, wholeB) <= longer / 5 ? TitleFit.Similar : TitleFit.No;
        }

        private static string WithoutGuests(string title) => Brackets.Replace(title, match => GuestsInBrackets.IsMatch(match.Groups[1].Value) ? " " : match.Value);

        private static HashSet<string> VersionOf(string title)
        {
            return Brackets.Matches(title).SelectMany(match => Words(match.Groups[1].Value))
                .Where(word => !SameVersion.Contains(word) && !Regex.IsMatch(word, @"^(19|20)\d\d\z")).ToHashSet();
        }

        // recordings that are something else, unless the list asks for them
        private static readonly Regex OtherKinds = new(
            @"(?<!\w)(remix|karaoke|instrumental|cover|slowed|sped|nightcore|acapella|a cappella|reverb|tribute|reaction|mashup)(?!\w)"
            + @"|[\(\[][^\)\]]*(?<!\w)live(?!\w)|(?<!\w)live (at|in|from|on|@)(?!\w)|[-–] *live(?!\w)|(?<!\w)live\s*\z", RegexOptions.IgnoreCase);

        private static bool IsOtherKind(WantedSong wanted, FoundSong song)
        {
            var asked = OtherKinds.Matches(wanted.Title).Select(match => Joined(match.Value)).ToHashSet();
            return OtherKinds.Matches(song.Title).Any(match => !asked.Contains(Joined(match.Value)));
        }

        private static readonly Regex Between = new(@"\s*[,;/&+]\s*|\s+(?:feat\.?|ft\.?|featuring|and|und|with|vs\.?|x)\s+", RegexOptions.IgnoreCase);

        // "Kool Savas & Azad" -> koolsavas, azad. None for "Various Artists": then nobody can tell
        private static List<List<string>> Names(string artist)
        {
            return Joined(artist) is "variousartists" or "various" or "unknownartist" ? new() : Cleaned(Between.Split(artist).Append(artist));
        }

        private static List<List<string>> Cleaned(IEnumerable<string> names)
        {
            return names.Select(Words)
                .Select(words => words.Count > 1 && words[0] == "the" ? words.Skip(1).ToList() : words)
                .Where(words => string.Concat(words).Length > 1).ToList();
        }

        private static readonly Regex GuestNames = new(@"(?:(?<!\w)(?:feat|ft|featuring)(?!\w)|[\(\[]\s*with(?!\w))\.?([^\(\)\[\]]*)", RegexOptions.IgnoreCase);

        // somebody the list doesn't name, neither as artist nor in the title: "Herbert Grönemeyer & LEA", "Demo (feat. LEA)"
        private static bool HasOthers(WantedSong wanted, FoundSong song)
        {
            var named = Names(wanted.Artist).Select(name => string.Concat(name)).ToHashSet();
            List<string> artist = Words(wanted.Artist), title = Words(wanted.Title);
            var guests = GuestNames.Matches(song.Title).SelectMany(match => Between.Split(match.Groups[1].Value));
            return Cleaned(Between.Split(song.Artist).Concat(guests)).Any(name => !named.Contains(string.Concat(name)) && !Contains(artist, name) && !Contains(title, name));
        }

        private static bool HasArtist(List<List<string>> names, FoundSong song)
        {
            var wanted = names.Select(name => string.Concat(name)).ToHashSet();
            if (Names(song.Artist).Any(name => wanted.Contains(string.Concat(name)))) return true;
            if (!song.Video) return false;
            // a video: its user is a fan or "<artist>VEVO", the artist is in the title
            var title = Words(song.Title);
            string user = Joined(song.Artist);
            return names.Any(name => Contains(title, name) || string.Concat(name).Length >= 4 && user.Contains(string.Concat(name)));
        }

        private static bool SameAlbum(string a, string b)
        {
            string first = Joined(Brackets.Replace(a, " ")), second = Joined(Brackets.Replace(b, " "));
            if (first.Length == 0 || second.Length == 0) return false;
            // "In the Nude" is "Luke In the Nude" there
            return first == second || Math.Min(first.Length, second.Length) >= 6 && (first.Contains(second) || second.Contains(first));
        }

        private static bool Contains(List<string> words, List<string> part)
        {
            for (int i = 0; part.Count > 0 && i + part.Count <= words.Count; i++)
                if (words.Skip(i).Take(part.Count).SequenceEqual(part)) return true;
            return false;
        }

        // the ways titles are written: "Baby U Got" is "Baby You Got"
        private static readonly Dictionary<string, string> Spellings = new()
        {
            ["u"] = "you", ["ur"] = "your", ["r"] = "are", ["n"] = "and", ["2"] = "to", ["4"] = "for", ["da"] = "the", ["tha"] = "the", ["dat"] = "that",
            ["wit"] = "with", ["lil"] = "little", ["luv"] = "love", ["nite"] = "night", ["thru"] = "through"
        };

        private static string Joined(string text) => string.Concat(Words(text));

        // small letters without accents, punctuation and apostrophes
        private static List<string> Words(string text)
        {
            var plain = new StringBuilder();
            foreach (char c in text.Replace('´', '\'').Replace("ß", "ss").Normalize(NormalizationForm.FormKD))
            {
                if (c is '\'' or '’' or '‘' or '`' || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (c == '&') plain.Append(" and ");
                else plain.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
            }
            return plain.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(word => Spellings.GetValueOrDefault(word, word))
                .Select(word => word.Length > 4 && word.EndsWith("ing", StringComparison.Ordinal) ? word[..^1] : word) // "Runnin'" is "Running"
                .ToList();
        }
    }
}
