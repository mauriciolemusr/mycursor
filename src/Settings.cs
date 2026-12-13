using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace MyCursor
{
    public enum CursorShape { Ring = 0, Dot = 1, Crosshair = 2, Image = 3 }

    // One game the cursor should appear in. A window matches when its class equals WindowClass
    // (if one is set) and its title contains TitleContains (if one is set). Only window text is read.
    public class GameEntry
    {
        public string Name = "";
        public string WindowClass = "";
        public string TitleContains = "";
        public bool Enabled = true;

        public GameEntry() { }

        public GameEntry(string name, string windowClass, string titleContains)
        {
            Name = Clean(name);
            WindowClass = Clean(windowClass);
            TitleContains = Clean(titleContains);
        }

        // The file format uses '|' between fields and one entry per line.
        public static string Clean(string s)
        {
            if (s == null) return "";
            return s.Replace("|", "/").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        // A name, and either a window class or at least 3 letters of the title.
        // A shorter title alone would match too many windows.
        public bool IsValid()
        {
            return Name.Length > 0 && (WindowClass.Length > 0 || TitleContains.Length >= 3);
        }

        public bool Matches(string windowClass, string title)
        {
            if (!Enabled || !IsValid()) return false;
            if (WindowClass.Length > 0 && !string.Equals(WindowClass, windowClass ?? "", StringComparison.OrdinalIgnoreCase))
                return false;
            if (TitleContains.Length > 0 && (title ?? "").IndexOf(TitleContains, StringComparison.OrdinalIgnoreCase) < 0)
                return false;
            return true;
        }

        public GameEntry Copy()
        {
            GameEntry g = new GameEntry();
            g.Name = Name; g.WindowClass = WindowClass; g.TitleContains = TitleContains; g.Enabled = Enabled;
            return g;
        }

        public string ToLine()
        {
            return Name + "|" + WindowClass + "|" + TitleContains + "|" + (Enabled ? "1" : "0");
        }

        public static GameEntry FromLine(string line)
        {
            string[] p = (line ?? "").Split('|');
            if (p.Length < 3) return null;
            GameEntry g = new GameEntry(p[0], p[1], p[2]);
            g.Enabled = p.Length < 4 || p[3].Trim() != "0";
            return g;
        }

        public override string ToString() { return Name; }
    }

    // User choices. Saved as a small key=value text file in %APPDATA%\MyCursor\settings.ini.
    public class Settings
    {
        public CursorShape Shape = CursorShape.Ring;
        public int Size = 80;            // outer diameter in pixels
        public int Thickness = 4;        // ring band or crosshair line, in pixels
        public Color CursorColor = Color.FromArgb(255, 61, 165);
        public bool Outline = true;
        public Color OutlineColor = Color.Black;
        public int FillPercent = 22;     // fill inside a ring, 0 to 100
        public int OpacityPercent = 100; // whole cursor, 10 to 100
        public string ImagePath = "";
        public bool Enabled = true;      // false = the cursor never shows (the app keeps running)
        public List<GameEntry> Games = DefaultGames();

        public const int MinSize = 8, MaxSize = 400;
        public const int MinThickness = 1, MaxThickness = 30;
        public const int MaxGames = 50;

        public static List<GameEntry> DefaultGames()
        {
            List<GameEntry> l = new List<GameEntry>();
            l.Add(new GameEntry("Albion Online", "UnityWndClass", "Albion Online"));
            return l;
        }

        public static string DefaultPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                    "MyCursor", "settings.ini");
            }
        }

        public Settings Clone() { Settings c = new Settings(); c.CopyFrom(this); return c; }

        public void CopyFrom(Settings o)
        {
            Shape = o.Shape; Size = o.Size; Thickness = o.Thickness; CursorColor = o.CursorColor;
            Outline = o.Outline; OutlineColor = o.OutlineColor; FillPercent = o.FillPercent;
            OpacityPercent = o.OpacityPercent; ImagePath = o.ImagePath; Enabled = o.Enabled;
            Games = new List<GameEntry>();
            foreach (GameEntry g in o.Games) Games.Add(g.Copy());
        }

        // Keeps every value inside a safe range, so a hand-edited file cannot break the overlay.
        public void Clamp()
        {
            if (!Enum.IsDefined(typeof(CursorShape), Shape)) Shape = CursorShape.Ring;
            Size = Math.Max(MinSize, Math.Min(MaxSize, Size));
            Thickness = Math.Max(MinThickness, Math.Min(MaxThickness, Thickness));
            FillPercent = Math.Max(0, Math.Min(100, FillPercent));
            OpacityPercent = Math.Max(10, Math.Min(100, OpacityPercent));
            if (Thickness > Size / 2) Thickness = Math.Max(MinThickness, Size / 2);
            if (ImagePath == null) ImagePath = "";
            // The cursor itself is always fully opaque; transparency comes from OpacityPercent.
            CursorColor = Color.FromArgb(255, CursorColor.R, CursorColor.G, CursorColor.B);
            OutlineColor = Color.FromArgb(255, OutlineColor.R, OutlineColor.G, OutlineColor.B);
            if (Games == null) Games = new List<GameEntry>();
            List<GameEntry> good = new List<GameEntry>();
            foreach (GameEntry g in Games)
                if (g != null && g.IsValid() && good.Count < MaxGames) good.Add(g);
            Games = good;
        }

        // Size and thickness that look right for each shape.
        public void ApplyShapeDefaults(CursorShape shape)
        {
            Shape = shape;
            switch (shape)
            {
                case CursorShape.Ring: Size = 80; Thickness = 4; break;
                case CursorShape.Dot: Size = 14; Thickness = 2; break;
                case CursorShape.Crosshair: Size = 40; Thickness = 2; break;
                default: Size = 64; break;
            }
        }

        // True when the foreground window belongs to one of the enabled games.
        public bool MatchesForeground(string windowClass, string title)
        {
            foreach (GameEntry g in Games)
                if (g.Matches(windowClass, title)) return true;
            return false;
        }

        public static string ColorToHex(Color c)
        {
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static bool TryParseColor(string text, out Color c)
        {
            c = Color.Empty;
            if (text == null) return false;
            text = text.Trim();
            if (text.StartsWith("#")) text = text.Substring(1);
            int v;
            if (text.Length != 6 || !int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v))
                return false;
            c = Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255);
            return true;
        }

        public string ToText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# MyCursor settings. Edit here or in the Settings window.");
            sb.AppendLine("enabled=" + (Enabled ? "true" : "false"));
            sb.AppendLine("shape=" + Shape.ToString());
            sb.AppendLine("size=" + Size.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("thickness=" + Thickness.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("color=" + ColorToHex(CursorColor));
            sb.AppendLine("outline=" + (Outline ? "true" : "false"));
            sb.AppendLine("outline_color=" + ColorToHex(OutlineColor));
            sb.AppendLine("fill_percent=" + FillPercent.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("opacity_percent=" + OpacityPercent.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("image=" + ImagePath);
            sb.AppendLine("# One line per game: game=Name|window class|title contains|1 (on) or 0 (off)");
            sb.AppendLine("games_configured=true");
            foreach (GameEntry g in Games) sb.AppendLine("game=" + g.ToLine());
            return sb.ToString();
        }

        // Sets one value by its file key. An unknown key or a bad value is ignored.
        public void SetValue(string key, string val)
        {
            int n; Color c; bool b;
            switch ((key ?? "").Trim().ToLowerInvariant())
            {
                case "enabled": if (bool.TryParse(val, out b)) Enabled = b; break;
                case "shape":
                    try { Shape = (CursorShape)Enum.Parse(typeof(CursorShape), val, true); } catch (ArgumentException) { }
                    break;
                case "size": if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) Size = n; break;
                case "thickness": if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) Thickness = n; break;
                case "color": if (TryParseColor(val, out c)) CursorColor = c; break;
                case "outline": if (bool.TryParse(val, out b)) Outline = b; break;
                case "outline_color": if (TryParseColor(val, out c)) OutlineColor = c; break;
                case "fill_percent": if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) FillPercent = n; break;
                case "opacity_percent": if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) OpacityPercent = n; break;
                case "image": ImagePath = val; break;
            }
        }

        public static Settings FromText(string text)
        {
            Settings s = new Settings();
            if (text == null) return s;
            List<GameEntry> fromFile = new List<GameEntry>();
            bool configured = false;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1).Trim();
                if (key == "games_configured") configured = val.ToLowerInvariant() == "true";
                else if (key == "game") { GameEntry g = GameEntry.FromLine(val); if (g != null) fromFile.Add(g); }
                else s.SetValue(key, val);
            }
            // A file without the marker keeps the default game list. With the marker, the file wins,
            // even when the user removed every game.
            if (configured) s.Games = fromFile;
            s.Clamp();
            return s;
        }

        // Loads the file. A missing or broken file gives the defaults.
        public static Settings Load(string path)
        {
            try { if (File.Exists(path)) return FromText(File.ReadAllText(path, Encoding.UTF8)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return new Settings();
        }

        // Writes to a temp file first, so a crash cannot leave half a file.
        public bool Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, ToText(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
