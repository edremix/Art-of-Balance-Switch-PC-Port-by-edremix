using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;

// RecompLauncher bridge: compile the player's extracted Switch game folder locally,
// or import an already recompiled SwitchRecomp output, then start the native runtime.
internal static class AobRecompLauncher
{
    private const string CodeFile = "Art-of-Balance_code.dll";
    private const string DataFolder = "Art-of-Balance_data";
    private const string RuntimeFile = "Art-of-Balance.exe";
    private const string LegacyIniFile = "Aob-Audio-Update.ini";
    private const string LegacyCodeFile = "Aob-Audio-Update_code.dll";
    private const string LegacyDataFolder = "Aob-Audio-Update_data";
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
                MigrateLegacyIni();
                return RunStandaloneWizard(data);
            }
            if (String.IsNullOrEmpty(data)) throw new InvalidOperationException("RecompLauncher did not provide its data folder.");
            data = Path.GetFullPath(data);
            MigrateLegacyIni();
            if (mode == "--prepare") return Prepare(input, data, romfsInput);
            if (mode == "--play") return Play(data, passthrough.ToString());
            throw new InvalidOperationException("Unknown launch mode.");
        }
        catch (Exception ex)
        {
            bool launchedByRecompLauncher = Array.Exists(args, delegate(string arg) { return arg == "--prepare" || arg == "--play"; });
            if (launchedByRecompLauncher) Console.Error.WriteLine(ex.ToString());
            else MessageBox.Show(ex.ToString(), "Art of Balance launcher could not start", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static int RunStandaloneWizard(string data)
    {
        string selected = Path.Combine(data, ManagedCopyName);
        string initialReason;
        if (!IsPreparedFolder(selected, out initialReason)) selected = null;
        var form = new Form
        {
            Text = "Art of Balance — PC Port by edremix",
            ClientSize = new Size(700, 430),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = Color.FromArgb(38, 25, 16),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f)
        };
        try { form.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        var header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Color.FromArgb(57, 37, 21) };
        header.Controls.Add(new Label { Left = 24, Top = 16, Width = 650, Height = 30, Text = "ART OF BALANCE  ·  PC PORT", Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = Color.FromArgb(255, 197, 50) });
        header.Controls.Add(new Label { Left = 26, Top = 50, Width = 620, Height = 20, Text = "Setup and launch  ·  by edremix", ForeColor = Color.FromArgb(220, 195, 164) });
        form.Controls.Add(header);

        var heading = new Label { Left = 26, Top = 105, Width = 640, Height = 24, Text = "Select your game folder or NUP file", Font = new Font("Segoe UI", 12f, FontStyle.Bold) };
        form.Controls.Add(heading);
        form.Controls.Add(new Label { Left = 26, Top = 138, Width = 642, Height = 44, Text = "Choose an extracted folder containing exefs\\main and updated romfs, or your unencrypted .nup package containing the base game and update. NUP files are checked and unpacked locally.", ForeColor = Color.FromArgb(220, 220, 220) });
        form.Controls.Add(new Label { Left = 26, Top = 184, Width = 642, Height = 38, Text = "Encrypted .nsp and .xci files are not supported. They are never decrypted by this launcher.", ForeColor = Color.FromArgb(255, 197, 50) });

        var path = new TextBox { Left = 26, Top = 232, Width = 642, Height = 30, ReadOnly = true, Text = selected ?? "", BackColor = Color.FromArgb(24, 17, 12), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        var browseFolder = new Button { Left = 26, Top = 273, Width = 176, Height = 34, Text = "Choose Folder…", BackColor = Color.FromArgb(74, 48, 27), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var browseNup = new Button { Left = 212, Top = 273, Width = 176, Height = 34, Text = "Choose NUP File…", BackColor = Color.FromArgb(74, 48, 27), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        browseFolder.FlatAppearance.BorderColor = Color.FromArgb(170, 124, 66);
        browseNup.FlatAppearance.BorderColor = Color.FromArgb(170, 124, 66);
        browseFolder.Click += delegate
        {
            using (var picker = new FolderBrowserDialog())
            {
                picker.Description = "Select the extracted Art of Balance folder containing exefs\\main and updated romfs, or select either sibling folder.";
                picker.ShowNewFolderButton = false;
                if (picker.ShowDialog(form) == DialogResult.OK) { selected = picker.SelectedPath; path.Text = selected; }
            }
        };
        browseNup.Click += delegate
        {
            using (var picker = new OpenFileDialog())
            {
                picker.Title = "Select your unencrypted Art of Balance NUP package";
                picker.Filter = "NUP game package (*.nup)|*.nup|All files (*.*)|*.*";
                picker.CheckFileExists = true;
                picker.Multiselect = false;
                if (picker.ShowDialog(form) == DialogResult.OK) { selected = picker.FileName; path.Text = selected; }
            }
        };
        form.Controls.Add(path); form.Controls.Add(browseFolder); form.Controls.Add(browseNup);

        var status = new Label { Left = 26, Top = 319, Width = 640, Height = 42, Text = "First setup may take several minutes while the game code is compiled.", ForeColor = Color.FromArgb(205, 190, 174) };
        form.Controls.Add(status);
        var play = new Button { Left = 492, Top = 377, Width = 176, Height = 36, Text = "Prepare and Play", BackColor = Color.FromArgb(255, 197, 50), ForeColor = Color.FromArgb(38, 25, 16), Font = new Font("Segoe UI", 10f, FontStyle.Bold), FlatStyle = FlatStyle.Flat };
        play.FlatAppearance.BorderSize = 0;
        var cancel = new Button { Left = 382, Top = 377, Width = 98, Height = 36, Text = "Close", BackColor = Color.FromArgb(74, 48, 27), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        cancel.FlatAppearance.BorderColor = Color.FromArgb(170, 124, 66);
        cancel.Click += delegate { form.Close(); };
        play.Click += delegate
        {
            bool selectedFolder = !String.IsNullOrEmpty(selected) && Directory.Exists(selected);
            bool selectedNup = !String.IsNullOrEmpty(selected) && File.Exists(selected) && String.Equals(Path.GetExtension(selected), ".nup", StringComparison.OrdinalIgnoreCase);
            if (!selectedFolder && !selectedNup)
            {
                MessageBox.Show(form, "Choose an extracted game folder or an unencrypted .nup file first.", "Game files required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            play.Enabled = false; browseFolder.Enabled = false; browseNup.Enabled = false;
            status.Text = "Preparing your game. Keep this window open; the first compile can take several minutes.";
            Task.Run(delegate
            {
                int result = 1;
                string failure = null;
                try
                {
                    result = Prepare(selected, data, null);
                    if (result == 0)
                    {
                        form.BeginInvoke((Action)delegate { status.Text = "Starting the game…"; form.Hide(); });
                        result = Play(data, "");
                    }
                }
                catch (Exception ex) { failure = ex.Message; }
                form.BeginInvoke((Action)delegate
                {
                    if (result == 0) form.Close();
                    else
                    {
                        form.Show(); play.Enabled = true; browseFolder.Enabled = true; browseNup.Enabled = true;
                        status.Text = "Setup failed. See recompile.log in the data folder for details.";
                        string detail = String.IsNullOrEmpty(failure) ? "Check recompile.log in the local data folder for details." : failure;
                        MessageBox.Show(form, "The game could not be prepared or started.\n\n" + detail, "Art of Balance setup failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                });
            });
        };
        form.Controls.Add(play); form.Controls.Add(cancel);
        Application.Run(form);
        return 0;
    }

    private static int Prepare(string input, string data, string romfsInput)
    {
        string target = Path.Combine(data, ManagedCopyName);
        string marker = Path.Combine(data, StateFile);
        Directory.CreateDirectory(data);
        MigrateLegacyManagedPair(target);

        string source = String.IsNullOrEmpty(input) ? target : Path.GetFullPath(input);
        string sourceCode;
        string sourceData;
        string reason;
        if (File.Exists(source) && String.Equals(Path.GetExtension(source), ".nup", StringComparison.OrdinalIgnoreCase))
            return CompileNupGame(source, data);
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
        return CompileExtractedGame(source, data, null);
    }

    private static int CompileExtractedGame(string source, string data, string fingerprintOverride)
    {
        string target = Path.Combine(data, ManagedCopyName);
        string marker = Path.Combine(data, StateFile);
        string fingerprint = String.IsNullOrEmpty(fingerprintOverride) ? SourceFingerprint(source) : fingerprintOverride;
        if (Directory.Exists(target) && File.Exists(marker) && File.ReadAllText(marker) == fingerprint &&
            File.Exists(Path.Combine(target, CodeFile)) &&
            Directory.Exists(Path.Combine(target, DataFolder, "romfs")))
        {
            Console.WriteLine("progress 1 Already built");
            return 0;
        }

        int toolFailure;
        string toolRoot;
        if (!EnsureToolchain(data, out toolRoot, out toolFailure)) return toolFailure;

        string installRoot = AppDomain.CurrentDomain.BaseDirectory;
        string python = Path.Combine(toolRoot, "python", "python.exe");
        string compiler = Path.Combine(toolRoot, "gcc", "Library", "bin", "x86_64-w64-mingw32-gcc.exe");

        Directory.CreateDirectory(target);
        string script = Path.Combine(toolRoot, "switchrecomp.py");
        string runtime = Path.Combine(installRoot, RuntimeFile);
        var args = new StringBuilder();
        AppendArg(args, script);
        AppendArg(args, source);
        AppendArg(args, "--out"); AppendArg(args, "Art-of-Balance");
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

    private static int CompileNupGame(string nupPath, string data)
    {
        string target = Path.Combine(data, ManagedCopyName);
        string marker = Path.Combine(data, StateFile);
        string fingerprint = Version + "\nNUP\n" + HashFile(nupPath);
        if (Directory.Exists(target) && File.Exists(marker) && File.ReadAllText(marker) == fingerprint &&
            File.Exists(Path.Combine(target, CodeFile)) &&
            Directory.Exists(Path.Combine(target, DataFolder, "romfs")))
        {
            Console.WriteLine("progress 1 Already built from this NUP");
            return 0;
        }

        int toolFailure;
        string toolRoot;
        if (!EnsureToolchain(data, out toolRoot, out toolFailure)) return toolFailure;

        string python = Path.Combine(toolRoot, "python", "python.exe");
        string importer = Path.Combine(toolRoot, "nup_import.py");
        if (!File.Exists(importer))
        {
            Console.Error.WriteLine("wrong-input game This RecompLauncher package has no NUP importer. Download the latest package.");
            return 2;
        }

        string stage = Path.Combine(data, "nup-import");
        if (Directory.Exists(stage)) DeleteOwnedDirectory(data, stage);
        Directory.CreateDirectory(stage);
        Console.WriteLine("progress 0.06 Validating and unpacking your unencrypted NUP");
        var args = new StringBuilder();
        AppendArg(args, "-I");
        AppendArg(args, importer);
        AppendArg(args, nupPath);
        AppendArg(args, stage);
        var start = new ProcessStartInfo(python, args.ToString());
        start.WorkingDirectory = toolRoot;
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        using (Process child = Process.Start(start))
        using (var log = new StreamWriter(Path.Combine(data, "recompile.log"), false, new UTF8Encoding(false)))
        {
            object logLock = new object();
            child.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) { lock (logLock) { log.WriteLine(e.Data); log.Flush(); } Console.WriteLine("progress 0.08 " + e.Data); } };
            child.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) { lock (logLock) { log.WriteLine(e.Data); log.Flush(); } Console.Error.WriteLine(e.Data); } };
            child.BeginOutputReadLine();
            child.BeginErrorReadLine();
            child.WaitForExit();
            child.WaitForExit();
            if (child.ExitCode != 0)
            {
                Console.Error.WriteLine("wrong-input game NUP validation or extraction failed. See recompile.log for details.");
                return child.ExitCode;
            }
        }

        if (!File.Exists(Path.Combine(stage, "exefs", "main")) || !Directory.Exists(Path.Combine(stage, "romfs")))
        {
            Console.Error.WriteLine("wrong-input game This NUP does not contain both exefs/main and romfs.");
            return 2;
        }
        int result = CompileExtractedGame(stage, data, fingerprint);
        if (result == 0) DeleteOwnedDirectory(data, stage);
        return result;
    }

    private static bool EnsureToolchain(string data, out string toolRoot, out int failureCode)
    {
        failureCode = 1;
        string installRoot = AppDomain.CurrentDomain.BaseDirectory;
        string bundledTools = Path.Combine(installRoot, "SwitchRecomp");
        toolRoot = Path.Combine(data, "switchrecomp-tools");
        if (!Directory.Exists(bundledTools) || !File.Exists(Path.Combine(bundledTools, "switchrecomp.py")))
        {
            Console.Error.WriteLine("wrong-input game The RecompLauncher package is missing its SwitchRecomp tools. Install the latest package.");
            failureCode = 2;
            return false;
        }

        Console.WriteLine("progress 0.05 Preparing the local recompilation tools");
        if (!Directory.Exists(Path.Combine(toolRoot, "python")) || !File.Exists(Path.Combine(toolRoot, "gcc", "Library", "bin", "x86_64-w64-mingw32-gcc.exe")))
        {
            if (!ConfirmToolchainDownload())
            {
                Console.Error.WriteLine("wrong-input game Setup cancelled. Recompilation tools were not downloaded.");
                failureCode = 2;
                return false;
            }
            CopyTree(bundledTools, toolRoot, true);
            if (!RunInstaller(Path.Combine(toolRoot, "Install.bat"), toolRoot)) return false;
        }

        string python = Path.Combine(toolRoot, "python", "python.exe");
        string compiler = Path.Combine(toolRoot, "gcc", "Library", "bin", "x86_64-w64-mingw32-gcc.exe");
        if (!File.Exists(python) || !File.Exists(compiler))
        {
            Console.Error.WriteLine("wrong-input game The local Python/GCC setup is incomplete. Run setup again and keep the network connection available.");
            return false;
        }

        // Repair the tool files left by earlier packages without touching downloaded Python/GCC.
        CopyTree(bundledTools, toolRoot, false, true);
        failureCode = 0;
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

    private static string HashFile(string path)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }

    private static void DeleteOwnedDirectory(string parent, string target)
    {
        string fullParent = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string fullTarget = Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!String.Equals(Path.GetDirectoryName(fullTarget).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), fullParent, StringComparison.OrdinalIgnoreCase) ||
            !String.Equals(Path.GetFileName(fullTarget), "nup-import", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to remove a folder outside the NUP staging area.");
        if (Directory.Exists(fullTarget)) Directory.Delete(fullTarget, true);
    }

    private static int Play(string data, string extraArgs)
    {
        string basePath = AppDomain.CurrentDomain.BaseDirectory;
        string target = Path.Combine(data, ManagedCopyName);
        string runtimeSource = Path.Combine(basePath, RuntimeFile);
        string runtime = Path.Combine(target, RuntimeFile);
        string reason;
        if (!File.Exists(runtimeSource)) throw new FileNotFoundException("The SwitchRecomp runtime is missing from this release folder.", runtimeSource);
        MigrateLegacyManagedPair(target);
        if (!IsPreparedFolder(target, out reason)) throw new InvalidDataException("Game files are not set up: " + reason);

        // The runtime resolves its code DLL and data folder from its own basename.
        // Copy the runtime beside the matched Art-of-Balance sidecar files.
        Directory.CreateDirectory(target);
        File.Copy(runtimeSource, runtime, true);
        string iniSource = Path.Combine(basePath, Path.ChangeExtension(RuntimeFile, ".ini"));
        if (File.Exists(iniSource))
            File.Copy(iniSource, Path.Combine(target, Path.ChangeExtension(RuntimeFile, ".ini")), true);

        var args = new StringBuilder();
        if (!String.IsNullOrEmpty(extraArgs)) args.Append(" ").Append(extraArgs);
        var start = new ProcessStartInfo(runtime, args.ToString());
        start.WorkingDirectory = target;
        start.UseShellExecute = false;
        start.EnvironmentVariables["RECOMPLAUNCHER_DATA"] = data;
        using (Process child = Process.Start(start))
        {
            child.WaitForExit();
            return child.ExitCode;
        }
    }

    private static void MigrateLegacyIni()
    {
        string root = AppDomain.CurrentDomain.BaseDirectory;
        string current = Path.Combine(root, Path.ChangeExtension(RuntimeFile, ".ini"));
        string legacy = Path.Combine(root, LegacyIniFile);
        if (!File.Exists(current) && File.Exists(legacy)) File.Copy(legacy, current);
    }

    private static void MigrateLegacyManagedPair(string target)
    {
        string oldCode = Path.Combine(target, LegacyCodeFile);
        string oldData = Path.Combine(target, LegacyDataFolder);
        string newCode = Path.Combine(target, CodeFile);
        string newData = Path.Combine(target, DataFolder);
        if (!File.Exists(oldCode) || !Directory.Exists(Path.Combine(oldData, "romfs"))) return;

        if (!File.Exists(newCode)) File.Copy(oldCode, newCode);
        // Merge missing files into a partially migrated directory as well.
        CopyTree(oldData, newData, true, false);
        string oldSave = Path.Combine(oldData, "save", "user");
        string newSave = Path.Combine(newData, "save", "user");
        if (Directory.Exists(oldSave)) CopyTree(oldSave, newSave, true, false);

        if (File.Exists(newCode) && Directory.Exists(Path.Combine(newData, "romfs")))
        {
            if (File.Exists(oldCode))
            {
                string retiredCode = oldCode + ".legacy-" + DateTime.UtcNow.Ticks.ToString();
                File.Move(oldCode, retiredCode);
            }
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
