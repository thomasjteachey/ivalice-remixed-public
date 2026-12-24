using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace IvaliceRemixed;

/// <summary>
/// A bug report in one file (asked 2026-12-24), made from the ReMixed tab of the in-game Options (its Bug Report group,
/// <see cref="Patches.OptionsPage"/>): a zip on the desktop with what a report needs and testers gathered by hand, often
/// without the log. Not part of ReMixed.
/// </summary>
/// <remarks>
/// In the zip: report.txt (the mods loaded and their versions, the game's exe, the options in play and the mod's
/// settings, where the game is), log-this-session.txt (every mod's log lines since this DLL started, kept here as they
/// are written), reloaded-logs/ (Reloaded-II's last log files: after a crash the report is made in the next session, so
/// the one before it is the one that matters), crash.txt (<see cref="CrashLog"/>), saves/ (the save folder's files)
/// and settings/ (the mod's own files beside Config.json: the options, the test mode's results and what the mod keeps
/// with the saves). Text files have the Windows user's name and the Steam id taken out of their paths.
/// It goes to the desktop: on the Deck (Wine) the desktop of the Deck itself, the game's own being inside its prefix
/// where nobody finds it; with neither, the mod's settings folder (Reloaded-II's User/Mods).
/// </remarks>
internal static class BugReport
{
    public enum Result { Ready, Saved, Failed }

    /// <summary>What the tab's row shows; the page reads it by name, as it reads a setting.</summary>
    public static Result State { get; private set; }

    /// <summary>The last report written.</summary>
    internal static string? LastPath { get; private set; }

    /// <summary>For a test (the harness's `report fail`): the next report can't be saved, as with no folder to take it.</summary>
    internal static bool FailNext { get; set; }

    internal const string Prefix = "IvaliceReMixed-report-";
    private const int MaxLines = 50_000, OldLogs = 3;
    private const long MaxFile = 16L << 20, MaxTotal = 96L << 20;

