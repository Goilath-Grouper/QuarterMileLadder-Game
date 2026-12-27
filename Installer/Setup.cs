// The installer for people who only want to play. It is a small program that fetches the newest version from the players'
// GitHub page, checks it, puts it in a folder that belongs to the person using it, and makes shortcuts. No administrator needed.
// It also removes the game again: Windows starts it with /uninstall from Settings > Apps.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// so Windows gives it the ways of a current program: long paths and secure connections
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.6.2", FrameworkDisplayName = ".NET Framework 4.6.2")]

static class Game
{
#if TEST
    public static string Repo = Environment.GetEnvironmentVariable("QML_TEST_REPO");
#else
    public const string Repo = "https://github.com/Goilath-Grouper/QuarterMileLadder-Game";
#endif
    public const string Title = "Quarter Mile Ladder", Exe = "QuarterMileLadder.exe", Inner = "QuarterMileLadder", Remover = "Uninstall.exe";
    public const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\QuarterMileLadder";

    public static string Usual { get { return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), Title); } }

    // where it is already, or where it would normally go
    public static string Where()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key))
            {
                string at = k == null ? null : k.GetValue("InstallLocation") as string;
                if (!string.IsNullOrEmpty(at) && IsGame(at)) return at;
            }
        }
        catch (Exception) { }
        return Usual;
    }

    public static bool IsGame(string dir) { return File.Exists(Path.Combine(dir, Exe)) && Directory.Exists(Path.Combine(dir, Inner)); }

    public static bool IsEmpty(string dir) { return !Directory.Exists(dir) || Directory.GetFileSystemEntries(dir).Length == 0; }

    public static string Version(string dir)
    {
        try { return File.ReadAllText(Path.Combine(Path.Combine(dir, Inner), "Version.txt")).Trim(); } catch (Exception) { return ""; }
    }

    // only the copy in this folder: the same game could be running from somewhere else
    public static List<Process> Running(string dir)
    {
        List<Process> found = new List<Process>();
        string root = Path.GetFullPath(dir).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        foreach (string name in new string[] { "QuarterMileLadder", "QuarterMileLadder-Win64-Shipping" })
        {
            foreach (Process p in Process.GetProcessesByName(name))
            {
                try { if (p.MainModule.FileName.StartsWith(root, StringComparison.OrdinalIgnoreCase)) found.Add(p); } catch (Exception) { }
            }
        }
        return found;
    }

    public static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Title + ".lnk"); } }
    public static string MenuLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Title + ".lnk"); } }

    public static void Link(string at, string dir)
    {
        Type shell = Type.GetTypeFromProgID("WScript.Shell");
        if (shell == null) return;
        object host = Activator.CreateInstance(shell);
        object link = shell.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, host, new object[] { at });
        Type t = link.GetType();
        string exe = Path.Combine(dir, Exe);
        t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { exe });
        t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { dir });
        t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { exe + ",0" });
        t.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
    }

    // Windows and virus scanners can hold on to a file for a moment, so each step gets a few tries
    public static void Patiently(Action act)
    {
        for (int go = 0; ; go++)
        {
            try { act(); return; }
            catch (IOException) { if (go >= 12) throw; }
            catch (UnauthorizedAccessException) { if (go >= 12) throw; }
            Thread.Sleep(500);
        }
    }

    public static void Move(string from, string to) { Patiently(delegate { if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to); }); }

    public static void Remove(string path)
    {
        Patiently(delegate
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
            else if (File.Exists(path)) { File.SetAttributes(path, FileAttributes.Normal); File.Delete(path); }
        });
    }
}

class Trouble : Exception { public Trouble(string why) : base(why) { } }
class Stopped : Exception { }

// Everything the installer does, apart from the window
class Work
{
    public string Dir;
    public bool Desktop = true, Menu = true;
    public Action<int, string> Say = delegate { };      // how far along, 0 to 100, and what is going on
    public volatile bool Stop;
    public string Got = "";

    void Check() { if (Stop) throw new Stopped(); }

