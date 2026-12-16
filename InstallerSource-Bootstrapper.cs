Attempting to perform the InitializeDefaultDrives operation on the 'FileSystem' provider failed.
using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

internal static class Bootstrapper
{
    private const string AppName = "Art of Balance Switch PC-Port by edremix";
    private static readonly Color Brown = Color.FromArgb(44, 27, 15);
    private static readonly Color Gold = Color.FromArgb(255, 197, 32);
    private static readonly Color Field = Color.FromArgb(31, 18, 10);
    private static TextBox exefsFolder;
    private static TextBox romfsFolder;
    private static TextBox installFolder;
    private static Label status;
    private static Button start;
    private static Button cancelButton;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(CreateWindow());
    }

    private static Form CreateWindow()
    {
        var form = new Form();
        form.Text = "Art of Balance Setup";
        form.StartPosition = FormStartPosition.CenterScreen;
        form.ClientSize = new Size(724, 480);
        form.MinimumSize = form.MaximumSize = new Size(740, 519);
        form.FormBorderStyle = FormBorderStyle.FixedSingle;
        form.MaximizeBox = false;
        form.BackColor = Brown;
        form.ForeColor = Color.White;
        try { form.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        var header = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = Color.FromArgb(55, 33, 18) };
        form.Controls.Add(header);
        var mark = new PictureBox { Left = 18, Top = 14, Width = 44, Height = 44, SizeMode = PictureBoxSizeMode.Zoom };
        try { mark.Image = Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap(); } catch { }
        header.Controls.Add(mark);
        header.Controls.Add(new Label { Left = 72, Top = 13, Width = 440, Height = 28, Text = "ART OF BALANCE  ·  PC PORT", Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = Gold });
        header.Controls.Add(new Label { Left = 73, Top = 43, Width = 360, Height = 20, Text = "Setup  ·  version 1.2.2", Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(210, 183, 151) });
        header.Controls.Add(new Label { Left = 568, Top = 24, Width = 125, Height = 24, Text = "WINDOWS  x64", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(210, 183, 151), TextAlign = ContentAlignment.MiddleRight });
        var stripe = new Panel { Left = 0, Top = 74, Width = 724, Height = 4, BackColor = Color.FromArgb(189, 47, 29) };
        form.Controls.Add(stripe);

        form.Controls.Add(new Label { Left = 16, Top = 94, Width = 688, Height = 38, Text = "Build Art of Balance from your own extracted Switch game files. The update must already be merged into RomFS.", Font = new Font("Segoe UI", 10), ForeColor = Color.White });

        var warning = new Panel { Left = 15, Top = 136, Width = 694, Height = 43, BackColor = Brown, BorderStyle = BorderStyle.FixedSingle };
        form.Controls.Add(warning);
        warning.Paint += delegate(object sender, PaintEventArgs e) { using (var p = new Pen(Gold, 2)) e.Graphics.DrawRectangle(p, 0, 0, warning.Width - 1, warning.Height - 1); };
        warning.Controls.Add(new Label { Left = 9, Top = 9, Width = 670, Height = 25, Text = "The selected folder contains game data. Use it only for your own copy; do not share or upload it.", Font = new Font("Segoe UI", 9), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft });

        form.Controls.Add(new Label { Left = 17, Top = 195, Width = 300, Height = 24, Text = "ExeFS folder", Font = new Font("Segoe UI", 9) });
        exefsFolder = MakeField(form, 333, 190, 283);
        AddBrowse(form, 624, 188, delegate { BrowseFolder(form, "Choose the ExeFS folder containing the game executable.", exefsFolder); });
        form.Controls.Add(new Label { Left = 17, Top = 229, Width = 300, Height = 24, Text = "RomFS folder (base + update merged)", Font = new Font("Segoe UI", 9) });
        romfsFolder = MakeField(form, 333, 224, 283);
        AddBrowse(form, 624, 222, delegate { BrowseFolder(form, "Choose the updated RomFS folder.", romfsFolder); });
        form.Controls.Add(new Label { Left = 17, Top = 277, Width = 300, Height = 24, Text = "Install folder", Font = new Font("Segoe UI", 9) });
        installFolder = MakeField(form, 333, 272, 283);
        installFolder.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);
        AddBrowse(form, 624, 270, delegate { BrowseInstallFolder(form); });

        form.Controls.Add(new Label { Left = 17, Top = 316, Width = 680, Height = 38, Text = "The setup compiles locally. Python/GCC downloads are confirmed before setup and verified by SHA-256.", Font = new Font("Segoe UI", 8), ForeColor = Color.FromArgb(208, 187, 165) });

        status = new Label { Left = 17, Top = 385, Width = 470, Height = 25, Text = "Ready to build and install.", Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(208, 187, 165) };
        form.Controls.Add(status);
        cancelButton = MakeButton("Cancel", 514, 435, 88, 34, false);
        cancelButton.Click += delegate { form.Close(); };
        form.Controls.Add(cancelButton);
        start = MakeButton("Start", 614, 435, 95, 34, true);
        start.Click += delegate { BeginInstall(form); };
        form.Controls.Add(start);
        form.AcceptButton = start;
        form.CancelButton = cancelButton;
        return form;
    }

    private static TextBox MakeField(Form form, int left, int top, int width)
    {
        var box = new TextBox { Left = left, Top = top, Width = width, Height = 27, BackColor = Field, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9) };
        form.Controls.Add(box);
        return box;
    }

    private static Button MakeButton(string text, int left, int top, int width, int height, bool primary)
    {
        var button = new Button { Left = left, Top = top, Width = width, Height = height, Text = text, FlatStyle = FlatStyle.Flat, BackColor = primary ? Gold : Color.FromArgb(72, 46, 28), ForeColor = primary ? Brown : Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), UseVisualStyleBackColor = false };
        button.FlatAppearance.BorderColor = primary ? Gold : Color.FromArgb(111, 77, 48);
        return button;
    }

    private static void AddBrowse(Form form, int left, int top, Action browse)
    {
        var button = MakeButton("Browse…", left, top, 85, 32, false);
        button.Click += delegate { browse(); };
        form.Controls.Add(button);
    }

    private static void BrowseFolder(Form form, string description, TextBox field)
    {
        using (var picker = new FolderBrowserDialog())
        {
            picker.Description = description;
            picker.ShowNewFolderButton = false;
            if (picker.ShowDialog(form) == DialogResult.OK) field.Text = picker.SelectedPath;
        }
    }

    private static void BrowseInstallFolder(Form form)
    {
        using (var picker = new FolderBrowserDialog())
        {
            picker.Description = "Choose where to install the PC port.";
            picker.SelectedPath = installFolder.Text;
            picker.ShowNewFolderButton = true;
            if (picker.ShowDialog(form) == DialogResult.OK) installFolder.Text = picker.SelectedPath;
        }
    }

    private static void BeginInstall(Form form)
    {
        if (String.IsNullOrWhiteSpace(exefsFolder.Text) || String.IsNullOrWhiteSpace(romfsFolder.Text) || String.IsNullOrWhiteSpace(installFolder.Text))
        {
            MessageBox.Show(form, "Choose the ExeFS folder, the updated RomFS folder, and an installation folder.", "Setup information missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        string exefs, romfs, destination;
        try
        {
            exefs = Path.GetFullPath(exefsFolder.Text.Trim());
            romfs = Path.GetFullPath(romfsFolder.Text.Trim());
            destination = Path.GetFullPath(installFolder.Text.Trim());
        }
        catch (Exception ex)
        {
            MessageBox.Show(form, "One of the selected paths is not valid. " + ex.Message, "Invalid folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        string resolvedExeFs = Directory.Exists(Path.Combine(exefs, "exefs")) ? Path.Combine(exefs, "exefs") : exefs;
        string resolvedRomFs = Directory.Exists(Path.Combine(romfs, "romfs")) ? Path.Combine(romfs, "romfs") : romfs;
        string inputError;
        if (!ValidateInputFolders(resolvedExeFs, resolvedRomFs, out inputError))
        {
            MessageBox.Show(form, inputError, "Game files not found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (String.Equals(exefs, destination, StringComparison.OrdinalIgnoreCase) ||
            destination.StartsWith(exefs.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            String.Equals(romfs, destination, StringComparison.OrdinalIgnoreCase) ||
            destination.StartsWith(romfs.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(form, "Choose an installation folder outside the selected game folders.", "Choose another folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        start.Enabled = false;
        cancelButton.Enabled = false;
        form.ControlBox = false;
        status.Text = "Copying your selected game folders…";
        Application.DoEvents();
        try
        {
            EnsureNoReparsePoints(destination);
            if (File.Exists(Path.Combine(destination, "AobRecompLauncher.exe")) ||
                Directory.Exists(Path.Combine(destination, "SwitchRecomp")) ||
                Directory.Exists(Path.Combine(destination, ".aob-setup-work")))
                throw new IOException("The selected folder contains a setup workspace from an earlier build. Choose an empty install folder or remove that incomplete setup workspace first.");
            InstallPayload(destination);
            string work = Path.Combine(destination, ".aob-setup-work");
            if (Directory.Exists(work)) throw new IOException("A previous setup workspace already exists. Move it out of the installation folder and try again.");
            string source = Path.Combine(work, "source");
            Directory.CreateDirectory(source);
            CopyDirectory(resolvedExeFs, Path.Combine(source, "exefs"));
            CopyDirectory(resolvedRomFs, Path.Combine(source, "romfs"));
            RunLocalRecompiler(form, destination, source, work);
            string output = Path.Combine(work, "game-files");
            string compiledCode = Path.Combine(output, "Aob-Audio-Update_code.dll");
            string compiledData = Path.Combine(output, "Aob-Audio-Update_data");
            if (!File.Exists(compiledCode) || !Directory.Exists(Path.Combine(compiledData, "romfs")))
                throw new InvalidDataException("The local build did not produce the expected game code and RomFS output. Review the build log in the setup workspace.");
            RejectReparsePoint(compiledCode);
            CopyDirectory(compiledData, Path.Combine(destination, "Aob-Audio-Update_data"));
            File.Copy(compiledCode, Path.Combine(destination, "Aob-Audio-Update_code.dll"), true);
            SafeDeleteTree(work);
            SafeDeleteTree(Path.Combine(destination, "SwitchRecomp"));
            string bridge = Path.Combine(destination, "AobRecompLauncher.exe");
            if (File.Exists(bridge)) File.Delete(bridge);
            CreateShortcut(destination);
            status.Text = "Build and installation complete.";
            MessageBox.Show(form, "Build and installation complete.\r\n\r\nStart the game from the Start Menu or installation folder.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            status.Text = "Installation failed.";
            MessageBox.Show(form, ex.Message, "Installation failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            form.ControlBox = true;
            start.Enabled = true;
            cancelButton.Enabled = true;
        }
    }

    private static bool ValidateInputFolders(string exefs, string romfs, out string error)
    {
        error = null;
        if (!Directory.Exists(exefs) || !Directory.Exists(romfs))
        {
            error = "Choose existing ExeFS and RomFS folders.";
            return false;
        }
        try
        {
            RejectReparsePoint(exefs);
            RejectReparsePoint(romfs);
            if (!File.Exists(Path.Combine(exefs, "main")))
            {
                error = "The selected ExeFS folder must contain a file named main. Select the folder that contains it.";
                return false;
            }
            if (Directory.GetFileSystemEntries(romfs).Length == 0)
            {
                error = "The selected RomFS folder is empty.";
                return false;
            }
        }
        catch (Exception ex) { error = ex.Message; return false; }
        return true;
    }

    private static void RunLocalRecompiler(Form form, string installRoot, string source, string data)
    {
        string compiler = Path.Combine(installRoot, "AobRecompLauncher.exe");
        if (!File.Exists(compiler) || !File.Exists(Path.Combine(installRoot, "SwitchRecomp", "switchrecomp.py")))
            throw new FileNotFoundException("The installer is missing the local recompilation tools.");
        status.Text = "Compiling the game locally. This may take several minutes…";
        Application.DoEvents();
        string args = "--prepare --game=" + QuoteArg(source) + " --romfs=" + QuoteArg(Path.Combine(source, "romfs")) + " --data=" + QuoteArg(data);
        var startInfo = new System.Diagnostics.ProcessStartInfo(compiler, args);
        startInfo.WorkingDirectory = installRoot;
        startInfo.UseShellExecute = false;
        startInfo.CreateNoWindow = true;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        using (var child = new System.Diagnostics.Process())
        {
            child.StartInfo = startInfo;
            child.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) SetStatus(form, e.Data); };
            child.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) SetStatus(form, e.Data); };
            child.Start();
            child.BeginOutputReadLine();
            child.BeginErrorReadLine();
            while (!child.WaitForExit(100)) Application.DoEvents();
            child.WaitForExit();
            if (child.ExitCode != 0)
                throw new InvalidOperationException("Local recompilation did not complete. Review the build log at " + Path.Combine(data, "recompile.log"));
        }
    }

    private static void SetStatus(Form form, string message)
    {
        if (form.IsDisposed) return;
        try { form.BeginInvoke((Action)delegate { if (!form.IsDisposed) status.Text = message; }); } catch { }
    }

    private static string QuoteArg(string value)
    {
        return "\"" + value.Replace("\"", "\\\"") + "\"";
    }

    private static void InstallPayload(string destination)
    {
        Directory.CreateDirectory(destination);
        Assembly assembly = Assembly.GetExecutingAssembly();
        string resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith("payload.zip", StringComparison.OrdinalIgnoreCase));
        using (Stream stream = assembly.GetManifestResourceStream(resource))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
        {
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string target = Path.GetFullPath(Path.Combine(destination, entry.FullName));
                string root = Path.GetFullPath(destination).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Invalid path in installer payload.");
                if (String.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(target); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                entry.ExtractToFile(target, true);
            }
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        RejectReparsePoint(source);
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
        {
            RejectReparsePoint(file);
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        }
        foreach (string folder in Directory.GetDirectories(source))
        {
            RejectReparsePoint(folder);
            CopyDirectory(folder, Path.Combine(destination, Path.GetFileName(folder)));
        }
    }

    private static void EnsureNoReparsePoints(string path)
    {
        Directory.CreateDirectory(path);
        RejectReparsePoint(path);
        foreach (string file in Directory.GetFiles(path, "*", SearchOption.TopDirectoryOnly)) RejectReparsePoint(file);
        foreach (string folder in Directory.GetDirectories(path, "*", SearchOption.TopDirectoryOnly))
        {
            RejectReparsePoint(folder);
            EnsureNoReparsePoints(folder);
        }
    }

    private static void RejectReparsePoint(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("For safety, this setup does not follow symbolic links or junctions: " + path);
    }

    private static void SafeDeleteTree(string path)
    {
        if (!Directory.Exists(path)) return;
        EnsureNoReparsePoints(path);
        Directory.Delete(path, true);
    }

    private static void CreateShortcut(string destination)
    {
        try
        {
            string menu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs");
            Directory.CreateDirectory(menu);
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            dynamic shell = Activator.CreateInstance(shellType);
            dynamic link = shell.CreateShortcut(Path.Combine(menu, AppName + ".lnk"));
            link.TargetPath = Path.Combine(destination, "Aob-Launcher.cmd");
            link.WorkingDirectory = destination;
            link.IconLocation = Path.Combine(destination, "ArtOfBalance.ico");
            link.Description = AppName;
            link.Save();
        }
        catch { }
    }
}

