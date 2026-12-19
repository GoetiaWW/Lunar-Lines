using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Moon Sweep Guide Setup")]
[assembly: AssemblyCompany("By Dev.Goetia")]
[assembly: AssemblyVersion("1.1.1.0")]

public static class Setup
{
    const string Title = "Moon Sweep Guide  |  By Dev.Goetia";
    const string Url = "https://github.com/Andrew1431/MoonSweepers-BepInExPack/releases/download/v0.1.0/BepInExPack_MoonSweepers-0.1.0.zip";
    const string Hash = "0B17928D590930EFCEBABFEFFAB396406E5504A552A8616EE320E6931A5E21B1";
    const string Plugin = @"BepInEx\plugins\MoonSweepGuide\MoonSweepGuide.dll";
    static readonly string[] Parts = { "dotnet", "BepInEx", ".doorstop_version", "doorstop_config.ini", "winhttp.dll" };

    static bool Game(string path)
    {
        return File.Exists(Path.Combine(path,"MoonSweepers.exe")) &&
            File.Exists(Path.Combine(path,"GameAssembly.dll")) &&
            Directory.Exists(Path.Combine(path,"MoonSweepers_Data"));
    }

    public static string Find(string steam)
    {
        if (String.IsNullOrEmpty(steam)) return null;
        var roots = new List<string>{steam};
        string libraries = Path.Combine(steam,@"steamapps\libraryfolders.vdf");
        if (File.Exists(libraries))
            foreach (Match m in Regex.Matches(File.ReadAllText(libraries), "\"path\"\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase))
                roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        foreach (string root in roots)
        {
            string apps = Path.Combine(root,"steamapps");
            string acf = Path.Combine(apps,"appmanifest_5335510.acf");
            if (!File.Exists(acf)) continue;
            Match name = Regex.Match(File.ReadAllText(acf),"\"installdir\"\\s*\"([^\"/\\\\:]+)\"", RegexOptions.IgnoreCase);
            if (!name.Success || name.Groups[1].Value.StartsWith(".")) continue;
            string candidate = Path.GetFullPath(Path.Combine(apps,"common",name.Groups[1].Value));
            if (Game(candidate)) return candidate;
        }
        return null;
    }

    public static string Detect()
    {
        return Find(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string)
            ?? Find(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath",null) as string)
            ?? Find(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
    }

    static bool Exists(string path) { return Directory.Exists(path) || File.Exists(path); }
    static string Digest(Stream s)
    {
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(s)).Replace("-","");
    }
    static string FileHash(string path) { using (var f = File.OpenRead(path)) return Digest(f); }
    static Stream Payload() { return typeof(Setup).Assembly.GetManifestResourceStream("Guide"); }

    public static bool AlreadyInstalled(string game)
    {
        if (!Game(game)) throw new IOException("Select the folder containing MoonSweepers.exe.");
        string dll = Path.Combine(game,Plugin);
        if (File.Exists(dll))
            using (var payload = Payload())
                if (FileHash(dll)==Digest(payload) && File.Exists(Path.Combine(game,"winhttp.dll")) &&
                    File.Exists(Path.Combine(game,@"BepInEx\core\BepInEx.Unity.IL2CPP.dll")) &&
                    File.Exists(Path.Combine(game,@"dotnet\coreclr.dll")) && File.Exists(Path.Combine(game,"doorstop_config.ini"))) return true;
        foreach (string part in Parts)
            if (Exists(Path.Combine(game,part))) throw new IOException("Existing loader or files detected ("+part+"). Nothing was overwritten. Use the plugin-only ZIP with a compatible loader.");
        foreach (string part in new[]{"MelonLoader","version.dll","dinput8.dll","Mods"})
            if (Exists(Path.Combine(game,part))) throw new IOException("Another mod setup may be present. Use the manual instructions on GitHub.");
        return false;
    }

    public static void Download(string zip)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        using (var client = new WebClient())
        {
            client.Headers["User-Agent"]="MoonSweepGuide-Setup/1.1.1";
            client.DownloadFile(Url,zip);
        }
    }

    public static void Install(string game, string zip)
    {
        if (AlreadyInstalled(game)) return;
        string stage = Path.Combine(game,".guide-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        var moved = new Stack<string>();
        try
        {
            using (var input = File.OpenRead(zip))
            {
                if (Digest(input)!=Hash) throw new IOException("Loader verification failed. Retry the download.");
                input.Position=0;
                using (var archive = new ZipArchive(input,ZipArchiveMode.Read))
                    archive.ExtractToDirectory(stage);
            }
            string pack = Path.Combine(stage,"BepInExPack");
            Directory.Move(Path.Combine(stage,"licenses"),Path.Combine(pack,@"BepInEx\licenses"));
            string dll = Path.Combine(pack,Plugin);
            Directory.CreateDirectory(Path.GetDirectoryName(dll));
            using (var output = new FileStream(dll,FileMode.CreateNew))
            using (var payload = Payload()) payload.CopyTo(output);
            using (var payload = Payload())
                if (Digest(payload)!=FileHash(dll)) throw new IOException("Plugin verification failed.");
            if (AlreadyInstalled(game)) return;
            foreach (string part in Parts)
            {
                string from = Path.Combine(pack,part), to = Path.Combine(game,part);
                if (Directory.Exists(from)) Directory.Move(from,to);
                else File.Move(from,to);
                moved.Push(part);
            }
            if (!AlreadyInstalled(game)) throw new IOException("Installation incomplete.");
        }
        catch
        {
            foreach (string part in moved)
            {
                string from = Path.Combine(game,part), to = Path.Combine(stage,part);
                if (Directory.Exists(from)) Directory.Move(from,to);
                else File.Move(from,to);
            }
            throw;
        }
        finally { try { Directory.Delete(stage,true); } catch (IOException) {} }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        try
        {
            if (!Environment.Is64BitOperatingSystem) throw new IOException("Windows x64 is required.");
            if (Process.GetProcessesByName("MoonSweepers").Length>0) throw new IOException("Close Moon Sweepers and run setup again.");
            string game = Detect();
            if (game==null)
                using (var picker = new FolderBrowserDialog {Description="Select your Moon Sweepers game folder", ShowNewFolderButton=false})
                {
                    if (picker.ShowDialog()!=DialogResult.OK) return;
                    game=picker.SelectedPath;
                }
            if (AlreadyInstalled(game)) { MessageBox.Show("Moon Sweep Guide is already installed.\n"+game,Title); return; }
            if (MessageBox.Show("Install Moon Sweep Guide and the unofficial BepInEx pack 0.1.0 here?\n\n"+game+
                "\n\nSetup downloads the loader from GitHub (39 MB). Both components run when the game starts. Multiplayer is unverified.",
                Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
            using (var progress = new Form { Text=Title, Width=430, Height=125, StartPosition=FormStartPosition.CenterScreen,
                FormBorderStyle=FormBorderStyle.FixedDialog, ControlBox=false })
            {
                progress.Controls.Add(new Label { Text="Downloading and verifying the loader, then installing…",Left=18,Top=14,Width=390 });
                progress.Controls.Add(new ProgressBar { Style=ProgressBarStyle.Marquee,Left=18,Top=45,Width=380 });
                Exception problem=null;
                progress.Shown += async delegate {
                    try {
                        await System.Threading.Tasks.Task.Run(delegate {
                            string zip=Path.GetTempFileName();
                            try {
                                Download(zip);
                                if (Process.GetProcessesByName("MoonSweepers").Length>0) throw new IOException("Close Moon Sweepers and retry.");
                                Install(game,zip);
                            } finally { File.Delete(zip); }
                        });
                    } catch(Exception e) { problem=e; }
                    progress.Close();
                };
                progress.ShowDialog();
                if (problem!=null) throw problem;
            }
            MessageBox.Show("Installed. Launch Moon Sweepers through Steam.\nThe first start can take a few minutes. Press F8 to toggle the guides.",Title);
        }
        catch (Exception e) { MessageBox.Show(e.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning); }
    }
}