    static HttpWebRequest Ask(string url)
    {
        HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
        r.UserAgent = "QuarterMileLadder-Setup";
        r.Timeout = 30000;
        r.ReadWriteTimeout = 30000;
        return r;
    }

    static string Value(string json, string name, string shape)
    {
        Match m = Regex.Match(json, "\"" + name + "\"\\s*:\\s*\"?(" + shape + ")\"?\\s*[,}]");
        if (!m.Success) throw new Trouble("The download page gave an answer that makes no sense. Try again later.");
        return m.Groups[1].Value;
    }

    public void Install()
    {
        Dir = Path.GetFullPath(Dir);
        bool had = Game.IsGame(Dir);
        if (!had && !Game.IsEmpty(Dir)) throw new Trouble("That folder already has other things in it. Pick an empty folder.");
        bool made = !Directory.Exists(Dir);
        try { Directory.CreateDirectory(Dir); string probe = Path.Combine(Dir, ".try"); File.WriteAllText(probe, ""); File.Delete(probe); }
        catch (Exception) { throw new Trouble("Windows won't let this program write in that folder. Pick another one."); }
        string work = Path.Combine(Dir, ".setup"), fresh = Path.Combine(work, "new"), old = Path.Combine(work, "old");
        List<string> placed = new List<string>(), moved = new List<string>();
        bool swapping = false;
        try
        {
            Game.Remove(work);
            Directory.CreateDirectory(fresh);
            Say(0, "Looking for the newest version...");
            string json;
            try { using (WebResponse a = Ask(Game.Repo + "/releases/latest/download/latest.json").GetResponse()) using (StreamReader s = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) json = s.ReadToEnd(); }
            catch (WebException e) { throw new Trouble(e.Response is HttpWebResponse && ((HttpWebResponse)e.Response).StatusCode == HttpStatusCode.NotFound ? "There is no version to download right now. Try again later." : "The download page can't be reached. Check your internet connection and try again."); }
            string version = Value(json, "version", @"\d+\.\d+\.\d+"), file = Value(json, "file", @"[A-Za-z0-9._-]+\.zip"), hash = Value(json, "sha256", "[0-9a-fA-F]{64}");
            long size = long.Parse(Value(json, "size", @"\d{1,15}"));
            string drive = Path.GetPathRoot(Dir);
            try { long free = new DriveInfo(drive).AvailableFreeSpace, need = size * 3; if (free < need) throw new Trouble("There isn't enough room on " + drive + " The game needs " + Math.Ceiling(need / 1073741824.0) + " GB free while it installs."); }
            catch (ArgumentException) { }
            catch (IOException) { }

            string zip = Path.Combine(work, "game.zip");
            string sum = Fetch(Game.Repo + "/releases/download/v" + version + "/" + file, zip, size, version);
            if (!string.Equals(sum, hash, StringComparison.OrdinalIgnoreCase)) throw new Trouble("The download was damaged on the way. Try again.");
            Unpack(zip, fresh);
            Game.Remove(zip);
            if (!Game.IsGame(fresh) || Game.Version(fresh) == "") throw new Trouble("The download is missing part of the game. Try again later.");
            Check();
            if (Game.Running(Dir).Count > 0) throw new Trouble("The game is open. Close it and press Install again.");

            Say(97, "Putting everything in place...");
            Directory.CreateDirectory(old);
            swapping = true;
            foreach (string item in Directory.GetFileSystemEntries(fresh))
            {
                string name = Path.GetFileName(item), there = Path.Combine(Dir, name);
                if (Directory.Exists(there) || File.Exists(there)) { Game.Move(there, Path.Combine(old, name)); moved.Add(name); }
                Game.Move(item, there);
                placed.Add(name);
            }
            string kept = Path.Combine(Path.Combine(old, Game.Inner), "Saved"), saved = Path.Combine(Path.Combine(Dir, Game.Inner), "Saved"); // picture settings and pictures
            if (Directory.Exists(kept) && !Directory.Exists(saved)) Game.Move(kept, saved);
            swapping = false;
            Got = version;
        }
        catch (Exception)
        {
            if (swapping)
            {
                foreach (string name in placed) try { Game.Remove(Path.Combine(Dir, name)); } catch (Exception) { }
                foreach (string name in moved) try { Game.Move(Path.Combine(old, name), Path.Combine(Dir, name)); } catch (Exception) { }
            }
            bool safe = true; // a part of the old version that couldn't go back stays where it is
            foreach (string name in moved) if (swapping && Directory.Exists(old) && (Directory.Exists(Path.Combine(old, name)) || File.Exists(Path.Combine(old, name)))) safe = false;
            if (safe) try { Game.Remove(work); if (made && Game.IsEmpty(Dir)) Directory.Delete(Dir); } catch (Exception) { }
            throw;
        }
        try { Game.Remove(work); } catch (Exception) { }
        Register();
        Say(100, "");
    }

