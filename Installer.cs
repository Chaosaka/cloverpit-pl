using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("CloverPit PL")]
[assembly: AssemblyFileVersion("1.0.2.0")]

internal static class Installer
{
    private const string Module = "CloverPit.Polish";
    private const string Build = "22785177";
    private const string Sticker = "CloverPit-PL-chaos.png";
    private const string FontFile = "CloverPit-PL-BebasNeue.ttf";
    private const string FontNotice = "CloverPit-PL-Font-OFL.txt";
    private static readonly string[] Manifests = { "ScriptingAssemblies.json", "RuntimeInitializeOnLoads.json" };

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 0)
        {
            try
            {
                bool install = args[0] == "--install";
                bool fanArt = args.Skip(1).Contains("--fan-art");
                string[] folders = args.Skip(1).Where(value => value != "--fan-art").ToArray();
                if (folders.Length != 1 || args.Length != (fanArt ? 3 : 2) ||
                    !new[] { "--check", "--install", "--restore" }.Contains(args[0]) || (fanArt && !install))
                    throw new ArgumentException("Użyj --check, --install lub --restore i podaj folder gry. Przy --install możesz dodać --fan-art.");
                string game = GameRoot(folders[0]);
                if (args[0] != "--check")
                    Change(game, install, fanArt);
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var form = new Form { Text = "CloverPit PL", ClientSize = new Size(520, 241),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, BackColor = Color.FromArgb(26, 22, 20), ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9) })
        {
            Color accent = Color.FromArgb(233, 133, 39);
            var heading = new Label { Text = "CLOVERPIT PL", Location = new Point(16, 16), AutoSize = true,
                ForeColor = accent, Font = new Font("Bahnschrift SemiCondensed", 22, FontStyle.Bold) };
            var description = new Label { Text = "Spolszczenie gry i dodatku Unholy Fusion", AutoSize = true,
                Location = new Point(20, 58) };
            var label = new Label { Text = "Folder z CloverPit.exe", AutoSize = true, Location = new Point(20, 94) };
            var path = new TextBox { Text = FindGame(), Location = new Point(20, 114), Width = 389 };
            var browse = new Button { Text = "Wybierz…", Location = new Point(419, 112), Size = new Size(81, 27) };
            var fan = new CheckBox { Text = "Dodatkowa naklejka Chaos", Location = new Point(20, 151), AutoSize = true,
                Checked = HasSticker(path.Text) };
            path.TextChanged += delegate { fan.Checked = HasSticker(path.Text); };
            var install = new Button { Text = "Zainstaluj polski", Location = new Point(20, 193),
                Size = new Size(165, 30), BackColor = accent, ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
            var remove = new Button { Text = "Usuń polski", Location = new Point(197, 193), Size = new Size(125, 30) };
            form.Controls.AddRange(new Control[] { heading, description, label, path, browse, fan, install, remove });
            browse.Click += delegate
            {
                using (var browser = new FolderBrowserDialog { Description = label.Text,
                    SelectedPath = Directory.Exists(path.Text) ? path.Text : "" })
                    if (browser.ShowDialog(form) == DialogResult.OK)
                        path.Text = browser.SelectedPath;
            };
            Action<bool> modify = add =>
            {
                try
                {
                    Change(GameRoot(path.Text), add, fan.Checked);
                    if (!add)
                    {
                        MessageBox.Show(form, "Polska lokalizacja została usunięta.", form.Text);
                        return;
                    }
                    heading.Text = "GOTOWE";
                    description.Text = "Uruchom CloverPit ze Steam i wybierz język Polski.";
                    label.Visible = path.Visible = browse.Visible = fan.Visible = install.Visible = remove.Visible = false;
                    var close = new Button { Text = "Zamknij", Location = new Point(20, 109), Size = new Size(140, 31),
                        BackColor = accent, ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
                    close.Click += delegate { form.Close(); };
                    form.Controls.Add(close);
                    form.AcceptButton = close;
                    form.ClientSize = new Size(520, 160);
                }
                catch (Exception error)
                {
                    MessageBox.Show(form, error.Message, form.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            install.Click += delegate { modify(true); };
            remove.Click += delegate { modify(false); };
            Application.Run(form);
        }
        return 0;
    }

    private static string FindGame()
    {
        var roots = new[]
        {
            Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string,
            Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam")
        };
        var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string root in roots.Where(Directory.Exists))
        {
            libraries.Add(root);
            string manifest = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(manifest))
                continue;
            foreach (Match match in Regex.Matches(File.ReadAllText(manifest), "(?m)^\\s*\"path\"\\s*\"([^\"]+)\""))
                libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
        }
        return libraries.Select(path => Path.Combine(path, "steamapps", "common", "CloverPit"))
            .FirstOrDefault(path => File.Exists(Path.Combine(path, "CloverPit.exe"))) ?? "";
    }

    private static string GameRoot(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new IOException("Wskaż folder z CloverPit.exe.");
        string path = Path.GetFullPath(folder.Trim().Trim('"'));
        string data = Path.Combine(path, "CloverPit_Data");
        if (!File.Exists(Path.Combine(path, "CloverPit.exe")) || !Directory.Exists(data))
            throw new IOException("Wskaż folder z CloverPit.exe.");
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(Path.Combine(data, "Managed", "Assembly-CSharp.dll")))
            if (BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant() !=
                "7e904219b9c26bb58efd9170d13dfb5070bd848add6d2d117223910284a7498e")
                throw new IOException("Ta wersja spolszczenia obsługuje kompilację Steam " + Build + ".");
        return path;
    }

    private static void VerifyClosed()
    {
        var processes = Process.GetProcessesByName("CloverPit");
        foreach (var process in processes)
            process.Dispose();
        if (processes.Length != 0)
            throw new IOException("Zamknij CloverPit i spróbuj ponownie.");
    }

    private static bool HasSticker(string path)
    {
        return Directory.Exists(path) && File.Exists(Path.Combine(path, "CloverPit_Data", Sticker));
    }

    private static void Change(string game, bool install, bool fanArt)
    {
        VerifyClosed();
        string root = Path.Combine(game, "CloverPit_Data");
        string module = Path.Combine(root, "Managed", Module + ".dll");
        string sticker = Path.Combine(root, Sticker);
        string font = Path.Combine(root, FontFile);
        string fontNotice = Path.Combine(root, FontNotice);
        using (var guard = new FileStream(Path.Combine(game, "CloverPit-UA.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose))
        {
            var edits = Manifests.Select(name =>
            {
                string path = Path.Combine(root, name);
                byte[] bytes = File.ReadAllBytes(path);
                return new Edit(path, bytes, UnityRegistration.Change(bytes, name, Module, install));
            }).ToList();
            if (install)
            {
                edits.InsertRange(0, new[]
                {
                    new Edit(module, Read(module), Resource(Module + ".dll")),
                    new Edit(font, Read(font), Resource(FontFile)),
                    new Edit(fontNotice, Read(fontNotice), Resource(FontNotice)),
                    new Edit(sticker, Read(sticker), fanArt ? Resource(Sticker) : null)
                });
            }
            else
            {
                edits.Reverse();
                edits.Insert(0, RestoreLanguage(game));
                edits.Add(new Edit(module, Read(module), null));
                edits.Add(new Edit(sticker, Read(sticker), null));
                edits.Add(new Edit(font, Read(font), null));
                edits.Add(new Edit(fontNotice, Read(fontNotice), null));
            }
            Apply(edits.Where(edit => edit != null && !Equal(edit.Before, edit.After)));
        }
    }

    private static byte[] Resource(string name)
    {
        using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var buffer = new MemoryStream())
        {
            if (source == null)
                throw new InvalidDataException("Brakuje pliku w instalatorze: " + name);
            source.CopyTo(buffer);
            return buffer.ToArray();
        }
    }

    private static Edit RestoreLanguage(string game)
    {
        string path = Path.Combine(game, "SaveData", "SettingsData", "SettingsDataFull.json");
        byte[] bytes = Read(path);
        if (bytes == null)
            return null;
        string content = Encoding.UTF8.GetString(bytes);
        var settings = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(content.TrimStart('\uFEFF'));
        object language;
        if (!settings.TryGetValue("language", out language) || !Equals(language, 13))
            return null;
        var pattern = new Regex(@"(?<key>[{,]\s*""language""\s*:\s*)13(?=\s*[,}])");
        if (pattern.Matches(content).Count != 1)
            throw new IOException("Wybierz język English w grze przed odinstalowaniem spolszczenia.");
        string restored = pattern.Replace(content, match => match.Groups["key"].Value + "0", 1);
        return new Edit(path, bytes, Encoding.UTF8.GetBytes(restored));
    }

    private static byte[] Read(string path)
    {
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    private static bool Equal(byte[] first, byte[] second)
    {
        return first == second || (first != null && second != null && first.SequenceEqual(second));
    }

    private static void Apply(IEnumerable<Edit> edits)
    {
        var completed = new Stack<Edit>();
        try
        {
            foreach (var edit in edits)
            {
                VerifyClosed();
                if (!Equal(Read(edit.Path), edit.Before))
                    throw new IOException("Plik zmienił się podczas instalacji. Spróbuj ponownie.");
                Write(edit.Path, edit.After);
                completed.Push(edit);
            }
        }
        catch (Exception failure)
        {
            var errors = new List<Exception> { failure };
            foreach (var edit in completed)
                try { Write(edit.Path, edit.Before); }
                catch (Exception rollback) { errors.Add(rollback); }
            if (errors.Count > 1)
                throw new AggregateException("Nie udało się przywrócić wszystkich plików.", errors);
            throw;
        }
    }

    private static void Write(string path, byte[] bytes)
    {
        if (bytes == null)
        {
            File.Delete(path);
            return;
        }
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, bytes);
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private sealed class Edit
    {
        public readonly string Path;
        public readonly byte[] Before;
        public readonly byte[] After;

        public Edit(string path, byte[] before, byte[] after)
        {
            Path = path;
            Before = before;
            After = after;
        }
    }
}