    private static readonly object Gate = new();
    private static readonly Queue<string> Lines = new();
    private static int _dropped;
    private static Log? _log;
    private static string _modDir = "", _configDir = "";
    private static Func<IEnumerable<string>> _about = () => [];

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandleW(string name);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true)]
    private static extern nint GetProcAddress(nint module, string name);

    /// <summary>Whether the game runs under Wine (the Deck's Proton): its ntdll says so.</summary>
    internal static bool OnWine
    {
        get
        {
            try
            {
                return GetProcAddress(GetModuleHandleW("ntdll.dll"), "wine_get_version") != 0;
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
            {
                return false;
            }
        }
    }

    /// <summary>Starts keeping the log's lines (every mod's, from here on) and notes where the mod's files are.
    /// <paramref name="about"/>: report.txt's lines about the mods and the game, asked for as a report is made.</summary>
    public static void Install(Reloaded.Mod.Interfaces.ILogger logger, Log log, string modDir, string configDir,
                               Func<IEnumerable<string>> about)
    {
        (_log, _modDir, _configDir, _about) = (log, modDir, configDir, about);
        logger.OnWriteLine += (_, line) => Keep(line.Item1);
    }

    internal static void Keep(string text)
    {
        lock (Gate)
        {
            Lines.Enqueue($"{DateTime.Now:HH:mm:ss.fff} {text}");
            if (Lines.Count > MaxLines)
            {
                Lines.Dequeue();
                _dropped++;
            }
        }
    }

    /// <summary>The row stepped: from Ready a report is made, and from its result the row is Ready again.</summary>
    public static Result Step() => State = State == Result.Ready ? Make() : Result.Ready;

    /// <summary>Writes a report to the first of <see cref="Folders"/> that takes it.</summary>
    public static Result Make()
    {
        var name = $"{Prefix}{DateTime.Now:yyyyMMdd-HHmmss}.zip";
        Contents contents;
        try
        {
            contents = Collect();
        }
        catch (Exception e)
        {
            _log?.Error($"bug report: its contents couldn't be gathered ({e.Message})");
            return Result.Failed;
        }
        var folders = FailNext ? [] : Folders();
        FailNext = false;
        foreach (var folder in folders)
        {
            var path = Path.Combine(folder, name);
            try
            {
                Directory.CreateDirectory(folder);
                Write(path, contents);
                LastPath = path;
                _log?.Info($"bug report: saved {path}");
                return Result.Saved;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException
                                          or System.Security.SecurityException or ArgumentException)
            {
                _log?.Warn($"bug report: not saved in {folder} ({e.Message})");
                try
                {
                    File.Delete(path);
                }
                catch (Exception d) when (d is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
                {
                    // nothing was written there, or it can't be taken away either
                }
            }
        }
        _log?.Error("bug report: couldn't be saved anywhere");
        return Result.Failed;
    }

    /// <summary>Where a report goes, best first: the Deck's own desktop under Wine, Windows's desktop, then the mod's
    /// settings folder.</summary>
    internal static IEnumerable<string> Folders()
    {
        var home = Environment.GetEnvironmentVariable("HOME");
        if (OnWine && home is { Length: > 1 } && home[0] == '/')
        {
            var host = @"Z:" + home.Replace('/', '\\') + @"\Desktop";
            if (Directory.Exists(host))
                yield return host;
        }
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (desktop.Length > 0 && Directory.Exists(desktop) && !OnWine)
            yield return desktop;
        if (_configDir.Length > 0)
            yield return _configDir;
        if (desktop.Length > 0 && Directory.Exists(desktop) && OnWine)
            yield return desktop; // inside the prefix: better than nothing
    }

    /// <summary>A report's contents: its texts, and the files to copy in (the entry's name, the file).</summary>
    internal sealed record Contents(string Report, string Log, List<(string Entry, string File)> Files, string User);

    private static Contents Collect()
    {
        var files = new List<(string, string)>();
        var notes = new List<string>();
        void Add(string entry, string file) => files.Add((entry, file));
        void Tree(string entry, string folder, Func<string, bool>? wanted = null)
        {
            if (!Directory.Exists(folder))
                return;
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase))
                if (!Path.GetFileName(file).StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) && (wanted == null || wanted(file)))
                    Add(entry + "/" + Path.GetRelativePath(folder, file).Replace('\\', '/'), file);
        }

        var logs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Reloaded-Mod-Loader-II", "Logs");
        if (Directory.Exists(logs))
            foreach (var file in new DirectoryInfo(logs).EnumerateFiles("*.txt").OrderByDescending(f => f.LastWriteTimeUtc).Take(OldLogs))
                Add("reloaded-logs/" + file.Name, file.FullName);
        else
            notes.Add($"no Reloaded-II logs at {logs}");
        var crash = Path.Combine(_modDir, CrashLog.FileName);
        if (File.Exists(crash))
            Add(CrashLog.FileName, crash);
        var saves = SaveFolders().ToList();
        foreach (var (folder, k) in saves.Select((folder, k) => (folder, k)))
            Tree(saves.Count == 1 ? "saves" : $"saves/{k + 1}", folder); // several Steam ids: numbered, not named
        if (saves.Count == 0)
            notes.Add("no save folder found");
        Tree("settings", _configDir);

        var report = new StringBuilder();
        report.AppendLine($"Ivalice ReMixed bug report, {DateTime.Now:yyyy-MM-dd HH:mm:ss} (local time)");
        foreach (var line in Section("the mods and the game", _about))
            report.AppendLine(line);
        report.AppendLine($"system: {RuntimeInformation.OSDescription}{(OnWine ? " (Wine: the Deck, or Linux)" : "")}, .NET {Environment.Version}");
        report.AppendLine($"options in play: {Options.Current}");
        report.AppendLine($"the mod's settings: {Options.Settings}");
        foreach (var line in Section("where the game is", () => [Harness.Execute("state")]))
            report.AppendLine("the game: " + line);
        foreach (var note in notes)
            report.AppendLine(note);
        string log;
        lock (Gate)
            log = (_dropped > 0 ? $"({_dropped} earlier lines dropped)\n" : "") + string.Join("\n", Lines) + "\n";
        return new Contents(report.ToString(), log, files, Environment.UserName);
    }

    private static IEnumerable<string> Section(string what, Func<IEnumerable<string>> lines)
    {
        try
        {
            return lines().ToList();
        }
        catch (Exception e)
        {
            return [$"({what}: not read, {e.Message})"];
        }
    }

    /// <summary>The save folders in play: Documents/My Games/&lt;the mod's folder, or the game's own with Separate saves
    /// off&gt;/Steam/&lt;the Steam id&gt;.</summary>
    private static IEnumerable<string> SaveFolders()
    {
        var games = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games");
        if (!Directory.Exists(games))
            yield break;
        var separate = Patches.SaveFolder.CopyAt != 0;
        foreach (var title in Directory.EnumerateDirectories(games, "FINAL FANTASY TACTICS*"))
        {
            var ours = Path.GetFileName(title).Equals(Patches.SaveFolder.Folder, StringComparison.OrdinalIgnoreCase);
            var steam = Path.Combine(title, "Steam");
            if (ours == separate && Directory.Exists(steam))
                foreach (var id in Directory.EnumerateDirectories(steam))
                    yield return id;
        }
    }

    /// <summary>A path or a text without the Windows user's name (Linux's too, on the Deck) and the Steam id.</summary>
    internal static string Scrub(string text, string user)
    {
        if (user.Length > 1)
            text = Regex.Replace(text, @"(?<=[\\/](?:Users|home)[\\/])" + Regex.Escape(user) + @"(?=[\\/])", "(user)", RegexOptions.IgnoreCase);
        return Regex.Replace(text, @"(?<=[\\/]Steam[\\/])\d{5,}(?=[\\/]|\b)", "(id)", RegexOptions.IgnoreCase);
    }

    private static bool IsText(string entry) =>
        Path.GetExtension(entry).ToLowerInvariant() is ".txt" or ".json" or ".html" or ".log";

    /// <summary>Writes the zip. A file that can't be read, or is too big, is left out and named in report.txt; the
    /// failure of the zip itself is the caller's.</summary>
    internal static void Write(string path, Contents contents)
    {
        using var zip = new ZipArchive(new FileStream(path, FileMode.CreateNew, FileAccess.Write), ZipArchiveMode.Create);
        void Text(string entry, string text)
        {
            using var writer = new StreamWriter(zip.CreateEntry(entry, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
            writer.Write(Scrub(text, contents.User));
        }

        var listed = new List<string>();
        var left = new List<string>();
        long total = 0;
        Text("log-this-session.txt", contents.Log);
        foreach (var (name, file) in contents.Files)
        {
            var entry = Scrub(name, contents.User);
            try
            {
                var size = new FileInfo(file).Length;
                if (size > MaxFile || total + size > MaxTotal)
                {
                    left.Add($"{entry} ({size:N0} bytes: too big)");
                    continue;
                }
                // Reloaded-II has this session's log open for writing, and the game its saves.
                using var source = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                if (IsText(entry))
                {
                    using var reader = new StreamReader(source, Encoding.UTF8);
                    Text(entry, reader.ReadToEnd());
                }
                else
                {
                    using var target = zip.CreateEntry(entry, CompressionLevel.Optimal).Open();
                    source.CopyTo(target);
                }
                total += size;
                listed.Add($"{entry} ({size:N0} bytes)");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                left.Add($"{entry} ({e.Message})");
            }
        }
        var report = new StringBuilder(contents.Report);
        report.AppendLine().AppendLine("in this zip: log-this-session.txt (every mod's log lines since the game started)");
        foreach (var line in listed)
            report.AppendLine("  " + line);
        if (left.Count > 0)
            report.AppendLine("left out:");
        foreach (var line in left)
            report.AppendLine("  " + line);
        Text("report.txt", report.ToString());
    }
}