    // carries on where it stopped if the connection drops
    string Fetch(string url, string to, long size, string version)
    {
        using (SHA256 sha = SHA256.Create()) using (FileStream o = File.Create(to))
        {
            byte[] b = new byte[1 << 17];
            long have = 0;
            Stopwatch clock = Stopwatch.StartNew();
            long shown = -1000;
            for (int fails = 0; have < size;)
            {
                Check();
                try
                {
                    HttpWebRequest r = Ask(url);
                    if (have > 0) r.AddRange(have);
                    using (HttpWebResponse a = (HttpWebResponse)r.GetResponse()) using (Stream s = a.GetResponseStream())
                    {
                        if (have > 0 && a.StatusCode != HttpStatusCode.PartialContent) throw new Trouble("The connection dropped and couldn't be picked up again. Try again.");
                        for (int n; (n = s.Read(b, 0, b.Length)) > 0;)
                        {
                            Check();
                            have += n;
                            if (have > size) throw new Trouble("The download was damaged on the way. Try again.");
                            o.Write(b, 0, n);
                            sha.TransformBlock(b, 0, n, null, 0);
                            fails = 0;
                            if (clock.ElapsedMilliseconds - shown > 200)
                            {
                                shown = clock.ElapsedMilliseconds;
                                Say((int)(1 + 79 * have / size), string.Format("Downloading version {0}: {1:N0} of {2:N0} MB", version, have / 1048576.0, size / 1048576.0));
                            }
                        }
                    }
                    if (have < size) throw new IOException("cut short");
                }
                catch (Exception e)
                {
                    HttpWebResponse no = e is WebException ? ((WebException)e).Response as HttpWebResponse : null;
                    if (no != null && no.StatusCode == HttpStatusCode.NotFound) throw new Trouble("Version " + version + " is still being posted. Try again later.");
                    if (!(e is WebException || e is IOException) || ++fails > 5) { if (e is WebException || e is IOException) throw new Trouble("The download stopped. Check your internet connection and try again."); throw; }
                    Say((int)(1 + 79 * have / size), "The connection dropped. Trying again...");
                    for (int i = 0; i < 20 * fails; i++) { Check(); Thread.Sleep(100); }
                }
            }
            sha.TransformFinalBlock(b, 0, 0);
            return BitConverter.ToString(sha.Hash).Replace("-", "");
        }
    }

