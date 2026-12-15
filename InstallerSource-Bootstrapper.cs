using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

internal static class Bootstrapper
{
    private const string AppName = "Art of Balance Switch PC-Port by edremix";

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string destination = PickDestination();
        if (destination == null) return;

#if !WITH_GAME_FILES
        string sourceCode = PickGameFiles();
        if (sourceCode == null) return;
#endif

        using (var form = new Form())
        {
            form.Text = AppName + " — Setup";
            form.StartPosition = FormStartPosition.CenterScreen;
            form.Width = 430;
            form.Height = 125;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.ControlBox = false;
            var label = new Label { Left = 18, Top = 14, Width = 380, Text = "Installing files. Please wait…" };
            var progress = new ProgressBar { Left = 18, Top = 45, Width = 380, Height = 22, Style = ProgressBarStyle.Marquee };
            form.Controls.Add(label);
            form.Controls.Add(progress);
            form.Shown += delegate { form.BeginInvoke((Action)delegate { Install(destination
#if !WITH_GAME_FILES
                , sourceCode
#endif
                ); form.Close(); }); };
            Application.Run(form);
        }
    }

    private static string PickDestination()
    {
        string defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);
        Directory.CreateDirectory(defaultPath);
        using (var picker = new FolderBrowserDialog())
        {
            picker.Description = "Choose the installation folder for " + AppName;
            picker.SelectedPath = defaultPath;
            picker.ShowNewFolderButton = true;
            return picker.ShowDialog() == DialogResult.OK ? picker.SelectedPath : null;
        }
    }

#if !WITH_GAME_FILES
    private static string PickGameFiles()
    {
        using (var picker = new OpenFileDialog())
        {
            picker.Title = "Select Aob-Audio-Update_code.dll from your prepared game-files folder";
            picker.Filter = "Recompiled game code (Aob-Audio-Update_code.dll)|Aob-Audio-Update_code.dll";
            picker.CheckFileExists = true;
            if (picker.ShowDialog() != DialogResult.OK) return null;
            string dataPath = Path.Combine(Path.GetDirectoryName(picker.FileName), "Aob-Audio-Update_data");
            if (!Directory.Exists(Path.Combine(dataPath, "romfs")))
            {
                MessageBox.Show("The selected code file must be beside an Aob-Audio-Update_data folder containing romfs. A raw NSP/XCI file is not supported.", "Game files not found", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            return picker.FileName;
        }
    }
#endif

    private static void Install(string destination
#if !WITH_GAME_FILES
        , string sourceCode
#endif
        )
    {
        try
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
                    string root = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;
                    if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Invalid path in installer payload.");
                    if (String.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(target); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    entry.ExtractToFile(target, true);
                }
            }

#if !WITH_GAME_FILES
            string sourceData = Path.Combine(Path.GetDirectoryName(sourceCode), "Aob-Audio-Update_data");
            File.Copy(sourceCode, Path.Combine(destination, "Aob-Audio-Update_code.dll"), true);
            CopyDirectory(sourceData, Path.Combine(destination, "Aob-Audio-Update_data"));
#endif

            CreateShortcut(destination);
            MessageBox.Show("Installation complete.\r\n\r\nStart the game from the Start Menu or the installation folder.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Installation failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

#if !WITH_GAME_FILES
    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (string folder in Directory.GetDirectories(source)) CopyDirectory(folder, Path.Combine(destination, Path.GetFileName(folder)));
    }
#endif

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
