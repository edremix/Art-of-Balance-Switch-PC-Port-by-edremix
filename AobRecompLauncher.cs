using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;

// RecompLauncher bridge: prepare a player-selected, already recompiled SwitchRecomp
// folder under RECOMPLAUNCHER_DATA, then start the same native runtime every time.
internal static class AobRecompLauncher
{
    private const string CodeFile = "Aob-Audio-Update_code.dll";
    private const string DataFolder = "Aob-Audio-Update_data";
    private const string RuntimeFile = "Aob-Audio-Update.exe";
    private const string ManagedCopyName = "game-files";
    private const string StateFile = "prepare.done";
    private const string Version = "1";

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            string mode = null;
            string input = null;
            string data = Environment.GetEnvironmentVariable("RECOMPLAUNCHER_DATA");
            var passthrough = new StringBuilder();
            foreach (string arg in args)
            {
                if (arg == "--prepare" || arg == "--play") mode = arg;
                else if (arg.StartsWith("--game=", StringComparison.Ordinal)) input = arg.Substring(7);
                else if (arg.StartsWith("--data=", StringComparison.Ordinal)) data = arg.Substring(7);
                else if (arg.StartsWith("--", StringComparison.Ordinal)) AppendArg(passthrough, arg);
            }
            if (mode == null)
            {
                if (String.IsNullOrEmpty(data))
                    data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Art of Balance Switch PC-Port by edremix", "recompdata");
                data = Path.GetFullPath(data);
                string cached = Path.Combine(data, ManagedCopyName);
                string reason;
                if (!IsPreparedFolder(cached, out reason))
                {
                    using (var picker = new FolderBrowserDialog())
                    {
                        picker.Description = "Choose the SwitchRecomp output folder containing the matching *_code.dll and *_data folder for Art of Balance.";
                        picker.ShowNewFolderButton = false;
                        if (picker.ShowDialog() != DialogResult.OK) return 0;
                        if (Prepare(picker.SelectedPath, data) != 0) return 1;
                    }
                }
                return Play(data, passthrough.ToString());
            }
            if (String.IsNullOrEmpty(data)) throw new InvalidOperationException("RecompLauncher did not provide its data folder.");
            data = Path.GetFullPath(data);
            if (mode == "--prepare") return Prepare(input, data);
            if (mode == "--play") return Play(data, passthrough.ToString());
            throw new InvalidOperationException("Unknown launch mode.");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static int Prepare(string input, string data)
    {
        string target = Path.Combine(data, ManagedCopyName);
        string marker = Path.Combine(data, StateFile);
        Directory.CreateDirectory(data);

        string source = String.IsNullOrEmpty(input) ? target : Path.GetFullPath(input);
        string sourceCode;
        string sourceData;
        string reason;
        if (!TryFindPreparedGame(source, out sourceCode, out sourceData, out reason))
        {
            Console.Error.WriteLine("wrong-input game " + reason);
            return 2;
        }

        if (String.IsNullOrEmpty(input) && Directory.Exists(target) && File.Exists(marker) &&
            File.ReadAllText(marker).StartsWith(Version + "\n", StringComparison.Ordinal) &&
            File.Exists(Path.Combine(target, CodeFile)) &&
            Directory.Exists(Path.Combine(target, DataFolder, "romfs")))
        {
            Console.WriteLine("progress 1 Already built");
            return 0;
        }

        FileInfo code = new FileInfo(sourceCode);
        string fingerprint = Version + "\n" + code.Length + "\n" + code.LastWriteTimeUtc.Ticks + "\n" + sourceCode + "\n" + sourceData;
        if (Directory.Exists(target) && File.Exists(marker) && File.ReadAllText(marker) == fingerprint)
        {
            Console.WriteLine("progress 1 Already built");
            return 0;
        }

        Console.WriteLine("progress 0.1 Checking prepared game files");
        if (!String.Equals(source.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                           target.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                           StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("progress 0.3 Copying the prepared code module and game data");
            Directory.CreateDirectory(target);
            File.Copy(sourceCode, Path.Combine(target, CodeFile), true);
            CopyTree(sourceData, Path.Combine(target, DataFolder),
                     !Directory.Exists(Path.Combine(target, DataFolder)));
        }

        string installedCode = Path.Combine(target, CodeFile);
        string installedData = Path.Combine(target, DataFolder);
        if (!File.Exists(installedCode) || !Directory.Exists(Path.Combine(installedData, "romfs")))
            throw new InvalidDataException("The selected folder is missing the matching code DLL or its _data\\romfs folder.");

        string tempMarker = marker + ".tmp";
        File.WriteAllText(tempMarker, fingerprint, new UTF8Encoding(false));
        if (File.Exists(marker)) File.Delete(marker);
        File.Move(tempMarker, marker);
        Console.WriteLine("progress 1 Prepared game files are ready");
        return 0;
    }

    private static int Play(string data, string extraArgs)
    {
        string basePath = AppDomain.CurrentDomain.BaseDirectory;
        string target = Path.Combine(data, ManagedCopyName);
        string codePath = Path.Combine(target, CodeFile);
        string gameDataPath = Path.Combine(target, DataFolder);
        string runtime = Path.Combine(basePath, RuntimeFile);
        string reason;
        if (!File.Exists(runtime)) throw new FileNotFoundException("The SwitchRecomp runtime is missing from this release folder.", runtime);
        if (!IsPreparedFolder(target, out reason)) throw new InvalidDataException("Game files are not set up: " + reason);

        var args = new StringBuilder();
        AppendArg(args, "--game_code_path=" + codePath);
        AppendArg(args, "--game_data_path=" + gameDataPath);
        if (!String.IsNullOrEmpty(extraArgs)) args.Append(" ").Append(extraArgs);
        var start = new ProcessStartInfo(runtime, args.ToString());
        start.WorkingDirectory = basePath;
        start.UseShellExecute = false;
        start.EnvironmentVariables["RECOMPLAUNCHER_DATA"] = data;
        using (Process child = Process.Start(start))
        {
            child.WaitForExit();
            return child.ExitCode;
        }
    }

    private static bool IsPreparedFolder(string path, out string reason)
    {
        string code, data;
        return TryFindPreparedGame(path, out code, out data, out reason);
    }

    private static bool TryFindPreparedGame(string path, out string codePath, out string dataPath, out string reason)
    {
        codePath = null;
        dataPath = null;
        if (!Directory.Exists(path)) { reason = "Choose a prepared SwitchRecomp output folder."; return false; }

        var matches = new System.Collections.Generic.List<string>();
        FindPreparedGamesIn(path, matches);
        if (matches.Count == 0)
        {
            reason = "No matching *_code.dll and *_data\\romfs pair was found. Recompile your own Art of Balance dump with SwitchRecomp, then choose its output folder.";
            return false;
        }
        if (matches.Count > 1)
        {
            reason = "More than one prepared game was found. Choose the folder for one Art of Balance SwitchRecomp output.";
            return false;
        }

        codePath = matches[0];
        dataPath = Path.Combine(Path.GetDirectoryName(codePath), Path.GetFileNameWithoutExtension(codePath).Substring(0,
            Path.GetFileNameWithoutExtension(codePath).Length - "_code".Length) + "_data");
        reason = null;
        return true;
    }

    private static void FindPreparedGamesIn(string folder, System.Collections.Generic.List<string> matches)
    {
        foreach (string file in Directory.GetFiles(folder, "*_code.dll", SearchOption.TopDirectoryOnly))
        {
            string stem = Path.GetFileNameWithoutExtension(file);
            if (!stem.EndsWith("_code", StringComparison.OrdinalIgnoreCase)) continue;
            string dataName = stem.Substring(0, stem.Length - "_code".Length) + "_data";
            string data = Path.Combine(Path.GetDirectoryName(file), dataName);
            if (Directory.Exists(Path.Combine(data, "romfs"))) matches.Add(file);
        }

        // Also accept the common SwitchRecomp games-root layout, where each game
        // has its own child folder. Don't recurse deeper into the game data.
        foreach (string child in Directory.GetDirectories(folder, "*", SearchOption.TopDirectoryOnly))
            foreach (string file in Directory.GetFiles(child, "*_code.dll", SearchOption.TopDirectoryOnly))
            {
                string stem = Path.GetFileNameWithoutExtension(file);
                if (!stem.EndsWith("_code", StringComparison.OrdinalIgnoreCase)) continue;
                string dataName = stem.Substring(0, stem.Length - "_code".Length) + "_data";
                string data = Path.Combine(Path.GetDirectoryName(file), dataName);
                if (Directory.Exists(Path.Combine(data, "romfs"))) matches.Add(file);
            }
    }

    private static void CopyTree(string source, string destination, bool includeSaves)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (string folder in Directory.GetDirectories(source))
        {
            if (!includeSaves && String.Equals(Path.GetFileName(folder), "save", StringComparison.OrdinalIgnoreCase)) continue;
            CopyTree(folder, Path.Combine(destination, Path.GetFileName(folder)), includeSaves);
        }
    }

    private static void AppendArg(StringBuilder target, string value)
    {
        if (target.Length > 0) target.Append(' ');
        target.Append('"');
        int backslashes = 0;
        foreach (char ch in value)
        {
            if (ch == '\\')
            {
                backslashes++;
                continue;
            }
            if (ch == '"')
            {
                target.Append('\\', backslashes * 2 + 1).Append('"');
                backslashes = 0;
                continue;
            }
            if (backslashes > 0)
            {
                target.Append('\\', backslashes);
                backslashes = 0;
            }
            target.Append(ch);
        }
        target.Append('\\', backslashes * 2).Append('"');
    }
}
