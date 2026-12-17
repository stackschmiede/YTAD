using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YTPD
{
    internal enum LinkKind { Artist, Song, List }

    // Url: what is read (the artist page, or the link given to yt-dlp). VideoId: the song of a song link,
    // or the song to tick first when a playlist was opened from one of its songs.
    internal sealed record PastedLink(LinkKind Kind, string Url, string VideoId);

    // a song as YouTube Music shows it next to the player; AlbumId = "MPREb_..." or "" (no album known)
    internal sealed record SongInfo(string Title, string Artist, string AlbumId, string Duration);

    // What a pasted link stands for (artist, song or list of songs), and the album of a single song.
    // Links that go to yt-dlp or to YouTube are put together from checked IDs only, never from other parts of a link.
    internal static class MusicLinks
    {
        // \z, not $: $ also matches before a newline at the end
        private static readonly Regex VideoIdPattern = new(@"^[A-Za-z0-9_-]{11}\z");
        private static readonly Regex IdPattern = new(@"^[A-Za-z0-9_-]+\z");
        private static readonly Regex AlbumIdPattern = new(@"^MPREb_[A-Za-z0-9_-]+\z");
        private static readonly Regex ChannelPattern = new(@"^/channel/(UC[A-Za-z0-9_-]+)");

        // the web player of YouTube Music; an old version keeps working for a long time
        private const string ClientVersion = "1.20261201.01.00";
        private const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:109.0) Gecko/20100101 Firefox/119.0";

        // for tests: YTAD_SONG_LOOKUP=none behaves as if YouTube Music didn't name the album of a song
        private static bool LookupOff => string.Equals(Environment.GetEnvironmentVariable("YTAD_SONG_LOOKUP"), "none", StringComparison.OrdinalIgnoreCase);

        public static bool IsVideoId(string id) => VideoIdPattern.IsMatch(id);

        public static bool IsYouTube(Uri uri)
        {
            string host = uri.Host.ToLowerInvariant();
            return host == "youtube.com" || host.EndsWith(".youtube.com", StringComparison.Ordinal) || host == "youtu.be";
        }

        // text = the link as it was pasted (checked by the caller: an absolute http(s) link without quotes)
        public static PastedLink Read(Uri uri, string text)
        {
            bool youTube = IsYouTube(uri);

            // the artist page is read at music.youtube.com, whose page the parser knows; test pages on this computer as they are
            var channel = ChannelPattern.Match(uri.AbsolutePath);
            if (youTube && channel.Success) return new(LinkKind.Artist, "https://music.youtube.com/channel/" + channel.Groups[1].Value, "");
            if (uri.IsLoopback && uri.AbsolutePath.StartsWith("/channel/", StringComparison.Ordinal)) return new(LinkKind.Artist, text, "");

            string video = youTube ? VideoOf(uri) : "";
            if (video.Length > 0)
            {
                string list = Query(uri, "list");
                // a song in an album or a playlist: the whole list, this song ticked. A mix ("RD...") is endless: the song alone.
                if (IdPattern.IsMatch(list) && !list.StartsWith("RD", StringComparison.Ordinal))
                    return new(LinkKind.List, "https://music.youtube.com/playlist?list=" + list, video);
                return new(LinkKind.Song, "https://music.youtube.com/watch?v=" + video, video);
            }

            return new(LinkKind.List, text, ""); // album, playlist or anything else: yt-dlp decides, as before
        }

        private static string VideoOf(Uri uri)
        {
            string[] parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            string id = uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase) ? parts.FirstOrDefault() ?? ""
                : parts.Length == 1 && parts[0] == "watch" ? Query(uri, "v")
                : parts.Length == 2 && parts[0] is "shorts" or "live" or "embed" ? parts[1]
                : "";
            return IsVideoId(id) ? id : "";
        }

        private static string Query(Uri uri, string name)
        {
            var match = Regex.Match(uri.Query, @"[?&]" + name + @"=([^&#]*)");
            return match.Success ? Uri.UnescapeDataString(match.Groups[1].Value) : "";
        }

        // one request to YouTube Music, the way its own page asks, without a login or cookies of the user; null if there is
        // no usable answer (no connection, or YouTube changed something)
        public static async Task<JObject?> AskAsync(string what, JObject body, CancellationToken cancel = default)
        {
            body["context"] = new JObject { ["client"] = new JObject { ["clientName"] = "WEB_REMIX", ["clientVersion"] = ClientVersion, ["hl"] = "en", ["gl"] = "US" } };
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                client.DefaultRequestHeaders.Add("User-Agent", UserAgent);
                client.DefaultRequestHeaders.Add("Cookie", "SOCS=CAI"); // no cookie consent page in the EU, as for the artist page
                using var content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
                using var response = await client.PostAsync($"https://music.youtube.com/youtubei/v1/{what}?prettyPrint=false", content, cancel);
                if (!response.IsSuccessStatusCode) return null;
                return JObject.Parse(await response.Content.ReadAsStringAsync(cancel));
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
            {
                return null;
            }
        }

        // what YouTube Music shows next to the player for this song; null if it can't be asked or doesn't know the song.
        // Only the song's ID is sent, without a login or cookies of the user.
        public static async Task<SongInfo?> FindSongAsync(string videoId)
        {
            if (LookupOff || !IsVideoId(videoId)) return null;
            var json = await AskAsync("next", new JObject { ["videoId"] = videoId });
            if (json == null) return null; // the caller has another way
            try
            {
                var item = json.SelectTokens("$..playlistPanelVideoRenderer").FirstOrDefault(t => (string?)t["videoId"] == videoId);
                string title = (string?)item?["title"]?["runs"]?[0]?["text"] ?? "";
                if (item == null || title.Trim().Length == 0) return null;

                // "Artist • Album • 2014": the artist is everything before the first dot, the album has its own page
                var runs = item["longBylineText"]?["runs"]?.ToList() ?? new List<JToken>();
                string artist = string.Concat(runs.Select(run => (string?)run["text"] ?? "").TakeWhile(text => text.Trim() != "•")).Trim();
                string album = runs.Select(run => (string?)run["navigationEndpoint"]?["browseEndpoint"]?["browseId"] ?? "").FirstOrDefault(AlbumIdPattern.IsMatch) ?? "";
                string duration = (string?)item["lengthText"]?["runs"]?[0]?["text"] ?? "Unknown";
                return new SongInfo(title.Trim(), artist, album, duration);
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException)
            {
                return null; // YouTube changed its answer
            }
        }

        public static string AlbumLink(string albumId) => AlbumIdPattern.IsMatch(albumId) ? "https://music.youtube.com/browse/" + albumId : "";
    }
}
