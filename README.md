# YouTube Album Downloader (YTAD)

> **This is a fork of [rkrehn/YTAD](https://github.com/rkrehn/YTAD)** with fixes and additions that are not part of the original yet. Most of them are also offered to the original project as [pull requests](https://github.com/rkrehn/YTAD/pulls).
>
> **Download:** [newest release of this fork](https://github.com/stackschmiede/YTAD/releases/latest), a ZIP with the app, yt-dlp and Deno. Unzip it into a folder of its own where you can write (not into "Program Files") and start `YTPD.exe`. You need Windows 10 or 11 (64-bit) and [ffmpeg](https://ffmpeg.org/) in the PATH. Windows SmartScreen may warn because the app is not signed: click "More info", then "Run anyway".
>
> The download links further below lead to the original version, which does not contain the changes listed here. The newest state between releases: open [Actions → Build](https://github.com/stackschmiede/YTAD/actions/workflows/build.yml?query=branch%3Amain), click the newest run and download "YTAD" under "Artifacts" (you need to be logged in to GitHub, and the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) must be installed). Or build the app yourself: on Windows with the .NET 10 SDK installed, `dotnet build YTPD.csproj -c Release` is enough. Visual Studio is not needed.

### What's different in this fork

* A failed song no longer stops the list. The other songs are downloaded first, then the failed ones are tried again (at most twice, with a pause in between)
* A message at the end tells you that everything is finished, or which songs failed
* The window can be resized and maximized
* The download progress is read correctly on Windows with a decimal comma. Before, it could crash the app or show wrong numbers
* yt-dlp is no longer updated while a download is running, which could break that download
* "DL %" only shows 100 when the song is also converted to MP3
* The first error is no longer missing in `error.log`, and the log no longer fills up with the same message every second
* In the "+ Artist" window, an album that you uncheck and check again is no longer skipped, and "Process" with no album selected no longer crashes
* An age-restricted song no longer pauses the whole list when you don't use cookies. It is marked as failed, the other songs go on, and the message at the end tells you that it needs the cookies of a signed-in account
* "+ Artist" also works in the EU and in countries where YouTube is not in English. Before, YouTube answered with its cookie consent page or in the local language, and the list stayed empty or showed only the albums of the top songs
* The cookie file can be in any folder and have spaces in its name. Before, it was only found next to the app, and a name with a space broke the download
* No cookie file needed: with "Use Cookies" ticked and no cookie file chosen, the app finds your browsers by itself and lets yt-dlp take your YouTube login (`--cookies-from-browser`), but only for a song that YouTube refuses without one (age-restricted, "confirm you're not a bot"). The app itself never opens your browser's data. Firefox works best: on Windows, Chrome and Edge don't let other programs read their login, so with them you still need a cookie file. If "Use Cookies" is off, the message at the end offers this for the age-restricted songs. A chosen cookie file is used for every song as before, and the "×" next to it forgets it. YouTube may block accounts that download a lot, so a second account is a good idea
* A new look that follows the light or dark mode of Windows (and high contrast). The list shows a progress bar and a status for every song: Queued, Downloading, Converting, Tagging, Done or Failed. All buttons can be reached with the keyboard and show where the focus is
* "Clear finished" removes the finished songs from the list in one click. Open and failed songs stay, and the files stay in your download folder ("Clear Data" in the right-click menu still empties the whole list)
* A finished song whose file you deleted, moved or renamed disappears from the list right away. If the download folder itself is missing, for example because the USB drive is unplugged, the list stays as it is
* Songs that need your YouTube login work again: for signed-in downloads YouTube now wants a JavaScript challenge solved, and yt-dlp needs [Deno](https://deno.com/) or Node.js for that. The release ZIP contains Deno. Without it (when you build the app yourself), yt-dlp finds an installed Deno by itself, the app passes an installed Node.js on to it, and it tells you if neither is there
* "Start" (after a pause: "Resume") also takes the failed songs again when no other song is waiting. Before, it did nothing in that case, and you had to find "Restart Broken Downloads" in the right-click menu
* The app tells you what went wrong. The message at the end names the reason for every failed song (not available on YouTube, refused by YouTube, no connection ...), and a click on a failed song shows it in the status bar. If something would make song after song fail (ffmpeg or yt-dlp.exe missing, no internet connection, three songs in a row failing the same way), the list pauses with a message that says what to do
* A song that is not available on YouTube no longer pauses the whole list. It is named in the message at the end
* "+ Album" and "+ Artist" say why nothing was added (no link, a link without songs, no connection) instead of doing nothing, and "+ Album" shows that it is working
* While "+ Album" or "+ Artist" adds songs, a thin bar under the link shows that it is working. "+ Artist" reads the albums one after the other ("Reading album 2 of 5..."), so their songs come in album by album, and the message at the end comes when all of them are in the list. Before, the songs popped up in any order after the message
* The button says "Start" when nothing was started yet, and "Resume" only after the downloads were paused
* Runs on .NET 10 instead of .NET 8, which gets no more security updates since November 2026. The release ZIP already contains it

## About

The software seamlessly downloads full albums from any YouTube Music playlist in the highest available MP3 format.

Simply copy and paste the artist link or the album link from YouTube Music into YTAD. With one click, it finds the best audio sources from the related YouTube video and stitches together the full album. It's perfect for use with [Plex Music](https://www.plex.tv/plexamp/). 

### Features

* Supports artist discographies
* Supports single albums
* MP3 Downloading
* IDV3 tagging

### Screenshot

![Screenshot](2025-09-16_11-13.png)

## Tutorial

View a video tutorial here: [https://krehnsolutions.com/ytadtutorial.php](https://krehnsolutions.com/ytadtutorial.php)

### Downloading an artist's discography

1. Open a browser and go to [https://music.youtube.com](https://music.youtube.com)
2. Find an artist and click on their artist page
3. Copy the URL
4. Paste the URL in YouTube Album Downloader at the top
5. Click "+ Artist"

### Downloading a single album

1. Open a browser and go to [https://music.youtube.com](https://music.youtube.com)
2. Find the album you want to download
3. Copy the URL
4. Paste the URL in YouTube Album Downloader at the top
5. Click "+ Album"

Press "Start" to begin downloading music. Subdirectories will include one subdirectory for each artist, a subdirectory for each album, and finally, the mp3s will be listed by track number and song name. Tags will be automatically applied based on the artist, album, song, and song number pulled.For example: "C:\Downloads\Lord Krehn\A Haunting at Dawn\3 - The Wretching Hour.mp3"

## Prerequisites

1. Must have [ffmpeg](https://ffmpeg.org/). The exe file should be in C:\Windows\System32 or defined in [System PATH](https://www.computerhope.com/issues/ch000549.htm)
2. Must have Windows 7 or later
3. [Download this file](https://github.com/rkrehn/YTAD/releases)
4. Must have an empty folder dedicated for only music

## Legal Disclaimer

All music files downloaded through this software must be legally owned and purchased by the user. By downloading music via this software, you represent that you have purchased and fully own the rights to any downloaded content or an active subscription to YouTube Music. Downloading or distributing pirated or illegal music copies is strictly prohibited. I claim no ownership rights to any downloaded music files - all such rights remain with the content owner. I accept no liability for the illegal use of any files downloaded through this software. Please contact me if you have any questions about the legal use of downloaded music.

## Download

[Download This File](https://github.com/rkrehn/YTAD/releases) | [Donate](https://www.paypal.com/donate/?hosted_button_id=E67KQM3NRZE6W)