    // the zip has one folder in it; what is inside that folder is the game
    void Unpack(string zip, string to)
    {
        string root = Path.GetFullPath(to).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        try
        {
            using (FileStream f = File.OpenRead(zip)) using (ZipArchive z = new ZipArchive(f, ZipArchiveMode.Read))
            {
                long all = 1, done = 0;
                foreach (ZipArchiveEntry e in z.Entries) all += e.Length;
                byte[] b = new byte[1 << 17];
                foreach (ZipArchiveEntry e in z.Entries)
                {
                    string name = e.FullName.Replace('\\', '/');
                    int cut = name.IndexOf('/');
                    if (cut < 0 || cut == name.Length - 1) continue;
                    string at = Path.GetFullPath(Path.Combine(to, name.Substring(cut + 1).Replace('/', Path.DirectorySeparatorChar)));
                    if (!at.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new Trouble("The download has a file in it that doesn't belong there, so nothing was installed.");
                    if (name.EndsWith("/")) { Directory.CreateDirectory(at); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(at));
                    using (Stream s = e.Open()) using (FileStream o = File.Create(at))
                    {
                        for (int n; (n = s.Read(b, 0, b.Length)) > 0;) { Check(); o.Write(b, 0, n); done += n; Say((int)(80 + 16 * done / all), "Unpacking..."); }
                    }
                }
            }
        }
        catch (InvalidDataException) { throw new Trouble("The download was damaged on the way. Try again."); }
        catch (PathTooLongException) { throw new Trouble("The path to that folder is too long. Pick one closer to the top of the drive."); }
        catch (IOException e) { throw new Trouble("The game couldn't be unpacked: " + e.Message); }
    }

    // shortcuts and the entry under Settings > Apps. The game works without any of these, so none of them can stop the install
    void Register()
    {
        try { if (Desktop) Game.Link(Game.DesktopLink, Dir); } catch (Exception) { }
        try { if (Menu) Game.Link(Game.MenuLink, Dir); } catch (Exception) { }
        try
        {
            string me = Assembly.GetExecutingAssembly().Location, remover = Path.Combine(Dir, Game.Remover);
            if (!string.Equals(Path.GetFullPath(me), Path.GetFullPath(remover), StringComparison.OrdinalIgnoreCase)) File.Copy(me, remover, true);
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Game.Key))
            {
                k.SetValue("DisplayName", Game.Title);
                k.SetValue("Publisher", "Goilath-Grouper");
                k.SetValue("DisplayIcon", Path.Combine(Dir, Game.Exe));
                k.SetValue("InstallLocation", Dir);
                k.SetValue("UninstallString", "\"" + remover + "\" /uninstall");
                k.SetValue("URLInfoAbout", Game.Repo);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }
        catch (Exception) { }
    }

    // takes away what the installer and the updates put there, and nothing else that may be in the folder
    public static void Uninstall(string dir)
    {
        if (!Game.IsGame(dir)) throw new Trouble("The game isn't in " + dir + " any more.");
        if (Game.Running(dir).Count > 0) throw new Trouble("The game is open. Close it and try again.");
        List<string> mine = new List<string>(new string[] { "Engine", Game.Inner, Game.Exe, "Read me.txt", "Credits.txt", "NOTICES.txt", "NVIDIA RTX SDK EULA.pdf", ".setup", Game.Remover });
        foreach (string f in Directory.GetFiles(dir, "Manifest_*.txt")) mine.Add(Path.GetFileName(f));
        foreach (string name in mine) Game.Remove(Path.Combine(dir, name));
        try { if (Game.IsEmpty(dir)) Directory.Delete(dir); } catch (Exception) { }
        foreach (string link in new string[] { Game.DesktopLink, Game.MenuLink }) try { File.Delete(link); } catch (Exception) { }
        try { Registry.CurrentUser.DeleteSubKeyTree(Game.Key, false); } catch (Exception) { }
    }
}

class Window : Form
{
    static readonly Color Night = Color.FromArgb(14, 10, 30), Card = Color.FromArgb(33, 24, 66), Cyan = Color.FromArgb(34, 229, 255), Pink = Color.FromArgb(255, 43, 214), Soft = Color.FromArgb(190, 180, 220), Red = Color.FromArgb(255, 110, 130);
    readonly Label text = new Label(), ask = new Label();
    readonly TextBox place = new TextBox();
    readonly Button browse = new Button(), main = new Button(), other = new Button();
    readonly CheckBox desk = new CheckBox(), menu = new CheckBox();
    readonly Panel track = new Panel(), bar = new Panel();
    readonly BackgroundWorker job = new BackgroundWorker();
    Work work;
    bool done, closing;

    public Window()
    {
        Text = Game.Title + " Setup";
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(560, 352);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Night;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.75f);
        try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch (Exception) { }

