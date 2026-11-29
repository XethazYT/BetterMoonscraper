// See LICENSE in project root for license information.

// Checks that the host's song files (audio, art, song.ini) reach a joiner byte for byte, and that joining again
// only sends the files that changed.

using System;
using System.Collections.Generic;
using System.IO;
using MoonscraperChartEditor.Song;

public static class FileTests
{
    static int s_failures = 0;

    public static int Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "duet-files-" + Guid.NewGuid().ToString("N"));
        string hostFolder = Path.Combine(root, "host", "My Song");
        string elsewhere = Path.Combine(root, "elsewhere");
        Directory.CreateDirectory(hostFolder);
        Directory.CreateDirectory(elsewhere);
        UnityEngine.Application.persistentDataPath = Path.Combine(root, "joiner-data");

        Random random = new Random(1);
        string song = Write(hostFolder, "song.ogg", 300 * 1024 + 17, random);
        Write(hostFolder, "guitar.ogg", 100 * 1024, random);
        Write(hostFolder, "album.png", 10 * 1024, random);
        File.WriteAllText(Path.Combine(hostFolder, "song.ini"), "[song]\nname = My Song\n");
        Write(hostFolder, "silence.wav", 0, random);
        File.WriteAllText(Path.Combine(hostFolder, "notes.chart"), "not shared");
        File.WriteAllText(Path.Combine(hostFolder, "readme.txt"), "not shared");
        string drums = Write(elsewhere, "drums.ogg", 50 * 1024, random);

        List<string> found = DuetFiles.FindSongFiles(hostFolder, new[] { song, drums });
        List<string> names = found.ConvertAll(Path.GetFileName);
        Expect("the song's files are found, wherever its audio is", names.Count == 6 && names.Contains("drums.ogg") && names.Contains("song.ini")
            && names.Contains("album.png") && names.Contains("silence.wav") && !names.Contains("notes.chart") && !names.Contains("readme.txt"));

        TestVideoPick(root, random);

        SessionTests.TestSong hostSong = new SessionTests.TestSong("files-host");
        hostSong.sharedFiles = found;

        DuetSession host = DuetSession.Host(hostSong, "Robert", 0, "pw");
        SessionTests.TestSong joinerSong = Join(host, "files-joiner-1");
        Expect("every file arrives byte for byte", joinerSong.receivedFiles != null && SameFiles(found, joinerSong.receivedFiles));

        // Joining again the next day: nothing to download
        DuetSession second;
        SessionTests.TestSong again = Join(host, "files-joiner-2", out second);
        Expect("joining again reuses the files already here", again.receivedFiles != null && second.songFiles.totalBytes == 0 && SameFiles(found, again.receivedFiles));
        second.Leave();

        // The host swapped the guitar track since then
        Write(hostFolder, "guitar.ogg", 120 * 1024, random);
        DuetSession third;
        SessionTests.TestSong changed = Join(host, "files-joiner-3", out third);
        Expect("only a file that changed is sent again", changed.receivedFiles != null && third.songFiles.totalBytes == 120 * 1024 && SameFiles(found, changed.receivedFiles));

        // The host opens another song mid-session: the joiner gets its chart and its own audio, and an edit made to
        // the old song is turned away instead of landing in the new one
        string otherFolder = Path.Combine(root, "host", "Other Song");
        Directory.CreateDirectory(otherFolder);
        List<string> otherFiles = new List<string> { Write(otherFolder, "song.ogg", 80 * 1024, random) };
        Song other = new Song();
        other.name = "Other Song";
        hostSong.song = other;
        hostSong.sharedFiles = otherFiles;
        ++hostSong.songNumber;
        changed.receivedFiles = null;
        SessionTests.Pump(new List<DuetSession> { host, third }, () => changed.receivedFiles != null);
        Expect("the host opening another song switches everyone to it", changed.song.name == "Other Song" && third.isActive);
        Expect("and its audio comes along", changed.receivedFiles != null && SameFiles(otherFiles, changed.receivedFiles));
        third.Leave();

        host.Leave();

        DuetFileEntry sneaky = DuetFiles.FromJson(new Dictionary<string, object> { { "name", "..\\..\\evil.ogg" }, { "size", 1.0 }, { "sha1", new string('a', 40) } });
        Expect("a file name can't point outside the download folder", sneaky != null && sneaky.name == "evil.ogg");
        Expect("a bad hash is refused", DuetFiles.FromJson(new Dictionary<string, object> { { "name", "a.ogg" }, { "size", 1.0 }, { "sha1", "../x" } }) == null);

        const long GB = 1024L * 1024 * 1024;
        List<DuetFileEntry> huge = new List<DuetFileEntry>
        {
            new DuetFileEntry { name = "song.ogg", size = 3 * GB, sha1 = new string('a', 40) },
            new DuetFileEntry { name = "guitar.ogg", size = 2 * GB, sha1 = new string('b', 40) },
            new DuetFileEntry { name = "album.png", size = GB / 2, sha1 = new string('c', 40) },
        };
        List<string> skipped = new List<string>();
        List<DuetFileEntry> kept = DuetFiles.WithinLimits(huge, DuetFiles.MaxSongBytes, skipped);
        Expect("a song's files can't add up to more than 4 GB", kept.Count == 2 && skipped.Count == 1 && skipped[0] == "guitar.ogg");
        skipped.Clear();
        Expect("nor past what's left of the session's 4 GB", DuetFiles.WithinLimits(huge, GB, skipped).Count == 1 && skipped.Count == 2);

        try { Directory.Delete(root, true); } catch (Exception) { }
        return s_failures;
    }

    static SessionTests.TestSong Join(DuetSession host, string name)
    {
        DuetSession joiner;
        SessionTests.TestSong song = Join(host, name, out joiner);
        joiner.Leave();
        return song;
    }

    static SessionTests.TestSong Join(DuetSession host, string name, out DuetSession joiner)
    {
        SessionTests.TestSong song = new SessionTests.TestSong(name);
        DuetSession session = DuetSession.Join(song, name, "127.0.0.1", host.port, "pw");
        joiner = session;
        SessionTests.Pump(new List<DuetSession> { host, session }, () => song.receivedFiles != null);
        return song;
    }

    static string Write(string folder, string name, int size, Random random)
    {
        byte[] data = new byte[size];
        random.NextBytes(data);
        string path = Path.Combine(folder, name);
        File.WriteAllBytes(path, data);
        return path;
    }

    static bool SameFiles(List<string> sent, Dictionary<string, string> received)
    {
        if (received.Count != sent.Count)
            return false;

        foreach (string path in sent)
        {
            string local;
            if (!received.TryGetValue(Path.GetFileName(path), out local) || !File.Exists(local))
                return false;

            byte[] a = File.ReadAllBytes(path), b = File.ReadAllBytes(local);
            if (a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; ++i)
            {
                if (a[i] != b[i])
                    return false;
            }
        }
        return true;
    }

    // A chart in a folder full of other things (Documents, Downloads, a folder of many songs) only ever gets its own
    // video, never a random one that happens to be there
    static void TestVideoPick(string root, Random random)
    {
        string shared = Path.Combine(root, "charts yayayay");
        Directory.CreateDirectory(shared);
        string chart = Path.Combine(shared, "que si que no.chart");
        File.WriteAllText(chart, "chart");
        string audio = Write(shared, "que si que no.ogg", 1024, random);
        Write(shared, "funny cat.mp4", 2048, random);
        Write(shared, "another song.webm", 2048, random);

        Expect("an unrelated video in the chart's folder isn't used", DuetFiles.FindSongVideo(chart, new[] { audio }) == null);
        List<string> shared1 = DuetFiles.FindSongFiles(shared, new[] { audio }, chart).ConvertAll(Path.GetFileName);
        Expect("an unrelated video isn't sent to joiners", !shared1.Contains("funny cat.mp4") && !shared1.Contains("another song.webm"));

        string named = Write(shared, "que si que no.mp4", 2048, random);
        Expect("a video named like the chart is used", DuetFiles.FindSongVideo(chart, new[] { audio }) == named);
        List<string> shared2 = DuetFiles.FindSongFiles(shared, new[] { audio }, chart).ConvertAll(Path.GetFileName);
        Expect("only that video is sent to joiners", shared2.Contains("que si que no.mp4") && !shared2.Contains("funny cat.mp4"));

        string video = Write(shared, "video.mp4", 2048, random);
        Expect("video.mp4 wins, as in Clone Hero", DuetFiles.FindSongVideo(chart, new[] { audio }) == video);

        // Audio kept in Downloads next to someone's videos: the chart's folder decides, not the audio's
        string chartFolder = Path.Combine(root, "My Chart");
        string downloads = Path.Combine(root, "Downloads");
        Directory.CreateDirectory(chartFolder);
        Directory.CreateDirectory(downloads);
        string chart2 = Path.Combine(chartFolder, "notes.chart");
        File.WriteAllText(chart2, "chart");
        string song = Write(downloads, "song.ogg", 1024, random);
        Write(downloads, "video.mp4", 2048, random);
        Write(downloads, "holiday.mp4", 2048, random);
        Expect("videos next to the audio in another folder aren't used", DuetFiles.FindSongVideo(chart2, new[] { song }) == null);
        Expect("an unsaved song can use video.mp4 next to its audio", DuetFiles.FindSongVideo(null, new[] { song }) == Path.Combine(downloads, "video.mp4"));
    }

    static void Expect(string label, bool condition)
    {
        Console.WriteLine((condition ? "PASS " : "FAIL ") + label);
        if (!condition)
            ++s_failures;
    }
}
