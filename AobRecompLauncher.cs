using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;

// RecompLauncher bridge: compile the player's extracted Switch game folder locally,
// or import an already recompiled SwitchRecomp output, then start the native runtime.
internal static class AobRecompLauncher
{
    private const string CodeFile = "Aob-Audio-Update_code.dll";
    private const string DataFolder = "Aob-Audio-Update_data";
    private const string RuntimeFile = "Aob-Audio-Update.exe";
    private const string ManagedCopyName = "game-files";
    private const string StateFile = "prepare.done";
    private const string Version = "7";

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            string mode = null;
            string input = null;
            string romfsInput = null;
            string data = Environment.GetEnvironmentVariable("RECOMPLAUNCHER_DATA");
            var passthrough = new StringBuilder();
            foreach (string arg in args)
            {
                if (arg == "--prepare" || arg == "--play") mode = arg;
                else if (arg.StartsWith("--game=", StringComparison.Ordinal)) input = arg.Substring(7);
                else if (arg.StartsWith("--romfs=", StringComparison.Ordinal)) romfsInput = arg.Substring(8);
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
                        picker.Description = "Choose the parent folder that contains both exefs and the updated romfs. You may also choose either exefs or romfs directly when they are sibling folders.";
                        picker.ShowNewFolderButton = false;
                        if (picker.ShowDialog() != DialogResult.OK) return 0;
                        if (Prepare(picker.SelectedPath, data, null) != 0) return 1;
                    }
                }
                return Play(data, passthrough.ToString());
            }
            if (String.IsNullOrEmpty(data)) throw new InvalidOperationException("RecompLauncher did not provide its data folder.");
            data = Path.GetFullPath(data);
            if (mode == "--prepare") return Prepare(input, data, romfsInput);
            if (mode == "--play") return Play(data, passthrough.ToString());
            throw new InvalidOperationException("Unknown launch mode.");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static int Prepare(string input, string data, string romfsInput)
    {
        string target = Path.Combine(data, ManagedCopyName);
        string marker = Path.Combine(data, StateFile);
        Directory.CreateDirectory(data);

        string source = String.IsNullOrEmpty(input) ? target : Path.GetFullPath(input);
        if (File.Exists(source))
        {
            if (!String.Equals(Path.GetExtension(source), ".nup", StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine("wrong-input game Choose a .nup file, an extracted folder, or a prepared SwitchRecomp output folder.");
                return 2;
            }
            return CompileExtractedGame(source, data);
        }
        string sourceCode;
        string sourceData;
        string reason;
        bool isPrepared = TryFindPreparedGame(source, out sourceCode, out sourceData, out reason);
        string extractedSource;
        if (!isPrepared && TryResolveExtractedGameFolder(source, romfsInput, data, out extractedSource))
        {
            return CompileExtractedGame(extractedSource, data);
        }
        if (!isPrepared)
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

    private static int CompileExtractedGame(string source, string data)
    {
        string target = Path.Combine(data, ManagedCopyName);
        string marker = Path.Combine(data, StateFile);
        bool isNup = File.Exists(source);
        string fingerprint = null;
        if (!isNup)
        {
            fingerprint = SourceFingerprint(source);
            if (Directory.Exists(target) && File.Exists(marker) && File.ReadAllText(marker) == fingerprint &&
                File.Exists(Path.Combine(target, CodeFile)) &&
                Directory.Exists(Path.Combine(target, DataFolder, "romfs")))
            {
                Console.WriteLine("progress 1 Already built");
                return 0;
            }
        }

        string installRoot = AppDomain.CurrentDomain.BaseDirectory;
        string bundledTools = Path.Combine(installRoot, "SwitchRecomp");
        string toolRoot = Path.Combine(data, "switchrecomp-tools");
        if (!Directory.Exists(bundledTools) || !File.Exists(Path.Combine(bundledTools, "switchrecomp.py")))
        {
            Console.Error.WriteLine("wrong-input game The RecompLauncher package is missing its SwitchRecomp tools. Install the latest package.");
            return 2;
        }

        Console.WriteLine("progress 0.05 Preparing the local recompilation tools");
        if (!Directory.Exists(Path.Combine(toolRoot, "python")) || !File.Exists(Path.Combine(toolRoot, "gcc", "Library", "bin", "x86_64-w64-mingw32-gcc.exe")))
        {
            if (!ConfirmToolchainDownload())
            {
                Console.Error.WriteLine("wrong-input game Setup cancelled. Recompilation tools were not downloaded.");
                return 2;
            }
            CopyTree(bundledTools, toolRoot, true);
            if (!RunInstaller(Path.Combine(toolRoot, "Install.bat"), toolRoot)) return 1;
        }
        else if (!Directory.Exists(toolRoot))
        {
            CopyTree(bundledTools, toolRoot, true);
        }

        string python = Path.Combine(toolRoot, "python", "python.exe");
        string compiler = Path.Combine(toolRoot, "gcc", "Library", "bin", "x86_64-w64-mingw32-gcc.exe");
        if (!File.Exists(python) || !File.Exists(compiler))
        {
            Console.Error.WriteLine("wrong-input game The local Python/GCC setup is incomplete. Run setup again and keep the network connection available.");
            return 1;
        }

        // Keep the managed copy in sync with this release. Players may already have
        // Python/GCC installed from an older package whose SwitchRecomp runtime
        // sources were incomplete; updating only when the compiler is absent would
        // leave cpu.h and other runtime files missing forever.
        CopyTree(bundledTools, toolRoot, false, true);

        if (isNup)
        {
            string staged = Path.Combine(data, "nup-source");
            if (!RunNupPreparation(python, toolRoot, source, staged, data)) return 1;
            source = staged;
            fingerprint = SourceFingerprint(source);
            if (Directory.Exists(target) && File.Exists(marker) && File.ReadAllText(marker) == fingerprint &&
                File.Exists(Path.Combine(target, CodeFile)) &&
                Directory.Exists(Path.Combine(target, DataFolder, "romfs")))
            {
                Console.WriteLine("progress 1 Already built");
                return 0;
            }
        }

        Directory.CreateDirectory(target);
        string script = Path.Combine(toolRoot, "switchrecomp.py");
        string runtime = Path.Combine(installRoot, RuntimeFile);
        var args = new StringBuilder();
        AppendArg(args, script);
        AppendArg(args, source);
        AppendArg(args, "--out"); AppendArg(args, "Aob-Audio-Update");
        AppendArg(args, "--title"); AppendArg(args, "Art of Balance");
        AppendArg(args, "--outdir"); AppendArg(args, target);
        AppendArg(args, "--cc"); AppendArg(args, compiler);
        AppendArg(args, "--target"); AppendArg(args, "win64");
        AppendArg(args, "--backend"); AppendArg(args, "win32");
        AppendArg(args, "--runtime"); AppendArg(args, runtime);
        AppendArg(args, "--jobs"); AppendArg(args, Math.Max(1, Math.Min(Environment.ProcessorCount, 8)).ToString());

        Console.WriteLine("progress 0.1 Recompiling the selected game folder locally");
        var start = new ProcessStartInfo(python, args.ToString());
        start.WorkingDirectory = toolRoot;
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        start.EnvironmentVariables["PATH"] = Path.Combine(toolRoot, "gcc", "Library", "bin") + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
        using (Process child = Process.Start(start))
        using (var log = new StreamWriter(Path.Combine(data, "recompile.log"), false, new UTF8Encoding(false)))
        {
            object logLock = new object();
            child.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) { lock (logLock) { log.WriteLine(e.Data); log.Flush(); } Console.WriteLine("progress 0.5 " + e.Data); } };
            child.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) { lock (logLock) { log.WriteLine(e.Data); log.Flush(); } Console.Error.WriteLine(e.Data); } };
            child.BeginOutputReadLine();
            child.BeginErrorReadLine();
            child.WaitForExit();
            child.WaitForExit();
            if (child.ExitCode != 0)
            {
                Console.Error.WriteLine("wrong-input game Local recompilation failed. See recompile.log in the RecompLauncher data folder.");
                return child.ExitCode;
            }
        }

        if (!File.Exists(Path.Combine(target, CodeFile)) || !Directory.Exists(Path.Combine(target, DataFolder, "romfs")))
        {
            Console.Error.WriteLine("wrong-input game Recompilation finished without the expected code DLL and romfs output.");
            return 1;
        }
        File.WriteAllText(marker, fingerprint, new UTF8Encoding(false));
        Console.WriteLine("progress 1 Your game was recompiled locally");
        return 0;
    }

    private static bool RunNupPreparation(string python, string toolRoot, string input, string output, string data)
    {
        string script = Path.Combine(toolRoot, "tool", "nup", "prepare_nup.py");
        if (!File.Exists(script))
        {
            Console.Error.WriteLine("wrong-input game The NUP import helper is missing from this RecompLauncher package.");
            return false;
        }
        if (Directory.Exists(output) &&
            (File.GetAttributes(output) & FileAttributes.ReparsePoint) != 0)
        {
            Console.Error.WriteLine("wrong-input game The NUP staging folder is a link or junction; choose another RecompLauncher data folder.");
            return false;
        }

        Console.WriteLine("progress 0.1 Verifying and extracting your NUP");
        var args = new StringBuilder();
        AppendArg(args, script);
        AppendArg(args, input);
        AppendArg(args, output);
        var start = new ProcessStartInfo(python, args.ToString());
        start.WorkingDirectory = toolRoot;
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        start.EnvironmentVariables["PYTHONPATH"] = Path.Combine(toolRoot, "tool", "pylib");
        using (Process child = Process.Start(start))
        using (var log = new StreamWriter(Path.Combine(data, "nup-prepare.log"), false, new UTF8Encoding(false)))
        {
            object logLock = new object();
            child.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) { lock (logLock) { log.WriteLine(e.Data); log.Flush(); } Console.WriteLine("progress 0.4 " + e.Data); } };
            child.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) { lock (logLock) { log.WriteLine(e.Data); log.Flush(); } Console.Error.WriteLine(e.Data); } };
            child.BeginOutputReadLine();
            child.BeginErrorReadLine();
            child.WaitForExit();
            child.WaitForExit();
            if (child.ExitCode != 0)
            {
                Console.Error.WriteLine("wrong-input game NUP validation or extraction failed. See nup-prepare.log in the RecompLauncher data folder.");
                return false;
            }
        }
        return true;
    }

    private static bool ConfirmToolchainDownload()
    {
        const string message = "This is the first local recompilation. Setup will download portable Python and GCC from the SwitchRecomp setup sources, verify their published SHA-256 checksums, and keep them only in this game's RecompLauncher data folder. Nothing is installed system-wide. Continue?";
        return MessageBox.Show(message, "Download recompilation tools", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes;
    }

    private static bool RunInstaller(string batchFile, string workingDirectory)
    {
        if (!File.Exists(batchFile))
        {
            Console.Error.WriteLine("wrong-input game The bundled SwitchRecomp Install.bat is missing.");
            return false;
        }
        Console.WriteLine("progress 0.08 Downloading and verifying local compiler tools");
        string comspec = Environment.GetEnvironmentVariable("ComSpec");
        if (String.IsNullOrEmpty(comspec)) comspec = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
        var start = new ProcessStartInfo(comspec, "/c \"\"" + batchFile + "\"\"");
        start.WorkingDirectory = workingDirectory;
        start.UseShellExecute = true;
        start.WindowStyle = ProcessWindowStyle.Normal;
        using (Process child = Process.Start(start))
        {
            child.WaitForExit();
            if (child.ExitCode != 0) Console.Error.WriteLine("wrong-input game Recompilation-tool setup failed. Run setup again with an internet connection and review the installer window.");
            return child.ExitCode == 0;
        }
    }

    private static bool TryResolveExtractedGameFolder(string path, string romfsInput, string data, out string root)
    {
        root = null;
        if (!Directory.Exists(path)) return false;

        if (!String.IsNullOrWhiteSpace(romfsInput))
        {
            string expectedRomfs = Path.Combine(path, "romfs");
            if (File.Exists(Path.Combine(path, "exefs", "main")) && Directory.Exists(expectedRomfs) &&
                String.Equals(Path.GetFullPath(romfsInput).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                              Path.GetFullPath(expectedRomfs).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                              StringComparison.OrdinalIgnoreCase))
            {
                root = path;
                return true;
            }
            string exefs = File.Exists(Path.Combine(path, "main")) ? path : Path.Combine(path, "exefs");
            string romfs = Directory.Exists(Path.Combine(romfsInput, "romfs")) ? Path.Combine(romfsInput, "romfs") : romfsInput;
            if (!File.Exists(Path.Combine(exefs, "main")) || !Directory.Exists(romfs)) return false;
            string staged = Path.Combine(data, "selected-source");
            if (Directory.Exists(staged)) Directory.Delete(staged, true);
            Directory.CreateDirectory(staged);
            CopyTree(exefs, Path.Combine(staged, "exefs"), true, true);
            CopyTree(romfs, Path.Combine(staged, "romfs"), true, true);
            root = staged;
            return true;
        }

        // Accept the combined parent, or either child folder when exefs and
        // romfs are siblings. This handles selecting exefs/ or romfs/ directly.
        string candidate = Path.GetFullPath(path);
        for (int depth = 0; depth < 4 && !String.IsNullOrEmpty(candidate); depth++)
        {
            if (File.Exists(Path.Combine(candidate, "exefs", "main")) &&
                Directory.Exists(Path.Combine(candidate, "romfs")))
            {
                root = candidate;
                return true;
            }
            DirectoryInfo info = Directory.GetParent(candidate);
            candidate = info == null ? null : info.FullName;
        }
        return false;
    }

    private static string SourceFingerprint(string root)
    {
        var sb = new StringBuilder(Version).Append('\n');
        string[] files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        foreach (string file in files)
        {
            var info = new FileInfo(file);
            sb.Append(file.Substring(root.Length).ToLowerInvariant()).Append('|')
              .Append(info.Length).Append('|').Append(info.LastWriteTimeUtc.Ticks).Append('\n');
        }
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
            return Version + "\n" + BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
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
        if (!Directory.Exists(path)) { reason = "Choose the parent folder containing exefs and romfs, or an existing SwitchRecomp output folder."; return false; }

        var matches = new System.Collections.Generic.List<string>();
        FindPreparedGamesIn(path, matches);
        if (matches.Count == 0)
        {
            reason = "No prepared SwitchRecomp output was found. Choose the parent folder containing both exefs\\main and the updated romfs; selecting both folders separately is not supported by this RecompLauncher input.";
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

    private static void CopyTree(string source, string destination, bool includeSaves, bool overwrite)
    {
        if ((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("For safety, recompilation does not follow symbolic links or junctions.");
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
        {
            if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("For safety, recompilation does not follow symbolic links or junctions.");
            string target = Path.Combine(destination, Path.GetFileName(file));
            if (overwrite || !File.Exists(target)) File.Copy(file, target, overwrite);
        }
        foreach (string folder in Directory.GetDirectories(source))
        {
            if (!includeSaves && String.Equals(Path.GetFileName(folder), "save", StringComparison.OrdinalIgnoreCase)) continue;
            if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("For safety, recompilation does not follow symbolic links or junctions.");
            CopyTree(folder, Path.Combine(destination, Path.GetFileName(folder)), includeSaves, overwrite);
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