        Label title = new Label();
        title.Text = "QUARTER MILE LADDER";
        title.Font = new Font("Segoe UI", 21f, FontStyle.Bold);
        title.ForeColor = Pink;
        title.SetBounds(26, 20, 508, 44);
        ask.SetBounds(29, 78, 502, 22);
        ask.Text = "Install in this folder:";
        place.SetBounds(30, 104, 396, 27);
        place.BackColor = Card;
        place.ForeColor = Color.White;
        place.BorderStyle = BorderStyle.FixedSingle;
        place.AccessibleName = "Folder to install in";
        Dress(browse, "Browse...", Card, Color.White);
        browse.SetBounds(436, 102, 94, 29);
        desk.Text = "Put a shortcut on the desktop";
        desk.Checked = true;
        desk.SetBounds(30, 146, 500, 26);
        menu.Text = "Add it to the Start menu";
        menu.Checked = true;
        menu.SetBounds(30, 174, 500, 26);
        text.SetBounds(29, 210, 502, 48);
        text.ForeColor = Soft;
        track.SetBounds(30, 262, 500, 10);
        track.BackColor = Card;
        track.Visible = false;
        bar.SetBounds(0, 0, 0, 10);
        bar.BackColor = Cyan;
        track.Controls.Add(bar);
        Dress(main, "Install", Cyan, Night);
        main.Font = new Font(Font, FontStyle.Bold);
        main.SetBounds(390, 292, 140, 38);
        Dress(other, "Cancel", Card, Color.White);
        other.SetBounds(280, 292, 100, 38);
        Controls.AddRange(new Control[] { title, ask, place, browse, desk, menu, text, track, other, main });
        place.TabIndex = 0; browse.TabIndex = 1; desk.TabIndex = 2; menu.TabIndex = 3; other.TabIndex = 5; main.TabIndex = 4;
        AcceptButton = main;
        CancelButton = other;

        place.Text = Game.Where();
        place.TextChanged += delegate { Hint(); };
        Hint();
        browse.Click += delegate
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "Pick a folder for the game";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string at = d.SelectedPath;
                place.Text = Game.IsGame(at) || Game.IsEmpty(at) ? at : Path.Combine(at, Game.Title); // never loose among other things
            }
        };
        main.Click += delegate { if (done) Play(); else Go(); };
        other.Click += delegate { Close(); };
        job.DoWork += delegate { work.Install(); };
        job.RunWorkerCompleted += Finished;
        FormClosing += delegate(object s, FormClosingEventArgs e)
        {
            if (!job.IsBusy) return;
            e.Cancel = true; // it closes itself once the half-finished files are gone
            if (closing) return;
            if (e.CloseReason == CloseReason.UserClosing && MessageBox.Show(this, "Stop installing?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (!job.IsBusy) return;
            closing = true;
            work.Stop = true;
            Tell("Stopping...", Soft);
        };
    }

    static void Dress(Button b, string words, Color back, Color ink)
    {
        b.Text = words;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = back;
        b.ForeColor = ink;
        b.UseVisualStyleBackColor = false;
    }

    void Tell(string s, Color c) { text.ForeColor = c; text.Text = s; }

    void Hint()
    {
        string v = "";
        bool here = false;
        try { here = Game.IsGame(place.Text.Trim()); if (here) v = Game.Version(place.Text.Trim()); } catch (Exception) { }
        main.Text = here ? "Update" : "Install";
        Tell(here ? "Version " + v + " is here. This brings it up to date. Your career is kept." : "Downloads the newest version, about 350 MB. You need Windows 10 or 11 and a graphics card that runs DirectX 12.", Soft);
    }

    void Go()
    {
        string to = place.Text.Trim();
        bool good;
        try { good = to.Length > 0 && Path.IsPathRooted(to) && Path.GetFullPath(to).Length > Path.GetPathRoot(to).Length; } catch (Exception) { good = false; }
        if (!good) { Tell("That isn't a folder the game can go in. Pick another one.", Red); return; }
        work = new Work();
        work.Dir = to;
        work.Desktop = desk.Checked;
        work.Menu = menu.Checked;
        work.Say = delegate(int n, string s) { try { BeginInvoke((MethodInvoker)delegate { if (closing) return; bar.Width = track.Width * n / 100; if (s != "" && text.Text != s) Tell(s, Soft); }); } catch (InvalidOperationException) { } };
        Lock(true);
        bar.Width = 0;
        track.Visible = true;
        job.RunWorkerAsync();
    }

    void Lock(bool on) { place.Enabled = browse.Enabled = desk.Enabled = menu.Enabled = main.Enabled = !on; }

    void Finished(object sender, RunWorkerCompletedEventArgs e)
    {
        if (e.Error is Stopped || closing && e.Error != null) { Close(); return; }
        if (e.Error != null)
        {
            Lock(false);
            track.Visible = false;
            Tell(e.Error is Trouble ? e.Error.Message : "Something went wrong: " + e.Error.Message, Red);
            return;
        }
        if (closing) { Close(); return; }
        done = true;
        bar.Width = track.Width;
        main.Enabled = true;
        main.Text = "Play";
        other.Text = "Close";
        Tell("Version " + work.Got + " is installed. The first start can take a minute, and Windows may ask to add a small Microsoft or DirectX component.", Color.White);
        main.Focus();
    }

    void Play()
    {
        try { ProcessStartInfo p = new ProcessStartInfo(Path.Combine(work.Dir, Game.Exe)); p.WorkingDirectory = work.Dir; p.UseShellExecute = true; Process.Start(p); Close(); }
        catch (Exception e) { Tell("The game didn't start: " + e.Message, Red); }
    }
}

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2, which older Windows 10 leaves off for programs like this
#if TEST
        if (args.Length > 1 && args[0] == "/quiet") { Work w = new Work(); w.Dir = args[1]; string last = ""; w.Say = delegate(int n, string s) { if (s != last && !s.StartsWith("Down")) Console.WriteLine(n + " " + s); last = s; }; try { w.Install(); Console.WriteLine("installed " + w.Got); return 0; } catch (Exception e) { Console.WriteLine(e.GetType().Name + ": " + e.Message); return 1; } }
        if (args.Length > 1 && args[0] == "/remove") { try { Work.Uninstall(args[1]); Console.WriteLine("removed"); return 0; } catch (Exception e) { Console.WriteLine(e.GetType().Name + ": " + e.Message); return 1; } }
#endif
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length > 0 && args[0] == "/uninstall") return Leave(args);
        if (!Environment.Is64BitOperatingSystem) { MessageBox.Show(Game.Title + " needs a 64-bit version of Windows 10 or 11.", Game.Title); return 1; }
        Application.Run(new Window());
        return 0;
    }

    static int Leave(string[] args)
    {
        string me = Assembly.GetExecutingAssembly().Location;
        if (args.Length < 2)
        {
            // a program can't remove itself, so a copy in the temporary folder does the work
            string here = Path.GetDirectoryName(me);
            if (MessageBox.Show("Remove " + Game.Title + " from this computer?\n\nYour career in Documents\\" + Game.Title + " stays.", Game.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 0;
            string copy = Path.Combine(Path.GetTempPath(), "QuarterMileLadder-Uninstall.exe");
            try { File.Copy(me, copy, true); ProcessStartInfo p = new ProcessStartInfo(copy, "/uninstall \"" + here + "\""); p.UseShellExecute = false; p.WorkingDirectory = Path.GetTempPath(); Process.Start(p); return 0; }
            catch (Exception e) { MessageBox.Show("It couldn't be removed: " + e.Message, Game.Title); return 1; }
        }
        try { Work.Uninstall(args[1]); MessageBox.Show(Game.Title + " has been removed.", Game.Title); return 0; }
        catch (Exception e) { MessageBox.Show(e is Trouble ? e.Message : "Not everything could be removed: " + e.Message, Game.Title); return 1; }
    }
}
