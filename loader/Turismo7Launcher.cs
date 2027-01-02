// Turismo7 launcher (FEAT-GTS-290: shared setup code for both supported game formats).
// from the player's own dump, firmware modules and fonts, then starts it. Built with build.cmd (C# for .NET Framework 4.x, which Windows includes).
// SPDX-License-Identifier: GPL-2.0-only

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyCopyright("Copyright © 2026 Turismo7")] // FIX-RT-315
[assembly: System.Reflection.AssemblyDescription("Gran Turismo Sport and Gran Turismo 7 launcher for Windows")]

namespace Turismo7
{
    static class Native
    {
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool CreateHardLink(string newFile, string existingFile, IntPtr security);

        // Returns a one-byte BOOLEAN, not a BOOL.
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool CreateSymbolicLink(string link, string target, int flags);

        [StructLayout(LayoutKind.Sequential)]
        struct ByHandleFileInformation
        {
            public uint Attributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME Created, Accessed, Written;
            public uint VolumeSerialNumber, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle file, out ByHandleFileInformation information);

        public struct FileIdentity { public uint Volume; public ulong Index; }

        /// The volume and file number of a file (following a link), which hard links of it share.
        public static bool Identify(string path, out FileIdentity identity)
        {
            identity = new FileIdentity();
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    ByHandleFileInformation information;
                    if (!GetFileInformationByHandle(stream.SafeFileHandle, out information)) return false;
                    identity.Volume = information.VolumeSerialNumber;
                    identity.Index = ((ulong)information.IndexHigh << 32) | information.IndexLow;
                    return true;
                }
            }
            catch { return false; }
        }

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr window, string appName, string idList);
    }

    /// Wine (Linux, Steam Proton): its kernel32 has wine_get_unix_file_name. Wine before 11 cannot
    /// make Windows links (CreateSymbolicLink does nothing there and mklink /J fails), so under Wine
    /// the game's files and folders are linked with Unix symbolic links, which Wine follows like the
    /// files themselves (and reports as reparse points when they are folders).
    static class Wine
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr GetModuleHandle(string name);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, BestFitMapping = false)]
        static extern IntPtr GetProcAddress(IntPtr module, string name);

        [DllImport("kernel32.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern IntPtr wine_get_unix_file_name(string dosPath);

        [DllImport("kernel32.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi, ExactSpelling = true,
                   BestFitMapping = false)]
        static extern IntPtr wine_get_dos_file_name(string unixPath);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetProcessHeap();

        [DllImport("kernel32.dll")]
        static extern bool HeapFree(IntPtr heap, uint flags, IntPtr memory);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct StartupInfo
        {
            public int cb;
            public string reserved, desktop, title;
            public int x, y, width, height, columns, rows, fill, flags;
            public short show, reserved2;
            public IntPtr reserved3, input, output, error;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ProcessInformation
        {
            public IntPtr process, thread;
            public int processId, threadId;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CreateProcess(string application, StringBuilder commandLine, IntPtr processAttributes,
            IntPtr threadAttributes, bool inheritHandles, uint flags, IntPtr environment, string directory,
            ref StartupInfo startup, out ProcessInformation information);

        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr handle);

        static readonly bool detected = DetectWine();

        public static bool Detected { get { return detected; } }

        static bool DetectWine()
        {
            try
            {
                IntPtr kernel = GetModuleHandle("kernel32.dll");
                return kernel != IntPtr.Zero && GetProcAddress(kernel, "wine_get_unix_file_name") != IntPtr.Zero;
            }
            catch { return false; }
        }

        /// The Unix path of a Windows path (whose last part need not exist yet).
        public static string UnixPath(string path)
        {
            IntPtr unix = wine_get_unix_file_name(Path.GetFullPath(path));
            if (unix == IntPtr.Zero) throw new Exception("Wine has no Unix path for " + path + ".");
            try
            {
                int length = 0;
                while (Marshal.ReadByte(unix, length) != 0) length++;
                var bytes = new byte[length];
                Marshal.Copy(unix, bytes, 0, length);
                return Encoding.UTF8.GetString(bytes);
            }
            finally { HeapFree(GetProcessHeap(), 0, unix); }
        }

        static string DosPath(string unixPath)
        {
            IntPtr dos = wine_get_dos_file_name(unixPath);
            if (dos == IntPtr.Zero) throw new Exception("Wine has no Windows path for " + unixPath + ".");
            try { return Marshal.PtrToStringUni(dos); }
            finally { HeapFree(GetProcessHeap(), 0, dos); }
        }

        static string Quote(string unixPath)
        {
            return "'" + unixPath.Replace("'", "'\\''") + "'";
        }

        /// Makes each link (key) a Unix symbolic link to its target (value), replacing an earlier
        /// symbolic link but never a real file or folder, with one /bin/sh script. Wine starts Unix
        /// programs detached, so the script's last line writes a file to wait for.
        public static void Link(IEnumerable<KeyValuePair<string, string>> links)
        {
            string name = "rygt-link-" + Guid.NewGuid().ToString("N");
            string script = Path.Combine(Path.GetTempPath(), name + ".sh");
            string done = Path.Combine(Path.GetTempPath(), name + ".done");
            var text = new StringBuilder();
            text.Append("#!/bin/sh\n# Written by Turismo7: links the game's files under Wine.\n");
            text.Append("PATH=/usr/local/bin:/usr/bin:/bin\n");
            text.Append("link() { if [ -L \"$2\" ] || [ ! -e \"$2\" ]; then ln -sfn \"$1\" \"$2\"; fi; }\n");
            foreach (var pair in links)
            {
                // The link's folder exists; its last part may not (Wine still gives the Unix path).
                string folder = UnixPath(Path.GetDirectoryName(Path.GetFullPath(pair.Key)));
                text.Append("link " + Quote(UnixPath(pair.Value)) + " " +
                            Quote(folder.TrimEnd('/') + "/" + Path.GetFileName(pair.Key)) + "\n");
            }
            text.Append("echo done > " + Quote(UnixPath(done)) + "\n");
            File.WriteAllText(script, text.ToString(), new UTF8Encoding(false));
            try
            {
                var startup = new StartupInfo { cb = Marshal.SizeOf(typeof(StartupInfo)) };
                ProcessInformation information;
                var command = new StringBuilder("\"" + DosPath("/bin/sh") + "\" \"" + UnixPath(script) + "\"");
                const uint CreateNoWindow = 0x08000000;
                if (!CreateProcess(null, command, IntPtr.Zero, IntPtr.Zero, false, CreateNoWindow, IntPtr.Zero, null,
                                   ref startup, out information))
                    throw new Exception("Could not start /bin/sh to link the game's files (error " +
                                        Marshal.GetLastWin32Error() + ").");
                if (information.thread != IntPtr.Zero) CloseHandle(information.thread);
                if (information.process != IntPtr.Zero) CloseHandle(information.process);
                var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(60);
                while (!File.Exists(done) && DateTime.UtcNow < deadline) Thread.Sleep(50);
                if (!File.Exists(done)) throw new Exception("Linking the game's files with /bin/sh did not finish.");
            }
            finally
            {
                try { File.Delete(script); } catch { }
                try { File.Delete(done); } catch { }
            }
        }
    }

    /// The Turismo7 launcher's blue-black surfaces and racing-red accent.
    static class Dark
    {
        // FEAT-RT-180: the navigation and garage surfaces use the blue from the Turismo7 wordmark.
        // FEAT-RT-182: red actions and cobalt details taken from the Turismo7 wordmark.
        // FEAT-RT-256: graphite surfaces with neutral highlights.
        public static readonly Color Back = Color.FromArgb(8, 8, 9);
        public static readonly Color Panel = Color.FromArgb(15, 15, 16);
        public static readonly Color Sidebar = Back;
        public static readonly Color Apex = Color.FromArgb(229, 229, 231);
        public static readonly Color Card = Color.FromArgb(31, 31, 33);
        public static readonly Color Field = Color.FromArgb(44, 44, 46);
        public static readonly Color Button = Field;
        public static readonly Color ButtonHover = Color.FromArgb(60, 60, 63);
        public static readonly Color ButtonDown = Color.FromArgb(23, 23, 24);
        public static readonly Color Hover = Color.FromArgb(47, 47, 49);
        public static readonly Color Line = Color.FromArgb(62, 62, 64);
        public static readonly Color Disabled = Color.FromArgb(135, 141, 150);
        public static readonly Color Ready = Color.FromArgb(106, 217, 162);
        // FEAT-GTS-290: the accent follows the target game and fades between
        // them, so these three are set by LoaderForm.FadeAccent; everything reads them when it paints.
        public static Color Accent = Color.FromArgb(178, 24, 36);
        public static Color AccentHover = Color.FromArgb(206, 40, 52);
        public static Color AccentText = Color.FromArgb(240, 92, 76);
        public static readonly Color Heading = Color.FromArgb(223, 223, 225);
        public static readonly Color Border = Color.FromArgb(91, 91, 94);
        public static readonly Color Text = Color.FromArgb(247, 248, 250);
        public static readonly Color DimText = Color.FromArgb(183, 183, 186);
        public const int Radius = 7;

        // FIX-RT-095: the launcher's fonts are Windows ones. Wine and Proton have no Segoe UI, Bahnschrift,
        // Consolas or Segoe MDL2 Assets, and Proton's prefixes replace Segoe UI with Times New Roman
        // (HKCU\Software\Wine\Fonts\Replacements): GDI+ lists it, but its text comes out in a serif font.
        // A family counts only if the font made from it has its name; otherwise the launcher takes
        // Tahoma, which Wine and Proton always have (Windows too).
        public const string Fallback = "Tahoma";
        static readonly Dictionary<string, bool> installed = new Dictionary<string, bool>();
        static readonly Dictionary<float, Font> caps = new Dictionary<float, Font>();

        /// Whether this font family is installed under its own name (not missing, not replaced by another).
        public static bool Installed(string family)
        {
            lock (installed)
            {
                bool found;
                if (!installed.TryGetValue(family, out found))
                    using (var font = new Font(family, 9f))
                        installed[family] = found = IsFamily(font.Name, family);
                return found;
            }
        }

        /// Whether the font GDI+ made (its name) is the family asked for.
        public static bool IsFamily(string made, string family)
        {
            return string.Equals(made, family, StringComparison.OrdinalIgnoreCase);
        }

        /// The first of these families that is installed, or Tahoma.
        public static string FamilyOf(params string[] families)
        {
            foreach (var family in families) if (Installed(family)) return family;
            return Fallback;
        }

        /// The launcher's text: Segoe UI, or Tahoma.
        public static string UiFamily { get { return FamilyOf("Segoe UI"); } }

        /// Text in the launcher's font.
        public static Font Ui(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font(UiFamily, size, style);
        }

        /// Segoe UI Semibold, or Tahoma in bold.
        public static Font Semibold(float size, FontStyle style = FontStyle.Regular, GraphicsUnit unit = GraphicsUnit.Point)
        {
            return Installed("Segoe UI Semibold") ? new Font("Segoe UI Semibold", size, style, unit)
                                                  : new Font(Fallback, size, style | FontStyle.Bold, unit);
        }

        /// The pages' titles: Segoe UI Light, or the launcher's text font.
        public static Font Light(float size)
        {
            return new Font(FamilyOf("Segoe UI Light", "Segoe UI"), size);
        }

        /// Switch names, paths and codes: Consolas, else Courier New (Proton has it), else the system's monospace font.
        public static Font Mono(float size, FontStyle style = FontStyle.Regular)
        {
            foreach (var family in new[] { "Consolas", "Courier New" })
                if (Installed(family)) return new Font(family, size, style);
            return new Font(FontFamily.GenericMonospace, size, style);
        }

        /// The capitals font of headings and buttons: Bahnschrift SemiBold (Windows 10 and later), or semibold text.
        public static Font Caps(float size)
        {
            Font font;
            if (!caps.TryGetValue(size, out font))
                caps[size] = font = Installed("Bahnschrift SemiBold") ? new Font("Bahnschrift SemiBold", size) : Semibold(size);
            return font;
        }

        /// The icon font of the settings button (Windows 10 and later); without it the gear is drawn (PaintGear).
        public const string Icons = "Segoe MDL2 Assets";

        /// FIX-RT-095: the settings gear where Segoe MDL2 Assets is missing: an outlined wheel of eight
        /// teeth around a hole, as large as the font's glyph would be at this size.
        public static void PaintGear(Graphics g, Rectangle area, Color color, float size)
        {
            const int teeth = 8;
            float em = size * g.DpiY / 72f;
            float tip = em * 0.45f, root = em * 0.34f, hole = em * 0.15f;
            float cx = area.X + area.Width / 2f, cy = area.Y + area.Height / 2f;
            // Each tooth: its sides lean in a little, then the gap to the next one touches the root circle.
            float[] radius = { root, tip, tip, root, root };
            double[] angle = { -0.24, -0.15, 0.15, 0.24, Math.PI / teeth };
            var points = new List<PointF>();
            for (int i = 0; i < teeth; ++i)
                for (int k = 0; k < radius.Length; ++k)
                {
                    double a = i * 2 * Math.PI / teeth + angle[k];
                    points.Add(new PointF(cx + radius[k] * (float)Math.Cos(a), cy + radius[k] * (float)Math.Sin(a)));
                }
            var smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(color, Math.Max(1f, em * 0.07f)) { LineJoin = LineJoin.Round })
            {
                g.DrawPolygon(pen, points.ToArray());
                g.DrawEllipse(pen, cx - hole, cy - hole, hole * 2, hole * 2);
            }
            g.SmoothingMode = smoothing;
        }

        /// The text with a hair space between its letters (spaced capitals), where the fonts draw it.
        public static string Spaced(string text)
        {
            string space = Or("\u200A", "");
            return space.Length == 0 ? text : string.Join(space, text.Select(c => c.ToString()).ToArray());
        }

        // FIX-RT-097: Windows draws a character its font lacks with another font. Wine only uses the
        // fonts linked to that font (FontLink\SystemLink, which gives Tahoma CJK fonts): Proton's
        // prefixes have them, a plain Wine prefix has none, and there a missing character is a box.
        // Under Wine the launcher writes a symbol only if its fonts or the fonts linked to them have it.
        static readonly Dictionary<char, bool> drawn = new Dictionary<char, bool>();

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetGlyphIndices(IntPtr dc, string text, int count, [Out] ushort[] glyphs, uint flags);

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr dc, IntPtr gdiObject);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr gdiObject);

        const uint MarkMissingGlyphs = 1; // GGI_MARK_NONEXISTING_GLYPHS: a missing character's index is 0xFFFF

        /// The symbol where the launcher's fonts draw all its characters, else the fallback.
        public static string Or(string symbol, string fallback)
        {
            return symbol.All(Draws) ? symbol : fallback;
        }

        /// The arrow of "Display → Render resolution", or "»".
        public static string Arrow { get { return Or("\u2192", "\u00BB"); } }

        /// Whether the launcher's text and capitals fonts draw this character (always on Windows).
        public static bool Draws(char c)
        {
            if (!Wine.Detected) return true;
            lock (drawn)
            {
                bool found;
                if (!drawn.TryGetValue(c, out found))
                    using (var ui = Ui(9f))
                        drawn[c] = found = FontDraws(ui, c) && FontDraws(Caps(9f), c);
                return found;
            }
        }

        static bool FontDraws(Font font, char c)
        {
            if (HasGlyph(font, c)) return true;
            foreach (var family in LinkedFamilies(font.Name))
            {
                if (!Installed(family)) continue;
                using (var linked = new Font(family, font.Size, font.Style)) if (HasGlyph(linked, c)) return true;
            }
            return false;
        }

        static bool HasGlyph(Font font, char c)
        {
            IntPtr handle = font.ToHfont();
            try
            {
                using (var bitmap = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(bitmap))
                {
                    IntPtr dc = g.GetHdc();
                    try
                    {
                        IntPtr previous = SelectObject(dc, handle);
                        var glyphs = new ushort[1];
                        bool found = GetGlyphIndices(dc, c.ToString(), 1, glyphs, MarkMissingGlyphs) == 1 && glyphs[0] != 0xFFFF;
                        SelectObject(dc, previous);
                        return found;
                    }
                    finally { g.ReleaseHdc(dc); }
                }
            }
            finally { DeleteObject(handle); }
        }

        /// The families the system links to this one for the characters it lacks (none if it has no link).
        static IEnumerable<string> LinkedFamilies(string family)
        {
            string[] links = null;
            try
            {
                using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                           @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontLink\SystemLink"))
                    if (key != null) links = key.GetValue(family) as string[];
            }
            catch { }
            return (links ?? new string[0]).Select(LinkedFamily).Where(name => name != null).ToArray();
        }

        /// The family of a SystemLink entry ("MSGOTHIC.TTC,MS UI Gothic" or "SIMSUN.TTC,SimSun,128,96"),
        /// or null for one that gives only a file.
        public static string LinkedFamily(string link)
        {
            var parts = (link ?? "").Split(',');
            return parts.Length > 1 && parts[1].Trim().Length > 0 ? parts[1].Trim() : null;
        }

        /// The ▾ or ▸ of a list's folding rows: the character where the fonts draw it, else a drawn triangle.
        public static void DrawTriangle(Graphics g, bool down, Font font, Rectangle area, Color color, TextFormatFlags flags)
        {
            string glyph = down ? "\u25BE" : "\u25B8";
            if (Or(glyph, "").Length > 0)
            {
                TextRenderer.DrawText(g, glyph, font, area, color, flags);
                return;
            }
            float size = font.SizeInPoints * g.DpiY / 72f * 0.42f;
            float cx = (flags & TextFormatFlags.HorizontalCenter) != 0 ? area.X + area.Width / 2f : area.X + size * 0.6f;
            float cy = area.Y + area.Height / 2f;
            var points = down
                ? new[] { new PointF(cx - size / 2, cy - size / 4), new PointF(cx + size / 2, cy - size / 4), new PointF(cx, cy + size / 4) }
                : new[] { new PointF(cx - size / 4, cy - size / 2), new PointF(cx + size / 4, cy), new PointF(cx - size / 4, cy + size / 2) };
            var smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(color)) g.FillPolygon(brush, points);
            g.SmoothingMode = smoothing;
        }

        public static void Apply(Control control)
        {
            // Other controls take their parent's color (a card's, the window's) unless they set one.
            if (control is Form) control.BackColor = Back;
            if(control is Label && control.Parent is Turismo7.Card && ((Turismo7.Card)control.Parent).Fill==Card &&
               control.BackColor==Card)control.BackColor=Color.Transparent;
            if (control.Tag as string != "heading") control.ForeColor = Text;
            var button = control as Button;
            if (button != null && !(button is HomeButton) && !(button is SettingsTab)) Round(button);
            var box = control as TextBox;
            if (box != null)
            {
                box.BackColor = Field;
                if (box.BorderStyle == BorderStyle.Fixed3D) box.BorderStyle = BorderStyle.FixedSingle;
                box.HandleCreated += delegate { Native.SetWindowTheme(box.Handle, "DarkMode_Explorer", null); };
            }
            var number = control as NumericUpDown;
            if (number != null)
            {
                number.BackColor = Field;
                number.BorderStyle = BorderStyle.None;
                // The up and down buttons, drawn over in the field's colors.
                var spin = number.Controls.Count > 0 ? number.Controls[0] : null;
                if (spin != null && !(spin is TextBoxBase)) spin.Paint += (sender, e) => PaintSpin(spin, e.Graphics);
            }
            var check = control as CheckBox;
            if (check != null && !(check is DarkCheckBox)) check.FlatStyle = FlatStyle.Flat;
            var combo = control as ComboBox;
            if (combo != null) DarkCombo(combo);
            var scroll = control as ScrollableControl;
            if (scroll != null && scroll.AutoScroll)
                scroll.HandleCreated += delegate { Native.SetWindowTheme(scroll.Handle, "DarkMode_Explorer", null); };
            foreach (Control child in control.Controls) Apply(child);
        }

        /// A dark title bar (Windows 10 2004 and later; ignored before).
        public static void TitleBar(Form form)
        {
            int on = 1;
            if (Native.DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int)) != 0)
                Native.DwmSetWindowAttribute(form.Handle, 19, ref on, sizeof(int));
            // FEAT-RT-182: Windows 11 accepts brand colors for the native frame.
            int caption = ColorTranslator.ToWin32(Back), border = ColorTranslator.ToWin32(Border);
            Native.DwmSetWindowAttribute(form.Handle, 35, ref caption, sizeof(int));
            Native.DwmSetWindowAttribute(form.Handle, 34, ref border, sizeof(int));
        }

        // FEAT-RT-255: local glass tint, no desktop capture or compositor dependency.
        public static void Glass(Graphics g, GraphicsPath path, Color tint, int strength)
        {
            var bounds=path.GetBounds();
            if(bounds.Width<1 || bounds.Height<1)return;
            using(var baseLayer=new SolidBrush(tint))g.FillPath(baseLayer,path);
            using(var sheen=new LinearGradientBrush(bounds, Color.FromArgb(strength,255,255,255),
                Color.FromArgb(12,0,0,0),LinearGradientMode.Vertical))g.FillPath(sheen,path);
        }

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, Color color, RectangleF r, float radius)
        {
            using (var path = RoundedRect(r, radius))
            using (var brush = new SolidBrush(color))
                g.FillPath(brush, path);
        }

        /// Copies the part of `picture` being painted, unscaled; `offset` is where the painted control
        /// sits in the picture.
        public static void CopyArea(Bitmap picture, Point offset, Graphics g)
        {
            var area = Rectangle.Intersect(Rectangle.Ceiling(g.ClipBounds), new Rectangle(-offset.X, -offset.Y, picture.Width, picture.Height));
            if (area.Width <= 0 || area.Height <= 0) return;
            var mode = g.CompositingMode;
            var interpolation = g.InterpolationMode;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(picture, area, new Rectangle(area.X + offset.X, area.Y + offset.Y, area.Width, area.Height), GraphicsUnit.Pixel);
            g.CompositingMode = mode;
            g.InterpolationMode = interpolation;
        }

        /// Paints what lies under `control`: the banner picture, or the nearest opaque parent's color.
        public static void PaintUnder(Control control, Graphics g)
        {
            // See-through cards between the control and what is under them, innermost first.
            var glass = new List<Card>();
            for (var parent = control.Parent; parent != null; parent = parent.Parent)
            {
                var card = parent as Card;
                if (card != null) { card.DrawUnder(control, g); FillGlass(glass, control, g); return; } // PERF-GTS-436
                var backdrop = parent as IBackdrop;
                if (backdrop != null && backdrop.DrawBackdrop(control, g, false)) { FillGlass(glass, control, g); return; }
                if (parent.BackColor.A == 255)
                {
                    using (var back = new SolidBrush(parent.BackColor)) g.FillRectangle(back, control.ClientRectangle);
                    FillGlass(glass, control, g);
                    return;
                }
            }
            g.Clear(Back);
            FillGlass(glass, control, g);
        }

        static void FillGlass(List<Card> glass, Control control, Graphics g)
        {
            for (int i = glass.Count - 1; i >= 0; --i)
            {
                using (var fill = new SolidBrush(glass[i].Fill)) g.FillRectangle(fill, control.ClientRectangle);
            }
        }

        /// Gives the controls that take their parent's color a transparent one, so the window's
        /// picture shows through them (the cards, fields, buttons and lists paint their own).
        public static void SeeThrough(Control control)
        {
            foreach (Control child in control.Controls)
            {
                bool own = child is Card || child is TextBoxBase || child is ListControl || child is ButtonBase ||
                           child is TrackBar || child is UpDownBase || child is DarkBar ||
                           child is Slider || child is ToggleRow ||
                           child is DataGridView; // FIX-GTS-434: cannot be see-through (ArgumentException)
                if (!own && !TypeDescriptor.GetProperties(child)["BackColor"].ShouldSerializeValue(child))
                    child.BackColor = Color.Transparent;
                if (!(child is TextBoxBase) && !(child is ListControl) && !(child is UpDownBase) && !(child is DataGridView)) SeeThrough(child);
            }
        }

        // FEAT-RT-256: clip native hover and focus repaints too. Leave a pixel for antialiasing.
        public static void MaskCorners(Control control,float radius)
        {
            Action fit=delegate {
                if(control.Width<4 || control.Height<4)return;
                using(var path=RoundedRect(new RectangleF(-1,-1,control.Width+2,control.Height+2),radius+1))
                    control.Region=new Region(path);
            };
            control.SizeChanged+=delegate {fit();};
            fit();
        }

        /// Draws a button as a rounded rectangle: white with dark text for the main action (Tag
        /// "accent"), grey otherwise; Tag "nav" is a top bar tab and "nav-on" the open one.
        static void Round(Button button)
        {
            // Paint the entire background so translucent edge pixels blend with the parent.
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;
            if (button.Padding == Padding.Empty) button.Padding = new Padding(18, 7, 18, 7);
            if (button.Font.Name == UiFamily && !(button.Tag is string && (string)button.Tag == "icon")) button.Font = Caps(9f);
            button.FlatAppearance.MouseOverBackColor=Color.Transparent;
            button.FlatAppearance.MouseDownBackColor=Color.Transparent;
            bool hover = false, down = false;
            button.MouseEnter += delegate { hover = true; button.Invalidate(); };
            button.MouseLeave += delegate { hover = false; down = false; button.Invalidate(); };
            button.MouseDown += delegate { down = true; button.Invalidate(); };
            button.MouseUp += delegate { down = false; button.Invalidate(); };
            button.Paint += (sender, e) => PaintButton(button, e.Graphics, hover, down);
        }

        static void PaintButton(Button button, Graphics g, bool hover, bool down)
        {
            PaintUnder(button, g);
            string kind = button.Tag as string;
            bool accent = kind == "accent", play = kind == "play", icon = kind == "icon";
            Color fill = Color.Empty, edge, text = Text;
            if (!button.Enabled)
            {
                fill = play ? Color.FromArgb(90, 20, 22, 27) : Color.Empty;
                edge = Color.FromArgb(52, 55, 62);
                text = Disabled;
            }
            else if (accent)
            {
                fill = down ? Color.FromArgb(200, 203, 210) : hover ? Color.White : Color.FromArgb(232, 234, 238);
                edge = fill;
                text = Back;
            }
            else if (play && (hover || down || button.Focused))
            {
                fill = down ? Color.FromArgb(214, 217, 224) : Color.White;
                edge = fill;
                text = Back;
            }
            else if (play)
            {
                fill = Color.FromArgb(120, 10, 11, 14);
                edge = Color.FromArgb(214, 218, 226);
            }
            else
            {
                fill = down ? Color.FromArgb(10, 255, 255, 255) : hover ? Color.FromArgb(22, 255, 255, 255) : Color.Empty;
                edge = hover ? Color.FromArgb(150, 156, 168) : Color.FromArgb(72, 77, 88);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1f, 1f, button.Width - 2f, button.Height - 2f);
            float corner=Math.Min(14f,r.Height/2);
            using(var surface=RoundedRect(r,corner)){
                if(!accent && !play && !icon && button.Enabled)
                    Glass(g,surface,fill.IsEmpty ? Color.FromArgb(155,45,45,47) : fill,hover?52:28);
                else if(!fill.IsEmpty)using(var brush=new SolidBrush(fill))g.FillPath(brush,surface);
            }
            if(button.Focused && button.Enabled)edge=Heading;
            using (var path = RoundedRect(r, corner))
            using (var pen = new Pen(edge))
                g.DrawPath(pen, path);
            string label = icon ? button.Text : play ? Spaced(button.Text.ToUpperInvariant()) : button.Text;
            TextRenderer.DrawText(g, label, button.Font, button.ClientRectangle, text,
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        static void PaintSpin(Control spin, Graphics g)
        {
            using (var back = new SolidBrush(Button)) g.FillRectangle(back, spin.ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = spin.Width / 2f, half = spin.Height / 2f;
            using (var pen = new Pen(spin.Enabled ? Color.FromArgb(200, 200, 200) : Color.FromArgb(100, 100, 100), 1.5f))
            {
                g.DrawLines(pen, new[] { new PointF(x - 3.5f, half / 2 + 2), new PointF(x, half / 2 - 1.5f), new PointF(x + 3.5f, half / 2 + 2) });
                g.DrawLines(pen, new[] { new PointF(x - 3.5f, half + half / 2 - 2), new PointF(x, half + half / 2 + 1.5f), new PointF(x + 3.5f, half + half / 2 - 2) });
            }
        }

        /// A drop-down list drawn dark: the closed box and the open list both in the field color.
        static void DarkCombo(ComboBox combo)
        {
            combo.BackColor = Field;
            if (combo.DrawMode != DrawMode.Normal) return;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = 18;
            combo.DrawItem += (sender, e) =>
            {
                bool edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
                bool selected = (e.State & DrawItemState.Selected) != 0 && !edit;
                using (var back = new SolidBrush(selected ? ButtonHover : Field)) e.Graphics.FillRectangle(back, e.Bounds);
                if (e.Index < 0) return;
                var bounds = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height);
                var form = combo.FindForm() as LoaderForm;
                string label = combo.GetItemText(combo.Items[e.Index]);
                TextRenderer.DrawText(e.Graphics, form == null ? label : form.Translate(label), combo.Font, bounds,
                                      combo.Enabled ? Text : Color.FromArgb(112, 112, 112),
                                      TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                                      TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            };
            combo.HandleCreated += delegate { Native.SetWindowTheme(combo.Handle, "DarkMode_CFD", null); };
        }
    }

    /// A window that paints a picture behind its controls (the launcher: launcher\background.png).
    interface IBackdrop
    {
        /// The picture as it lies under `control`; `raw` without the darkening. False without one.
        bool DrawBackdrop(Control control, Graphics g, bool raw);
    }

    /// A check box drawn in the loader's colors: a dark rounded square, red with a white tick when checked.
    class DarkCheckBox : CheckBox
    {
        public bool BoxRight = false; // the box at the row's right edge, the text at its left

        public DarkCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            var text = TextRenderer.MeasureText(Text, Font);
            return new Size(text.Width + 26, Math.Max(text.Height, 18) + 4);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Dark.PaintUnder(this, e.Graphics);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            OnPaintBackground(e);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int size = 16;
            var box = new RectangleF(BoxRight ? Width - size - 1.5f : 1.5f, (Height - size) / 2 + 0.5f, size - 1, size - 1);
            bool hover = ClientRectangle.Contains(PointToClient(Cursor.Position));
            Dark.FillRounded(g, !Enabled ? Color.FromArgb(36, 36, 36) : Checked ? (hover ? Dark.AccentHover : Dark.Accent) : Dark.Field, box, 4);
            if (!Checked)
            {
                using (var path = Dark.RoundedRect(box, 4))
                using (var border = new Pen(!Enabled ? Color.FromArgb(58, 58, 58) : hover ? Color.FromArgb(140, 140, 140) : Color.FromArgb(88, 88, 88)))
                    g.DrawPath(border, path);
            }
            else
            {
                using (var tick = new Pen(Enabled ? Color.White : Color.FromArgb(140, 140, 140), 2f))
                {
                    g.DrawLines(tick, new[]
                    {
                        new PointF(box.Left + 3.5f, box.Top + 8f),
                        new PointF(box.Left + 6.5f, box.Top + 11f),
                        new PointF(box.Left + 11.5f, box.Top + 4.5f)
                    });
                }
            }
            TextRenderer.DrawText(g, Text, Font, new Point(BoxRight ? 0 : size + 8, (Height - TextRenderer.MeasureText(Text, Font).Height) / 2),
                                  Enabled ? ForeColor : Color.FromArgb(112, 112, 112), TextFormatFlags.NoPrefix);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
    }

    /// A drop-down list with a rounded dark frame and arrow, drawn over the flat combo box's
    /// white border once Windows has painted it (its items are drawn by Dark.Apply).
    class DarkComboBox : ComboBox
    {
        public DarkComboBox(){Dark.MaskCorners(this,9f);}
        bool hover;

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        // Windows redraws parts of the box for these without a full paint; paint the frame again.
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
        protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (!IsHandleCreated || Width < 28 || Height < 8) return;
            // FEAT-RT-180: the same frame is used during WinForms painting and DrawToBitmap transitions.
            const int Paint = 0x000f, Print = 0x0317;
            if (m.Msg != Paint && (m.Msg != Print || m.WParam == IntPtr.Zero)) return;
            using (var g = m.Msg == Paint ? Graphics.FromHwnd(Handle) : Graphics.FromHdc(m.WParam))
            {
                // FEAT-RT-256: keep the native frame and arrow inside the same rounded mask.
                var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                using (var outside = new Region(ClientRectangle))
                using (var path = Dark.RoundedRect(r, 9))
                {
                    outside.Exclude(path);
                    var clip = g.Save();
                    g.SetClip(outside, CombineMode.Intersect);
                    Dark.PaintUnder(this, g);
                    g.Restore(clip);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    var inside=g.Save();
                    g.SetClip(path,CombineMode.Intersect);
                    // The flat style's inner white line, then the arrow's area.
                    using(var inner=new Pen(Dark.Field,5f))g.DrawPath(inner,path);
                    var arrow = new RectangleF(Width - 22, 2, 20, Height - 4);
                    using (var field = new SolidBrush(Dark.Field)) g.FillRectangle(field, arrow);
                    g.Restore(inside);
                    using (var pen = new Pen(!Enabled ? Dark.Line : Focused || DroppedDown ? Dark.AccentText :
                                             hover ? Dark.Heading : Dark.Border))
                        g.DrawPath(pen, path);
                    float x = arrow.X + arrow.Width / 2 - 1, y = Height / 2f;
                    using (var pen = new Pen(Enabled ? Dark.DimText : Dark.Disabled, 1.5f))
                        g.DrawLines(pen, new[] { new PointF(x - 4, y - 2), new PointF(x, y + 2), new PointF(x + 4, y - 2) });
                }
            }
        }
    }

    /// A rounded panel with a thin border; the controls on it take its color.
    class Card : TableLayoutPanel
    {
        public float Radius = Dark.Radius;
        public Color Edge = Dark.Border;
        /// The card's color; a translucent one lets the window's picture show through it.
        public readonly Color Fill;

        public Card(Color fill)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Fill = fill;
            BackColor = fill.A == 255 ? fill : Color.Transparent;
            ColumnCount = 1;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        }

        // PERF-GTS-436: WinForms paints a see-through label or row by painting its parent card under
        // it first, so a card was drawn again (picture, glass, rounded border) for every row on it,
        // several times per scroll step. The card is drawn once into this picture, kept until it
        // moves in the window or changes size; the repaints copy it.
        Bitmap look;
        Point lookAt;

        Bitmap Look()
        {
            var form = FindForm();
            var at = form != null ? form.PointToClient(PointToScreen(Point.Empty)) : Point.Empty;
            if (look != null && look.Size == Size && lookAt == at) return look;
            if (look != null) look.Dispose();
            look = new Bitmap(Math.Max(1, Width), Math.Max(1, Height), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(look))
            {
                Dark.PaintUnder(this, g);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                using (var path = Dark.RoundedRect(r, Radius))
                {
                    if(Fill==Dark.Card) Dark.Glass(g,path,Color.FromArgb(223,22,22,23),23);
                    else using (var fill = new SolidBrush(Fill)) g.FillPath(fill, path);
                    if(Fill==Dark.Card){
                        using(var rim=new LinearGradientBrush(r,Color.FromArgb(118,200,200,202),Color.FromArgb(58,110,110,112),65f))
                        using(var pen=new Pen(rim)) g.DrawPath(pen,path);
                    } else if (!Edge.IsEmpty) using (var pen = new Pen(Edge)) g.DrawPath(pen, path);
                }
            }
            lookAt = at;
            return look;
        }

        /// The card as it lies under `control` (the card itself or a control on it).
        public void DrawUnder(Control control, Graphics g)
        {
            var offset = control == this ? Point.Empty : PointToClient(control.PointToScreen(Point.Empty));
            Dark.CopyArea(Look(), offset, g);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            DrawUnder(this, e.Graphics);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && look != null) { look.Dispose(); look = null; }
            base.Dispose(disposing);
        }
    }

    /// A setting that is on or off: its text on the left, a switch on the right, a line under it.
    class ToggleRow : CheckBox
    {
        bool hover;
        float knob = -1; // 0 off .. 1 on, while it slides
        int version;

        /// FEAT-GTS-527: no line under the row (a hint that belongs to the setting follows), as SettingRow.NoLine.
        public bool NoLine;

        public ToggleRow()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            AutoSize = false;
            Dock = DockStyle.Fill;
            Height = 40;
            Margin = new Padding(0);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(TextRenderer.MeasureText(Text, Font).Width + 70, 40);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Dark.PaintUnder(this, e.Graphics);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            OnPaintBackground(e);
            if (hover && Enabled)
                using (var lit = new SolidBrush(Color.FromArgb(8, 255, 255, 255))) g.FillRectangle(lit, ClientRectangle);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width - 56, Height - 1), Enabled ? Dark.Text : Dark.Disabled,
                                  TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new RectangleF(Width - 40, (Height - 1 - 18) / 2f, 36, 18);
            float on = knob < 0 ? (Checked ? 1 : 0) : knob;
            Color trackColor = !Enabled ? Color.FromArgb(36, 39, 46) : Anim.Mix(Color.FromArgb(52, 56, 64), Color.FromArgb(232, 234, 238), on);
            Dark.FillRounded(g, trackColor, track, 9);
            const float size = 12;
            float x = track.X + 3 + (track.Width - size - 6) * on;
            Color knobColor = !Enabled ? Color.FromArgb(70, 74, 84) : Anim.Mix(Color.FromArgb(150, 155, 166), Dark.Back, on);
            using (var fill = new SolidBrush(knobColor)) g.FillEllipse(fill, x, track.Y + 3, size, size);
            if (NoLine) return;
            using (var line = new Pen(Dark.Line)) g.DrawLine(line, 0, Height - 1, Width, Height - 1);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            if (!Visible || !IsHandleCreated) { knob = -1; return; }
            int mine = ++version;
            float from = knob < 0 ? (Checked ? 0 : 1) : knob, to = Checked ? 1 : 0;
            int start = Environment.TickCount;
            Anim.Run(() =>
            {
                if (mine != version || IsDisposed) return false;
                float t = Math.Min(1, (Environment.TickCount - start) / 140f);
                knob = from + (to - from) * Anim.Ease(t);
                Invalidate();
                if (t >= 1) knob = -1;
                return t < 1;
            });
        }
    }

    /// A setting with a control (a drop-down, a slider, a button): its name on the left, the control
    /// on the right, a line under it. The name greys out with the control.
    class SettingRow : TableLayoutPanel
    {
        readonly Label label;
        readonly Control control;

        /// The row's line goes elsewhere (under a hint that belongs to the setting).
        public bool NoLine;

        internal Control Editor {get{return control;}}
        public string Caption { get{return label.Text;} set { label.Text = value; } }

        public SettingRow(string text, Control control)
        {
            this.control = control;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ColumnCount = 2;
            RowCount = 1;
            Dock = DockStyle.Fill;
            Margin = new Padding(0);
            Padding = new Padding(0, 0, 0, 1);
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            label = new Label { Text = text, UseMnemonic = false, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0), BackColor = Color.Transparent, Tag = "heading" };
            Controls.Add(label, 0, 0);
            control.Anchor = AnchorStyles.Right;
            control.Margin = new Padding(12, 0, 0, 0);
            Controls.Add(control, 1, 0);
            control.EnabledChanged += delegate { ShowEnabled(); };
            ShowEnabled();
            // A table sizes its rows from this height (a new one is 100 high).
            Height = GetPreferredSize(Size.Empty).Height;
            control.SizeChanged += delegate { Height = GetPreferredSize(Size.Empty).Height; };
        }

        void ShowEnabled()
        {
            label.ForeColor = control.Enabled ? Dark.Text : Dark.Disabled;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            // From the label and the control (a table offered more height would take all of it).
            var text = label.GetPreferredSize(Size.Empty);
            var right = control.AutoSize ? control.GetPreferredSize(Size.Empty) : control.Size;
            return new Size(text.Width + control.Margin.Horizontal + right.Width, Math.Max(40, Math.Max(text.Height, right.Height) + 12));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Dark.PaintUnder(this, e.Graphics);
            if (NoLine) return;
            using (var line = new Pen(Dark.Line)) e.Graphics.DrawLine(line, 0, Height - 1, Width, Height - 1);
        }
    }

    /// A thin slider: a line filled up to the value, a round knob, and the value on its right.
    class Slider : Control
    {
        int minimum, maximum = 100, value;
        bool dragging;
        public int TickFrequency = 10, SmallChange = 1, LargeChange = 10;
        /// Shown after the value ("%").
        public string Suffix = "";
        /// Shown instead of the number, when set.
        public Func<int, string> Format;
        public event EventHandler ValueChanged;

        public Slider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(280, 28);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public int Minimum { get { return minimum; } set { minimum = value; Value = this.value; Invalidate(); } }
        public int Maximum { get { return maximum; } set { maximum = value; Value = this.value; Invalidate(); } }

        public int Value
        {
            get { return value; }
            set
            {
                int v = Math.Max(minimum, Math.Min(maximum, value));
                if (v == this.value) return;
                this.value = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        Rectangle Track { get { return new Rectangle(8, Height / 2 - 1, Math.Max(10, Width - 8 - 64), 2); } }

        void SetFromX(int x)
        {
            var track = Track;
            float amount = Math.Max(0, Math.Min(1, (x - track.X) / (float)track.Width));
            Value = minimum + (int)Math.Round(amount * (maximum - minimum));
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); dragging = true; Capture = true; SetFromX(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) SetFromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; Capture = false; }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value -= SmallChange;
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value += SmallChange;
            else if (e.KeyCode == Keys.PageDown) Value -= LargeChange;
            else if (e.KeyCode == Keys.PageUp) Value += LargeChange;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Dark.PaintUnder(this, g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var track = Track;
            float amount = maximum > minimum ? (value - minimum) / (float)(maximum - minimum) : 0;
            float x = track.X + track.Width * amount;
            using (var rest = new SolidBrush(Color.FromArgb(62, 66, 76))) g.FillRectangle(rest, track);
            using (var done = new SolidBrush(Enabled ? Color.FromArgb(220, 223, 230) : Dark.Disabled))
                g.FillRectangle(done, track.X, track.Y, x - track.X, track.Height);
            float knob = Focused ? 14 : 12;
            using (var fill = new SolidBrush(Enabled ? Color.White : Dark.Disabled)) g.FillEllipse(fill, x - knob / 2, track.Y + 1 - knob / 2, knob, knob);
            TextRenderer.DrawText(g, Format != null ? Format(value) : value + Suffix, Dark.Caps(9f), new Rectangle(track.Right + 8, 0, Width - track.Right - 8, Height),
                                  Enabled ? Dark.Text : Dark.Disabled, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// FEAT-RT-180: a category in the launcher's horizontal settings navigation.
    class SettingsTab : Button
    {
        bool active, hover;

        // FEAT-RT-255: keyboard navigation follows the visible tab order.
        protected override bool ProcessCmdKey(ref Message msg,Keys key)
        {
            if(Parent==null || (key!=Keys.Left && key!=Keys.Right && key!=Keys.Home && key!=Keys.End))
                return base.ProcessCmdKey(ref msg,key);
            var tabs=Parent.Controls.OfType<SettingsTab>().Where(t=>t.Visible && t.Enabled).ToList();
            int index=tabs.IndexOf(this);
            if(index<0)return false;
            int next=key==Keys.Home?0:key==Keys.End?tabs.Count-1:
                (index+(key==Keys.Left?-1:1)+tabs.Count)%tabs.Count;
            tabs[next].Focus();
            tabs[next].PerformClick();
            return true;
        }

        public SettingsTab(string text)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Text = text;
            Height = 42;
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Font = Dark.Semibold(10.5f);
            Margin = new Padding(0, 0, 4, 0);
            Width = TextRenderer.MeasureText(text, Font).Width + 22;
            TabStop = true;
        }

        public bool Active { get { return active; } set { active = value; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var back = new SolidBrush(Dark.Sidebar)) g.FillRectangle(back, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (active || hover || (Focused && ShowFocusCues))
            {
                var box=new RectangleF(1.5f,2.5f,Width-3,Height-5);
                using(var shape=Dark.RoundedRect(box,box.Height/2))
                using(var surface=new LinearGradientBrush(box,active?Color.White:Dark.ButtonHover,
                    active?Color.FromArgb(202,202,205):Dark.Card,90f))
                using(var rim=new Pen(Focused && ShowFocusCues?Dark.Text:active?Dark.Apex:Dark.Border)){
                    g.FillPath(surface,shape);
                    g.DrawPath(rim,shape);
                }
                if(Focused && ShowFocusCues){
                    using(var focus=new Pen(active?Dark.Back:Dark.Text){DashStyle=DashStyle.Dot})
                    using(var inner=Dark.RoundedRect(new RectangleF(4,5,Width-8,Height-10),(Height-10)/2f))
                        g.DrawPath(focus,inner);
                }
            }
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,
                active?Dark.Back:hover?Dark.Text:Color.FromArgb(216,216,218),CaptionFlags);
        }

        internal const TextFormatFlags CaptionFlags = TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

        internal static void ArrangeTabs(FlowLayoutPanel bar, SettingsTab[] tabs)
        {
            if(bar.ClientSize.Width<100 || tabs.Length==0)return;
            int room=bar.ClientSize.Width-bar.Padding.Horizontal-2;
            var widths=tabs.Select(t=>TextRenderer.MeasureText(t.Text,t.Font,Size.Empty,CaptionFlags).Width).ToArray();
            int h=Math.Max(40,tabs.Max(t=>t.Font.Height)+18);
            int pad=Math.Max(14,Math.Min(26,(room-widths.Sum())/tabs.Length-4));
            int rows=0;
            bar.SuspendLayout();
            try {
                for(int first=0;first<tabs.Length;){
                    int count=1;
                    int used=widths[first]+pad+4;
                    while(first+count<tabs.Length && used+widths[first+count]+pad+4<=room){
                        used+=widths[first+count]+pad+4;
                        count++;
                    }
                    if(first+count<tabs.Length && tabs.Length-first<=count*2){
                        int split=(tabs.Length-first+1)/2;
                        if(widths.Skip(first+split).Sum(w=>w+pad+4)<=room)count=split;
                    }
                    int slack=Math.Max(0,room-widths.Skip(first).Take(count).Sum(w=>w+pad+4));
                    for(int n=0;n<count;n++){
                        var tab=tabs[first+n];
                        int extra=tabs.Length<=2?0:slack/count+(n<slack%count?1:0);
                        tab.Margin=new Padding(0,0,4,3);
                        tab.Size=new Size(widths[first+n]+pad+extra,h);
                        bar.SetFlowBreak(tab,n==count-1);
                    }
                    first+=count;
                    rows++;
                }
                bar.Height=rows*(h+3);
                if(bar.Parent!=null)bar.Parent.Height=66+bar.Height;
            } finally {bar.ResumeLayout(true);}
        }
    }

    /// The launcher's animations: one timer (about 60 times a second) that calls each running
    /// animation's step until the step says it is done.
    static class Anim
    {
        static readonly List<Func<bool>> running = new List<Func<bool>>();
        static System.Windows.Forms.Timer timer;

        /// Runs `step` every tick while it returns true.
        public static void Run(Func<bool> step)
        {
            running.Add(step);
            if (timer == null)
            {
                timer = new System.Windows.Forms.Timer { Interval = 15 };
                timer.Tick += delegate
                {
                    for (int i = running.Count - 1; i >= 0; --i)
                    {
                        bool more;
                        try { more = running[i](); } catch { more = false; }
                        if (!more) running.RemoveAt(i);
                    }
                    if (running.Count == 0) timer.Stop();
                };
            }
            if (!timer.Enabled) timer.Start();
        }

        /// Ease-out (fast start, gentle end) of 0..1.
        public static float Ease(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return 1 - (1 - t) * (1 - t) * (1 - t);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }

    // FEAT-RT-178: launcher actions with a solid primary button and an explicit focus outline.
    class HomeButton : Button
    {
        public bool Primary;
        public bool PlayIcon;
        public bool SettingsIcon; // FEAT-RT-182
        public bool SupportIcon;
        bool hover, pressing;

        public HomeButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=pressing=false;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressing=e.Button==MouseButtons.Left;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressing=false;Invalidate();}
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){pressing=false;Invalidate();}}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);pressing=false;Invalidate();}
        protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);if(!Enabled)hover=pressing=false;Invalidate();}
        protected override void OnVisibleChanged(EventArgs e){
            base.OnVisibleChanged(e);
            if(!Visible){hover=pressing=false;}
        }
        // Paint the real parent behind the curved corners instead of the flat button rectangle.
        protected override void OnPaintBackground(PaintEventArgs e) { }

        void DrawStart(Graphics g)
        {
            float inset=pressing?3f:1.5f;
            var box=new RectangleF(inset,inset,Width-2*inset,Height-2*inset);
            if(box.Width<=0 || box.Height<=0)return;
            float u=Enabled && (hover || (Focused && ShowFocusCues))?1f:0f;
            using(var shape=Dark.RoundedRect(box,box.Height/2)){
                Dark.Glass(g,shape,Anim.Mix(Color.FromArgb(232,12,12,13),Color.FromArgb(245,46,46,48),u),37);
                var state=g.Save();
                g.SetClip(shape,CombineMode.Intersect);
                const float end=49;
                using(var edge=new SolidBrush(Enabled?Color.FromArgb(241,241,242):Dark.Disabled))
                    g.FillPolygon(edge,new[]{new PointF(0,0),new PointF(end+11,0),new PointF(end-11,Height),new PointF(0,Height)});
                for(int k=0;k<3;k++){
                    float x=end+8+k*6;
                    using(var stripe=new Pen(Color.FromArgb((int)((145+90*u)*(1-k*.29f)),255,255,255),3))
                        g.DrawLine(stripe,x+11,0,x-11,Height);
                }
                g.Restore(state);
                using(var line=new Pen(Focused && ShowFocusCues?Color.White:Color.FromArgb(160,215,215,217),Focused && ShowFocusCues?2f:1f))
                    g.DrawPath(line,shape);
            }
            float cx=27,cy=Height/2f;
            using(var pen=new Pen(Dark.Back,3.2f){LineJoin=LineJoin.Round})
                g.DrawLines(pen,new[]{new PointF(cx-5,cy-8),new PointF(cx+4,cy),new PointF(cx-5,cy+8)});
            var label=new Rectangle(78,0,Width-94,Height);
            string title=Text.ToUpperInvariant();
            string spaced=Dark.Spaced(title);
            if(TextRenderer.MeasureText(spaced,Font).Width<=label.Width)title=spaced;
            TextRenderer.DrawText(g,title,Font,label,Enabled?Dark.Text:Dark.Disabled,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            // ButtonBase can skip OnPaintBackground. Composite in this same buffer on every frame.
            Dark.PaintUnder(this,g);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(PlayIcon){DrawStart(g);return;}
            Color fill=!Enabled?Dark.Panel:pressing?Dark.ButtonDown:hover?Dark.ButtonHover:Dark.Card;
            Color text = Enabled ? Dark.Text : Dark.Disabled;
            var bounds = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            using (var shape = Dark.RoundedRect(bounds, Math.Min(20f,bounds.Height/2)))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(Focused && ShowFocusCues ? Dark.Text : Primary && Enabled ? fill : Dark.Border))
            {
                if(Enabled) Dark.Glass(g,shape,fill,Primary?26:39);
                else g.FillPath(brush,shape);
                g.DrawPath(pen, shape);
            }
            if (SettingsIcon)
            {
                Dark.PaintGear(g, ClientRectangle, hover ? Dark.Text : Dark.Heading, 16f);
                return;
            }
            var label = ClientRectangle;
            if (SupportIcon)
            {
                float x=Width<=Height ? Width/2f : 23f, y=Height/2f;
                using (var heart=new GraphicsPath())
                using (var red=new SolidBrush(Color.FromArgb(255,81,104))) {
                    heart.AddBezier(x,y+8,x-16,y-3,x-6,y-12,x,y-5);
                    heart.AddBezier(x,y-5,x+6,y-12,x+16,y-3,x,y+8);
                    g.FillPath(red,heart);
                }
                if(Width<=Height)return;
                label=new Rectangle(32,0,Width-44,Height);
            }
            TextRenderer.DrawText(g, Text, Font, label, text,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    // FEAT-RT-181: the photo fills the window behind the launch button and the wordmark.
    class HomeView : Control, IBackdrop
    {
        readonly List<Image> pictures;
        readonly HomeButton play, settings;
        internal const string SupportUrl="https://livepix.gg/turismo7project";
        internal readonly HomeButton Support=new HomeButton {
            Name="LivePixSupport", SupportIcon=true, Height=42, Font=Dark.Semibold(10f), TabIndex=2
        };
        readonly System.Windows.Forms.Timer ticker;
        readonly Font statusFont = Dark.Semibold(10.5f);
        readonly Font captionFont = Dark.Semibold(10f);
        readonly Font versionFont = Dark.Ui(9f);
        public Image Logo, PlayerLogo;
        public string Status = "", Caption = "", Version = "", Player = "";
        int pictureIndex;
        const int BottomInset = 30;

        public HomeView(List<Image> pictures, HomeButton play, HomeButton settings)
        {
            this.pictures = pictures;
            this.play = play;
            this.settings = settings;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Dark.Back;
            Controls.AddRange(new Control[] { play, settings, Support });
            Support.Click+=delegate {
                try { Process.Start(new ProcessStartInfo(SupportUrl) { UseShellExecute=true }); }
                catch (Exception ex) { MessageBox.Show(this,ex.Message+Environment.NewLine+SupportUrl,"Turismo7 · LivePix"); }
            };
            play.EnabledChanged += delegate { Invalidate(); };
            ticker = new System.Windows.Forms.Timer { Interval = 10000 };
            ticker.Tick += delegate
            {
                if (pictures.Count < 2) return;
                pictureIndex = (pictureIndex + 1) % pictures.Count;
                Invalidate(true);
            };
            VisibleChanged += delegate { UpdateTicker(); };
            UpdateTicker();
        }

        void UpdateTicker() { ticker.Enabled = Visible && pictures.Count > 1; }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (play == null || settings == null) return;
            play.Location = new Point((ClientSize.Width - play.Width) / 2,
                                      ClientSize.Height - play.Height - BottomInset);
            settings.Location = new Point(ClientSize.Width - settings.Width - 24, 22);
            int width=Math.Max(180,TextRenderer.MeasureText(Support.Text,Support.Font).Width+54);
            Support.SetBounds(24,play.Top+(play.Height-42)/2,play.Left>=width+40?width:42,42);
        }

        public void ReplacePictures(List<Image> replacement)
        {
            foreach (var picture in pictures) if (!replacement.Contains(picture)) picture.Dispose();
            pictures.Clear();
            pictures.AddRange(replacement);
            pictureIndex = 0;
            UpdateTicker();
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ticker.Dispose();
                foreach (var picture in pictures) picture.Dispose();
                if (Logo != null) Logo.Dispose();
                if (PlayerLogo != null) PlayerLogo.Dispose();
                statusFont.Dispose();
                captionFont.Dispose();
                versionFont.Dispose();
            }
            base.Dispose(disposing);
        }

        public bool DrawBackdrop(Control control, Graphics g, bool raw)
        {
            var offset = PointToClient(control.PointToScreen(Point.Empty));
            var state = g.Save();
            g.TranslateTransform(-offset.X, -offset.Y);
            PaintPhoto(g, raw);
            g.Restore(state);
            return true;
        }

        void PaintPhoto(Graphics g, bool raw)
        {
            var area = ClientRectangle;
            if (area.Width < 1 || area.Height < 1) return;
            if (pictures.Count == 0) { g.Clear(Dark.Back); return; }
            var picture = pictures[pictureIndex];
            // FEAT-RT-330: fill the full home surface, preserving the signed right edge.
            bool panorama = Equals(picture.Tag, "turismo7-background.png");
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            float scale = Math.Max(area.Width / (float)picture.Width, area.Height / (float)picture.Height);
            float width = picture.Width * scale, height = picture.Height * scale;
            // FEAT-RT-181: keep the foreground cars in frame when a wide window crops the sky.
            float x = panorama ? area.Width - width : (area.Width - width) / 2f;
            float y = panorama ? (area.Height - height) / 2f : area.Height - height;
            g.DrawImage(picture, x, y, width, height);
            if (raw) return;
            Color clear = Color.FromArgb(0, Dark.Back), shade = Color.FromArgb(166, Dark.Back);
            using (var fade = new LinearGradientBrush(area, clear, shade, 90f))
            {
                fade.InterpolationColors = new ColorBlend {
                    Colors = new[] { clear, clear, shade },
                    Positions = new[] { 0f, Math.Max(0.01f, 1f - 114f / area.Height), 1f }
                };
                g.FillRectangle(fade, area);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            PaintPhoto(g, false);
            // FEAT-GT7-315: the selected edition and update, and the version line, stay visible
            // on the home view without disturbing the centered Play button or the wordmark.
            int textX = 28, textY = 18;
            if (Caption.Length > 0)
            {
                TextRenderer.DrawText(g, Caption, captionFont, new Point(textX, textY), Dark.Text,
                    TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                textY += 18;
            }
            if (Version.Length > 0)
            {
                TextRenderer.DrawText(g, Version, versionFont, new Point(textX, textY), Dark.DimText,
                    TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                textY += 18;
            }
            if (Player.Length > 0)
            {
                int iconX = textX;
                if (PlayerLogo != null)
                {
                    g.DrawImage(PlayerLogo, new Rectangle(iconX, textY + 1, 16, 16));
                    iconX += 22;
                }
                TextRenderer.DrawText(g, Player, versionFont, new Point(iconX, textY), Dark.Text,
                    TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
            if (Logo != null && (pictures.Count == 0 || !Equals(pictures[pictureIndex].Tag, "turismo7-background.png")))
            {
                int width = Math.Min(200, ClientSize.Width / 5);
                int height = Math.Max(1, width * Logo.Height / Logo.Width);
                g.DrawImage(Logo, new Rectangle(ClientSize.Width - width - BottomInset,
                                                ClientSize.Height - height - BottomInset, width, height));
            }
            if (!play.Enabled && Status.Length > 0)
                TextRenderer.DrawText(g, Status, statusFont,
                    new Rectangle((ClientSize.Width - 500) / 2, play.Top - 33, 500, 26), Dark.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            base.OnPaint(e);
        }
    }
    /// Covers the window while it changes views: the old view darkens, then the new one appears.
    class Curtain : Control
    {
        Bitmap picture;
        float dark;

        public Curtain()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.Black;
        }

        public void Show(Bitmap image, float darkness)
        {
            picture = image;
            dark = darkness;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (picture != null) g.DrawImageUnscaled(picture, 0, 0);
            else g.Clear(Dark.Back);
            float x=(Width+Height*.42f)*dark;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            for(int n=0;n<3;n++){
                using(var edge=new Pen(Color.FromArgb(190-50*n,Dark.Apex),n==0?4:2))
                    g.DrawLine(edge,x+n*7,0,x+n*7-Height*.42f,Height);
            }
        }
    }

    /// A level meter in the launcher's colors (the live input of the wheel window): a dark rounded
    /// track, filled red up to Value.
    class DarkBar : Control
    {
        int minimum, maximum = 100, value;

        public DarkBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
        }

        public int Minimum { get { return minimum; } set { minimum = value; Invalidate(); } }
        public int Maximum { get { return maximum; } set { maximum = value; Invalidate(); } }

        public int Value
        {
            get { return value; }
            set { if (value != this.value) { this.value = value; Invalidate(); } }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Dark.PaintUnder(this, g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new RectangleF(0, 0, Width - 0.5f, Height - 0.5f);
            Dark.FillRounded(g, Dark.Field, track, Height / 2f);
            int range = maximum - minimum;
            float amount = range > 0 ? Math.Max(0, Math.Min(1, (value - minimum) / (float)range)) : 0;
            if (amount > 0)
                Dark.FillRounded(g, Dark.Accent, new RectangleF(0, 0, Math.Max(Height, (Width - 0.5f) * amount), Height - 0.5f), Height / 2f);
        }
    }

    /// A game or system module file Set up can't use (missing, not a SELF/ELF, encrypted): the dump is
    /// incomplete or damaged, and Set up shows how to fix it (dump again). File is null when unknown.
    class DumpFileException : Exception
    {
        public readonly string File;
        public DumpFileException(string file, string message) : base(message) { File = file; }
    }

    /// GT Sport's message for the same: its text already says what to do.
    sealed class SetupDumpException : DumpFileException
    {
        public SetupDumpException(string message) : base(null, message) { }
    }

    /// FIX-RT-029: a game or system module file that is not a decrypted dump: a SELF with encrypted
    /// segments, a file with neither SELF nor ELF magic, or an ELF whose header tables point outside the
    /// file (what the converter rejects with "Invalid ELF section header table"). Such a file is most
    /// likely still encrypted, e.g. copied out of an FPKG folder (RyGT#87). Set up says to decrypt the
    /// dump first instead of showing the converter's generic failure.
    sealed class NotDecryptedException : DumpFileException
    {
        public NotDecryptedException(string file, string message) : base(file, message) { }

        public const string Title = "Set up: decrypt your game dump first";

        public string Explanation
        {
            get
            {
                return "Set up couldn't use this file:\n" + (File ?? "(unknown)") + "\n\n" + Message + "\n\n" +
                       "It is not a decrypted dump and is most likely still encrypted, for example a file copied " +
                       "out of an FPKG or PKG folder. Turismo7 needs decrypted game files and system modules.\n\n" +
                       "Decrypt your dump first: dump the game (and sys_modules) from your PS4 with a dumper that " +
                       "writes decrypted files, select those folders, then run Set up again.";
            }
        }

        /// The converter's log after a failed run: its ELF header errors mean an input that is not a
        /// decrypted dump (the launcher's own check, Self.HeaderProblem, normally finds these first).
        public static NotDecryptedException FromConverterLog(string log, string source)
        {
            try
            {
                if (!System.IO.File.Exists(log)) return null;
                string fail = System.IO.File.ReadAllLines(log).FirstOrDefault(line =>
                    line.Contains("Invalid ELF section header table") || line.Contains("Invalid ELF program header table") ||
                    line.Contains("Invalid ELF section string table index") || line.Contains("Invalid ELF magic number") ||
                    line.Contains("Expected little-endian ELF64 x86-64") || line.Contains("Invalid ELF header size"));
                if (fail == null) return null;
                return new NotDecryptedException(source, "The converter could not read the game executable or one of its modules: " +
                                                         fail.Trim());
            }
            catch (Exception) { return null; }
        }
    }

    /// Unwraps an unencrypted (fake-signed) PS4 SELF into a plain ELF.
    static class Self
    {
        public static bool IsElf(byte[] d)
        {
            return d.Length >= 4 && d[0] == 0x7f && d[1] == (byte)'E' && d[2] == (byte)'L' && d[3] == (byte)'F';
        }

        public static byte[] ToElf(byte[] d, string name)
        {
            if (IsElf(d)) return d;
            if (d.Length < 32 || d[0] != 0x4f || d[1] != 0x15 || d[2] != 0x3d || d[3] != 0x1d)
                throw new NotDecryptedException(name, name + " is neither a SELF nor an ELF file.");
            int count = BitConverter.ToUInt16(d, 24);
            var entries = new Dictionary<long, long[]>();
            for (int i = 0; i < count; i++)
            {
                long props = (long)BitConverter.ToUInt64(d, 32 + i * 32);
                long offset = (long)BitConverter.ToUInt64(d, 40 + i * 32);
                long size = (long)BitConverter.ToUInt64(d, 48 + i * 32);
                if ((props & 0xA) != 0)
                    throw new NotDecryptedException(name, name + " has encrypted or compressed segments. The dump must be decrypted.");
                if ((props & 0x800) != 0) entries[(props >> 20) & 0xFFF] = new[] { offset, size };
            }
            int elf = 32 + count * 32;
            long phoff = (long)BitConverter.ToUInt64(d, elf + 0x20);
            int phnum = BitConverter.ToUInt16(d, elf + 0x38);
            if (phoff != 0x40) throw new Exception(name + ": unexpected ELF header layout.");
            int headerLength = 0x40 + phnum * 0x38;
            long outSize = headerLength;
            var headers = new List<long[]>();
            for (int i = 0; i < phnum; i++)
            {
                int b = elf + 0x40 + i * 0x38;
                long type = BitConverter.ToUInt32(d, b);
                long offset = (long)BitConverter.ToUInt64(d, b + 8);
                long fileSize = (long)BitConverter.ToUInt64(d, b + 0x20);
                headers.Add(new[] { type, offset, fileSize });
                outSize = Math.Max(outSize, offset + fileSize);
            }
            var output = new byte[outSize];
            Array.Copy(d, elf, output, 0, headerLength);
            long selfSize = (long)BitConverter.ToUInt64(d, 16);
            for (int i = 0; i < headers.Count; i++)
            {
                long type = headers[i][0], offset = headers[i][1], fileSize = headers[i][2];
                if (fileSize == 0) continue;
                long[] entry;
                if (entries.TryGetValue(i, out entry))
                    Array.Copy(d, entry[0], output, offset, Math.Min(entry[1], fileSize));
                else if (type == 0x6fffff01 && selfSize + fileSize <= d.Length)
                    Array.Copy(d, selfSize, output, offset, fileSize); // PT_SCE_VERSION follows the body
            }
            return output;
        }

        /// FIX-RT-029: why the converter would reject this ELF's header (the checks of ReadHeader in
        /// core/relinker/relinker/src/parsing/ElfReader.cpp), or null. A decrypted GT7 or GT Sport eboot.bin
        /// or module has no section header table (offset and count 0).
        public static string HeaderProblem(byte[] e)
        {
            if (e.Length < 0x40) return "it is too small for an ELF header";
            if (!IsElf(e)) return "it has no ELF magic";
            if (e[4] != 2 || e[5] != 1 || e[6] != 1 || BitConverter.ToUInt16(e, 0x12) != 62 || BitConverter.ToUInt32(e, 0x14) != 1)
                return "it is not a little-endian ELF64 x86-64 file";
            if (BitConverter.ToUInt16(e, 0x34) != 64) return "its ELF header size is invalid";
            ulong phoff = BitConverter.ToUInt64(e, 0x20), shoff = BitConverter.ToUInt64(e, 0x28);
            int phentsize = BitConverter.ToUInt16(e, 0x36), phnum = BitConverter.ToUInt16(e, 0x38);
            int shentsize = BitConverter.ToUInt16(e, 0x3a), shnum = BitConverter.ToUInt16(e, 0x3c), shstrndx = BitConverter.ToUInt16(e, 0x3e);
            if (phnum != 0 && (phentsize != 56 || !Fits(phoff, (ulong)phnum * (ulong)phentsize, e.Length)))
                return "its program header table (offset 0x" + phoff.ToString("x") + ") is outside the file";
            if (shnum != 0 && (shentsize != 64 || !Fits(shoff, (ulong)shnum * (ulong)shentsize, e.Length)))
                return "its section header table (offset 0x" + shoff.ToString("x") + ") is outside the file";
            if (shstrndx != 0 && shstrndx >= shnum) return "its section string table index is invalid";
            return null;
        }

        static bool Fits(ulong offset, ulong size, long length)
        {
            return offset <= (ulong)length && size <= (ulong)length - offset;
        }

        /// Rewrites PT_SCE_RELRO (0x61000010) as a read-write PT_LOAD so the converter maps it and
        /// allows relocations into it.
        public static byte[] RelroToLoad(byte[] elf)
        {
            long phoff = (long)BitConverter.ToUInt64(elf, 0x20);
            int phnum = BitConverter.ToUInt16(elf, 0x38);
            for (int i = 0; i < phnum; i++)
            {
                int header = (int)phoff + i * 0x38;
                if (BitConverter.ToUInt32(elf, header) != 0x61000010) continue;
                BitConverter.GetBytes(1u).CopyTo(elf, header);     // PT_LOAD
                BitConverter.GetBytes(6u).CopyTo(elf, header + 4); // read, write
            }
            return elf;
        }
    }

    /// Finishes the converted GTSport.exe: the launcher's icon (RyGTLauncher.exe's embedded copy of ryGT.ico),
    /// so Explorer and shortcuts show the game's art instead of a blank program icon, and the Windows
    /// (GUI) subsystem, so a double-click opens only the game window, without a console.
    static class GameExe
    {
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr BeginUpdateResource(string file, bool deleteExisting);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool UpdateResource(IntPtr update, IntPtr type, IntPtr name, ushort language, byte[] data, uint size);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool EndUpdateResource(IntPtr update, bool discard);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr LoadLibraryEx(string file, IntPtr reserved, uint flags);

        [DllImport("kernel32.dll")]
        static extern IntPtr FindResource(IntPtr module, IntPtr name, IntPtr type);

        [DllImport("kernel32.dll")]
        static extern bool FreeLibrary(IntPtr module);

        const int RtIcon = 3, RtGroupIcon = 14;
        const ushort GuiSubsystem = 2;

        public static bool IsPrepared(string exe)
        {
            return (Wine.Detected || HasIcon(exe)) && ReadSubsystem(exe) == GuiSubsystem &&
                   (Wine.Detected || HasResource(exe, RtManifest));
        }

        public static void Prepare(string exe)
        {
            // (Not the icon under Wine: it is only for Windows' Explorer, and this keeps Set up from
            // depending on Wine rewriting the resources of a 100 MB program.)
            if (!Wine.Detected && !HasIcon(exe)) ApplyIcon(exe, EmbeddedIcon());
            if (ReadSubsystem(exe) != GuiSubsystem) WriteSubsystem(exe, GuiSubsystem);
            ApplyManifest(exe);
        }

        const int RtManifest = 24;

        /// PERF-RT-069: the game runs on the Segment Heap (Windows 10 2004 and later; older Windows
        /// ignores the setting). AMD's shader compiler allocates its large blocks from the process
        /// heap, whose default (NT) heap takes one lock for them: on a Radeon 610M, 15 of 16
        /// precompile workers waited there and GT7's cold precompile built ~1,000 pipelines in
        /// 75 s on 3.7 logical processors; on the Segment Heap, in ~10 s on 12.7.
        const string SegmentHeapManifest =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\r\n" +
            "<assembly xmlns=\"urn:schemas-microsoft-com:asm.v1\" manifestVersion=\"1.0\">\r\n" +
            "  <application xmlns=\"urn:schemas-microsoft-com:asm.v3\">\r\n" +
            "    <windowsSettings>\r\n" +
            "      <heapType xmlns=\"http://schemas.microsoft.com/SMI/2020/WindowsSettings\">SegmentHeap</heapType>\r\n" +
            "    </windowsSettings>\r\n" +
            "  </application>\r\n" +
            "</assembly>\r\n";

        /// Writes the Segment Heap manifest into a game executable that has none (not under Wine, which
        /// ignores it; an executable that already has a manifest keeps its own).
        public static void ApplyManifest(string exe)
        {
            if (Wine.Detected || HasResource(exe, RtManifest)) return;
            byte[] data = Encoding.UTF8.GetBytes(SegmentHeapManifest);
            IntPtr update = BeginUpdateResource(exe, false);
            if (update == IntPtr.Zero) throw new Exception("Could not open " + exe + " (error " + Marshal.GetLastWin32Error() + ").");
            bool ok = UpdateResource(update, (IntPtr)RtManifest, (IntPtr)1, 0x0409, data, (uint)data.Length);
            if (!EndUpdateResource(update, !ok) || !ok)
                throw new Exception("Could not write the manifest into " + exe + " (error " + Marshal.GetLastWin32Error() + ").");
        }

        /// FEAT-GTS-290 (from ryGT7): GT7.exe gets the player's own game icon (sce_sys\icon0.png, by default
        /// the one in app0 beside the executable) instead of the launcher's.
        public static void PrepareGt7(string exe, string iconPath = null)
        {
            if (iconPath == null) iconPath = Path.Combine(App0Layout.Top(Path.GetDirectoryName(exe), GameInfo.GT7.TitleId), "sce_sys", "icon0.png");
            if (!Wine.Detected && File.Exists(iconPath) && !HasIcon(exe)) ApplyIcon(exe, IconFromPng(iconPath));
            if (ReadSubsystem(exe) != GuiSubsystem) WriteSubsystem(exe, GuiSubsystem);
            ApplyManifest(exe); // PERF-RT-069
        }

        static byte[] EmbeddedIcon()
        {
            using (var stream = typeof(GameExe).Assembly.GetManifestResourceStream("turismo7.ico"))
            {
                if (stream == null) throw new Exception("Turismo7.exe has no embedded icon.");
                var ico = new byte[stream.Length];
                stream.Read(ico, 0, ico.Length);
                return ico;
            }
        }

        /// A .ico of PNG images (16 to 256 pixels) made from a picture.
        static byte[] IconFromPng(string iconPath)
        {
            using (var original = Image.FromFile(iconPath))
            using (var output = new MemoryStream())
            using (var writer = new BinaryWriter(output))
            {
                int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
                var images = new List<byte[]>();
                foreach (int size in sizes)
                    using (var bitmap = new Bitmap(original, size, size))
                    using (var png = new MemoryStream())
                    { bitmap.Save(png, System.Drawing.Imaging.ImageFormat.Png); images.Add(png.ToArray()); }
                writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)sizes.Length);
                int offset = 6 + sizes.Length * 16;
                for (int i = 0; i < sizes.Length; i++)
                {
                    writer.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
                    writer.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
                    writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)32);
                    writer.Write(images[i].Length); writer.Write(offset); offset += images[i].Length;
                }
                foreach (byte[] image in images) writer.Write(image);
                return output.ToArray();
            }
        }

        public static void ApplyVersionInfo(string exe)
        {
            if (Wine.Detected) return;
            if (HasResource(exe, RtVersion) &&
                !String.Equals(FileVersionInfo.GetVersionInfo(exe).CompanyName, "RyGT", StringComparison.Ordinal)) return;
            byte[] data = VersionInfo(new[] {
                new[] { "CompanyName", LauncherVersion.Product },
                new[] { "FileDescription", "Gran Turismo Sport" },
                new[] { "FileVersion", "1.69" },
                new[] { "InternalName", "Gran Turismo Sport" },
                new[] { "OriginalFilename", "Gran Turismo Sport.exe" }, // FEAT-RT-082
                new[] { "ProductName", "Gran Turismo Sport" },
                new[] { "ProductVersion", "1.69" },
            });
            IntPtr update = BeginUpdateResource(exe, false);
            if (update == IntPtr.Zero) throw new Exception("Could not open " + exe + " (error " + Marshal.GetLastWin32Error() + ").");
            bool ok = UpdateResource(update, (IntPtr)RtVersion, (IntPtr)1, 0x0409, data, (uint)data.Length);
            if (!EndUpdateResource(update, !ok) || !ok)
                throw new Exception("Could not write the version information into " + exe + " (error " + Marshal.GetLastWin32Error() + ").");
        }

        const int RtVersion = 16;

        static bool HasResource(string exe, int type)
        {
            IntPtr module = LoadLibraryEx(exe, IntPtr.Zero, 0x2 | 0x20);
            if (module == IntPtr.Zero) return false;
            try { return FindResource(module, (IntPtr)1, (IntPtr)type) != IntPtr.Zero; }
            finally { FreeLibrary(module); }
        }

        static byte[] VersionInfo(string[][] strings)
        {
            var fixedInfo = new MemoryStream();
            var w = new BinaryWriter(fixedInfo);
            w.Write(0xFEEF04BDu); w.Write(0x00010000u);
            w.Write(0x00010045u); w.Write(0u);
            w.Write(0x00010045u); w.Write(0u);
            w.Write(0x3Fu); w.Write(0u); w.Write(0x40004u);
            w.Write(1u); w.Write(0u); w.Write(0u); w.Write(0u);
            var table = new List<byte[]>();
            foreach (var s in strings)
                table.Add(Block(s[0], Encoding.Unicode.GetBytes(s[1] + "\0"), (s[1].Length + 1), 1, null));
            byte[] stringTable = Block("040904b0", null, 0, 1, table);
            byte[] stringFileInfo = Block("StringFileInfo", null, 0, 1, new List<byte[]> { stringTable });
            byte[] translation = Block("Translation", new byte[] { 0x09, 0x04, 0xb0, 0x04 }, 4, 0, null);
            byte[] varFileInfo = Block("VarFileInfo", null, 0, 1, new List<byte[]> { translation });
            return Block("VS_VERSION_INFO", fixedInfo.ToArray(), 52, 0,
                         new List<byte[]> { stringFileInfo, varFileInfo });
        }

        static byte[] Block(string key, byte[] value, int valueLength, ushort type, List<byte[]> children)
        {
            var block = new MemoryStream();
            var w = new BinaryWriter(block);
            w.Write((ushort)0); w.Write((ushort)valueLength); w.Write(type);
            w.Write(Encoding.Unicode.GetBytes(key + "\0"));
            while (block.Length % 4 != 0) w.Write((byte)0);
            if (value != null) w.Write(value);
            if (children != null)
                foreach (var child in children)
                {
                    while (block.Length % 4 != 0) w.Write((byte)0);
                    w.Write(child);
                }
            byte[] bytes = block.ToArray();
            BitConverter.GetBytes((ushort)bytes.Length).CopyTo(bytes, 0);
            return bytes;
        }

        // The subsystem field of the PE optional header: PE header offset at 0x3c, then the "PE\0\0"
        // signature (4 bytes), the file header (20 bytes) and 68 bytes into the optional header.
        static long SubsystemOffset(BinaryReader reader)
        {
            reader.BaseStream.Position = 0x3c;
            return reader.ReadInt32() + 4 + 20 + 68;
        }

        static ushort ReadSubsystem(string exe)
        {
            using (var reader = new BinaryReader(File.OpenRead(exe)))
            {
                reader.BaseStream.Position = SubsystemOffset(reader);
                return reader.ReadUInt16();
            }
        }

        static void WriteSubsystem(string exe, ushort subsystem)
        {
            using (var stream = new FileStream(exe, FileMode.Open, FileAccess.ReadWrite))
            {
                long offset = SubsystemOffset(new BinaryReader(stream));
                stream.Position = offset;
                stream.Write(BitConverter.GetBytes(subsystem), 0, 2);
            }
        }

        static bool HasIcon(string exe)
        {
            IntPtr module = LoadLibraryEx(exe, IntPtr.Zero, 0x2 | 0x20); // as a data file and image resource
            if (module == IntPtr.Zero) return false;
            try { return FindResource(module, (IntPtr)1, (IntPtr)RtGroupIcon) != IntPtr.Zero; }
            finally { FreeLibrary(module); }
        }

        /// Adds every image of the .ico as RT_ICON 1..n and the icon group as RT_GROUP_ICON 1.
        static void ApplyIcon(string exe, byte[] ico)
        {
            int count = BitConverter.ToUInt16(ico, 4);
            IntPtr update = BeginUpdateResource(exe, false);
            if (update == IntPtr.Zero) throw new Exception("Could not open " + exe + " (error " + Marshal.GetLastWin32Error() + ").");
            bool ok = false;
            try
            {
                var group = new MemoryStream();
                var writer = new BinaryWriter(group);
                writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)count);
                for (int i = 0; i < count; i++)
                {
                    int entry = 6 + 16 * i;
                    int size = BitConverter.ToInt32(ico, entry + 8), offset = BitConverter.ToInt32(ico, entry + 12);
                    var image = new byte[size];
                    Array.Copy(ico, offset, image, 0, size);
                    if (!UpdateResource(update, (IntPtr)RtIcon, (IntPtr)(i + 1), 0, image, (uint)size))
                        throw new Exception("Could not add the icon (error " + Marshal.GetLastWin32Error() + ").");
                    writer.Write(ico, entry, 12);   // width, height, colors, reserved, planes, bit count, size
                    writer.Write((ushort)(i + 1)); // the RT_ICON id instead of the file offset
                }
                var data = group.ToArray();
                if (!UpdateResource(update, (IntPtr)RtGroupIcon, (IntPtr)1, 0, data, (uint)data.Length))
                    throw new Exception("Could not add the icon group (error " + Marshal.GetLastWin32Error() + ").");
                ok = true;
            }
            finally
            {
                if (!EndUpdateResource(update, !ok) && ok)
                    throw new Exception("Could not write the icon into " + exe + " (error " + Marshal.GetLastWin32Error() + ").");
            }
        }
    }

    static class AmdSoftware
    {
        // AMD Software can mark a manually added game hidden again; every start clears that.
        static void Unhide(string list, string exe)
        {
            // AMD Software rewrites the list when it closes; leave it alone while it is open.
            if (Process.GetProcessesByName("RadeonSoftware").Length != 0) return;
            string text = File.ReadAllText(list);
            int at = text.IndexOf(exe.Replace("\\", "\\\\"), StringComparison.OrdinalIgnoreCase);
            if (at < 0) return;
            int entry = text.LastIndexOf("\"FSRUpgradeAvailable\"", at, StringComparison.Ordinal);
            int hidden = entry < 0 ? -1 : text.IndexOf("\"hidden\"", entry, StringComparison.Ordinal);
            if (hidden < 0) return;
            int value = text.IndexOf('"', text.IndexOf(':', hidden)) + 1;
            if (String.CompareOrdinal(text, value, "TRUE", 0, 4) != 0) return;
            File.Copy(list, list + ".turismo7-unhide-backup", true);
            File.WriteAllText(list, text.Substring(0, value) + "FALSE" + text.Substring(value + 4), new UTF8Encoding(false));
        }

        public static void EnsureGameEntry(string root, string exe)
        {
            try
            {
                if (Wine.Detected || Environment.GetEnvironmentVariable("RYGT_AMD_SOFTWARE") == "0") return;
                string list = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                           "AMD", "CN", "gmdb.blb");
                string script = Path.Combine(root, "tools", "amd", "Add-To-AMD-Software.ps1");
                string marker = Path.Combine(root, "user", "amd-software-entry.txt");
                if (!File.Exists(list) || !File.Exists(script) || !File.Exists(exe)) return;
                Unhide(list, exe);
                if (File.Exists(marker) && File.ReadAllText(marker).Trim() == exe) return;
                string escaped = exe.Replace("\\", "\\\\");
                if (File.ReadAllText(list).IndexOf(escaped, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    File.WriteAllText(marker, exe);
                    return;
                }
                var start = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -GameExe \"" + exe + "\"")
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                };
                using (var process = Process.Start(start))
                {
                    string output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
                    if (!process.WaitForExit(30000)) return;
                    if (process.ExitCode == 0) File.WriteAllText(marker, exe);
                    // The game whose exe this is: its logs\<serial> folder.
                    string serial = GameInfo.Of(GameInfo.GT7.IsExeName(Path.GetFileName(exe)) ? GameKind.GT7 : GameKind.GTSport).TitleId; // FEAT-RT-082
                    Directory.CreateDirectory(LogFiles.Folder(root, serial));
                    File.AppendAllText(Path.Combine(LogFiles.Folder(root, serial), "setup.log"),
                                       "AMD Software game list: " + output.Trim() + Environment.NewLine);
                }
            }
            catch { }
        }
    }

    // A local build record, not an authenticity signature. Written only after setup succeeds.
    static class GameBuildIntegrity
    {
        public static string Hash(string exe)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (var stream = File.OpenRead(exe))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        public static bool Matches(string exe)
        {
            string stamp = exe + ".sha256";
            if (!File.Exists(exe) || !File.Exists(stamp)) return false;
            string recorded = File.ReadAllText(stamp).Trim();
            return recorded.Length == 64 && recorded.All(Uri.IsHexDigit) &&
                   String.Equals(recorded, Hash(exe), StringComparison.OrdinalIgnoreCase);
        }

        public static void RequireStopped(string exe)
        {
            if (!File.Exists(exe)) return;
            try { using (File.Open(exe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } }
            catch (IOException e) { throw new IOException("Close the game before rebuilding its executable.", e); }
        }

        public static void Record(string exe)
        {
            File.WriteAllText(exe + ".sha256", Hash(exe) + Environment.NewLine);
        }

        public static bool Ensure(string exe, Action rebuild)
        {
            if (Matches(exe)) return false;
            RequireStopped(exe);
            rebuild();
            if (!Matches(exe)) throw new IOException("The rebuilt game did not match its recorded SHA-256; it will not be started.");
            return true;
        }
    }

    /// FIX-GTS-286: a release's notes, one entry per heading, paragraph or bullet; headings bold, nested
    /// bullets indented, long entries wrapped. Scrolled by pixels, so it ends where the text ends.
    class ChangelogDialog : Form
    {
        sealed class NotesView : Control
        {
            readonly List<KeyValuePair<int, string>> entries;
            readonly Font heading, italic;
            readonly List<Rectangle> areas = new List<Rectangle>();
            const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.Left;
            const TextFormatFlags Line = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            // FEAT-RT-045: a nightly's commit, "title *(author)*": the author in italics after the title.
            static readonly System.Text.RegularExpressions.Regex Authored = new System.Text.RegularExpressions.Regex(@"^(.*) \*(\([^()]*\))\*$");

            public NotesView(List<KeyValuePair<int, string>> entries, Font font)
            {
                this.entries = entries;
                Font = font;
                heading = new Font(font.FontFamily, font.Size + 2.5f, FontStyle.Bold); // FEAT-RT-045: larger than the entries
                italic =new Font(font, FontStyle.Italic);
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            static int Indent(int level) { return level == 0 ? 8 : level == 1 ? 24 : 42; }

            /// Lays the entries out for `width`; the height they take.
            public new int Layout(int width)
            {
                areas.Clear();
                int y = 6;
                foreach (var entry in entries)
                {
                    if (entry.Key == 0 && y > 6) y += 10;
                    int x = Indent(entry.Key), w = Math.Max(100, width - x - 12);
                    var size = TextRenderer.MeasureText(entry.Value, entry.Key == 0 ? heading : Font, new Size(w, 0), Flags);
                    var authored = entry.Key > 0 ? Authored.Match(entry.Value) : System.Text.RegularExpressions.Match.Empty;
                    if (authored.Success && !FitsOneLine(authored, w))
                        // A long title wraps, and its author goes on the line under it.
                        size = new Size(w, TextRenderer.MeasureText(authored.Groups[1].Value, Font, new Size(w, 0), Flags).Height +
                                           TextRenderer.MeasureText(authored.Groups[2].Value, italic, new Size(w, 0), Line).Height);
                    else if (authored.Success)
                        size = new Size(w, TextRenderer.MeasureText(authored.Groups[1].Value, Font, new Size(w, 0), Line).Height);
                    areas.Add(new Rectangle(x, y, w, size.Height));
                    y += size.Height + (entry.Key == 0 ? 12 : 6); // FEAT-RT-045: more room under a heading
                }
                return y + 4;
            }

            /// Where the author starts after a title: the title's width and one space (GDI drops a trailing
            /// space from a measure, and padding added more than a space).
            int AuthorX(string title)
            {
                int space = TextRenderer.MeasureText("a a", Font, Size.Empty, Line).Width - TextRenderer.MeasureText("aa", Font, Size.Empty, Line).Width;
                return TextRenderer.MeasureText(title, Font, Size.Empty, Line).Width + space;
            }

            bool FitsOneLine(System.Text.RegularExpressions.Match authored, int width)
            {
                return AuthorX(authored.Groups[1].Value) +
                       TextRenderer.MeasureText(authored.Groups[2].Value, italic, Size.Empty, Line).Width <= width;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                for (int k = 0; k < entries.Count && k < areas.Count; ++k)
                {
                    var area = areas[k];
                    if (!e.ClipRectangle.IntersectsWith(area)) continue;
                    var entry = entries[k];
                    if (entry.Key > 0)
                        TextRenderer.DrawText(e.Graphics, entry.Key == 1 ? "\u2022" : "\u2013", Font, new Point(area.X - 13, area.Y), Dark.DimText, TextFormatFlags.NoPrefix);
                    var authored = entry.Key > 0 ? Authored.Match(entry.Value) : System.Text.RegularExpressions.Match.Empty;
                    if (authored.Success)
                    {
                        string title = authored.Groups[1].Value, author = authored.Groups[2].Value;
                        if (FitsOneLine(authored, area.Width))
                        {
                            TextRenderer.DrawText(e.Graphics, title, Font, area.Location, Dark.Text, Line);
                            int x = area.X + AuthorX(title);
                            TextRenderer.DrawText(e.Graphics, author, italic, new Point(x, area.Y), Dark.DimText, Line);
                        }
                        else
                        {
                            int h = TextRenderer.MeasureText(title, Font, new Size(area.Width, 0), Flags).Height;
                            TextRenderer.DrawText(e.Graphics, title, Font, new Rectangle(area.X, area.Y, area.Width, h), Dark.Text, Flags);
                            TextRenderer.DrawText(e.Graphics, author, italic, new Point(area.X, area.Y + h), Dark.DimText, Line);
                        }
                        continue;
                    }
                    TextRenderer.DrawText(e.Graphics, entry.Value, entry.Key == 0 ? heading : Font, area, entry.Key == 0 ? Color.White : Dark.Text, Flags);
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) { heading.Dispose(); italic.Dispose(); }
                base.Dispose(disposing);
            }
        }

        public ChangelogDialog(ReleaseInfo release)
        {
            Text = release.Name.Length > 0 ? System.Text.RegularExpressions.Regex.Replace(release.Name, @"(?i)\bRyGT[7S]?\b", LauncherVersion.Product) : "Changelog"; // FIX-RT-010: one name
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { } // the launcher's logo
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            ClientSize = new Size(760, 560);
            MinimumSize = new Size(420, 300);
            Font = Dark.Ui(9.5f);
            Padding = new Padding(12);
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Dark.Field };
            var view = new NotesView(release.Changes(), Font) { BackColor = Dark.Field, Location = new Point(0, 0) };
            scroll.Controls.Add(view);
            // The view is as tall as its text, so the panel scrolls exactly to its end.
            Action fit = delegate
            {
                int width = scroll.ClientSize.Width;
                int height = view.Layout(width);
                if (height > scroll.ClientSize.Height && !scroll.VerticalScroll.Visible)
                    height = view.Layout(width - SystemInformation.VerticalScrollBarWidth); // room for the bar
                view.Size = new Size(Math.Max(1, scroll.ClientSize.Width), height);
                view.Invalidate();
            };
            scroll.Resize += delegate { fit(); };
            scroll.MouseEnter += delegate { scroll.Focus(); };
            view.MouseEnter += delegate { scroll.Focus(); };
            var close = new Button { Text = "Close", DialogResult = DialogResult.Cancel, AutoSize = true };
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0), BackColor = Color.Transparent };
            bottom.Controls.Add(close);
            Controls.Add(scroll);
            Controls.Add(bottom);
            CancelButton = close;
            Dark.Apply(this);
            scroll.BackColor = Dark.Field;
            view.BackColor = Dark.Field;
            HandleCreated += delegate { Dark.TitleBar(this); };
            Shown += delegate { fit(); scroll.Focus(); };
        }
    }

    class Settings
    {
        public string Game = "", Update = "", Modules = "", Fonts = "";
        public string StdoutLevel = "Warning";
        public bool HddStreaming = false;
        public bool ShowAdvanced = false; // FEAT-GTS-438: the Advanced page; FEAT-GTS-266: hidden by default
        public bool PromptObsolete = true; // FEAT-GTS-469: offer to remove obsolete config entries
        public List<EnvVar> Env = new List<EnvVar>(); // FEAT-GTS-433
        readonly string path;

        /// FEAT-GTS-290: a null path (a game without its folder yet) keeps the values in memory only.
        public Settings(string path)
        {
            this.path = path;
            if (path == null || !File.Exists(path)) return;
            foreach (var line in File.ReadAllLines(path))
            {
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                if (line.Substring(0, eq).Trim() == "env")
                {
                    var entry = CustomEnvironment.Parse(line.Substring(eq + 1)); // the value as written, not trimmed
                    if (entry != null) Env.Add(entry);
                    continue;
                }
                string key = line.Substring(0, eq).Trim(), value = line.Substring(eq + 1).Trim();
                if (key == "game") Game = value;
                else if (key == "update") Update = value;
                else if (key == "modules") Modules = value;
                else if (key == "fonts") Fonts = value;
                else if (key == "stdout_level") StdoutLevel = LogFiles.Levels[LogFiles.LevelIndex(value)];
                else if (key == "hdd_streaming") HddStreaming = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
                else if (key == "show_advanced") ShowAdvanced = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
                else if (key == "prompt_obsolete") PromptObsolete = !(value == "0" || value.Equals("false", StringComparison.OrdinalIgnoreCase));
            }
        }

        /// FEAT-GTS-291: each game's settings are <TitleId>.RyGT.ini in its folder (CUSA03220.RyGT.ini for GT
        /// Sport, CUSA24769.RyGT.ini for GT7, where GT Sport had RyGT.ini and GT7 RyGT7.ini plus a RyGT.ini the
        /// runtime read; SharedNames). The runtime reads the same file (game=, update=, stdout_level=), so
        /// GT7's values are no longer mirrored into another one. GT7's has no hdd_streaming or
        /// prompt_obsolete line, as ryGT7's launcher wrote it.
        public bool IsGt7 { get { return path != null && Path.GetFileName(path).StartsWith(GameInfo.GT7.TitleId, StringComparison.OrdinalIgnoreCase); } }

        static readonly string[] OwnKeys = { "game", "update", "modules", "fonts", "stdout_level", "hdd_streaming", "show_advanced", "prompt_obsolete", "env" };

        /// Writes this class's lines, then every other line of the file as it was (online play's keys, which
        /// OnlinePlay keeps in the same file, and anything else).
        public void Save()
        {
            if (path == null) return;
            var lines = new List<string> { "game=" + Game, "update=" + Update, "modules=" + Modules, "fonts=" + Fonts, "stdout_level=" + StdoutLevel };
            if (!IsGt7) lines.Add("hdd_streaming=" + (HddStreaming ? "1" : "0"));
            lines.Add("show_advanced=" + (ShowAdvanced ? "1" : "0"));
            if (!IsGt7) lines.Add("prompt_obsolete=" + (PromptObsolete ? "1" : "0"));
            foreach (var entry in Env) lines.Add("env=" + CustomEnvironment.Format(entry));
            if (File.Exists(path))
                foreach (var line in File.ReadAllLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0 && OwnKeys.Contains(line.Substring(0, eq).Trim())) continue;
                    if (line.Trim().Length == 0) continue;
                    lines.Add(line);
                }
            File.WriteAllLines(path, lines);
        }
    }

    partial class LoaderForm : Form, IBackdrop
    {
        // FEAT-GTS-290: one launcher for GT Sport and GT7. Each game has its folder (its exe, runtime,
        // <TitleId>.RyGT.ini, config, logs and shaders; FEAT-GTS-291: both may be one folder), so `root` and
        // `settings` are the selected game's. The settings pages are built for the selected game and built again when it changes.
        readonly string launcherRoot = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        readonly LauncherState state;
        GameKind target;
        readonly Dictionary<GameKind, Settings> loadedSettings = new Dictionary<GameKind, Settings>();
        readonly Dictionary<GameKind, string> loadedFrom = new Dictionary<GameKind, string>();

        /// The selected game's folder (its GTSport.exe or GT7.exe and everything Set up makes).
        string root { get { return state.RootOf(target); } }

        /// The selected game's <TitleId>.RyGT.ini (CUSA03220.RyGT.ini for GT Sport, CUSA24769.RyGT.ini for GT7).
        Settings settings { get { return SettingsOf(target); } }

        Settings SettingsOf(GameKind game)
        {
            string folder = state.Ready(game) ? state.RootOf(game) : "";
            Settings found;
            string from;
            if (loadedSettings.TryGetValue(game, out found) && loadedFrom.TryGetValue(game, out from) &&
                string.Equals(from, folder, StringComparison.OrdinalIgnoreCase)) return found;
            // A game without its folder yet keeps its paths in memory only (Save does nothing).
            found = new Settings(folder.Length > 0 ? GameInfo.Of(game).IniPath(folder) : null);
            loadedSettings[game] = found;
            loadedFrom[game] = folder;
            return found;
        }

        bool RootReady(GameKind game) { return state.Ready(game); }

        GameInfo info { get { return GameInfo.Of(target); } }

        TextBox log;
        Button setup, addDlss, downloadDlss;
        readonly Button play;
        readonly Label status;
        volatile bool busy;
        Action<bool> showAdvanced; // FEAT-GTS-438
        // Home: the picture over the whole window with the title, Play and the settings button.
        // Settings: a horizontal category bar and its pages.
        readonly HomeView home;
        readonly HomeButton homeSettings, settingsBack;
        readonly ToolStripMenuItem settingsItem;
        readonly ToolTip homeToolTip = new ToolTip();
        readonly ToolStripMenuItem updateItem; // FEAT-GTS-272
        readonly ToolStripMenuItem changelogItem; // FIX-GTS-286
        ReleaseInfo pendingUpdate;
        bool zipUpdateRunning; // FEAT-RT-186
        readonly Panel settingsView, pagesHost;
        readonly FlowLayoutPanel settingsTabs;
        readonly Curtain curtain;
        readonly Dictionary<string, Panel> pages = new Dictionary<string, Panel>();
        readonly Dictionary<string, SettingsTab> pageItems = new Dictionary<string, SettingsTab>();
        string[] pageNames = { "Game" };
        string lastPage = "Game";
        // Pages left out of navigation (Advanced when Settings > About turns it off). Control.Visible
        // cannot tell: it is false for every item while the settings view is hidden.
        readonly HashSet<string> hiddenPages = new HashSet<string>();
        // Each game's folder, game, update, system modules and fonts fields on the Game page.
        readonly Dictionary<GameKind, TextBox[]> pathBoxes = new Dictionary<GameKind, TextBox[]>();
        bool pagesStale, obsoleteAsked;
        string logCarry = "";

        internal void FitLauncherArea(Size area)
        {
            if(area.Width<=0 || area.Height<=0)return;
            MinimumSize=new Size(Math.Min(1040,area.Width),Math.Min(640,area.Height));
            Size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
        }

        public LoaderForm() : this(null, null) { }

        /// The tests and --setup --game: a game (and a folder for it) instead of RyGT-Launcher.ini's.
        internal LoaderForm(GameKind? game, string folder) : this(game, folder, true) { }

        /// FIX-RT-076: transient false is the launcher's own window opened with --game gts|gt7 (each RecompLauncher
        /// tile, RyGT #181): that game is shown first, and the launcher saves its settings as usual.
        internal LoaderForm(GameKind? game, string folder, bool transient)
        {
            // FIX-RT-320: assign the embedded multi-size icon before any window handle is created.
            using (var stream = typeof(LoaderForm).Assembly.GetManifestResourceStream("turismo7.ico"))
            {
                if (stream != null)
                {
                    using (var source = new Icon(stream, SystemInformation.IconSize))
                        Icon = (Icon)source.Clone();
                    var ownedIcon = Icon;
                    Disposed += delegate { ownedIcon.Dispose(); };
                }
            }
            state = new LauncherState(launcherRoot);
            if (game.HasValue)
            {
                state.Transient = transient;
                state.Last = game.Value;
                if (folder != null) state.SetRoot(game.Value, folder);
            }
            // FEAT-RT-177: normal startup and setup target GT7, including installs that saved game=gts.
            // Explicit legacy invocations still select their requested game.
            target = game ?? GameKind.GT7;
            MigrateGt7Serial(); // GAME-004, FEAT-GTS-291: before anything reads either game's settings
            SetAccent(info.Accent, info.AccentHover, info.AccentText);
            Font = Dark.Ui(9.5f);
            ClientSize = target == GameKind.GT7 ? new Size(1640, 684) : new Size(1280, 760);
            // FEAT-RT-257: the logical work area can be shorter than 640 at high Windows scale.
            FitLauncherArea(Screen.FromPoint(Cursor.Position).WorkingArea.Size);
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            BackColor = Dark.Back;
            // The launcher pictures (launcher\background*.png or .jpg in the game's folder, else the
            // game's own pic1.png) fill the home view, one after another when there are several.
            pictures = LoadBackgrounds();
            ResizeRedraw = true;

            settingsView = new Panel { Dock = DockStyle.Fill, BackColor = Dark.Panel, Visible = false };

            play = new HomeButton { Size = new Size(218, 54), Font = Dark.Semibold(12f), Primary = true, PlayIcon = true };
            Disposed+=delegate{ClearCues();};
            play.Click += delegate
            {
                if(!autoPlay)Cue("Start");
                if (pagesStale) BuildPages(); // GT7's online play uses its pages' fields
                if (target == GameKind.GT7) PlayFromSwitch(); else Play();
            };
            // FEAT-RT-182: a compact, keyboard-accessible settings button over the photograph.
            homeSettings = new HomeButton { Size = new Size(43, 40), SettingsIcon = true, Name = "LauncherSettings" };
            homeSettings.Click += delegate { ShowSettings(lastPage); };
            home = new HomeView(pictures, (HomeButton)play, homeSettings) { Dock = DockStyle.Fill };
            var homeMenu = new ContextMenuStrip { BackColor = Dark.Card, ForeColor = Dark.Text, ShowImageMargin = false };
            settingsItem = new ToolStripMenuItem { ShortcutKeyDisplayString = "F2" };
            settingsItem.Click += delegate { ShowSettings(lastPage); };
            homeMenu.Items.Add(settingsItem);
            // FIX-RT-171: leave pending updates in an existing installation alone.
            if (Updater.RemoteAvailable && RootReady(GameKind.GTSport)) Updater.CleanUp(state.RootOf(GameKind.GTSport));
            if (Updater.RemoteAvailable && RootReady(GameKind.GT7)) Updater.CleanUp(state.RootOf(GameKind.GT7));
            updateItem = new ToolStripMenuItem { Available = false };
            updateItem.Click += delegate { InstallUpdate(); };
            changelogItem = new ToolStripMenuItem { Available = false };
            changelogItem.Click += delegate
            {
                if (pendingUpdate == null) return;
                using (var dialog = new ChangelogDialog(pendingUpdate)) dialog.ShowDialog(this);
            };
            homeMenu.Items.AddRange(new ToolStripItem[] { updateItem, changelogItem });
            home.ContextMenuStrip = play.ContextMenuStrip = homeMenu;
            home.Disposed += delegate { homeMenu.Dispose(); homeToolTip.Dispose(); };
            curtain = new Curtain { Dock = DockStyle.Fill, Visible = false };
            Controls.Add(curtain);
            Controls.Add(settingsView);
            Controls.Add(home);
            // The status shows on the home view and on the Game page.
            status = new Label { AutoSize = true };
            status.TextChanged += delegate { home.Status = status.Text; home.Invalidate(false); };

            // FEAT-RT-180: one horizontal category bar across the settings workspace.
            var settingsHeader = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = Dark.Back };
            var headerLogo = EmbeddedPicture("turismo7-logo.png");
            if (headerLogo != null)
            {
                var logo = new PictureBox { Image = headerLogo, SizeMode = PictureBoxSizeMode.Zoom,
                    Location = new Point(32, 13), Size = new Size(145, 42) };
                logo.Disposed += delegate { headerLogo.Dispose(); };
                settingsHeader.Controls.Add(logo);
            }
            else
                settingsHeader.Controls.Add(new Label { Text = LauncherVersion.Product, AutoSize = true,
                    Font = Dark.Semibold(16f), Location = new Point(32, 21) });
            settingsBack = new HomeButton {
                Size = new Size(108, 33), Font = Dark.Semibold(10f) };
            settingsBack.Click += delegate { ShowHome(); };
            settingsHeader.Controls.Add(settingsBack);
            // FEAT-RT-197: leave Home and the existing tab order intact.
            overviewButton = new HomeButton {Location=new Point(204,18),Size=new Size(152,33),Font=Dark.Semibold(10f)};
            overviewButton.Click += delegate { FoundationDialog(); };
            settingsHeader.Controls.Add(overviewButton);
            var release = new Label { AutoSize = true, Text = LauncherVersion.Semantic,
                Font = Dark.Mono(9.5f), ForeColor = Dark.DimText, Tag = "heading" };
            settingsHeader.Controls.Add(release);
            settingsHeader.Paint += delegate(object sender, PaintEventArgs e) {
                var g=e.Graphics;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                // Carry the angled edge of the launch button across the header.
                int left=overviewButton.Visible?overviewButton.Right+24:205;
                int right=release.Left-20;
                if(right-left>110){
                    using(var rule=new Pen(Dark.Line))
                        g.DrawLine(rule,left,35,right-75,35);
                    for(int n=0;n<7;n++){
                        float x=right-66+n*9;
                        using(var brush=new SolidBrush(Color.FromArgb(48+26*n,Dark.Apex)))
                            g.FillPolygon(brush,new[]{new PointF(x,44),new PointF(x+8,26),
                                new PointF(x+13,26),new PointF(x+5,44)});
                    }
                }
            };
            settingsHeader.Resize += delegate {
                settingsHeader.Invalidate();
                settingsBack.Location = new Point(settingsHeader.Width - 34 - settingsBack.Width, 18);
                release.Location = new Point(settingsBack.Left - release.Width - 18, 26);
            };
            settingsTabs = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46,
                Padding = new Padding(16, 0, 12, 0), BackColor = Dark.Back, WrapContents = true };
            settingsHeader.Controls.Add(settingsTabs);
            settingsTabs.SizeChanged+=delegate { FitSettingsTabs(); };
            settingsTabs.AutoScroll=false;
            pagesHost = new Panel { Dock = DockStyle.Fill, BackColor = Dark.Panel };
            settingsView.Controls.Add(pagesHost);
            settingsView.Controls.Add(settingsHeader);

            LocalizeNavigation();
            ShowGameOnHome(false);
            Dark.Apply(this);
            Dark.SeeThrough(home);
            BuildPages();
            HandleCreated += delegate { Dark.TitleBar(this); };
            Shown += delegate
            {
                ActiveControl = play.Enabled ? (Control)play : homeSettings;
                if (target == GameKind.GT7 && onlineState != null) RefreshOnline(); // FIX-RT-187: the window can now receive the ping result.
                if (target == GameKind.GTSport) BeginInvoke((MethodInvoker)PromptObsoleteSettings); // once the window is up
                if (RootReady(target) && ReadSetting("Launcher", "check_updates", true)) CheckForUpdate(false); // FEAT-GTS-272
                // FEAT-RT-078: --play presses Play once the window is up (Shift held: the window as usual).
                if (autoPlay && (ModifierKeys & Keys.Shift) == 0) BeginInvoke((MethodInvoker)AutoPlay);
            };
            FormClosing += delegate (object sender, FormClosingEventArgs e)
            {
                if (zipUpdateRunning) { e.Cancel = true; return; }
                if (busy && target == GameKind.GT7 && e.CloseReason == CloseReason.UserClosing && !IsGameRunning())
                {
                    e.Cancel = true;
                    status.Text = "Please wait until the current GT7 operation finishes.";
                    return;
                }
                CommitPaths();
            };
            // FIX-RT-075: under RecompLauncher the launcher only hides while the game runs, and ends with it.
            FormClosing += delegate (object sender, FormClosingEventArgs e)
            {
                if (!KeepRunningForGame(e.CloseReason)) return;
                e.Cancel = true;
                Hide();
                AppendSetupLog(root, info.TitleId, "The launcher was closed while the game runs: it is hidden and ends with the game, for RecompLauncher.");
            };
            RefreshState();
            // GT7 (from ryGT7): Play and Set up follow whether GT7.exe is running.
            var stateTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            stateTimer.Tick += delegate { stateTimer.Interval=Thread.VolatileRead(ref runningGames)>0 && (WindowState==FormWindowState.Minimized || !Visible)?5000:1000; if (!busy && target == GameKind.GT7) RefreshState(); };
            stateTimer.Start();
            FormClosed += delegate { stateTimer.Dispose(); if(guest!=null)guest.Dispose(); }; // FEAT-RT-260
        }

        // ---- FEAT-GTS-290: the target game

        /// Makes another game the target: the accent and the pictures fade to it (about 300 ms), and its
        /// settings pages are built once the fade is done (or at once when they are needed sooner).
        void SwitchGame(GameKind game)
        {
            if (game == target) return;
            if (busy || preparingServer)
            {
                MessageBox.Show(this, "Wait until " + info.Short + " has finished setting up or starting.");
                return;
            }
            CommitPaths();
            target = game;
            state.Last = game;
            MigrateGt7Serial(); // GAME-004, FEAT-GTS-291
            try { state.Save(); } catch { }
            setupLogPath = null;
            logCarry = "";
            ClearUpdate();
            pagesStale = true;
            FadeAccent(game, delegate
            {
                // After the fade, so building the pages (which reads the GPUs) never stalls it.
                if (pagesStale && !IsDisposed) BuildPages();
            });
            ShowGameOnHome(true);
            RefreshState();
            if (game == GameKind.GTSport && !obsoleteAsked) BeginInvoke((MethodInvoker)PromptObsoleteSettings);
            if (RootReady(game) && ReadSetting("Launcher", "check_updates", true)) CheckForUpdate(false);
        }

        /// GAME-004: renames GT7's files from GT Sport's serial to its own in GT7's folder
        /// (SerialMigration), each move in that folder's setup log. Safe to call often: once done it finds
        /// nothing to rename. GT Sport's folder is never touched.
        void MigrateGt7Serial()
        {
            if (RootReady(GameKind.GT7)) LogFor(GameKind.GT7, SerialMigration.MigrateGt7(state.RootOf(GameKind.GT7)));
            // FEAT-GTS-291: and both games' settings file, convert, temp0 and data take their serial
            // (SharedNames), before anything reads the settings.
            MigrateSharedNames(GameKind.GTSport);
            MigrateSharedNames(GameKind.GT7);
            // FEAT-RT-082: GTSport.exe and GT7.exe take their new names.
            foreach (var game in new[] { GameInfo.GTSport, GameInfo.GT7 })
                if (RootReady(game.Kind)) LogFor(game.Kind, ExeNames.Migrate(state.RootOf(game.Kind), game));
        }

        /// FEAT-GTS-291: moves a game's old shared names in its folder (SharedNames.Migrate), each step in its
        /// setup log. Once done it finds nothing to do.
        void MigrateSharedNames(GameKind game)
        {
            if (!RootReady(game)) return;
            List<string> notes;
            try { notes = SharedNames.Migrate(state.RootOf(game), GameInfo.Of(game)); }
            catch (Exception e) { notes = new List<string> { "Could not give the settings file and folders their serial names: " + e.Message }; }
            LogFor(game, notes);
        }

        /// Lines for a game's setup log: the log view's while it is the selected game, else appended to its
        /// logs\<TitleId>\setup.log.
        void LogFor(GameKind game, List<string> notes)
        {
            if (notes.Count == 0) return;
            if (target == game) { foreach (string note in notes) Log(note); return; }
            AppendSetupLog(state.RootOf(game), GameInfo.Of(game).TitleId, notes.ToArray());
        }

        public void SelectGame(GameKind game)
        {
            if (game != target) SwitchGame(game);
        }

        int accentVersion;
        const int AccentFadeMs = 300;

        /// Fades Dark.Accent, AccentHover and AccentText to the game's over AccentFadeMs on the animation
        /// timer; the home view and settings tabs read them as they paint.
        void FadeAccent(GameKind game, Action done)
        {
            var to = GameInfo.Of(game);
            Color fromAccent = Dark.Accent, fromHover = Dark.AccentHover, fromText = Dark.AccentText;
            int mine = ++accentVersion, start = Environment.TickCount;
            if (!IsHandleCreated || !Visible)
            {
                SetAccent(to.Accent, to.AccentHover, to.AccentText);
                if (done != null) done();
                return;
            }
            Anim.Run(() =>
            {
                if (mine != accentVersion || IsDisposed) return false;
                float t = Math.Min(1, (Environment.TickCount - start) / (float)AccentFadeMs);
                float k = t * t * (3 - 2 * t); // smooth start and end
                SetAccent(Anim.Mix(fromAccent, to.Accent, k), Anim.Mix(fromHover, to.AccentHover, k), Anim.Mix(fromText, to.AccentText, k));
                if (t < 1) return true;
                if (done != null) BeginInvoke(done);
                return false;
            });
        }

        void SetAccent(Color accent, Color hover, Color text)
        {
            Color old = Dark.AccentText;
            Dark.Accent = accent;
            Dark.AccentHover = hover;
            Dark.AccentText = text;
            if (old.ToArgb() != text.ToArgb()) Recolor(this, old, text);
            if (home != null && home.Visible) home.Invalidate(false);
            else if (settingsView != null && settingsView.Visible) settingsView.Invalidate(true);
        }

        /// The labels written in the accent colour, including warnings, follow it.
        static void Recolor(Control control, Color old, Color now)
        {
            foreach (Control child in control.Controls)
            {
                if (child.ForeColor.ToArgb() == old.ToArgb()) { child.ForeColor = now; child.Invalidate(); }
                if (child.HasChildren) Recolor(child, old, now);
            }
        }

        /// The home view for the selected game: its title, caption, version, logo and pictures, and the
        /// window's title and icon.
        void ShowGameOnHome(bool fadePictures)
        {
            Text = info.WindowTitle;
            bool ready = RootReady(target);
            Image gameIcon = null;
            if (target == GameKind.GT7 && ready)
            {
                // GT7's own icon (icon0.png) beside the player's online ID once Set up has found it.
                try
                {
                    string iconPath = GameFile("sce_sys\\icon0.png");
                    if (iconPath != null)
                        using (var bitmap = new Bitmap(iconPath)) gameIcon = new Bitmap(bitmap);
                }
                catch { }
            }
            var oldLogo = home.Logo;
            home.Logo = LoadLogo();
            if (oldLogo != null) oldLogo.Dispose();
            home.Player = "";
            home.PlayerLogo = null;
            if (target == GameKind.GT7)
            {
                home.Caption = home.Version = ""; // FEAT-RT-319: clear both overlays when switching to GT7.
                try { home.PlayerLogo = gameIcon ?? Icon.ToBitmap(); } catch { }
            }
            else
            {
                string installed = ready ? Updater.InstalledVersion(root) : null;
                home.Caption = Dark.Spaced("CUSA03220   " + (char)183 + "   UPDATE 1.69");
                home.Version = "Turismo7 " + LauncherVersion.Semantic + (installed == null ? "" : " " + Updater.Display(installed)) +
                               "  " + (char)183 + "  GT Sport 1.69 " + (char)183 + " CUSA03220";
            }
            if (fadePictures) home.ReplacePictures(LoadBackgrounds());
            home.PerformLayout();
            home.Invalidate(true);
        }

        /// Builds the settings pages and category tabs for the selected game, replacing the
        /// other game's. A game without its folder yet gets only the Game and About pages.
        internal void ReloadRig(){BuildPages();ShowSettings("Rig",false);}

        void BuildPages()
        {
            refreshSceneChoice = null;
            refreshSaves = null;
            importGt7Save = null;
            pagesStale = false;
            if (log != null) logCarry = log.Text;
            LauncherText.DetachHost(pagesHost); // FIX-RT-317: the host survives language changes.
            pagesHost.SuspendLayout();
            settingsTabs.SuspendLayout();
            foreach (var old in pagesHost.Controls.Cast<Control>().ToList()) { pagesHost.Controls.Remove(old); old.Dispose(); }
            foreach (var tab in pageItems.Values) { settingsTabs.Controls.Remove(tab); tab.Dispose(); }
            pages.Clear();
            pageItems.Clear();
            hiddenPages.Clear();
            pathBoxes.Clear();
            log = null;
            setup = addDlss = downloadDlss = null;
            controls = rig = null;
            uiHiresBox = null;
            rendererCombo = null;
            showAdvanced = null;
            bool ready = RootReady(target);
            overviewButton.Visible = ready && target == GameKind.GT7;
            overviewButton.Parent.Invalidate();
            overviewButton.Text = LocalText("Overview","Visão geral");
            SwitchWalker.Game = target;
            CustomEnvironment.ExeName = info.ExeName;
            pageNames = !ready ? new[] { "Game", "About" }
                      : target == GameKind.GT7 ? new[] { "Game", "Display", "Units", "Graphics", "Shaders", "Controls", "Rig", "Account", "Trophies", "Online", "Advanced", "About" }
                      : new[] { "Game", "Display", "Graphics", "Shaders", "Controls", "Rig", "Advanced", "About" };

            foreach (var name in pageNames)
            {
                string page = name;
                var item = new SettingsTab(SettingsTitle(page));
                item.Click += delegate { ShowSettings(page); };
                settingsTabs.Controls.Add(item);
                pageItems[page] = item;
            }

            BuildGamePage();
            if (ready && target == GameKind.GT7) BuildSavePage();
            Action afterRowify = null;
            if (ready)
            {
                if (target == GameKind.GT7) EnsureGT7Defaults();
                var displayPage = NewPage("Display", "Display", "Window mode, resolution, ultrawide and HDR. Changes apply the next time the game starts.");
                var graphicsPage = NewPage("Graphics", "Graphics", "Console mode, image reconstruction and rendering options. Changes apply the next time the game starts.");
                var shadersPage = NewPage("Shaders", "Shaders", "Shaders are built once per car and track; these settings decide when that happens.");
                if (target == GameKind.GT7) {
                    FoundationRow(displayPage);
                    graphicsProfiles = Section(graphicsPage,"Graphics+");
                    graphicsManual = Section(graphicsPage,GraphicsLabel("Custom","Personalizado","Personalizado"));
                    graphicsManual.Visible=ReadIntSetting("GPU","t7plus_profile",0)==5;
                    graphicsCache=Section(shadersPage,GraphicsLabel("Shader cache","Cache de shaders","Caché de sombreadores"));
                }
                BuildDisplaySettings(displayPage);
                if(target==GameKind.GT7) BuildUnitsPage();
                var pro = Section(graphicsPage, "PS4 Pro mode");
                var upscaling = Section(graphicsPage, "Upscaling");
                var frameGen = Section(graphicsPage, "Frame generation");
                if (target == GameKind.GT7)
                {
                    afterRowify = BuildGt7Pages(graphicsPage, pro, upscaling, frameGen);
                    GraphicsFold(graphicsProfiles,"GraphicsAdvanced",GraphicsLabel("advanced settings","configurações avançadas","ajustes avanzados"),pro,upscaling,frameGen,graphicsPicture,graphicsExtras,graphicsExperimental);
                }
                else
                    BuildGtsPages(graphicsPage, pro, upscaling, frameGen);
                BuildShadersPage(shadersPage);
                BuildRigPage(); // FEAT-GT7-793
            }
            BuildAboutPage(ready);
            if (ready) BuildAdvancedPage();

            // The setting helpers build label + drop-down rows; they become full-width rows here.
            foreach (var pair in pages) if (pair.Key != "Advanced") Rowify(pair.Value); // the Advanced page lays out its own
            // GT7: Rowify replaced the Graphics rows' panels: shows and hides them again (the multiplier).
            if (afterRowify != null) afterRowify();
            Dark.Apply(pagesHost);
            LauncherText.Apply(pagesHost, state.Language);
            if(target==GameKind.GT7 && ready){
                BindCues(pagesHost);
                if(state.Language==LauncherText.Portuguese)LocalizeGraphics(pages["Graphics"]);
            }
            if (log != null)
            {
                log.BackColor = Dark.Field;
                log.ForeColor = Color.FromArgb(180, 186, 196);
                if (logCarry.Length > 0) log.AppendText(logCarry);
            }
            FitSettingsTabs();
            settingsTabs.ResumeLayout(true);
            pagesHost.ResumeLayout(true);
            if (!pages.ContainsKey(lastPage) || hiddenPages.Contains(lastPage)) lastPage = "Game";
            if (settingsView.Visible) ShowSettings(lastPage, false);
            RefreshState();
        }

        /// Game: the selected game's folder and files (the game list on the start screen picks it; the
        /// other game's stay saved in its own settings and show when it is picked), Set up and its log.
        void BuildGamePage()
        {
            var gamePage = NewPage("Game", "Installation", string.Format(Translate(
                "Your own decrypted {0} dump, its update if it is separate, and your PS4 firmware's system modules and fonts. Set up prepares the game files for Play."),
                info.Short));
            AddGameFiles(gamePage, target);
            var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 16, 0, 0) };
            setup = new Button { Text = string.Format(Translate("Set up {0}"), info.Short), AutoSize = true, Tag = "accent", Margin = new Padding(0, 0, 10, 0) };
            setup.Click += delegate { StartSetup(); };
            var open = new Button { Text = "Open folder", AutoSize = true, Margin = new Padding(0) };
            open.Click += delegate { OpenFolder(); };
            actions.Controls.Add(setup);
            actions.Controls.Add(open);
            if (target == GameKind.GT7)
            {
                // Allow rollback even before setup or after switching versions.
                importGt7Save = new Button { Name = "Gt7Saves", Text = "GT7 saves", AutoSize = true, Visible = false, Margin = new Padding(10, 0, 0, 0) };
                importGt7Save.Click += delegate { ShowSettings(SavePage); };
                actions.Controls.Add(importGt7Save);
            }
            gamePage.Controls.Add(actions);
            var gameStatus = new Label { AutoSize = true, MaximumSize = new Size(860, 0), ForeColor = Dark.DimText, Tag = "heading", Margin = new Padding(1, 12, 0, 0), Text = status.Text };
            gamePage.Controls.Add(gameStatus);
            EventHandler follow = delegate { if (!gameStatus.IsDisposed) gameStatus.Text = status.Text; };
            status.TextChanged += follow;
            gameStatus.Disposed += delegate { status.TextChanged -= follow; };
            AddPlayerSettings(gamePage); // FEAT-RT-154
            if (target == GameKind.GT7) AddPowerPack(gamePage); // FEAT-GT7-334
            var logSection = Section(gamePage, "Set up log");
            var logBox = new Card(Dark.Field) { Dock = DockStyle.Fill, Height = 190, Radius = 3, Edge = Color.Empty, Padding = new Padding(10, 8, 4, 8), Margin = new Padding(0, 6, 0, 0) };
            logBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            log = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None,
                Font = Dark.Mono(8.5f), Margin = new Padding(0)
            };
            logBox.Controls.Add(log);
            logSection.Controls.Add(logBox);
        }

        /// One game's section on the Game page: its folder, then its dump, update, modules and fonts
        /// (the labels its own launcher had). Saved to that game's <TitleId>.RyGT.ini when left.
        void AddGameFiles(TableLayoutPanel page, GameKind game)
        {
            var gameInfo = GameInfo.Of(game);
            bool ready = RootReady(game);
            var files = Section(page, gameInfo.Name);
            var boxes = new TextBox[5];
            pathBoxes[game] = boxes;
            // FEAT-RT-005: both games' folder is the launcher's own (each game's files follow its serial),
            // so neither has a folder field.
            var s = SettingsOf(game);
            if (game == GameKind.GTSport)
            {
                boxes[1] = AddRow(files, "Game (CUSA03220)", s.Game);
                boxes[2] = AddRow(files, "Update 1.69 (if separate)", s.Update);
                boxes[3] = AddRow(files, "System modules", s.Modules);
                boxes[4] = AddRow(files, "Fonts (optional)", s.Fonts);
            }
            else
            {
                boxes[1] = AddRow(files, "Base game (US or Europe)", s.Game);
                boxes[2] = AddRow(files, "Update 1.71 or 1.73 (if separate)", s.Update); // FIX-RT-034
                boxes[3] = AddRow(files, "System modules", s.Modules);
                boxes[4] = AddRow(files, "Fonts", s.Fonts);
            }
            for (int i = 1; i < boxes.Length; i++)
            {
                boxes[i].Enabled = ready;
                boxes[i].Leave += delegate { CommitPaths(game); };
            }
            if (game == GameKind.GT7)
            {
                var config = SettingsOf(game);
                var debug = new ToggleRow {
                    Name = "Gt7DebugSettings", Text = Translate("GT7 1.73 · Debug menu"),
                    Checked = DebugSettingsEnabled(config.Env), Enabled = ready
                };
                debug.CheckedChanged += delegate {
                    SetDebugSettings(config.Env, debug.Checked);
                    try { config.Save(); }
                    catch (Exception error) { MessageBox.Show(this, error.Message); }

                };
                files.Controls.Add(debug);
                files.Controls.Add(Hint(Translate("Off by default. Restart GT7 to show or hide the Debug tab in the game settings.")));
                AddSophyFolder(files, ready);
            }
            if (game == GameKind.GT7 && ready)
            {
                // FEAT-GT7-315: which edition and update the selected folders hold, and what can be selected.
                var found = Hint("");
                Action describe = delegate
                {
                    bool usable;
                    found.Text = GameLayout.Describe(boxes[1].Text.Trim(), boxes[2].Text.Trim(), out usable) ?? "Select the folder of your own Gran Turismo 7 dump.";
                    found.ForeColor = usable ? Dark.DimText : Dark.Text;
                };
                boxes[1].TextChanged += delegate { describe(); };
                boxes[2].TextChanged += delegate { describe(); };
                describe();
                files.Controls.Add(found);
                files.Controls.Add(Hint("Supported: US (CUSA24769) and Europe (CUSA24767), with update 1.73 or 1.71. " +
                                        "1.73 is recommended if you have it. The launcher recognizes your version from the folders: base game and update " +
                                        "must be the same edition. Leave the update empty when your dump already includes it. Use a separate Turismo7 folder for each version, and run Set up after a change.")); // FIX-RT-315
            }
            string former = game == GameKind.GT7 ? state.FormerGt7Root() : null;
            if (!ready)
                files.Controls.Add(Hint(game == GameKind.GT7
                    ? "This folder is missing GT7's files (libs\\libSceTextToSpeech.prx or patches\\CUSA24769.xml). Extract the Turismo7 release package to get them."
                    : "The launcher's folder can't be used (it must hold converter, libs and tools)."));
            else if (game == GameKind.GTSport)
                files.Controls.Add(Hint("Without PS4 dumped fonts, some in-game UI fonts may not draw or appear correctly."));
            if (former != null)
                files.Controls.Add(Hint("GT7 used to have its own folder, " + former + ". Its saves and settings are still there: " +
                                        "copy user\\savedata\\CUSA24769 and the GT7 settings file into this folder to keep them."));
        }

        /// FEAT-GT7-464: GT7's optional Sophy AI folder. It is the Advanced page's SHADGT_GT7_SOPHY_DIR entry
        /// (one value, shown in both places): with the three files of a PS5 copy of GT7 1.71 in it, Gran Turismo
        /// Sophy drives the computer cars; empty, the game's own drivers do.
        const string SophyFolderName = "SHADGT_GT7_SOPHY_DIR";
        static readonly string[] SophyFiles = { "eboot.bin", @"contents\0\8\PMRUT", @"contents\9\M\6JKA3" };

        /// FEAT-GT7-333: the renderer's switch behind "Sophy only on official layouts": on unless it is 0.
        const string SophyOfficialName = "SHADGT_GT7_SOPHY_OFFICIAL_TRACKS";

        internal static bool SophyOfficialOnly(List<EnvVar> env)
        {
            EnvVar entry = env.Find(e => e.Name == SophyOfficialName);
            return entry == null || !entry.Enabled || entry.Value != "0";
        }

        internal static void SetSophyOfficialOnly(List<EnvVar> env, bool on)
        {
            env.RemoveAll(e => e.Name == SophyOfficialName);
            if (!on) env.Add(new EnvVar { Enabled = true, Name = SophyOfficialName, Value = "0" });
        }

        static string SophyFolderState(string folder)
        {
            if (folder.Length == 0) return "Empty: the game's own drivers race you.";
            foreach (string file in SophyFiles)
            {
                bool there = false;
                try { there = File.Exists(Path.Combine(folder, file)); } catch { }
                if (!there) return "Not found in this folder: " + file + ". Sophy stays off.";
            }
            return "All three files are there: Sophy drives the computer cars on the tracks it knows.";
        }

        internal static bool DebugSettingsEnabled(List<EnvVar> vars)
        {
            var row = vars.LastOrDefault(v => string.Equals(v.Name, "SHADGT_DEBUG_SETTINGS", StringComparison.OrdinalIgnoreCase));
            return row != null && row.Enabled && row.Value == "1";
        }

        internal static void SetDebugSettings(List<EnvVar> vars, bool enabled)
        {
            vars.RemoveAll(v => string.Equals(v.Name, "SHADGT_DEBUG_SETTINGS", StringComparison.OrdinalIgnoreCase));
            vars.Add(new EnvVar { Enabled = true, Name = "SHADGT_DEBUG_SETTINGS", Value = enabled ? "1" : "0" });
        }

        void AddSophyFolder(TableLayoutPanel files, bool ready)
        {
            var settings = SettingsOf(GameKind.GT7);
            EnvVar saved = settings.Env.Find(e => e.Name == SophyFolderName);
            var state = Hint("");
            TextBox box = null;
            Action commit = delegate
            {
                if (box == null || box.IsDisposed) return;
                string folder = box.Text.Trim();
                state.Text = SophyFolderState(folder);
                var s = SettingsOf(GameKind.GT7);
                EnvVar entry = s.Env.Find(e => e.Name == SophyFolderName);
                string before = entry != null && entry.Enabled ? entry.Value : "";
                if (folder == before) return;
                if (folder.Length == 0) s.Env.Remove(entry);
                else if (entry != null) { entry.Value = folder; entry.Enabled = true; }
                else s.Env.Add(new EnvVar { Enabled = true, Name = SophyFolderName, Value = folder });
                try { s.Save(); } catch { }
            };
            box = AddRow(files, "Sophy AI folder (optional)", saved != null && saved.Enabled ? saved.Value : "", commit);
            box.Enabled = ready;
            box.Leave += delegate { commit(); };
            files.Controls.Add(Hint("Gran Turismo Sophy from your own PS5 copy of GT7 1.71: a folder with eboot.bin, " +
                                    "contents\\0\\8\\PMRUT and contents\\9\\M\\6JKA3 (laid out as in the PS5 game)."));
            state.Text = SophyFolderState(box.Text.Trim());
            files.Controls.Add(state);
            var official = new ToggleRow { Name = "SophyOfficialTracks", Text = "Sophy only on official layouts",
                                           Checked = SophyOfficialOnly(settings.Env), Enabled = ready, NoLine = true };
            var pileups = Hint("Might cause erratic AI behaviour, expect pileups.");
            pileups.Name = "SophyTracksWarning";
            pileups.ForeColor = Dark.AccentText;
            pileups.Visible = !official.Checked;
            official.CheckedChanged += delegate
            {
                pileups.Visible = !official.Checked;
                var s = SettingsOf(GameKind.GT7);
                SetSophyOfficialOnly(s.Env, official.Checked);
                try { s.Save(); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            files.Controls.Add(official);
            files.Controls.Add(pileups);
            files.Controls.Add(Hint("Sophy knows ten layouts that GT7 never offers with her, such as High Speed Ring reversed, and can " +
                                    "weave and spin there. On: the game's own drivers race you on those. Off: Sophy does."));
        }

        /// The Game page's paths into each game's settings (saved when they changed).
        void CommitPaths()
        {
            CommitPaths(GameKind.GTSport);
            CommitPaths(GameKind.GT7);
        }

        void CommitPaths(GameKind game)
        {
            TextBox[] boxes;
            if (!pathBoxes.TryGetValue(game, out boxes) || boxes[1] == null || boxes[1].IsDisposed || !RootReady(game)) return;
            var s = SettingsOf(game);
            string g = boxes[1].Text.Trim(), u = boxes[2].Text.Trim(), m = boxes[3].Text.Trim(), f = boxes[4].Text.Trim();
            if (g == s.Game && u == s.Update && m == s.Modules && f == s.Fonts) return;
            s.Game = g; s.Update = u; s.Modules = m; s.Fonts = f;
            try { s.Save(); } catch { }
        }

        /// Shaders: when they are built (both games), and GT Sport's shader storage and options.
        internal static int ShaderStepPercent(string line)
        {
            if (line == "done") return 100;
            var parts = (line ?? "").Split(' ');
            int step, total;
            if (parts.Length < 4 || parts[0] != "pending" || parts[2] != "of" ||
                !int.TryParse(parts[1], out step) || !int.TryParse(parts[3], out total) ||
                total <= 0 || step < 0 || step > total) return -1;
            return (int)(100L * step / total);
        }

        internal static string ArchiveDriverCache(string home)
        {
            string dir = Path.Combine(home, "shaders");
            if (!Directory.Exists(dir)) return null;
            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) throw new IOException(dir);
            string backup = Path.Combine(home, "T7-cache-" + Guid.NewGuid().ToString("N"));
            var moved = new Stack<string>();
            try {
                foreach (string file in Directory.GetFiles(dir)) {
                    string name = Path.GetFileName(file);
                    if (name != "T7-prewarm.txt" && !((name.StartsWith("CUSA24769-", StringComparison.Ordinal) || name.StartsWith("CUSA24767-", StringComparison.Ordinal)) &&
                        (name.EndsWith(".vkpipelinecache", StringComparison.Ordinal) || name.EndsWith(".precompiled", StringComparison.Ordinal)))) continue;
                    if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) throw new IOException(file);
                    Directory.CreateDirectory(backup);
                    File.Move(file, Path.Combine(backup, name));
                    moved.Push(file);
                }
            } catch {
                foreach (string file in moved) File.Move(Path.Combine(backup, Path.GetFileName(file)), file);
                throw;
            }
            return moved.Count == 0 ? null : backup;
        }

        static long ShaderBytes(DirectoryInfo dir)
        {
            if (!dir.Exists || (dir.Attributes & FileAttributes.ReparsePoint) != 0) return 0;
            long bytes = 0;
            foreach (var f in dir.GetFiles()) bytes += f.Length;
            foreach (var child in dir.GetDirectories()) bytes += ShaderBytes(child);
            return bytes;
        }

        internal static bool CatalogMenuFailed(string home)
        {
            string log = Path.Combine(home, "logs", GameInfo.GT7.TitleId, "stderr.log");
            if (!File.Exists(log)) return false;
            using (var input = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(input)) {
                char[] buffer = new char[262144];
                int n = reader.ReadBlock(buffer, 0, buffer.Length);
                return new string(buffer, 0, n).Contains("[T7-MAP] incompatible menu");
            }
        }

        void ShaderProgress(TableLayoutPanel page)
        {
            var box = Section(page, "Shader preparation");
            var label = Hint("");
            var bar = new ProgressBar { Width = 320, Height = 12, Visible = false };
            box.Controls.Add(label);
            box.Controls.Add(bar);
            var catalog = Hint("");
            box.Controls.Add(catalog);
            // FEAT-RT-353: catalog and pipeline preparation advance independently.
            var catalogBar=new ProgressBar{Name="ShaderCatalogProgress",Width=320,Height=12,Visible=false};
            box.Controls.Add(catalogBar);
            var usage = Hint("");
            DateTime measured = DateTime.MinValue;
            box.Controls.Add(usage);
            var timer = new System.Windows.Forms.Timer { Interval = 2000 };
            Action read = delegate {
                catalogBar.Visible=false;
                catalog.Visible=false;
                int value = -1;
                bool pending = false, paused = false;
                try {
                    string folder = Path.Combine(root, "shaders");
                    if ((DateTime.UtcNow - measured).TotalSeconds >= 30) {
                        measured = DateTime.UtcNow;
                        var place = new DirectoryInfo(folder);
                        System.Threading.Tasks.Task.Factory.StartNew(() => ShaderBytes(place)).ContinueWith(t => {
                            if (t.IsFaulted) { GC.KeepAlive(t.Exception); return; }
                            if (!usage.IsDisposed) usage.Text = Translate("Shader storage used") + " · " + (t.Result / 1048576.0).ToString("N1") + " MiB";
                        }, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
                    }
                    if (Directory.Exists(folder)) {
                        string stateFile = Directory.GetDirectories(folder, "CUSA247*")
                            .Where(dir => (File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0)
                            .Select(dir => File.Exists(Path.Combine(dir, "turismo7-prepare.txt")) ? Path.Combine(dir, "turismo7-prepare.txt") : Path.Combine(dir, "rygt-prepare.txt"))
                            .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
                        catalog.Visible = stateFile != null;
                        if (stateFile != null) {
                            string step = File.ReadAllText(stateFile).Trim();
                            int pct = ShaderStepPercent(step);
                            if(pct>=0){catalogBar.Value=pct;catalogBar.Visible=true;}
                            var counts = step.Split(' ');
                            string countText = pct < 0 || counts.Length < 4 ? "" : " · " + counts[1] + "/" + counts[3];
                            bool failed = step == "pending" && CatalogMenuFailed(root);
                            catalog.Text = Translate("Car and track catalog (test)") + " · " +
                                (failed ? Translate("Menu incompatible. Catalog stopped.") : step == "done" ? Translate("Preparation completed") :
                                 Translate("Preparation pending") + countText + (pct < 0 ? "" : " · " + pct + "%") +
                                 (step.Contains("missed ") ? Translate(" (some steps skipped)") : ""));
                        }
                        var file = Path.Combine(folder, "T7-prewarm.txt");
                        if (File.Exists(file) && new FileInfo(file).Length <= 16384) {
                            string line = File.ReadAllText(file).Trim();
                            paused = line == "menu";
                            value = ShaderStepPercent(line);
                            pending = line.StartsWith("pending", StringComparison.Ordinal);
                        }
                    }
                } catch (IOException) { } catch (UnauthorizedAccessException) { }
                bar.Visible = value >= 0;
                if (value >= 0) bar.Value = value;
                label.Text = paused ? Translate("Menu preparation paused") : pending ? Translate("Last pipeline progress") + (value >= 0 ? " · " + value + "%" : "")
                    : value == 100 ? Translate("Last pipeline preparation completed")
                    : Translate("No stored pipeline progress yet.");
            };
            timer.Tick += delegate { read(); };
            page.VisibleChanged += delegate {
                if (page.IsDisposed || page.Disposing) return;
                timer.Enabled = page.Visible;
                if (page.Visible) read();
            };
            page.Disposed += delegate { timer.Dispose(); };
            if (page.Visible) { read(); timer.Start(); }
        }

        void BuildShadersPage(TableLayoutPanel shadersPage)
        {
            bool gts = target == GameKind.GTSport;
            if (!gts) ShaderProgress(shadersPage);
            TableLayoutPanel shaders;
            if (gts)
            {
                // Shaders: the stored ones are built while the splash screen shows; a new one pauses
                // the game until it is compiled (instead of a stutter and missing objects).
                var storage = Section(shadersPage, "Storage");
                var hddStreaming = new ToggleRow { Text = "HDD streaming read-ahead (experimental)", Checked = settings.HddStreaming };
                hddStreaming.CheckedChanged += delegate {
                    settings.HddStreaming = hddStreaming.Checked;
                    try { settings.Save(); }
                    catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
                };
                storage.Controls.Add(hddStreaming);
                storage.Controls.Add(Hint("For game data on a hard drive. May help sequential loads; restart required."));
                shaders = Section(shadersPage, "Compiling");
                AddOption(shaders, "Precompile shaders on the splash screen", "GPU", "precompile_shaders", true);
                // FEAT-GTS-445 (from RyGT7's PERF-GT7-111/117; RyGT-Team/rygt7#3): shader pre-translation
                // (SHADGT_MANIFEST_RECORD / SHADGT_MANIFEST_PRETRANSLATE). FIX-RT-157: off unless checked, as
                // GT7's (FEAT-GTS-285 had it on): checked, the renderer also records (FIX-SGT-364).
                // FIX-RT-028: the "Shader objects (experimental)" and compile pack options (GPU.shader_objects,
                // GPU.compile_pack; the pack needs shader objects) are gone: shader objects caused rendering
                // issues and are off on every GPU (shadGT FIX-GT7-147), and a player who had them on kept
                // running a path nobody tests. GT Sport now always starts with SHADGT_SHADER_OBJECT=0.
                AddOption(shaders, "Rebuild translated shaders in the background after a renderer update",
                          "GPU", "shader_pretranslate", false);
            }
            else
            {
                shaders = Section(shadersPage, "Compiling");
                var prep = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 285, FlatStyle = FlatStyle.Flat };
                prep.Items.AddRange(new object[] { "Automatic (recommended)", "All known pipelines", "On demand only", "Full in menu (manual)", "Car and track catalog (test)" });
                int savedMode = ReadIntSetting("GPU", "t7_shader_mode", 0);
                prep.SelectedIndex = savedMode >= 0 && savedMode <= 4 ? savedMode : 0;
                prep.SelectedIndexChanged += delegate {
                    if (prep.SelectedIndex < 0) return;
                    try { WriteSetting("GPU", "t7_shader_mode", prep.SelectedIndex); }
                    catch (Exception e) { MessageBox.Show(this, e.Message); }
                };
                shaders.Controls.Add(new SettingRow("Startup preparation", prep));
                shaders.Controls.Add(Hint("Automatic prepares new entries and reuses compatible results. Full preparation checks all known pipelines at each start. On demand skips preparation. New content can still compile during play."));
                var catalogHelp = Hint("Test only. Open the World Map and wait. The catalog starts automatically without choosing a car or track. Minimizing pauses new loads. Stay in the menus. Race loading may hang. After preparation, close GT7 and switch back to Automatic.");
                shaders.Controls.Add(catalogHelp);
                catalogHelp.Visible = prep.SelectedIndex == 4;
                prep.SelectedIndexChanged += delegate { catalogHelp.Visible = prep.SelectedIndex == 4; };
                var menuHelp = Hint("Choose this mode before launch. Once in the GT7 menu, return here and press Start. Pause before loading a race. Wait for completion before exiting.");
                var menuButton = OpenRow("Known graphics pipelines", delegate {
                    try {
                        if (!IsGameRunning()) { MessageBox.Show(this, Translate("Start GT7 in menu preparation mode first.")); return; }
                        string folder = Path.Combine(root, "shaders");
                        string file = Path.Combine(folder, "T7-prewarm.txt");
                        string line = File.Exists(file) ? File.ReadAllText(file).Trim() : "";
                        string signal = Path.Combine(folder, "T7-menu.run");
                        if (File.Exists(signal)) File.Delete(signal);
                        else if (line == "menu") {
                            File.WriteAllText(signal, "1");
                            AppendSetupLog(root, GameInfo.GT7.TitleId, "T7-SHADER manual start requested");
                        }
                        else MessageBox.Show(this, Translate(line == "done" ? "Last pipeline preparation completed" : "Start GT7 in menu preparation mode first."));
                    } catch (Exception e) { MessageBox.Show(this, e.Message); }
                }, "Start / Pause");
                shaders.Controls.Add(menuHelp);
                shaders.Controls.Add(menuButton);
                menuButton.Visible = menuHelp.Visible = prep.SelectedIndex == 3;
                prep.SelectedIndexChanged += delegate { menuButton.Visible = menuHelp.Visible = prep.SelectedIndex == 3; };
                shaders.Controls.Add(OpenRow("Driver cache", delegate {
                    if (busy || IsGameRunning()) { MessageBox.Show(this, Translate("Close the game first.")); return; }
                    if (MessageBox.Show(this, Translate("Back up the driver cache and rebuild it on next use? Known shaders and saves are preserved."), "Turismo7", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    try {
                        string backup = ArchiveDriverCache(root);
                        MessageBox.Show(this, backup == null ? Translate("No driver cache found.") : Translate("Backup saved in") + " " + backup);
                    } catch (Exception e) { MessageBox.Show(this, e.Message); }
                }, "Rebuild cache"));
            }
            // What the game does while a new shader compiles during play (GPU.compile_mode): GT Sport
            // slows down by default, GT7 keeps going.
            var mode = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230, FlatStyle = FlatStyle.Flat };
            mode.Items.AddRange(new object[] { "Pause the game", "Slow motion", "Keep going (objects pop in)" });
            mode.SelectedIndex = Math.Max(0, Math.Min(2, ReadIntSetting("GPU", "compile_mode", gts ? 1 : 2)));
            shaders.Controls.Add(new SettingRow("When new shaders compile", mode));
            // How long one pause may go on compiling the shaders of what comes next: longer pauses,
            // fewer of them (GPU.compile_batch_ms).
            var batch = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230, FlatStyle = FlatStyle.Flat };
            var batchValues = new[] { 0, 100, 300, 1000 };
            batch.Items.AddRange(new object[] { "Off (only what is needed)", "Short (up to 0.1 s)", "Medium (up to 0.3 s)", "Long (up to 1 s)" });
            int current = ReadIntSetting("GPU", "compile_batch_ms", 0);
            int index = Array.IndexOf(batchValues, current);
            batch.SelectedIndex = index >= 0 ? index : 0;
            batch.SelectedIndexChanged += delegate
            {
                try { WriteSetting("GPU", "compile_batch_ms", batchValues[batch.SelectedIndex]); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            shaders.Controls.Add(new SettingRow("Compile batching (when pausing)", batch));
            batch.Enabled = mode.SelectedIndex == 0;
            mode.SelectedIndexChanged += delegate
            {
                batch.Enabled = mode.SelectedIndex == 0;
                try { WriteSetting("GPU", "compile_mode", mode.SelectedIndex); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
        }

        /// About: what the launcher is, the game's folders, updates, logging and the Advanced page's switch.
        // FEAT-RT-257: optional local WAV pack, separate from game and trophy audio.
        int soundLevel=1;
        readonly Dictionary<string,System.Media.SoundPlayer> cues=new Dictionary<string,System.Media.SoundPlayer>();
        long lastCue;
        void ClearCues(){
            foreach(var player in cues.Values)player.Dispose();
            cues.Clear();
        }
        void Cue(string name){
            if(target!=GameKind.GT7 || soundLevel==0 || !Visible || IsDisposed || !ContainsFocus)return;
            long now=Stopwatch.GetTimestamp();
            if((name=="Move" || name=="Slider") && now-lastCue<Stopwatch.Frequency/10)return;
            try{
                string key=name+soundLevel;
                System.Media.SoundPlayer player;
                if(!cues.TryGetValue(key,out player)){
                    string path=Path.Combine(launcherRoot,"launcher","sounds",key+".wav");
                    if(!File.Exists(path))return;
                    var bytes=File.ReadAllBytes(path);
                    if(bytes.Length<44 || bytes.Length>1000000 || Encoding.ASCII.GetString(bytes,0,4)!="RIFF" ||
                       Encoding.ASCII.GetString(bytes,8,4)!="WAVE")return;
                    player=new System.Media.SoundPlayer(new MemoryStream(bytes,false));
                    cues[key]=player;
                }
                player.Play();
                lastCue=now;
            }catch(Exception){ /* Audio must never block a launcher action. */ }
        }
        void BindCues(Control parent){
            foreach(Control c in parent.Controls){
                var list=c as ComboBox;
                if(list!=null && list.Name!="MenuSoundLevel" && list.Name!="LauncherLanguage")
                    list.SelectionChangeCommitted+=delegate{Cue("Slider");};
                var slider=c as Slider;
                if(slider!=null)slider.ValueChanged+=delegate{if(slider.Focused || slider.Capture)Cue("Slider");};
                if(c is ToggleRow)c.Click+=delegate{Cue("Slider");};
                if(c.HasChildren)BindCues(c);
            }
        }

        // FEAT-RT-319: refresh edition and update on entry, including after setup.
        Label aboutEdition;
        string EditionSummary(bool ready)
        {
            if (target != GameKind.GT7) return "GT Sport 1.69  ·  " + info.TitleId;
            string update;
            string edition = Gt7Edition(ready, out update);
            return "GT7  ·  " + (string.IsNullOrEmpty(update)
                ? LocalText("Update unavailable", "Atualização não identificada")
                : LocalText("Update ", "Atualização ") + update) + "  ·  " + edition;
        }

        void BuildAboutPage(bool ready)
        {
            bool gt7 = target == GameKind.GT7;
            // FEAT-RT-170: product provenance comes from the package beside this executable.
            var aboutPage = NewPage("About", "About", LauncherVersion.Banner + "  ·  Windows x64");
            aboutEdition = new Label { Name = "AboutEdition", Text = EditionSummary(ready),
                AutoSize = true, ForeColor = Dark.Text, Margin = new Padding(2, 0, 0, 8) };
            aboutPage.Controls.Add(aboutEdition);
            var preferences = Section(aboutPage, "Launcher");
            var locale = new DarkComboBox { Name = "LauncherLanguage", Width = 246, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            locale.Items.AddRange(new object[] { "English (US)", "Português (Brasil)", "Español" });
            locale.SelectedIndex = state.Language == LauncherText.Spanish ? 2 : state.Language == LauncherText.Portuguese ? 1 : 0;
            locale.SelectedIndexChanged += delegate {
                string language = locale.SelectedIndex == 2 ? LauncherText.Spanish : locale.SelectedIndex == 1 ? LauncherText.Portuguese : LauncherText.English;
                BeginInvoke((MethodInvoker)delegate { if (!locale.IsDisposed) SelectLauncherLanguage(language); });
            };
            preferences.Controls.Add(new SettingRow("Launcher language", locale));
            preferences.Controls.Add(Hint("Choose the language used by the launcher."));
            if(gt7 && ready){
                soundLevel=Math.Max(0,Math.Min(2,ReadIntSetting("Launcher","menu_sound_level",1)));
                var volume=new DarkComboBox {Name="MenuSoundLevel",Width=246,FlatStyle=FlatStyle.Flat,
                    DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=LocalText("Menu sounds","Sons do menu")};
                volume.Items.AddRange(new object[]{LocalText("Off","Desligado"),LocalText("Soft","Suave"),"Normal"});
                volume.SelectedIndex=soundLevel;
                volume.SelectedIndexChanged+=delegate{
                    if(volume.SelectedIndex<0 || soundLevel==volume.SelectedIndex)return;
                    try{
                        WriteSetting("Launcher","menu_sound_level",volume.SelectedIndex);
                        soundLevel=volume.SelectedIndex;
                        if(soundLevel==0){foreach(var sound in cues.Values){sound.Stop();break;}}
                        else Cue("Select");
                    }catch(Exception ex){volume.SelectedIndex=soundLevel;MessageBox.Show(this,ex.Message);}
                };
                preferences.Controls.Add(new SettingRow(volume.AccessibleName,volume));
                preferences.Controls.Add(Hint(File.Exists(Path.Combine(launcherRoot,"launcher","sounds","Select1.wav"))?
                    LocalText("Applies to menus only. Ctrl+Tab moves between pages. Ctrl+Shift+Tab goes back.",
                              "Afeta apenas o menu. Ctrl+Tab avança entre as abas e Ctrl+Shift+Tab volta."):
                    LocalText("Menu sound pack unavailable.","Pacote de sons do menu indisponível.")));
            }
            var wordmark = EmbeddedPicture("turismo7-logo.png");
            if (wordmark != null)
            {
                var picture = new PictureBox { Image = wordmark, SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(280, 96) };
                picture.Disposed += delegate { wordmark.Dispose(); };
                aboutPage.Controls.Add(picture);
            }
            try
            {
                string manifest = Path.Combine(launcherRoot, "Turismo7-BuildManifest.json");
                if (File.Exists(manifest))
                {
                    var build = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(manifest));
                    aboutPage.Controls.Add(Hint("Build " + build["commit"] + " · " + build["built_at"]));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            catch (KeyNotFoundException) { }

            aboutPage.Controls.Add(Hint(string.Format(Translate("{0} converts your own copy of {1} to run on Windows."), LauncherVersion.Product, info.Name)));
            var licenses = Section(aboutPage, "Licenses and third-party components");
            licenses.Controls.Add(Hint("The main source uses GPL-2.0-only. See AUTHORS.md and THIRD_PARTY_NOTICES.md for attribution."));
            licenses.Controls.Add(Hint("Gran Turismo is a trademark of Sony Interactive Entertainment. This project is independent of Sony and Polyphony Digital."));
            licenses.Controls.Add(Hint("This software uses NVIDIA DLSS. NVIDIA, the NVIDIA logo and DLSS are trademarks and/or registered trademarks of NVIDIA Corporation in the U.S. and other countries."));
            var updates = Section(aboutPage, "Updates");
            AddUpdateSettings(updates);
            if (!ready)
            {
                aboutPage.Controls.Add(Hint(string.Format(Translate("{0} has no folder yet: pick it on the Game page."), info.Name)));
                return;
            }
            var folders = Section(aboutPage, "Folders");
            folders.Controls.Add(OpenRow(string.Format(Translate("The {0} folder"), info.Product), OpenFolder, "Open folder"));
            folders.Controls.Add(OpenRow("Logs (stdout.log, stderr.log, setup.log)", delegate { OpenSubfolder(Path.Combine("logs", info.TitleId)); }, "Open log folder"));
            folders.Controls.Add(OpenRow("Shaders", delegate { OpenSubfolder("shaders"); }, "Open folder"));
            if (gt7) folders.Controls.Add(OpenRow("Photos (exported from the game's gallery)", delegate { OpenSubfolder("Photos"); }, "Open folder"));

            // ---- About > Logging, and whether the Advanced page shows
            var logging = Section(aboutPage, "Logging");
            var logLevel = new DarkComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            logLevel.Items.AddRange(LogFiles.Levels);
            logLevel.SelectedIndex = LogFiles.LevelIndex(settings.StdoutLevel);
            logLevel.SelectedIndexChanged += delegate
            {
                if (logLevel.SelectedIndex < 0) return;
                settings.StdoutLevel = LogFiles.Levels[logLevel.SelectedIndex];
                try { settings.Save(); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the logging level: " + e.Message); }
            };
            logging.Controls.Add(new SettingRow("stdout.log minimum level", logLevel));
            logging.Controls.Add(Hint("The selected level and below, from the next launch. All logs are in the logs folder; previous logs are kept with a timestamp."));
            // FEAT-GTS-438: the Advanced page (experimental renderer switches) only for those who want it.
            var advancedShown = new ToggleRow { Text = "Show the Advanced page (experimental renderer switches)", Checked = settings.ShowAdvanced };
            advancedShown.CheckedChanged += delegate
            {
                settings.ShowAdvanced = advancedShown.Checked;
                if (showAdvanced != null) showAdvanced(advancedShown.Checked);
                try { settings.Save(); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            logging.Controls.Add(advancedShown);
            logging.Controls.Add(Hint("Hiding it keeps the switches already set there; they still apply when the game starts."));
        }

        /// FEAT-GTS-437: Advanced, the experimental renderer and runtime switches (RYGT_*, SHADGT_* and
        /// SHARED_* environment variables) with a description on hover, and any other variable for the
        /// game's exe. The same page for both games, reading the game's own libs\*.prx.
        void BuildAdvancedPage()
        {
            var advancedHost = new Panel { Dock = DockStyle.Fill, BackColor = Dark.Panel, Visible = false, Padding = new Padding(46, 34, 46, 24) };
            var advancedPage = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            advancedHost.Controls.Add(advancedPage);
            pagesHost.Controls.Add(advancedHost);
            pages["Advanced"] = advancedHost;
            // FEAT-GTS-271: built the first time the page is shown: the walk reads every libs\*.prx (the
            // renderer and the runtime modules), which most players, with the page hidden, never need.
            bool advancedBuilt = false;
            var pageSettings = settings;
            string pageRoot = root;
            var pageGame = target;
            advancedHost.VisibleChanged += delegate
            {
                if (advancedBuilt && advancedHost.Visible) AdvancedPage.ShowEnv(advancedPage, pageSettings.Env); // FEAT-GT7-793
                if (advancedBuilt || !advancedHost.Visible) return;
                advancedBuilt = true;
                SwitchWalker.Game = pageGame;
                CustomEnvironment.ExeName = GameInfo.Of(pageGame).ExeName;
                advancedPage.SuspendLayout();
                AdvancedPage.Build(advancedPage,
                    PageTitle(SettingsTitle("Advanced"), "Experimental renderer switches for testing and diagnosis. They can break rendering, slow the game " +
                                          "or write large logs; hover a switch for what it does. Saved as you change them; used the next time the game starts."),
                    Dark.Card, pageRoot, CustomEnvironment.Copy(pageSettings.Env), list =>
                    {
                        pageSettings.Env = CustomEnvironment.Copy(list); // the page keeps its own
                        try { pageSettings.Save(); }
                        catch (Exception e) { MessageBox.Show(this, "Could not save the switches: " + e.Message); }
                    });
                Dark.Apply(advancedPage);
                LauncherText.Apply(advancedPage, state.Language);
                advancedPage.ResumeLayout(true);
            };
            showAdvanced = delegate (bool on)
            {
                if (on) hiddenPages.Remove("Advanced"); else hiddenPages.Add("Advanced");
                pageItems["Advanced"].Visible = on;
                FitSettingsTabs();
                if (!on && lastPage == "Advanced") ShowSettings("About", false); // hidden while open: back to About
            };
            showAdvanced(settings.ShowAdvanced);
        }

        /// Shows the settings at one of their pages (Game, Display, Graphics, Shaders, Controls, Advanced, About;
        /// GT7 also Account and Online).
        public void ShowSettings(string page, bool animate = true)
        {
            if (pagesStale) BuildPages();
            if (page == "About" && aboutEdition != null)
                aboutEdition.Text = EditionSummary(RootReady(target));
            if (page == "Graphics" && target == GameKind.GT7) {
                RefreshQuality(LoadConfig());
                if(refreshPreviewOptions!=null)refreshPreviewOptions();
            }
            if (!pages.ContainsKey(page) || hiddenPages.Contains(page)) page = "Game";
            if(!settingsView.Visible)Cue("Select");
            else if(lastPage!=page)Cue("Move");
            lastPage = page;
            foreach (var pair in pages) pair.Value.Visible = pair.Key == page;
            foreach (var pair in pageItems) pair.Value.Active = pair.Key == (page == SavePage ? "Game" : page);
            if (page == SavePage && refreshSaves != null) refreshSaves();
            if(settingsTabs.HorizontalScroll.Visible)settingsTabs.ScrollControlIntoView(pageItems[page]);
            // FIX-RT-048: upscaling and the renderer are chosen on the Graphics page; the Display
            // page's preview says what Play accepts with them as they are now.
            if (page == "Display" && refreshSceneChoice != null) refreshSceneChoice();
            if (settingsView.Visible) return;
            Fade(home, delegate { home.Visible = false; settingsView.Visible = true; }, settingsView, animate);
        }

        void ClearUpdate()
        {
            pendingUpdate = null;
            updateItem.Available = false;
            changelogItem.Available = false;
        }

        /// Asks for the newest build for the selected game's folder in the background; never holds up Play.
        void CheckForUpdate(bool manual)
        {
            if (!Updater.RemoteAvailable)
            {
                if (manual) MessageBox.Show(this, Translate(Updater.UnavailableMessage));
                return;
            }
            // FIX-RT-071: under RecompLauncher no check at start, on a game or channel change, or by hand.
            if (Updater.ManagedElsewhere)
            {
                if (manual) MessageBox.Show(this, Updater.ManagedElsewhereText);
                return;
            }
            if (!RootReady(target))
            {
                if (manual) MessageBox.Show(this, "Pick the " + info.Product + " folder on the Game page first.");
                return;
            }
            CheckForUpdateOfFolder(manual);
        }


        /// FEAT-GTS-272: the update channel (Launcher.update_channel): stable (the newest release), prerelease
        /// (the newest release or pre-release) or nightly (the newest build of development). Stable by default
        /// (FIX-GTS-286: RyGTS publishes releases on GitHub now; it was nightly while there were none).
        string UpdateChannel()
        {
            try
            {
                object section, value;
                var launcher = LoadConfig().TryGetValue("Launcher", out section) ? section as Dictionary<string, object> : null;
                string channel = launcher != null && launcher.TryGetValue("update_channel", out value) ? value as string : null;
                return Array.IndexOf(Updater.Channels, channel) >= 0 ? channel : Updater.Stable;
            }
            catch { return Updater.Stable; }
        }


        static string ChannelName(string channel)
        {
            return channel == Updater.Nightly ? "nightly" : channel == Updater.Prerelease ? "release or prerelease" : "stable release";
        }


        /// Asks GitHub for the newest RyGTS build on the update channel in the background, for the selected
        /// game's folder (FEAT-GTS-291: one updater for both games); never holds up Play.
        void CheckForUpdateOfFolder(bool manual)
        {
            string installed = Updater.InstalledVersion(root);
            if (installed == null)
            {
                if (manual) MessageBox.Show(this, "The " + info.Product + " folder didn't come from a compatible Turismo7 package (it has no manifest.json or BUILD_INFO.txt), " +
                                           "so the launcher can't update it.");
                return;
            }
            string channel = UpdateChannel();
            GameKind game = target;
            string folder = root;
            ThreadPool.QueueUserWorkItem(delegate
            {
                ReleaseInfo latest = null;
                Exception error = null;
                try { latest = Updater.Latest(channel); }
                catch (Exception e) { error = e; }
                // FEAT-RT-045: a newer nightly's changelog lists the commits it brings.
                if (latest != null && latest.Artifact && Updater.IsNewer(latest, installed, folder)) Updater.ChangesSince(latest, folder);
                try { BeginInvoke((Action)delegate { ShowUpdate(game, installed, channel, latest, error, manual); }); }
                catch (InvalidOperationException) { } // closed meanwhile
            });
        }


        void ShowUpdate(GameKind game, string installed, string channel, ReleaseInfo latest, Exception error, bool manual)
        {
            if (target != game) return; // FEAT-GTS-290: the game changed meanwhile
            if (channel != UpdateChannel()) return; // the channel changed meanwhile; that check shows its own
            if (latest != null && Updater.IsNewer(latest, installed, root)) // FIX-GTS-286: not the same build again
            {
                pendingUpdate = latest;
                updateItem.Text = Translate("Update to") + " " + Updater.Display(latest.Version);
                updateItem.ToolTipText = Translate("Installed version:") + " " + Updater.Display(installed);
                updateItem.Available = true;
                changelogItem.Available = latest.Changes().Count > 0;
                if (manual) MessageBox.Show(this, updateItem.Text + Environment.NewLine +
                    Translate("Use the right-click menu on the home screen to install."), LauncherVersion.Product);
            }
            else if (manual)
            {
                MessageBox.Show(this, error != null ? "Could not check for updates: " + error.Message
                                    : latest == null && channel == Updater.Nightly ? "No nightly to update to was found (nightlies are kept for 7 days)."
                                    : latest == null ? "No Turismo7 " + ChannelName(channel) + " was found on GitHub."
                                    : LauncherVersion.Product + " " + Updater.Display(installed) + " is the newest " + ChannelName(channel) + "."); // FIX-RT-189
            }
        }


        /// Downloads and installs the pending update, then restarts the launcher.
        void InstallUpdate()
        {
            var release = pendingUpdate;
            if (release == null || busy || Updater.ManagedElsewhere || !Updater.RemoteAvailable) return; // FIX-RT-071
            if (MessageBox.Show(this, "Update Turismo7 to " + Updater.Display(release.Version) + (release.Prerelease ? " (prerelease)" : "") + "?" +
                                Environment.NewLine + Environment.NewLine +
                                "The launcher restarts when it is done. Your game, saves and settings are kept, and you can roll back " +
                                "from Settings > About.", "Update Turismo7", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
                return;
            busy = true;
            updateItem.Enabled = false;
            play.Enabled = false;
            string last = null;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Exception error = null;
                try
                {
                    Updater.Install(root, info.TitleId, release, (text, fraction) =>
                    {
                        if (text == last) return;
                        last = text;
                        BeginInvoke((Action)delegate { status.Text = text; });
                    });
                }
                catch (Exception e) { error = e; }
                BeginInvoke((Action)delegate
                {
                    busy = false;
                    if (error == null) { Updater.Restart(root); return; }
                    updateItem.Enabled = true;
                    RefreshState();
                    status.Text = "The update failed: " + error.Message;
                    MessageBox.Show(this, "The update failed, and the launcher's files are as they were." + Environment.NewLine + error.Message);
                });
            });
        }


        /// Updates (About, both games): the check at start, the channel, a check now, and a roll back of the
        /// selected game's folder's last update.
        void AddUpdateSettings(TableLayoutPanel panel)
        {
            if (!Updater.ManagedElsewhere) AddZipUpdateSettings(panel);
            if (!Updater.RemoteAvailable)
            {
                panel.Controls.Add(Hint(Updater.ManagedElsewhere ? Updater.ManagedElsewhereText : Updater.UnavailableMessage));
                return;
            }
            // FIX-RT-071: under RecompLauncher one line in place of the check, the channel, Check now and Roll back.
            if (Updater.ManagedElsewhere)
            {
                string current = Updater.InstalledVersion(root);
                panel.Controls.Add(new Label { Text = "Launcher " + LauncherVersion.Semantic + (current == null ? "" : " (" + Updater.Display(current) + ")"),
                                               AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) });
                panel.Controls.Add(Hint(Updater.ManagedElsewhereText + " The launcher's own updater is off while RecompLauncher starts it."));
                return;
            }
            AddOption(panel, "Check for updates at start", "Launcher", "check_updates", true);
            var channelRow = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 2), WrapContents = false };
            var channelLabel = new Label { Text = "Update channel", AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) };
            var channelBox = new DarkComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            channelBox.Items.AddRange(new object[] { "Stable", "Prerelease", "Nightly" });
            channelBox.SelectedIndex = Array.IndexOf(Updater.Channels, UpdateChannel());
            channelBox.SelectedIndexChanged += delegate
            {
                try { WriteSetting("Launcher", "update_channel", Updater.Channels[channelBox.SelectedIndex]); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); return; }
                // What was found on the old channel no longer applies.
                ClearUpdate();
                if (ReadSetting("Launcher", "check_updates", true)) CheckForUpdate(false);
            };
            channelRow.Controls.Add(channelLabel);
            channelRow.Controls.Add(channelBox);
            panel.Controls.Add(channelRow);
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 2), WrapContents = false };
            string installed = Updater.InstalledVersion(root);
            var label = new Label
            {
                Text = "Launcher " + LauncherVersion.Semantic + (installed == null ? "" : " (" + Updater.Display(installed) + ")"),
                AutoSize = true, MinimumSize = new Size(196, 20), BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) // FIX-GTS-286: not cut off
            };
            var check = new Button { Text = "Check now", AutoSize = true, Margin = new Padding(0, 0, 6, 0) };
            check.Click += delegate { CheckForUpdate(true); };
            var last = Updater.LastUpdate(root);
            var rollBack = new Button { Text = last == null ? "Roll back" : "Roll back to " + Updater.Display(last.Item2), AutoSize = true, Enabled = last != null, Margin = new Padding(0) };
            rollBack.Click += delegate
            {
                if (busy) return;
                if (MessageBox.Show(this, "Restore Turismo7 " + Updater.Display(last.Item2) + " (as before the update to " + Updater.Display(last.Item3) +
                                    ") and restart the launcher?", "Roll back", MessageBoxButtons.OKCancel) != DialogResult.OK)
                    return;
                try { Updater.RollBack(root); Updater.Restart(root); }
                catch (Exception e) { MessageBox.Show(this, "Could not roll back: " + e.Message); }
            };
            row.Controls.Add(label);
            row.Controls.Add(check);
            row.Controls.Add(rollBack);
            panel.Controls.Add(row);
            panel.Controls.Add(Hint("Stable is the newest release on GitHub, Prerelease the newest release or prerelease, and Nightly " +
                                    "the newest build of development (downloaded through nightly.link; nightlies are kept for 7 days). " +
                                    "No GitHub account is needed. Your game, saves, settings and caches are never touched."));
        }


        // FEAT-RT-186: the ZIP updates the launcher installation, even if the game dump is elsewhere.
        void AddZipUpdateSettings(TableLayoutPanel panel)
        {
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, WrapContents = false };
            var install = new Button { Text = Translate("Update from ZIP..."), AutoSize = true };
            var rollback = new Button { Text = Translate("Roll back to previous version"), AutoSize = true };
            var progress = new Label { AutoSize = true, BackColor = Color.Transparent, MaximumSize = new Size(520, 0) };
            Action refresh = delegate
            {
                rollback.Enabled = false;
                try {
                    rollback.Enabled = ZipUpdater.Previous(launcherRoot) != null;
                    if (progress.Text.Length == 0)
                        progress.Text = Translate(rollback.Enabled ? "A previous version is available." : "Rollback becomes available after a ZIP update.");
                }
                catch (Exception error) { progress.Text = error.Message; }
            };
            refresh();

            Action<Action<Action<string>>> run = operation =>
            {
                if (busy) return;
                CommitPaths();
                busy = true;
                zipUpdateRunning = true;
                var owner = panel.FindForm();
                row.Enabled = false;
                play.Enabled = false;
                if (setup != null) setup.Enabled = false;
                FormClosingEventHandler preventClose = (sender, args) => { if (zipUpdateRunning) args.Cancel = true; };
                if (owner != this && owner != null) owner.FormClosing += preventClose;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    Exception failure = null;
                    try { operation(text => BeginInvoke((Action)delegate { progress.Text = Translate(text); })); }
                    catch (Exception error) { failure = error; }
                    BeginInvoke((Action)delegate
                    {
                        zipUpdateRunning = false;
                        busy = false;
                        if (owner != this && owner != null) owner.FormClosing -= preventClose;
                        if (failure == null) { ZipUpdater.Restart(launcherRoot); return; }
                        row.Enabled = true;
                        refresh();
                        RefreshState();
                        progress.Text = Translate("The update could not be completed.");
                        MessageBox.Show(owner ?? this, progress.Text + Environment.NewLine + failure.Message,
                                        Translate("Updates"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    });
                });
            };

            install.Click += delegate
            {
                if (busy) return;
                using (var zip = new OpenFileDialog { Title = Translate("Select the Turismo7 release ZIP"), Filter = "ZIP (*.zip)|*.zip" })
                using (var checksum = new OpenFileDialog { Title = Translate("Select the release SHA-256 file"), Filter = "SHA-256 (*.txt;*.sha256)|*.txt;*.sha256" })
                {
                    var owner = panel.FindForm() ?? this;
                    if (zip.ShowDialog(owner) != DialogResult.OK) return;
                    checksum.InitialDirectory = Path.GetDirectoryName(zip.FileName);
                    string sidecar = Path.Combine(checksum.InitialDirectory, "Turismo7-SHA256.txt");
                    if (File.Exists(sidecar)) checksum.FileName = sidecar;
                    if (checksum.ShowDialog(owner) != DialogResult.OK) return;
                    string archivePath = zip.FileName, checksumPath = checksum.FileName;
                    if (MessageBox.Show(owner, Translate("Install this update and restart? Saves and profiles will be backed up.") +
                        Environment.NewLine + Path.GetFileName(archivePath), Translate("Updates"),
                        MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
                    run(report => ZipUpdater.Install(launcherRoot, archivePath, checksumPath, report));
                }
            };
            rollback.Click += delegate
            {
                if (busy) return;
                if (MessageBox.Show(panel.FindForm() ?? this,
                    Translate("Restore the previous launcher and runtime? Your current saves and profiles will be kept."),
                    Translate("Updates"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
                run(report => ZipUpdater.RollBack(launcherRoot, report));
            };
            row.Controls.Add(install);
            row.Controls.Add(rollback);
            panel.Controls.Add(row);
            panel.Controls.Add(progress);
            panel.Controls.Add(Hint("Download the Windows ZIP and Turismo7-SHA256.txt from the same GitHub release."));
        }


        void RefreshState()
        {
            if (!RootReady(target))
            {
                play.Enabled = false;
                if (setup != null) setup.Enabled = false;
                if (addDlss != null) addDlss.Enabled = false;
                if (downloadDlss != null) downloadDlss.Enabled = false;
                if (!busy) status.Text = Translate("Choose the game folder in Installation.");
                return;
            }
            if (target == GameKind.GT7) RefreshStateGt7(); else RefreshStateGts();
        }

        void Play()
        {
            MigrateApp0();
            if (target == GameKind.GT7) PlayGt7(); else PlayGts();
        }

        /// FIX-RT-029: Set up found a game or system module file that is not a decrypted dump.
        void ShowNotDecrypted(NotDecryptedException problem)
        {
            MessageBox.Show(this, problem.Explanation, NotDecryptedException.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void RunSetup()
        {
            MigrateApp0();
            if (target == GameKind.GT7) RunSetupGt7(); else RunSetupGts();
        }

        /// FEAT-GTS-291: finishes a move of app0 into app0\<serial> that was cut short, and moves app0 there
        /// when the game's executable does not load app0\sce_module any more (App0Layout.Migrate). Set up
        /// moves it itself before it writes the new modules. Each step goes to the game's setup log.
        void MigrateApp0()
        {
            if (!RootReady(target)) return;
            MigrateSharedNames(target); // FEAT-GTS-291: the settings file, convert, temp0 and data too
            try { foreach (string note in App0Layout.Migrate(root, info, false)) Log(note); }
            catch (Exception e) { Log("app0: " + e.Message); }
        }

        void StartSetup()
        {
            CommitPaths();
            if (!RootReady(target)) { MessageBox.Show(this, "Pick the " + info.Product + " folder on the Game page first."); return; }
            try { setupLogPath = LogFiles.Prepare(root, "setup.log", info.TitleId); }
            catch (Exception e) { MessageBox.Show(this, "Could not prepare setup log: " + e.Message); return; }
            var game = target;
            busy = true;
            RefreshState();
            if (log != null) log.Clear();
            var thread = new Thread(delegate ()
            {
                bool ok = false;
                Exception failure = null;
                try { RunSetup(); ok = true; }
                catch (Exception e) { failure = e; Log("ERROR: " + e.Message); }
                PostIfAlive(this, new Action(delegate
                {
                    busy = false;
                    RefreshState();
                    if (failure is OperationCanceledException) { status.Text = "Cancelled. Save unchanged."; return; }
                    if (ok) status.Text = "Set up finished. Press Play.";
                    else
                    {
                        status.Text = "Set up failed; see the log.";
                        if (game == GameKind.GT7)
                        {
                            if (failure is DumpFileException) ShowRedumpHint((DumpFileException)failure);
                            else if (failure is InvalidDataException) MessageBox.Show(this, failure.Message, "GT7 setup stopped");
                        }
                        else ShowSetupDumpHelp(failure);
                    }
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }

        /// FIX-RT-008: the folders holding the selected game's launcher pictures, first its own one,
        /// launcher\<serial>, then launcher itself when those pictures are this game's. launcher\background.png
        /// and logo.png are GT Sport's (the RyGT package ships GT Sport's), except in a folder with only
        /// GT7.exe (a ryGT7 release). FIX-RT-016: also before Set up, when the package's folder has no
        /// game exe yet (FIX-RT-008 gave them to GT7 there, so its home view stayed red).
        List<string> PictureFolders()
        {
            var folders = new List<string> { Path.Combine(root, "launcher", info.TitleId) };
            bool gts = GameInfo.GTSport.HasExe(root), gt7 = GameInfo.GT7.HasExe(root); // FEAT-RT-082: either name
            // FIX-RT-077: a RyGT package's launcher\background.png is GT Sport's (the launcher's own gts-background.png)
            // even where only GT7 is set up; GT7 then shows its own built-in picture.
            bool gt7Folder = gt7 && !gts && !SameAsEmbedded(Path.Combine(root, "launcher", "background.png"), "gts-background.png");
            if (gt7 && !gts ? gt7Folder && target == GameKind.GT7 : target == GameKind.GTSport) folders.Add(Path.Combine(root, "launcher"));
            return folders;
        }

        /// FIX-RT-077: whether the file is byte for byte the picture built into RyGTLauncher.exe under that name.
        static bool SameAsEmbedded(string path, string name)
        {
            try
            {
                using (var stream = typeof(LoaderForm).Assembly.GetManifestResourceStream(name))
                    return stream != null && File.Exists(path) && SameBytes(path, stream);
            }
            catch { return false; }
        }

        internal static bool SameBytes(string path, Stream other)
        {
            using (var file = File.OpenRead(path))
            {
                if (other.CanSeek && file.Length != other.Length) return false;
                byte[] a = new byte[65536], b = new byte[65536];
                while (true)
                {
                    int read = file.Read(a, 0, a.Length);
                    int got = 0;
                    while (got < read) { int n = other.Read(b, got, read - got); if (n == 0) return false; got += n; }
                    if (read == 0) return other.ReadByte() < 0;
                    for (int i = 0; i < read; ++i) if (a[i] != b[i]) return false;
                }
            }
        }

        /// The pictures behind the home view: launcher\<serial>\background*.png or .jpg, else
        /// launcher\background* when they are this game's (PictureFolders; not the .bak ones), else the
        /// picture built into the launcher, else the game's own pic1.png.
        List<Image> LoadBackgrounds()
        {
            var found = new List<Image>();
            if (!RootReady(target))
            {
                // FEAT-GTS-290: before a folder is picked, the game's own picture built into RyGTLauncher.exe.
                var builtIn = EmbeddedPicture(target == GameKind.GT7 ? "turismo7-background.png" : "gts-background.png");
                if (builtIn != null) found.Add(builtIn);
                return found;
            }
            foreach (string folder in PictureFolders())
            try
            {
                if (found.Count == 0 && Directory.Exists(folder))
                {
                    var paths = Directory.GetFiles(folder, "background*.*")
                        .Where(p => p.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                        .Where(p => Path.GetFileName(p).IndexOf("bak", StringComparison.OrdinalIgnoreCase) < 0)
                        .OrderBy(p => p, StringComparer.OrdinalIgnoreCase);
                    foreach (var path in paths)
                    {
                        var picture = LoadPicture(path);
                        if (picture != null) found.Add(picture);
                    }
                }
            }
            catch { }
            if (found.Count == 0)
            {
                // FEAT-GTS-290: the game's launcher picture built into the executable, then
                // the game's own pic1.png.
                var builtIn = EmbeddedPicture(target == GameKind.GT7 ? "turismo7-background.png" : "gts-background.png");
                if (builtIn != null) found.Add(builtIn);
            }
            if (found.Count == 0)
            {
                string path = GameFile("sce_sys\\pic1.png");
                var picture = path != null ? LoadPicture(path) : null;
                if (picture != null) found.Add(picture);
            }
            return found;
        }

        /// A picture built into RyGTLauncher.exe (build.cmd's /resource), or null.
        static Image EmbeddedPicture(string name)
        {
            try
            {
                using (var stream = typeof(LoaderForm).Assembly.GetManifestResourceStream(name))
                {
                    if (stream == null) return null;
                    var copy = new MemoryStream();
                    stream.CopyTo(copy);
                    copy.Position = 0;
                    var image = Image.FromStream(copy);
                    if (name == "turismo7-background.png") image.Tag = name;
                    return image;
                }
            }
            catch { return null; }
        }

        string Exe { get { return Path.Combine(root, info.ExeName); } }

        static readonly string[] FirmwareModules = { "libSceFont", "libSceFontFt", "libSceFreeTypeOt", "libSceJson2", "libSceNgs2", "libSceBluetoothHid" };

        // Used when present: the JPEG decoder (Scapes thumbnails and backgrounds) and PNG encoder (photos).
        // Both are plain software modules needing only libkernel and libSceLibcInternal.
        // Other firmware modules GT Sport imports use the runtime's stubs in libs: some, such as
        // libSceOttvCapture, need modules nothing provides and make GTSport.exe fail at startup.
        static readonly string[] OptionalFirmwareModules = { "libSceJpegDec", "libScePngEnc" };


        // FEAT-RT-182: language changes rebuild the visible settings from the same stored values.
        internal string Translate(string text) { return LauncherText.Translate(state.Language, text); }

        // FEAT-RT-255: retain all localized destinations at the minimum window width.
        bool fittingTabs;
        void FitSettingsTabs()
        {
            if(fittingTabs || settingsTabs==null || settingsTabs.IsDisposed)return;
            fittingTabs=true;
            try {
                SettingsTab.ArrangeTabs(settingsTabs,settingsTabs.Controls.OfType<SettingsTab>()
                    .Where(t=>pageItems.Any(p=>p.Value==t && !hiddenPages.Contains(p.Key))).ToArray());
            } finally {fittingTabs=false;}
        }

        string SettingsTitle(string key) { return Translate(key == "Game" ? "Installation" : key == "Rig" ? "Wheel and pedals" : key); }

        void LocalizeNavigation()
        {
            play.Text = Translate("Play");
            home.Support.Text=Translate("Support the project");
            home.Support.AccessibleName=home.Support.Text+" · LivePix";
            homeToolTip.SetToolTip(home.Support,home.Support.AccessibleName+Environment.NewLine+HomeView.SupportUrl);
            home.PerformLayout();
            homeSettings.Text = homeSettings.AccessibleName = settingsItem.Text = Translate("Settings");
            homeToolTip.SetToolTip(homeSettings, homeSettings.Text + " (F2)");
            settingsBack.Text = "‹  " + Translate("Home");
            settingsBack.AccessibleName = Translate("Back to Home");
            updateItem.Text = Translate("Update Turismo7");
            changelogItem.Text = Translate("Release notes");
        }

        void SelectLauncherLanguage(string language)
        {
            if (language == state.Language) return;
            string previous = state.Language;
            CommitPaths();
            state.Language = language;
            try { state.Save(); }
            catch (Exception error)
            {
                state.Language = previous;
                MessageBox.Show(this, Translate("Could not save the launcher language.") + Environment.NewLine + error.Message,
                    LauncherVersion.Product);
            }
            LocalizeNavigation();
            BuildPages();
        }

        /// Shows the home view (the picture, Play).
        public void ShowHome(bool animate = true)
        {
            if (home.Visible) return;
            Cue("Back");
            if(fading)curtain.Visible=false;
            settingsView.Visible=false;
            home.Visible=true;
        }

        // FEAT-RT-365: search only display and graphics, using localized labels.
        internal static IEnumerable<KeyValuePair<string,Control>> FindVisualOptions(Control parent) {
            foreach(Control child in parent.Controls) {
                var row=child as SettingRow;
                if(row!=null)yield return new KeyValuePair<string,Control>(row.Caption,row.Editor);
                else if(child is CheckBox && child.Name!="GraphicsAdvanced")yield return new KeyValuePair<string,Control>(child.Text,child);
                else if(child.HasChildren)foreach(var entry in FindVisualOptions(child))yield return entry;
            }
        }
        void SearchVisualOptions() {
            if(pagesStale)BuildPages();
            var choices=new List<KeyValuePair<string,Control>>();
            foreach(string key in new[]{"Display","Graphics"}) {
                if(!pages.ContainsKey(key))continue;
                string tab=key=="Display"?GraphicsLabel("Display","Tela","Pantalla"):GraphicsLabel("Graphics","Gráficos","Gráficos");
                foreach(var item in FindVisualOptions(pages[key]))if(!string.IsNullOrWhiteSpace(item.Key))
                    choices.Add(new KeyValuePair<string,Control>(tab+"   ·   "+item.Key,item.Value));
            }
            using(var dialog=new Form{Text=GraphicsLabel("Find settings","Buscar configurações","Buscar ajustes")+" · Ctrl + F",Size=new Size(620,440),BackColor=Dark.Panel,Font=Font,StartPosition=FormStartPosition.CenterParent}) {
                var input=new TextBox{Dock=DockStyle.Top,BackColor=Dark.Field,ForeColor=Color.White};
                var list=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true,BackColor=Dark.Field,ForeColor=Color.White,IntegralHeight=false};
                var open=new Button{Dock=DockStyle.Bottom,Height=36,Text=GraphicsLabel("Go to setting","Ir para o ajuste","Ir al ajuste"),DialogResult=DialogResult.OK,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
                dialog.Controls.Add(list);dialog.Controls.Add(open);dialog.Controls.Add(input);
                dialog.AcceptButton=open;
                dialog.Shown+=delegate {input.Focus();};
                dialog.KeyPreview=true;
                dialog.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)dialog.Close();};
                list.DoubleClick+=delegate {if(list.SelectedIndex>=0)open.PerformClick();};
                var matches=new List<Control>();
                Action filter=delegate {
                    list.BeginUpdate();list.Items.Clear();matches.Clear();
                    foreach(var item in choices)if(System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(item.Key,input.Text.Trim(),System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0){
                        list.Items.Add(item.Key);matches.Add(item.Value);
                    }
                    open.Enabled=matches.Count>0;
                    if(open.Enabled)list.SelectedIndex=0;
                    list.EndUpdate();
                };
                input.TextChanged+=delegate {filter();};filter();
                if(dialog.ShowDialog(this)!=DialogResult.OK || list.SelectedIndex<0)return;
                Control editor=matches[list.SelectedIndex];
                if(editor.IsDisposed)return;
                string page=pages["Graphics"].Contains(editor)?"Graphics":"Display";
                ShowSettings(page,false);
                if(page=="Graphics" && !editor.Visible) {
                    var fold=pages[page].Controls.Find("GraphicsAdvanced",true).OfType<CheckBox>().FirstOrDefault();
                    if(fold!=null)fold.Checked=true;
                }
                pages[page].ScrollControlIntoView(editor);editor.Focus();
            }
        }
        protected override bool ProcessCmdKey(ref Message message, Keys keyData)
        {
            if(target==GameKind.GT7 && settingsView!=null && settingsView.Visible && !fading && keyData==(Keys.Control|Keys.F) && (lastPage=="Graphics" || lastPage=="Display")){
                SearchVisualOptions();return true;
            }
            // FEAT-RT-256: cycle only visible settings, including from a field.
            if(settingsView!=null && settingsView.Visible && !fading &&
               (keyData==(Keys.Control|Keys.Tab) || keyData==(Keys.Control|Keys.Shift|Keys.Tab))){
                var tabs=settingsTabs.Controls.OfType<SettingsTab>().Where(t=>t.Visible && t.Enabled).ToList();
                int index=tabs.FindIndex(t=>t.Active);
                if(index>=0){
                    var next=tabs[(index+tabs.Count+((keyData&Keys.Shift)!=0?-1:1))%tabs.Count];
                    next.Focus();next.PerformClick();return true;
                }
            }
            if (keyData == Keys.F2 && home != null && home.Visible)
            {
                ShowSettings(lastPage);
                return true;
            }
            return base.ProcessCmdKey(ref message, keyData);
        }

        /// For --snapshot: 0 home, 1 the settings (Display), 2 the controls.
        public void ShowPage(int index)
        {
            if (index == 0) ShowHome(false);
            else ShowSettings(index == 2 ? "Controls" : "Display", false);
        }


        bool fading;


        // Reveal the live destination with the same slant as the Turismo7 launch key.
        void Fade(Control from,Action change,Control to,bool animate)
        {
            if(!animate || fading || !IsHandleCreated || !Visible || !from.Visible ||
               !SystemInformation.IsMenuAnimationEnabled || SystemInformation.TerminalServerSession ||
               ClientSize.Width<=0 || ClientSize.Height<=0){
                change();return;
            }
            var before=new Bitmap(ClientSize.Width,ClientSize.Height);
            try {from.DrawToBitmap(before,new Rectangle(Point.Empty,from.Size));}
            catch(ArgumentException){before.Dispose();change();return;}
            fading=true;
            curtain.Region=null;
            curtain.Show(before,0);
            curtain.Visible=true;
            curtain.BringToFront();
            Action finish=delegate {
                if(!curtain.IsDisposed){
                    curtain.Visible=false;
                    curtain.Region=null;
                    curtain.Show(null,0);
                }
                before.Dispose();
                fading=false;
            };
            try {change();}
            catch {finish();throw;}
            var clock=Stopwatch.StartNew();
            const float duration=275f;
            Anim.Run(delegate {
                float t=clock.ElapsedMilliseconds/duration;
                if(t>=1 || IsDisposed || !Visible || !to.Visible || curtain.IsDisposed || ClientSize!=before.Size){
                    finish();return false;
                }
                float k=Anim.Ease(t);
                float x=(curtain.Width+curtain.Height*.42f)*k;
                using(var mask=new GraphicsPath()){
                    mask.AddPolygon(new[]{new PointF(x,0),new PointF(curtain.Width+curtain.Height,0),
                        new PointF(curtain.Width+curtain.Height,curtain.Height),new PointF(x-curtain.Height*.42f,curtain.Height)});
                    curtain.Region=new Region(mask);
                }
                curtain.Show(before,k);
                return true;
            });
        }

        /// A settings page: a scrolling column with its title and the line under it.
        TableLayoutPanel NewPage(string name, string title, string subtitle)
        {
            var page = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Dark.Panel, Visible = false, Padding = new Padding(46, 34, 46, 30) };
            var content = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Margin = new Padding(0) };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.Controls.Add(PageTitle(name == title ? SettingsTitle(name) : title, subtitle));
            page.Controls.Add(content);
            pagesHost.Controls.Add(page);
            pages[name] = page;
            return content;
        }


        /// A page's large title and the grey line under it.
        static Control PageTitle(string title, string subtitle)
        {
            var panel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 0, 10) };
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Font = Dark.Semibold(27f), Margin = new Padding(0, 0, 0, 5) });
            panel.Controls.Add(new Label { Text = subtitle, AutoSize = true, MaximumSize = new Size(900, 0), ForeColor = Dark.DimText, Tag = "heading", Margin = new Padding(2, 0, 0, 0) });
            return panel;
        }


        /// FEAT-RT-180: settings groups are separated into panels within the active category.
        TableLayoutPanel Section(TableLayoutPanel parent, string heading)
        {
            var panel = new Card(Dark.Card) { AutoSize = true, Dock = DockStyle.Fill, Radius = 19,
                Padding = new Padding(17, 13, 17, 12), Margin = new Padding(0, 16, 0, 0) };
            var label = new Label
            {
                Text = heading, AutoSize = false, Dock = DockStyle.Fill, Height = 27, Font = Dark.Semibold(10f),
                ForeColor = Dark.Heading, Tag = "heading", Margin = new Padding(0), TextAlign = ContentAlignment.TopLeft
            };
            label.Paint += (sender, e) => { using (var line = new Pen(Dark.Line)) e.Graphics.DrawLine(line, 0, label.Height - 1, label.Width, label.Height - 1); };
            panel.Controls.Add(label);
            parent.Controls.Add(panel);
            return panel;
        }


        static Label Hint(string text)
        {
            return new Label { Text = text, AutoSize = true, MaximumSize = new Size(860, 0), ForeColor = Dark.DimText, Tag = "heading", Margin = new Padding(0, 8, 0, 0) };
        }


        /// A row with a button that opens a window or a folder.
        static SettingRow OpenRow(string text, Action action, string button = "Open")
        {
            var open = new Button { Text = button, AutoSize = true };
            open.Click += delegate { action(); };
            return new SettingRow(text, open);
        }


        /// The label + drop-down rows the setting helpers build (in FlowLayoutPanels) become
        /// SettingRows, in the same place.
        static void Rowify(Control root)
        {
            foreach (var child in root.Controls.Cast<Control>().ToList())
            {
                var flow = child as FlowLayoutPanel;
                if (flow != null && flow.Controls.Count == 2 && flow.Controls[0] is Label && flow.Controls[1] is ListControl)
                {
                    var text = flow.Controls[0].Text;
                    var control = flow.Controls[1];
                    control.Width = Math.Max(control.Width, 260);
                    int index = root.Controls.GetChildIndex(flow);
                    flow.Controls.Clear();
                    root.Controls.Remove(flow);
                    var row = new SettingRow(text, control);
                    root.Controls.Add(row);
                    root.Controls.SetChildIndex(row, index);
                    continue;
                }
                Rowify(child);
            }
        }


        /// The logo: launcher\<serial>\logo.png, or launcher\logo.png when it is this game's
        /// (PictureFolders), else the one built into the launcher.
        Image LoadLogo()
        {
            if (target == GameKind.GT7) return EmbeddedPicture("turismo7-logo.png");
            if (RootReady(target))
                foreach (string folder in PictureFolders())
                {
                    string path = Path.Combine(folder, "logo.png");
                    try { if (File.Exists(path)) return Image.FromStream(new MemoryStream(File.ReadAllBytes(path))); }
                    catch { }
                }
            return EmbeddedPicture("turismo7-logo.png");
        }


        void OpenSubfolder(string name)
        {
            string path = Path.Combine(root, name);
            try { Directory.CreateDirectory(path); } catch { }
            Process.Start("explorer.exe", "\"" + path + "\"");
        }


        ControlsPage controls;


        /// FEAT-RT-062: the Controls page, the same for both games (it was GT7's): the controller, keyboard
        /// and wheel drawn, with the HD rumble and the adaptive triggers; the controller ports open from it.
        /// It saves as you change things. Its Input settings are the ones both games share
        /// (SharedControls); the wheel is still the game's own (<serial>.ryty-wheel.ini).
        void BuildControlsPage()
        {
            MigrateSharedControls();
            var controlsHost = new Panel { Dock = DockStyle.Fill, BackColor = Dark.Panel, Visible = false, Padding = new Padding(46, 34, 46, 24) };
            string shared = root;
            controls = new ControlsPage(root, info,
                                        (section, key, fallback) => SharedControls.ReadInt(shared, key, fallback),
                                        (section, key, value) => SharedControls.Write(shared, key, value),
                                        OpenPorts, Translate, ()=>Cue("Move")) { Dock = DockStyle.Fill };
            controlsHost.Controls.Add(controls);
            pagesHost.Controls.Add(controlsHost);
            pages["Controls"] = controlsHost;
        }


        /// FEAT-RT-062: moves the games' own controller settings into the shared file (SharedControls.Migrate),
        /// the selected game's values first; a line per setting in the selected game's setup log. Once done it
        /// finds nothing to do.
        void MigrateSharedControls()
        {
            var other = GameInfo.Of(GameInfo.Other(target));
            List<string> notes;
            try
            {
                // Only a game in the same folder shares it (FEAT-RT-005: both use the launcher's folder).
                bool sameFolder = string.Equals(state.RootOf(other.Kind), root, StringComparison.OrdinalIgnoreCase);
                notes = SharedControls.Migrate(root, info, sameFolder ? other : null);
            }
            catch (Exception e) { notes = new List<string> { "FEAT-RT-062: could not move the controller settings: " + e.Message }; }
            LogFor(target, notes);
        }


        /// For --snapshot: the Controls page's tab (0 controller, 1 keyboard, 2 wheel).
        public void ShowControlsTab(int index)
        {
            if(index==2 && rig!=null){ShowSettings("Rig",false);rig.ShowTab(0);return;}
            if (controls != null) controls.ShowTab(index);
        }


        void OpenPorts()
        {
            using (var form = new PortsForm(ReadStringSetting("Input", "controller_ports", ""),
                                            ReadStringSetting("General", "player_names", "").Split(','),
                                            (ports, names) =>
                                            {
                                                WriteSetting("Input", "controller_ports", ports);
                                                // Read by the game's user service (libSceUserService).
                                                WriteSetting("General", "player_names",
                                                             string.Join(",", names.Select(n => n.Replace(",", ""))));
                                            }))
            {
                form.ShowDialog(this);
            }
        }


        void OpenFolder()
        {
            Process.Start("explorer.exe", "\"" + root + "\"");
        }


        // ---- The pictures behind the home view

        readonly List<Image> pictures;


        static Image LoadPicture(string path)
        {
            try
            {
                var picture = Image.FromStream(new MemoryStream(File.ReadAllBytes(path)));
                if (picture.Width <= 2560) return picture;
                // A window never needs more; a 4K picture would hold 33 MB of memory.
                using (picture)
                    return new Bitmap(picture, 2560, picture.Height * 2560 / picture.Width);
            }
            catch { return null; }
        }


        /// The home view's picture (for --snapshot and the controls over it).
        public bool DrawBackdrop(Control control, Graphics g, bool raw)
        {
            return home.Visible && home.DrawBackdrop(control, g, raw);
        }


        /// A file setting: its name, the folder in a field, and a Browse button.
        TextBox AddRow(TableLayoutPanel section, string label, string value, Action browsed = null)
        {
            var inner = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0) };
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var field = new Card(Dark.Field) { AutoSize = false, Size = new Size(520, 30), Radius = 3, Edge = Color.Empty, Padding = new Padding(10, 7, 10, 4), Margin = new Padding(0, 0, 8, 0) };
            var box = new TextBox { Text = value, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Margin = new Padding(0) };
            field.Controls.Add(box);
            inner.Controls.Add(field, 0, 0);
            var browse = new Button { Text = "Browse", AutoSize = true, Margin = new Padding(0) };
            browse.Click += delegate
            {
                using (var dialog = new FolderBrowserDialog { Description = label, SelectedPath = box.Text })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK) { box.Text = dialog.SelectedPath; if (browsed != null) browsed(); }
                }
            };
            inner.Controls.Add(browse, 1, 0);
            section.Controls.Add(new SettingRow(label, inner));
            return box;
        }


        // GAME-004: the selected game's own serial, CUSA03220.json for GT Sport and CUSA24769.json for GT7.
        string ConfigPath { get { return info.ConfigPath(root); } }


        /// A shadGT setting in a section of the GT Sport config (General: show_splash,
        /// show_fps_counter, discord_rpc_enabled; GPU: full_screen, particle_effects, fsr_enabled, fsr3_enabled, rcas_enabled, dlss_enabled,
        /// framegen_enabled, precompile_shaders, compile_freeze).
        bool ReadSetting(string sectionName, string key, bool fallback)
        {
            try
            {
                var config = LoadConfig();
                object found, value;
                var section = config.TryGetValue(sectionName, out found) ? found as Dictionary<string, object> : null;
                if (section != null && section.TryGetValue(key, out value) && value is bool) return (bool)value;
            }
            catch { }
            return fallback;
        }


        int ReadIntSetting(string sectionName, string key, int fallback)
        {
            try
            {
                var config = LoadConfig();
                object found, value;
                var section = config.TryGetValue(sectionName, out found) ? found as Dictionary<string, object> : null;
                if (section != null && section.TryGetValue(key, out value) && value is int) return (int)value;
            }
            catch { }
            return fallback;
        }


        void WriteSetting(string sectionName, string key, object on)
        {
            var config = LoadConfig();
            object found;
            var section = config.TryGetValue(sectionName, out found) ? found as Dictionary<string, object> : null;
            if (section == null) { section = new Dictionary<string, object>(); config[sectionName] = section; }
            section[key] = on;
            if(sectionName=="GPU" && target==GameKind.GT7 && (key=="t7plus_profile" || key=="t7plus_aa")) PlusSync(section);
            if(sectionName=="GPU" && target==GameKind.GT7) {
                if(key=="texture_lod_bias" && Equals(section.ContainsKey("t7plus_profile")?section["t7plus_profile"]:null,5))
                    section["t7plus_texture"]=on as string=="-1"?3:on as string=="-0.5"?2:1;
                SyncPreviewEdit(config,key,on,root);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            File.WriteAllText(ConfigPath, new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(config),
                              new UTF8Encoding(false));
            if (sectionName == "GPU" && target == GameKind.GT7) {
                // FIX-RT-251: a manual change must not resurrect an old preset.
                if (!IsBalanced(ConfigPath,config)) {
                    try { RememberQuality(ConfigPath,config,-1); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                RefreshQuality(config);
                if(refreshPreviewOptions!=null && (key=="ps4_pro_mode" || key=="ps4_pro" || key=="ps4_pro_checkerboard" || key=="t7_wide" || key=="t7_detail" || key=="hdr_allowed" || key=="fsr_enabled" || key=="fsr3_enabled" || key=="dlssg_enabled" || key=="framegen_enabled" || key=="screen_aspect" || key.StartsWith("window_") || key.StartsWith("full_screen"))) refreshPreviewOptions();
                if(key!="t7_profile" && section.ContainsKey("t7_profile") && (Equals(section["t7_profile"],5) || key=="screen_aspect")) {
                    foreach(string id in new[]{"t7_profile","t7_af","CarReflections"}) {
                        var control=Controls.Find(id,true).OfType<ComboBox>().FirstOrDefault();
                        if(id=="CarReflections" && control!=null && control.Enabled && (key=="ps4_pro_mode" || key=="screen_aspect")) {
                            var spec=PictureSettings.For(target).First(x=>x.Name==id);
                            syncingPreview=true;
                            try { control.SelectedIndex=spec.Selected(k=>section.ContainsKey(k)?section[k]:null); }
                            finally { syncingPreview=false; }
                        }
                        if(control!=null && section.ContainsKey(id)) {
                            syncingPreview=true;
                            try { control.SelectedIndex=Convert.ToInt32(section[id]); }
                            finally { syncingPreview=false; }
                        }
                    }
                }
            }
        }


        [StructLayout(LayoutKind.Sequential)]
        struct MemoryStatusEx
        {
            public uint Length;
            public uint MemoryLoad;
            public ulong TotalPhys;
            public ulong AvailPhys;
            public ulong TotalPageFile;
            public ulong AvailPageFile;
            public ulong TotalVirtual;
            public ulong AvailVirtual;
            public ulong AvailExtendedVirtual;
        }


        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx status);


        static int InstalledRamGb()
        {
            var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf(typeof(MemoryStatusEx)) };
            if (!GlobalMemoryStatusEx(ref status)) return 32;
            return (int)Math.Round(status.TotalPhys / (1024.0 * 1024 * 1024));
        }


        // FEAT-RT-080: the most memory Windows can commit is RAM plus the page file. GT7 with other
        // programs open went past 20 GB (16 GB of RAM, a fixed 4 GB page file): shaders compiled one
        // at a time (FIX-SGT-146) and the game closed at a race start with "The paging file is too
        // small" (libkernel's direct memory). Below this, Play asks the player to raise it first.
        internal const long PageFileWantedMb = 32 * 1024;


        /// The most commit Windows can give, in MB: RAM plus each page file's largest size, from
        /// Memory Management's PagingFiles ("C:\pagefile.sys 4096 4096"). A page file Windows sizes
        /// itself ("?:\pagefile.sys", sizes 0 0 or none) grows as needed: -1, nothing to warn about.
        internal static long MostCommitMb(long ramMb, string[] pagingFiles)
        {
            long total = ramMb;
            if (pagingFiles == null) return total;
            foreach (var raw in pagingFiles)
            {
                var parts = (raw ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                if (parts[0].StartsWith("?:", StringComparison.Ordinal)) return -1;
                long initial, maximum;
                if (parts.Length < 3 || !long.TryParse(parts[1], out initial) || !long.TryParse(parts[2], out maximum)) return -1;
                if (initial <= 0 && maximum <= 0) return -1;
                total += Math.Max(initial, maximum);
            }
            return total;
        }


        /// FIX-RT-083: Memory Management's PagingFiles as its lines. Windows writes a multi-string, but
        /// a plain string works too: "?:\pagefile.sys" as REG_SZ (left by a page file set back to
        /// automatic) gave no lines, so a system-managed page file read as none and 32 GB of RAM was
        /// warned about. Null when the value is missing or neither: nothing to judge by.
        internal static string[] PagingFilesOf(object value)
        {
            var lines = value as string[];
            if (lines != null) return lines;
            var text = value as string;
            if (text == null) return null;
            return text.Split(new[] { '\0', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }


        /// FEAT-RT-080: true when the commit RyGT can count on is under PageFileWantedMb. A fixed page file
        /// is judged by its largest size. One Windows sizes itself is judged by its size now
        /// (currentLimitMb, RAM plus page file): it grows when commit runs short, but while it grows
        /// Windows refuses memory, and GT7 commits in bursts (a race load, a compile wave).
        internal static bool PageFileTooSmall(long ramMb, string[] pagingFiles, long currentLimitMb, out long mostMb, out bool managed)
        {
            long fixedMost = MostCommitMb(ramMb, pagingFiles);
            managed = fixedMost < 0;
            mostMb = managed ? currentLimitMb : fixedMost;
            return mostMb > 0 && mostMb < PageFileWantedMb;
        }


        delegate bool EnumWindowsProc(IntPtr window, IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback, IntPtr data);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int size);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr dialog, int id);


        /// FEAT-RT-080: Windows has no command for the Virtual Memory dialog. Performance Options opens on
        /// Visual Effects, so its sheet is switched to Advanced (PSM_SETCURSEL, page 1) and that page's
        /// Change button (dialog item 201, the same in every language) is pressed. Off the UI thread; if a
        /// step finds nothing (another Windows build), Performance Options stays open as it is.
        internal static void OpenVirtualMemorySettings()
        {
            var process = Process.Start(Path.Combine(Environment.SystemDirectory, "SystemPropertiesPerformance.exe"));
            if (process == null) return;
            uint processId = (uint)process.Id;
            var thread = new Thread(delegate ()
            {
                try
                {
                    IntPtr sheet = IntPtr.Zero;
                    for (int tries = 0; tries < 50 && sheet == IntPtr.Zero; ++tries)
                    {
                        Thread.Sleep(100);
                        EnumWindows(delegate (IntPtr window, IntPtr data)
                        {
                            uint owner;
                            GetWindowThreadProcessId(window, out owner);
                            if (owner != processId || !IsWindowVisible(window)) return true;
                            var name = new StringBuilder(32);
                            GetClassName(window, name, name.Capacity);
                            if (name.ToString() != "#32770" || GetDlgItem(window, 12320) == IntPtr.Zero) return true; // the sheet's tabs
                            sheet = window;
                            return false;
                        }, IntPtr.Zero);
                    }
                    if (sheet == IntPtr.Zero) return;
                    const uint PSM_SETCURSEL = 0x0400 + 101, PSM_GETCURRENTPAGEHWND = 0x0400 + 118, BM_CLICK = 0x00F5;
                    SendMessage(sheet, PSM_SETCURSEL, new IntPtr(1), IntPtr.Zero);
                    IntPtr page = SendMessage(sheet, PSM_GETCURRENTPAGEHWND, IntPtr.Zero, IntPtr.Zero);
                    IntPtr change = page == IntPtr.Zero ? IntPtr.Zero : GetDlgItem(page, 201);
                    if (change != IntPtr.Zero) PostMessage(change, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
                }
                catch { }
            });
            thread.IsBackground = true;
            thread.Start();
        }


        /// FEAT-RT-080: asked when Play is pressed. False when the game should not start now.
        bool ConfirmPageFile()
        {
            long most;
            long ramMb;
            bool managed;
            try
            {
                var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf(typeof(MemoryStatusEx)) };
                if (!GlobalMemoryStatusEx(ref status)) return true;
                ramMb = (long)(status.TotalPhys >> 20);
                string[] files = null;
                using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                           @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management"))
                    if (key != null) files = PagingFilesOf(key.GetValue("PagingFiles"));
                if (files == null) return true; // FIX-RT-083: can't tell, so no warning
                if (!PageFileTooSmall(ramMb, files, (long)(status.TotalPageFile >> 20), out most, out managed)) return true;
            }
            catch { return true; }
            // Answered "Play anyway" already: asked again only when the page file changes. A page file
            // Windows sizes itself changes size by itself, so it is remembered as -1, not by its size.
            int remembered = managed ? -1 : (int)most;
            if (ReadIntSetting("Launcher", "pagefile_warned_mb", 0) == remembered) return true;
            var answer = MessageBox.Show(this, PageFileMessage(ramMb, most, managed), PageFileTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Error);
            if (answer == DialogResult.Yes)
            {
                try { OpenVirtualMemorySettings(); }
                catch (Exception e) { MessageBox.Show(this, "Could not open the settings: " + e.Message); }
                return false;
            }
            if (answer != DialogResult.No) return false;
            try { WriteSetting("Launcher", "pagefile_warned_mb", remembered); } catch { }
            return true;
        }


        internal const string PageFileTitle = "Page file too small: Turismo7 will crash";


        internal static string PageFileMessage(long ramMb, long most, bool managed)
        {
            long pageMb = most - ramMb;
            long wantedGb = (PageFileWantedMb - ramMb + 1023) / 1024;
            string pageText = pageMb <= 0 ? "no page file"
                            : "a " + (pageMb + 512) / 1024 + " GB page file" + (managed ? " that Windows sizes itself" : "");
            string text = "Windows can give Turismo7 and your other programs " + (managed ? "" : "at most ") + (most + 512) / 1024 +
                          " GB of memory" + (managed ? " right now" : "") + ": " + (ramMb + 512) / 1024 + " GB of RAM and " + pageText +
                          ". That is not enough.\n\n" +
                          (managed ? "Windows grows its page file when memory runs short, but while it grows it refuses memory to programs, " +
                                     "and Turismo7 asks for a lot at once (loading a race, compiling shaders). "
                                   : "") +
                          "Turismo7 will run out of memory: shaders compile very slowly, then the game crashes " +
                          "(\"The paging file is too small\"). When Windows runs out of memory, other programs can crash or freeze too, " +
                          "and the screen can go black.\n\n" +
                          "Untick \"Automatically manage paging file size\", choose \"Custom size\" and set both Initial and Maximum size " +
                          "to at least " + wantedGb * 1024 + " MB (" + wantedGb + " GB), press Set, then restart Windows. " +
                          "(Windows' Performance Options > Advanced > Virtual memory > Change.)\n\n" +
                          "Yes: open the Virtual Memory settings now.\nNo: play anyway (not asked again until the page file changes).\nCancel: don't start.";
            return text;
        }


        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DevMode
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            public ushort SpecVersion, DriverVersion, Size, DriverExtra;
            public uint Fields;
            public int PositionX, PositionY;
            public uint DisplayOrientation, DisplayFixedOutput;
            public short Color, Duplex, YResolution, TTOption, Collate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
            public ushort LogPixels;
            public uint BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency;
            public uint IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
        }


        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplaySettings(string device, int mode, ref DevMode devMode);


        class Descending<T> : IComparer<T> where T : IComparable<T>
        {
            public int Compare(T a, T b) { return b.CompareTo(a); }
        }


        /// The primary display's modes (resolution, largest first -> refresh rates in Hz, highest
        /// first) and its current mode.
        static SortedDictionary<long, SortedSet<int>> DisplayModes(out int currentWidth, out int currentHeight, out int currentHz)
        {
            var modes = new SortedDictionary<long, SortedSet<int>>(new Descending<long>());
            var mode = new DevMode { Size = (ushort)Marshal.SizeOf(typeof(DevMode)) };
            for (int i = 0; EnumDisplaySettings(null, i, ref mode); ++i)
            {
                if (mode.BitsPerPel < 24 || mode.PelsWidth < 640 || mode.PelsHeight < 360) continue;
                long key = ((long)mode.PelsWidth << 32) | mode.PelsHeight;
                SortedSet<int> rates;
                if (!modes.TryGetValue(key, out rates)) modes[key] = rates = new SortedSet<int>(new Descending<int>());
                if (mode.DisplayFrequency > 1) rates.Add((int)mode.DisplayFrequency);
            }
            currentWidth = currentHeight = currentHz = 0;
            if (EnumDisplaySettings(null, -1, ref mode))
            {
                currentWidth = (int)mode.PelsWidth;
                currentHeight = (int)mode.PelsHeight;
                currentHz = (int)mode.DisplayFrequency;
            }
            return modes;
        }


        string ReadStringSetting(string sectionName, string key, string fallback)
        {
            try
            {
                var config = LoadConfig();
                object found, value;
                var section = config.TryGetValue(sectionName, out found) ? found as Dictionary<string, object> : null;
                if (section != null && section.TryGetValue(key, out value) && value is string) return (string)value;
            }
            catch { }
            return fallback;
        }


        static string ModeText(long key)
        {
            return string.Format("{0} x {1}", key >> 32, key & 0xffffffff);
        }

        static Size WindowSize(int width, int height, int desktopWidth, int desktopHeight)
        {
            if (width >= 640 && height >= 360) return new Size(width, height);
            return new Size(desktopWidth > 0 ? Math.Min(1920, desktopWidth) : 1920,
                            desktopHeight > 0 ? Math.Min(1080, desktopHeight) : 1080);
        }

        static Dictionary<string, object> ReadGpuSettings(string root, GameInfo game)
        {
            try {
                var config = new System.Web.Script.Serialization.JavaScriptSerializer()
                    .DeserializeObject(File.ReadAllText(game.ConfigPath(root))) as Dictionary<string, object>;
                object section;
                if (config != null && config.TryGetValue("GPU", out section) && section is Dictionary<string, object>)
                    return (Dictionary<string, object>)section;
            } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (ArgumentException) { } catch (InvalidOperationException) { }
            return new Dictionary<string, object>();
        }

        // The window the game opens, or the desktop for borderless full screen.
        static Size OutputSize(Func<string, object> setting)
        {
            var desktop = new DevMode { Size = (ushort)Marshal.SizeOf(typeof(DevMode)) };
            bool haveDesktop = EnumDisplaySettings(null, -1, ref desktop);
            bool borderless = Equals(setting("full_screen"), true) && !Equals(setting("full_screen_mode"), "Fullscreen");
            return borderless && haveDesktop ? new Size((int)desktop.PelsWidth, (int)desktop.PelsHeight)
                : WindowSize(setting("window_width") as int? ?? 0, setting("window_height") as int? ?? 0,
                             (int)desktop.PelsWidth, (int)desktop.PelsHeight);
        }

        // FEAT-RT-031: both games use the same scene and output selection.
        static int ConfigureDisplayLaunch(ProcessStartInfo start, string root, GameInfo game, List<EnvVar> overrides)
        {
            var gpu = ReadGpuSettings(root, game);
            Func<string, object> setting = delegate(string key) {
                object value;
                return gpu.TryGetValue(key, out value) ? value : null;
            };
            // FIX-RT-345: the renderer reads the profile from disk. Sync old profiles and monitor changes.
            if(game.Kind==GameKind.GT7 && PlusMode(setting,"t7plus_profile",5)==3) {
                bool fsrAA=PlusAA(setting)==3;
                if(!Equals(setting("fsr_enabled"),fsrAA) || !Equals(setting("fsr3_enabled"),fsrAA) ||
                   !Equals(setting("t7_wide"),fsrAA?1:0)) {
                    UpdateGpuProfile(root,game,PlusSync);
                    gpu=ReadGpuSettings(root,game);
                }
            }
            ConfigurePro(start, game.Kind, setting);
            if (game.Kind == GameKind.GT7) {
                // FEAT-RT-349: never persist presets over the manual picture or headset settings.
                var scene=GraphicsScene(setting,HeadsetLaunch(start,overrides));
                PictureSettings.Apply(GameKind.GT7,scene,start.EnvironmentVariables);
                ConfigureTextureDetail(start,root);
                ConfigureGraphicsPreview(start,root,scene);
                ApplyPlus(start,setting);
            }
            int count = CustomEnvironment.Apply(start, overrides);
            var env = start.EnvironmentVariables;
            // An aspect set outside the Display page (the Advanced page, a script's environment).
            string preset = env["SHADGT_ASPECT"];
            if (game.Kind == GameKind.GT7) {
                string camera = env["RYGT_ASPECT"];
                if (camera != null && preset != null && camera != preset)
                    throw new InvalidOperationException("Use the same aspect for RYGT_ASPECT and SHADGT_ASPECT in Advanced.");
                preset = camera ?? preset;
            }
            ApplyNativeResolution(start, root, game, setting, preset);
            if (game.Kind == GameKind.GT7) ApplyGt7Country(start, root);
            return count;
        }

        // FEAT-RT-154 / FIX-RT-316: GT7 offline shows the chosen country's flag instead of a globe.
        // The launcher finds the game's "UN\0" country fallback block (1.71 or 1.73) and appends a
        // SHADGT_PATCH that writes the selected country in its place. Default leaves the game alone.
        static void ApplyGt7Country(ProcessStartInfo start, string root)
        {
            string country = OnlinePlay.PlayerCountry(root);
            if (country == PlayerProfile.DefaultCountry || !PlayerProfile.KnownCountry(country)) return;
            if (!App0Layout.FileContains(Path.Combine(root, SwitchWalker.RendererFile), "SHADGT_PATCH\0")) return;
            int[] sites = RenderResolution.FindGt7CountryPatchRvas(root);
            if (sites.Length == 0) {
                AppendSetupLog(root, GameInfo.GT7.TitleId, "Country " + country.ToUpperInvariant() + ": this GT7 exe does not match; the flag stays a globe offline.");
                return;
            }
            var env = start.EnvironmentVariables;
            foreach (int rva in sites) {
                string original = RenderResolution.ReadGameHex(root, true, rva, PlayerProfile.Gt7CountryOriginal.Length / 2);
                if (original == null) continue;
                string patch = rva == PlayerProfile.Gt7CountryRva &&
                               string.Equals(original, PlayerProfile.Gt7CountryOriginal, StringComparison.OrdinalIgnoreCase)
                    ? PlayerProfile.Gt7CountryPatch(country)
                    : PlayerProfile.Gt7CountryCodePatch(country, rva, original);
                env["SHADGT_PATCH"] = String.IsNullOrEmpty(env["SHADGT_PATCH"]) ? patch : env["SHADGT_PATCH"] + "," + patch;
                AppendSetupLog(root, GameInfo.GT7.TitleId, "Country " + country.ToUpperInvariant() + ": patching GT7 offline country fallback at RVA 0x" + rva.ToString("x") + ".");
            }
        }

        static bool SceneDlssAvailable(string root, Func<string, object> setting, string enabled)
        {
            return enabled != "0" && !Equals(setting("native_renderer"), false) &&
                !Equals(setting("hdr_allowed"), true) &&
                App0Layout.FileContains(DistributionTools.DlssPlugin(Path.Combine(root, "dlss")), "RygtDlss_EvaluateTemporal\0") &&
                File.Exists(Path.Combine(root, "dlss", "nvngx_dlss.dll")) &&
                App0Layout.FileContains(Path.Combine(root, SwitchWalker.RendererFile), "RYGT_DLSS_OUTPUT_SIZE\0");
        }

        // FEAT-RT-041: GT7's scene below the output for FSR 3.1 too (shadGT FEAT-SGT-198), with the same
        // conditions as DLSS's and AMD's FidelityFX library next to the game.
        static bool SceneFsrAvailable(string root, Func<string, object> setting, string enabled)
        {
            return enabled != "0" && !Equals(setting("native_renderer"), false) &&
                !Equals(setting("hdr_allowed"), true) &&
                File.Exists(Path.Combine(root, "amd_fidelityfx_vk.dll")) &&
                App0Layout.FileContains(Path.Combine(root, SwitchWalker.RendererFile), "RYGT_FSR_GUEST_OUTPUT\0") &&
                App0Layout.FileContains(Path.Combine(root, SwitchWalker.RendererFile), "RYGT_DLSS_OUTPUT_SIZE\0");
        }

                static void ApplyNativeResolution(ProcessStartInfo start, string root, GameInfo game, Func<string, object> setting, string preset)
        {
            var env = start.EnvironmentVariables;
            bool gts = game.Kind == GameKind.GTSport;
            Size output = OutputSize(setting);
            string mode = RenderResolution.SavedMode(gts, setting, output);
            string forced = env["RYGT_NATIVE_4K"];
            if (forced != null) mode = forced == "1" ? "3840x2160" : "game";
            string pro = EffectiveProMode(start, game.Kind, Equals(setting("ps4_pro"), true));
            // FIX-RT-353: an automatic AA profile cannot require an unsupported scene patch.
            bool wideAA = !gts && NativeWideAA(setting,output) &&
                (RendererReads(root,"SHADGT_PATCH") || RendererReads(root,"RYGT_PATCH"));
            bool nativeUltrawide = forced == null && preset == null && (wideAA || RenderResolution.PanelScene(
                gts, RenderResolution.SavedShape(setting, mode), output, mode,
                RenderResolution.SavedStretch(setting, mode) && setting("screen_stretch") is bool, name => RendererReads(root, name)));
            if (nativeUltrawide) {
                mode = RenderResolution.ModeKey(output);
                pro = "off";
                env["RYGT_NEO"] = env["SHADGT_NEO"] = "0";
                env.Remove("RYGT_NEO_TV");
                env.Remove("SHADGT_NEO_TV");
            }
            // FEAT-RT-042, FIX-RT-049, FIX-RT-050: the scene and the aspect, from Render resolution,
            // Screen shape and Shape rendering, unless an aspect is set outside the Display page. The
            // same decision the page previews (FIX-RT-048); what it refuses is announced.
            // FEAT-RT-041: GT7's temporal DLSS or FSR 3.1 draws the scene below the output and
            // rebuilds it before the HUD (base PS4, or PS4 Pro on a 1080p TV). Where it can run, the
            // plan sizes that output at any shape (16:9, wider or taller, FEAT-RT-051) and does not
            // refuse the upscaler beside it.
            bool dlss = Equals(setting("dlss_enabled"), true) && !Equals(setting("fsr_enabled"), true);
            bool fsr = !gts && !dlss && Equals(setting("fsr_enabled"), true) && !Equals(setting("fsr3_enabled"), false);
            string dlssMode = RenderResolution.SavedDlssMode(gts, setting);
            bool previewFsr = nativeUltrawide && fsr && env["T7_FSR_WIDE"] == "1" &&
                !Equals(setting("framegen_enabled"), true) && !Equals(setting("dlssg_enabled"), true);
            int plus=gts?0:PlusAA(setting);
            if(plus>=3 && (preset!=null || forced!=null || (pro!="off" && pro!="1080p")))
                throw new InvalidOperationException("AA / SSAA: select base or Pro 1080p and remove aspect / resolution overrides.");
            if (previewFsr) dlssMode = env["T7_FSR_MODE"] ?? dlssMode;
            if(plus==3 || plus==4)dlssMode="native";
            bool previewDlss = nativeUltrawide && dlss && !Equals(setting("framegen_enabled"),true) && !Equals(setting("dlssg_enabled"),true);
            bool layoutReady = (!nativeUltrawide || previewFsr || previewDlss) && (dlss || fsr) && (pro == "off" || (!gts && pro == "1080p")) &&
                (dlss ? (gts || CanUseDlss(PreviewAdapter(root))) && SceneDlssAvailable(root, setting, env["RYGT_DLSS_GUEST_OUTPUT"])
                      : SceneFsrAvailable(root, setting, env["RYGT_DLSS_GUEST_OUTPUT"])) &&
                (dlssMode != "native" || env["RYGT_NATIVE_DLAA"] != "0");
            if(plus>=5)mode=RenderResolution.ModeKey(SuperSize(output,plus));
            if(nativeUltrawide && dlss && !layoutReady)
                AppendSetupLog(root,game.TitleId,"T7-GFX DLSS temporal unavailable. Native scene layout.");
            if (nativeUltrawide && env["T7_FSR_WIDE"] == "1" && !layoutReady)
                AppendSetupLog(root, game.TitleId, "T7-GFX FSR unavailable or incompatible with HDR/frame generation. Native fallback.");
            Func<string, object> shown = ShownUpscaling(root, game.Kind, setting);
            Func<string, object> planSetting = !layoutReady && !nativeUltrawide ? shown
                : (Func<string, object>)(key => key == "dlss_enabled" || key == "fsr_enabled" ? (object)false : shown(key));
            var plan = RenderResolution.Plan(gts, preset, mode, pro, output, planSetting,
                                             name => RendererReads(root, name));
            // FEAT-RT-042: GT7 is handed "Match the window or display" as the output's own
            // width:height (RenderResolution.ScreenShape), so the runtime and the renderer get one
            // number. GT Sport's renderer reads "auto" itself.
            string aspect = !gts && plan.Aspect == "auto" ? RenderResolution.ScreenShape("auto", output) : plan.Aspect;
            if (!gts) env["RYGT_ASPECT"] = aspect;
            env["SHADGT_ASPECT"] = aspect;
            if (plan.Refusal != null) throw new InvalidOperationException(plan.Refusal);
            if (plan.SportPicture) {
                // WIDE-001 on the game's own 16:9 scene: the race picture composed over the whole
                // screen, the menus 16:9 in the middle. On a wider screen the race HUD is unstretched
                // with its sides at the screen's edges (WIDE-005), and the renderer reads the
                // allocation flag from the profile only. On a taller one the scene stays 16:9 by
                // itself (FEAT-SGT-203).
                if (plan.Kind == "stretched" && !Equals(setting("wide_scene_alloc"), false))
                    UpdateGpuProfile(root, game, gpu => gpu["wide_scene_alloc"] = false);
                if (env["SHADGT_WIDE_SCENE"] == null) env["SHADGT_WIDE_SCENE"] = "1";
                if (env["SHADGT_UI_HIRES"] == null) env["SHADGT_UI_HIRES"] = "1";
                AppendSetupLog(root, game.TitleId, "GT Sport fills the screen from its 16:9 scene (" + plan.Kind + "); menus 16:9, race HUD unstretched.");
            }
            if (pro == "4k") {
                if (gts) env["SHADGT_WIDE_SCENE"] = "0";
                AppendSetupLog(root, game.TitleId, "PS4 Pro 4K TV: the game controls scene resolution.");
                return;
            }
            Size? size = plan.Scene;
            string renderer = Path.Combine(root, SwitchWalker.RendererFile);
            bool temporal = layoutReady && (size.HasValue || mode == "game");
            if((plus==3 || plus==4) && !temporal)
                throw new InvalidOperationException("Native AA unavailable. Check GPU, resolution and reconstruction files.");
            if(plus>=5 && (!size.HasValue || size.Value!=SuperSize(output,plus)))
                throw new InvalidOperationException("SSAA: incompatible aspect ratio or resolution.");
            if(plus>0 || env["TURISMO7_FILTER"]!=null)
                AppendSetupLog(root,game.TitleId,"T7 Graphics Preview AA="+plus+" filter="+env["TURISMO7_FILTER"]+" AF="+env["SHADGT_ANISOTROPY"]+" LOD="+env["SHADGT_TEXTURE_LOD_BIAS"]);
            string upscalerName = dlss ? "DLSS" : "FSR 3.1";
            Size? input = null;
            if (temporal) {
                size = size ?? RenderResolution.NativeSize(RenderResolution.Auto, output);
                dlssMode = RenderResolution.ResolveDlssMode(dlssMode, size.Value);
                input = RenderResolution.DlssScene(size.Value, dlssMode);
                env["RYGT_DLSS_GUEST_OUTPUT"] = "1";
                env["RYGT_DLSS_SCENE_SIZE"] = RenderResolution.ModeKey(input.Value);
                env["RYGT_DLSS_OUTPUT_SIZE"] = RenderResolution.ModeKey(size.Value);
                env["RYGT_NATIVE_DLAA"] = dlssMode == "native" ? "1" : "0";
                if (dlss) {
                    env["SHADGT_DLSS_STREAMLINE"] = "0";
                    env["SHADGT_DLSS_TEMPORAL"] = "1";
                } else {
                    // FEAT-RT-041: FSR 3.1 rebuilds the scene in the frame instead of at the present.
                    env["RYGT_FSR_GUEST_OUTPUT"] = "1";
                    env["SHADGT_FSR_TEMPORAL"] = "1";
                }
                if (gts && !RenderResolution.SupportsWideScene(size.Value)) env["SHADGT_UI_HIRES"] = "0";
                env["SHADGT_DLSS_QUALITY"] = dlssMode == "native" ? "dlaa" : dlssMode;
                env["SHADGT_UPSCALE_QUALITY"] = dlssMode;
                AppendSetupLog(root, game.TitleId, "Temporal " + upscalerName + " " + dlssMode + ": scene " +
                    RenderResolution.ModeKey(input.Value) + ", output " + RenderResolution.ModeKey(size.Value) + ".");
            }
            bool wide = plan.Wide || plan.Tall;
            if (gts && !wide && env["SHADGT_WIDE_SCENE"] == null)
                env["SHADGT_WIDE_SCENE"] = "0";
            // FIX-RT-048: Auto in a 1920 x 1080 window is the game's own scene: nothing to patch
            // (unless the temporal layout draws it smaller).
            if (!temporal && RenderResolution.IsGameDefault(size, pro)) return;
            if (wide) {
                if (gts) {
                    // WIDE-001 reads its height and allocation flag from the game's profile.
                    if (!temporal && (Convert.ToString(setting("wide_scene_height")) != size.Value.Height.ToString() ||
                        Equals(setting("wide_scene_alloc"), false)))
                        SaveRenderMode(root, game, mode, size);
                    env["SHADGT_ASPECT"] = size.Value.Width + ":" + size.Value.Height;
                    env["SHADGT_WIDE_SCENE"] = env["SHADGT_UI_HIRES"] = "1";
                    // FEAT-RT-051: the scene allocated at a taller screen's shape (FEAT-SGT-210).
                    if (plan.Tall) env["RYGT_TALL_SCENE"] = "1";
                    AppendSetupLog(root, game.TitleId, "Native GT Sport scene " + RenderResolution.ModeKey(size.Value) +
                                   (plan.Tall ? " (taller allocation)." : " (wide allocation)."));
                    return;
                }
            }

            string patchVariable = "SHADGT_PATCH";
            if (!App0Layout.FileContains(renderer, patchVariable + "\0"))
            {
                patchVariable = "RYGT_PATCH";
                if (!App0Layout.FileContains(renderer, patchVariable + "\0"))
                    throw new InvalidOperationException("This renderer does not support custom render resolutions.");
            }
            RenderResolution.ConfigureNative(start, root, game.Kind == GameKind.GT7, patchVariable, size.Value, pro == "1080p", input);
            var scene = input ?? size.Value;
            AppendSetupLog(root, game.TitleId, "Native scene " + scene.Width + " x " + scene.Height +
                ": RYGT_NEO=" + start.EnvironmentVariables["RYGT_NEO"] +
                ", SHADGT_NEO=" + start.EnvironmentVariables["SHADGT_NEO"] +
                ", SHADGT_PS4_PRO=" + start.EnvironmentVariables["SHADGT_PS4_PRO"]);
        }

        // FIX-RT-050: whether this folder's renderer reads a switch, which says what it can do:
        // RYGT_TALL_SCREEN, GT Sport's menus and HUD kept 16:9 on a screen taller than 16:9
        // (FEAT-SGT-203; older renderers stretch them with the picture); RYGT_TALL_SCENE, GT Sport's
        // scene allocated at such a screen's shape (FEAT-SGT-210).
        static bool RendererReads(string root, string name)
        {
            return App0Layout.FileContains(Path.Combine(root, SwitchWalker.RendererFile), name + "\0");
        }

        static void SaveRenderMode(string root, GameInfo game, string mode, Size? size)
        {
            UpdateGpuProfile(root, game, gpu => {
                bool wide = size.HasValue && (RenderResolution.SupportsWideScene(size.Value) ||
                                              RenderResolution.SupportsTallScene(size.Value));
                gpu["native_resolution"] = mode;
                gpu["aspect_ratio"] = wide ? "auto" : "16:9";
                gpu.Remove("native_resolution_16_9");
                if (game.Kind == GameKind.GTSport) {
                    gpu["wide_scene"] = wide;
                    if (wide) {
                        gpu["native_renderer"] = gpu["ui_hires"] = gpu["wide_scene_alloc"] = true;
                        gpu["wide_scene_height"] = size.Value.Height;
                    }
                }
            });
        }

        // The game profile's GPU section, changed and written back whole (other sections kept).
        static void UpdateGpuProfile(string root, GameInfo game, Action<Dictionary<string, object>> change)
        {
            string path = game.ConfigPath(root);
            var json = new System.Web.Script.Serialization.JavaScriptSerializer();
            var config = File.Exists(path) ? (Dictionary<string, object>)json.DeserializeObject(File.ReadAllText(path))
                                           : new Dictionary<string, object>();
            object section;
            var gpu = config.TryGetValue("GPU", out section) ? section as Dictionary<string, object> : null;
            if (gpu == null) config["GPU"] = gpu = new Dictionary<string, object>();
            change(gpu);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                File.WriteAllText(temp, json.Serialize(config), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        // FIX-RT-048: upscaling as the Graphics pages show it. DLSS counts only with its files in the
        // dlss folder: without them the pages show it off while the saved flag can stay on, nothing
        // upscales, and "turn off upscaling" would ask for what the page already shows.
        internal static Func<string, object> ShownUpscaling(string root, GameKind game, Func<string, object> setting)
        {
            string dir = Path.Combine(root, "dlss");
            Func<string, bool> has = name => File.Exists(Path.Combine(dir, name));
            bool usable = has("nvngx_dlss.dll") &&
                          (File.Exists(DistributionTools.DlssPlugin(Path.Combine(root, "dlss"))) || (game == GameKind.GT7 && has("sl.interposer.dll") && has("sl.common.dll") && has("sl.dlss.dll")));
            return key => key == "dlss_enabled" ? (object)(usable && Equals(setting(key), true)) : setting(key);
        }

        // FIX-RT-048: a game that could not be started says so in the window, not only in setup.log
        // (the status line kept reading "... is starting" while nothing ran). Called from the
        // launch thread, after the caller wrote its "is starting" line.
        void ReportStartFailure(string message)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try {
                BeginInvoke(new Action(delegate {
                    status.Text = info.Short + " was not started: " + message;
                    MessageBox.Show(this, info.Short + " was not started.\n\n" + message, info.Product + " Launcher");
                }));
            } catch (InvalidOperationException) { } // the window closed meanwhile
        }

        Action refreshSceneChoice;

        // FEAT-RT-356: retain the existing FPS toggle and allow independent placement.
        // FIX-RT-364. Align GT7 selectors and allow space for localized text at the current font size.
        static void FitGpuChoice(ComboBox box) {
            Action resize=delegate {
                int widest=0;
                foreach(var item in box.Items)
                    widest=Math.Max(widest,TextRenderer.MeasureText(item.ToString(),box.Font).Width);
                int required=widest+SystemInformation.VerticalScrollBarWidth+18;
                box.Width=Math.Max(250,Math.Min(330,required));
                box.DropDownWidth=Math.Max(box.Width,required);
            };
            resize();
            box.FontChanged+=delegate {resize();};
        }

        DarkComboBox AddHudChoice(TableLayoutPanel panel,CheckBox toggle,string key,string label,int fallback,string[] items) {
            var box=new DarkComboBox{Name=key,Width=230,DropDownStyle=ComboBoxStyle.DropDownList,Enabled=toggle==null || toggle.Checked};
            box.Items.AddRange(items);
            FitGpuChoice(box);
            int index=ReadIntSetting("GPU",key,fallback);
            box.SelectedIndex=index>=0 && index<items.Length?index:fallback;
            if(toggle!=null)toggle.CheckedChanged+=delegate {box.Enabled=toggle.Checked;};
            box.SelectedIndexChanged+=delegate {if(box.SelectedIndex>=0)WriteSetting("GPU",key,box.SelectedIndex);};
            panel.Controls.Add(new SettingRow(label,box));
            return box;
        }

        // FEAT-RT-365: ordered like T7Hud::Draw. Preserve selection across presets.
        static readonly string[] HudKeys="fps out ms gpu cpu vram ram low cputemp gputemp ffb pso graph cpuclock gpuclock power".Split(' ');
        void EditHudFields() {
            using(var form=new Form{Text="Overlay T7",Size=new Size(340,480),MinimumSize=new Size(300,350),StartPosition=FormStartPosition.CenterParent,BackColor=Dark.Field}) {
                var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,IntegralHeight=false,BackColor=Dark.Field,ForeColor=Color.White,Font=Font};
                var names=new[]{"FPS","OUT","ms","GPU %","CPU %","VRAM","RAM","1% Low","CPU °C","GPU °C","FFB","PSO",GraphicsLabel("Frame time graph","Gráfico de frametime","Gráfico de tiempo por cuadro"),"CPU MHz","GPU MHz","GPU W"};
                for(int i=0;i<names.Length;i++)list.Items.Add(names[i],ReadSetting("GPU","t7_show_"+HudKeys[i],true));
                var apply=new Button{Dock=DockStyle.Bottom,Height=40,FlatStyle=FlatStyle.Flat,ForeColor=Color.White,Text=GraphicsLabel("Apply","Aplicar","Aplicar")};
                apply.Click+=delegate {
                    if(list.CheckedIndices.Count==0){MessageBox.Show(form,GraphicsLabel("Select a metric.","Selecione uma métrica.","Selecciona una métrica."));return;}
                    try {
                        UpdateGpuProfile(root,GameInfo.GT7,d=>{
                            for(int i=0;i<HudKeys.Length;i++)d["t7_show_"+HudKeys[i]]=list.GetItemChecked(i);
                        });
                        form.Close();
                    } catch(Exception ex){MessageBox.Show(form,ex.Message);}
                };
                form.Controls.Add(list);form.Controls.Add(apply);form.ShowDialog(this);
            }
        }

        void BuildDisplaySettings(TableLayoutPanel page)
        {
            bool gts = target == GameKind.GTSport;
            AddScreenSettings(Section(page, "Screen mode"));
            // FEAT-RT-096: the camera is set in the game (the renderer's Camera Manager,
            // docs/user/CAMERA_MANAGER.md), not here, so the page says where.
            var cameraHint = Hint(gts
                ? "Press F4 while playing to open the camera menu: field of view, height and distance for each view, right-stick orbit for the chase view, and presets per car."
                : "Press F4 while playing to open the camera menu: field of view, height and distance for the cockpit, chase, bumper and bonnet views, and a field of view for every race camera.");
            cameraHint.Name = "CameraHint";
            Section(page, "Camera").Controls.Add(cameraHint);
            var hdr = Section(page, "HDR");
            var hdrOutput = AddOption(hdr, "HDR output", "GPU", "hdr_allowed", false);
            hdrOutput.Name = "HdrOutput";
            if (gts)
                hdr.Controls.Add(Hint("Turn on HDR in Windows and HDR Output in the game's Options > Video Output. Set peak brightness there."));
            else
                AddGt7HdrLevels(hdr, hdrOutput);

            var hardware = Section(page, "Hardware");
            AddVulkanDeviceSetting(hardware);
            if (gts) AddRendererSetting(hardware);
            AddMemorySetting(hardware);
            if (!gts) {
                AddVideoMemorySetting(hardware);
                BuildOpenXrSection(page);
            }
            var options = Section(page, "Display options");
            var counter=AddOption(options, gts?"Show an FPS counter":"Overlay T7", "General", "show_fps_counter", false);
            if(!gts) {
                // FEAT-RT-357. Preserve defaults and advanced overrides.
                counter.Name="T7Performance";
                options.Controls.Add(Hint(GraphicsLabel("Ctrl + F searches Display and Graphics.","Ctrl + F busca ajustes em Tela e Gráficos.","Ctrl + F busca ajustes en Pantalla y Gráficos.")));
                var hudMode=AddHudChoice(options,counter,"t7_hud",GraphicsLabel("Performance strip","Faixa de desempenho","Barra de rendimiento"),2,
                    new[]{GraphicsLabel("Minimal","Minimalista","Mínima"),GraphicsLabel("Standard","Intermediária","Intermedia"),GraphicsLabel("Full","Completa","Completa"),GraphicsLabel("Custom","Personalizada","Personalizada")});
                var fields=new Button{Name="T7Fields",Text=GraphicsLabel("Select metrics","Selecionar métricas","Seleccionar métricas"),Width=250,Height=34,FlatStyle=FlatStyle.Flat,ForeColor=Dark.Text,Enabled=counter.Checked && hudMode.SelectedIndex==3};
                fields.Click+=delegate {EditHudFields();};
                hudMode.SelectedIndexChanged+=delegate {fields.Enabled=counter.Checked && hudMode.SelectedIndex==3;};
                counter.CheckedChanged+=delegate {fields.Enabled=counter.Checked && hudMode.SelectedIndex==3;};
                options.Controls.Add(new SettingRow("Overlay T7 · Ctrl + F8",fields));
                AddHudChoice(options,counter,"t7_hud_race",GraphicsLabel("Visibility","Visibilidade","Visibilidad"),0,new[]{GraphicsLabel("Always","Sempre","Siempre"),GraphicsLabel("On track","Na pista","En pista")});
                AddHudChoice(options,counter,"t7_hud_scale",GraphicsLabel("Overlay size","Tamanho da faixa","Tamaño de la barra"),1,new[]{"85%","100%","115%","130%","150%"});
                AddHudChoice(options,counter,"t7_hud_opacity",GraphicsLabel("Overlay opacity","Opacidade da faixa","Opacidad de la barra"),4,
                    new[]{"35%","50%","70%","85%","100%"});
                AddHudChoice(options,counter,"t7_hud_position",GraphicsLabel("Position","Posição","Posición"),0,
                    new[]{GraphicsLabel("Top left","Superior esquerda","Arriba a la izquierda"),GraphicsLabel("Top center","Superior central","Arriba al centro"),GraphicsLabel("Top right","Superior direita","Arriba a la derecha")});
                options.Controls.Add(Hint(GraphicsLabel("CPU temperature in Full or Custom mode requires a CPU sensor exposed by LibreHardwareMonitor or OpenHardwareMonitor.",
                    "A temperatura da CPU na faixa completa ou personalizada requer um sensor exposto pelo LibreHardwareMonitor ou OpenHardwareMonitor.",
                    "La temperatura de CPU en modo completo o personalizado requiere un sensor de LibreHardwareMonitor u OpenHardwareMonitor.")));
                options.Controls.Add(Hint(GraphicsLabel("One row. OUT includes generated frames. CPU and GPU show game usage. PSO counts active pipeline builds.",
                    "Uma linha. OUT inclui quadros gerados. CPU e GPU mostram o uso do jogo. PSO indica compilações gráficas em andamento.",
                    "Una fila. OUT incluye fotogramas generados. CPU y GPU muestran el uso del juego. PSO indica compilaciones activas.")));
            }
            AddOption(options, "Show the splash screen while the game starts", "General", "show_splash", false);
            AddOption(options, "Show the game on Discord (Rich Presence)", "General", "discord_rpc_enabled", true);
            if (!gts) {
                AddLanguageSetting(options); // FEAT-RT-032
                options.Controls.Add(OpenRow(LocalText("Weight, torque and power","Peso, torque e potência"),
                    ()=>ShowSettings("Units",false),LocalText("Units","Unidades"))); // FEAT-RT-255
            }

            if (gts)
            {
                AddOption(options, "Fast flips (improves frame pacing)", "GPU", "fast_flips", false);
                AddOption(options, "Play the opening movie", "General", "opening_movie", true);
            }
        }

        Size? PickDimensions(string title, Size initial, bool render)
        {
            using (var dialog = new Form { Text = Translate(title), StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(255, 94), FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false }) {
                var w = new NumericUpDown { Left = 12, Top = 12, Width = 94, Minimum = 640, Maximum = 32767 };
                var h = new NumericUpDown { Left = 131, Top = 12, Width = 94, Minimum = 360, Maximum = 32767 };
                w.Value = Math.Max(w.Minimum, Math.Min(w.Maximum, initial.Width));
                h.Value = Math.Max(h.Minimum, Math.Min(h.Maximum, initial.Height));
                var ok = new Button { Text = "OK", Left = 62, Top = 51, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = Translate("Cancel"), Left = 149, Top = 51, DialogResult = DialogResult.Cancel };
                dialog.Controls.AddRange(new Control[] { w, new Label { Left = 111, Top = 14, Width = 16, Text = "×" }, h, ok, cancel });
                dialog.AcceptButton = ok; dialog.CancelButton = cancel;
                while (dialog.ShowDialog(this) == DialogResult.OK) {
                    var size = new Size((int)w.Value, (int)h.Value);
                    if (!render || RenderResolution.NativeSize(RenderResolution.ModeKey(size), size).HasValue)
                        return size;
                    MessageBox.Show(dialog, Translate("Choose a 16:9 size up to 3840 × 2160, or an ultrawide size under 6:1 with a width divisible by 16. Ultrawide limits are 7680 pixels wide, 2160 high and 8,294,400 pixels total."), dialog.Text);
                }
                return null;
            }
        }

        void AddScreenSettings(TableLayoutPanel panel)
        {
            int desktopWidth, desktopHeight, desktopHz;
            var modes = DisplayModes(out desktopWidth, out desktopHeight, out desktopHz);

            var screenRow = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 2, 0, 2), WrapContents = false };
            var screen = new DarkComboBox { Name = "DisplayMode", DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, FlatStyle = FlatStyle.Flat };
            screen.Items.AddRange(new object[] { "Windowed", "Borderless fullscreen", "Exclusive fullscreen" });
            bool full = ReadSetting("GPU", "full_screen", false);
            bool exclusive = ReadStringSetting("GPU", "full_screen_mode", "Windowed") == "Fullscreen";
            screen.SelectedIndex = !full ? 0 : exclusive ? 2 : 1;
            screenRow.Controls.Add(new Label { Text = "Display mode", AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) });
            screenRow.Controls.Add(screen);
            panel.Controls.Add(screenRow);

            var resolutionRow = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 2, 0, 2), WrapContents = false };
            var resolution = new DarkComboBox { Name = "OutputResolution", DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, FlatStyle = FlatStyle.Flat };
            var keys = new List<long>();
            Size window = WindowSize(ReadIntSetting("GPU", "window_width", 0),
                ReadIntSetting("GPU", "window_height", 0), desktopWidth, desktopHeight);
            long wanted = ((long)window.Width << 32) | (uint)window.Height;
            Action<long> fillSizes = delegate(long selected) {
                if (screen.SelectedIndex == 1 && desktopWidth > 0 && desktopHeight > 0)
                    selected = ((long)desktopWidth << 32) | (uint)desktopHeight;
                keys.Clear();
                keys.AddRange(modes.Keys);
                if (screen.SelectedIndex == 0) {
                    foreach (var preset in RenderResolution.NativeModes.Skip(2)) {
                        Size? scene = RenderResolution.NativeSize(preset, window);
                        if (scene.HasValue) keys.Add(((long)scene.Value.Width << 32) | (uint)scene.Value.Height);
                    }
                    keys.Add(selected);
                } else if (!keys.Contains(selected) && screen.SelectedIndex == 2 && keys.Count > 0) {
                    long desktop = ((long)desktopWidth << 32) | (uint)desktopHeight;
                    selected = keys.Contains(desktop) ? desktop : keys[0];
                } else keys.Add(selected);
                keys = keys.Distinct().OrderByDescending(k => k).ToList();
                resolution.Items.Clear();
                foreach (long key in keys) resolution.Items.Add(ModeText(key));
                resolution.SelectedIndex = keys.IndexOf(selected);
            };
            fillSizes(wanted);
            resolutionRow.MinimumSize = new Size(260, 0);
            resolutionRow.Controls.Add(resolution);
            var customSize = new Button { Text = "Custom…", AutoSize = true, FlatStyle = FlatStyle.Flat };
            resolutionRow.Controls.Add(customSize);
            var displaySizeRow = new SettingRow("Window size", resolutionRow);
            panel.Controls.Add(displaySizeRow);
            customSize.Click += delegate {
                long key = keys[resolution.SelectedIndex];
                Size? picked = PickDimensions("Window size", new Size((int)(key >> 32), (int)(uint)key), false);
                if (!picked.HasValue) return;
                key = ((long)picked.Value.Width << 32) | (uint)picked.Value.Height;
                if (!keys.Contains(key)) { keys.Add(key); resolution.Items.Add(ModeText(key)); }
                resolution.SelectedIndex = keys.IndexOf(key);
            };
            var native = new DarkComboBox { Name = "SceneResolution", DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, FlatStyle = FlatStyle.Flat };
            // FIX-RT-052: the list holds 16:9 sizes; a wider or a taller scene comes from Screen shape,
            // and each line shows the size really rendered for that shape (see sceneLabel).
            Func<string, Size, bool> standardMode = (mode, at) => {
                if (mode == "game" || mode == RenderResolution.Auto) return true;
                Size? size = RenderResolution.NativeSize(mode, at);
                return size.HasValue && size.Value.Width * 9 == size.Value.Height * 16;
            };
            var nativeModes = RenderResolution.NativeModes.Where(mode => standardMode(mode, new Size(1920, 1080))).ToList();
            bool gts = target == GameKind.GTSport;
            var gpu = ReadGpuSettings(root, info);
            Func<Size> selectedOutput = delegate {
                long key = keys[resolution.SelectedIndex];
                return new Size((int)(key >> 32), (int)(uint)key);
            };
            var initialOutput = selectedOutput();
            string savedMode = RenderResolution.SavedMode(gts, k => gpu.ContainsKey(k) ? gpu[k] : null, initialOutput);
            var savedSize = RenderResolution.NativeSize(savedMode, initialOutput);
            bool legacyWide = savedSize.HasValue && RenderResolution.SupportsWideScene(savedSize.Value) &&
                              (!gpu.ContainsKey("native_resolution") || !Equals(gpu["native_resolution"], savedMode));
            foreach (long key in modes.Keys) {
                var size = new Size((int)(key >> 32), (int)(uint)key);
                string mode = RenderResolution.ModeKey(size);
                if (!nativeModes.Contains(mode) && standardMode(mode, size))
                    nativeModes.Add(mode);
            }
            if (!nativeModes.Contains(savedMode) && RenderResolution.NativeSize(savedMode, initialOutput).HasValue)
                nativeModes.Add(savedMode);
            // Every size the list can show; nativeModes holds the lines shown now (see relabelScenes).
            var allModes = nativeModes.ToList();
            Func<string> autoLabel = () => screen.SelectedIndex == 0 ? "Auto (fit to window size)" : "Auto (fit to display resolution)";
            foreach (string option in nativeModes)
                native.Items.Add(option == "game" ? "Game default" : option == RenderResolution.Auto ? autoLabel() : option.Replace("x", " x "));
            native.SelectedIndex = Math.Max(0, nativeModes.IndexOf(savedMode));
            var customRender = new Button { Name = "CustomRenderResolution", Text = "Custom…", AutoSize = true, FlatStyle = FlatStyle.Flat };
            var renderRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            renderRow.Controls.Add(native);
            renderRow.Controls.Add(customRender);
            panel.Controls.Add(new SettingRow("Render resolution", renderRow));
            if(!gts) graphicsNative=native;
            var effective = Hint("");
            effective.Name = "ScenePreview";
            panel.Controls.Add(effective);
            bool dlssLayoutInstalled = RendererReads("RYGT_DLSS_OUTPUT_SIZE");
            bool dlssCapable=gts || (CanUseDlss(PreviewAdapter(root)) &&
                File.Exists(Path.Combine(root,"dlss","nvngx_dlss.dll")) &&
                App0Layout.FileContains(DistributionTools.DlssPlugin(Path.Combine(root,"dlss")),"RygtDlss_EvaluateTemporal\0"));
            bool fsrLayoutInstalled = !gts && dlssLayoutInstalled && RendererReads("RYGT_FSR_GUEST_OUTPUT") &&
                                      File.Exists(Path.Combine(root, "amd_fidelityfx_vk.dll")); // FEAT-RT-041
            // FEAT-RT-042: the screen's shape (GPU.screen_aspect). FIX-RT-049: a shape saved by a
            // launcher before 0.3.20 is shown and kept. FIX-RT-050: the same two rows and the same
            // rule for both games (RenderResolution.Plan): a wider shape is rendered at that shape
            // (Native) or stretched from the 16:9 picture (the old method, GPU.screen_stretch).
            var shapes = new[] { "16:9", "auto", "16:10", "4:3", "21:9", "32:9" }.ToList();
            var shape = new DarkComboBox { Name = "ScreenShape", DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, FlatStyle = FlatStyle.Flat };
            shape.Items.Add("16:9 (game default)");
            shape.Items.Add("Match the window or display");
            foreach (string named in shapes.Skip(2)) shape.Items.Add(named);
            Func<string, object> savedGpu = k => gpu.ContainsKey(k) ? gpu[k] : null;
            string savedShape = RenderResolution.SavedShape(savedGpu, savedMode);
            if (!shapes.Contains(savedShape)) { shapes.Add(savedShape); shape.Items.Add("Custom (" + savedShape + ")"); }
            shape.SelectedIndex = shapes.IndexOf(savedShape);
            panel.Controls.Add(new SettingRow("Screen shape", shape));
            // FEAT-GT7-263: the 21:9 profile now presents GT7's menus as well as races.
            panel.Controls.Add(Hint(gts
                ? "The race view fills a screen of this shape: wider shows more to the sides, taller more above and below. Menus stay 16:9. Auto or an ultrawide Render resolution sets the shape by itself."
                : "Matching ultrawide screens use base PS4 mode. Temporal ultrawide requires SDR and frame generation off."));
            var widePicture = new DarkComboBox { Name = "WidePicture", DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, FlatStyle = FlatStyle.Flat };
            widePicture.Items.Add("Native (at the screen's shape)");
            widePicture.Items.Add("Stretched (old method, lighter)");
            widePicture.SelectedIndex = RenderResolution.SavedStretch(savedGpu, savedMode) ? 1 : 0;
            panel.Controls.Add(new SettingRow("Shape rendering", widePicture));
            panel.Controls.Add(Hint("Native renders the race at the screen's shape: wider at the Render resolution's height, taller at its width. Sharp, more pixels to draw. Stretched fits the game's 16:9 picture to the screen: fewer pixels to draw, less sharp the further the screen is from 16:9."));
            bool loading = true;
            var rendererKnown = new Dictionary<string, bool>();
            Func<string, bool> rendererHas = delegate(string name) {
                bool known;
                if (!rendererKnown.TryGetValue(name, out known)) rendererKnown[name] = known = RendererReads(root, name);
                return known;
            };
            // The page's choices as Play would read them (upscaling, the renderer and Pro mode are
            // set on other cards and read as they are saved now).
            Func<string, Dictionary<string, object>, RenderResolution.ScenePlan> planWith = delegate(string mode, Dictionary<string, object> saved) {
                return RenderResolution.Plan(gts, null, mode, SavedProMode() == "1080p" ? "1080p" : "off", selectedOutput(),
                                             ShownUpscaling(root, target, k => saved.ContainsKey(k) ? saved[k] : null), rendererHas);
            };
            Func<string, RenderResolution.ScenePlan> pagePlan = mode => planWith(mode, ReadGpuSettings(root, info));
            // FIX-RT-052: what a line of the Render resolution list says. With a Native shape the scene
            // is not the 16:9 size the line stands for (1920 x 1200 on a 16:10 screen for the game's
            // own 1920 x 1080): the line shows the size really rendered, and nothing else. "Game
            // default" is the game's own 1920 x 1080 scene only: a scene of another size is never
            // called a default. A size of another shape (older profile, Custom) is fixed.
            Func<string, Dictionary<string, object>, string> sceneLabel = delegate(string mode, Dictionary<string, object> saved) {
                if (mode == RenderResolution.Auto) return autoLabel();
                if (mode != "game" && !standardMode(mode, selectedOutput())) return mode.Replace("x", " x ") + " (fixed shape)";
                var plan = planWith(mode, saved);
                bool shaped = plan.FromShape && plan.Scene.HasValue;
                if (shaped) return plan.Scene.Value.Width + " x " + plan.Scene.Value.Height;
                return mode == "game" ? "Game default" : mode.Replace("x", " x ");
            };
            Action relabelScenes = delegate {
                var saved = ReadGpuSettings(root, info);
                bool was = loading;
                loading = true;
                string current = native.SelectedIndex >= 0 ? nativeModes[native.SelectedIndex] : null;
                // Two lines that render the same scene (the game's size and 1920 x 1080 at a Native
                // shape) are shown once: the chosen one, else the first.
                var shownModes = new List<string>();
                var shownLabels = new List<string>();
                foreach (string mode in allModes) {
                    string label = sceneLabel(mode, saved);
                    int at = shownLabels.IndexOf(label);
                    if (at < 0) { shownModes.Add(mode); shownLabels.Add(label); }
                    else if (mode == current) shownModes[at] = mode;
                }
                if (!shownModes.SequenceEqual(nativeModes) || !shownLabels.SequenceEqual(native.Items.Cast<string>())) {
                    nativeModes.Clear();
                    nativeModes.AddRange(shownModes);
                    native.Items.Clear();
                    foreach (string label in shownLabels) native.Items.Add(label);
                    native.SelectedIndex = Math.Max(0, nativeModes.IndexOf(current));
                }
                loading = was;
            };
            Action showScene = delegate {
                if (resolution.SelectedIndex < 0 || native.SelectedIndex < 0) return;
                var output = selectedOutput();
                relabelScenes();
                bool nativeUltrawide = RenderResolution.PanelScene(gts, shapes[shape.SelectedIndex], output,
                    nativeModes[native.SelectedIndex], widePicture.SelectedIndex == 1, rendererHas);
                bool checker = UsesCheckerboard(SavedProMode(), ReadSetting("GPU", "ps4_pro_checkerboard", false));
                native.Enabled = customRender.Enabled = widePicture.Enabled = !checker;
                // On a Pro 4K TV the game sets the scene: GT7 keeps its shape there, GT Sport stays 16:9.
                shape.Enabled = !gts || !checker;
                string place = screen.SelectedIndex == 0 ? "window" : "display";
                string displayed = Translate(screen.SelectedIndex == 0 ? "Window" : "Display") + " " + output.Width + " × " + output.Height + ".";
                if (nativeUltrawide) {
                    effective.ForeColor = Dark.DimText;
                    var wideSaved=ReadGpuSettings(root,info);
                    Func<string,object> getWide=k=>wideSaved.ContainsKey(k)?wideSaved[k]:null;
                    bool fsrOn=Equals(getWide("fsr_enabled"),true);
                    bool wantDlss=!fsrOn && Equals(getWide("dlss_enabled"),true);
                    int choice=ReadIntSetting("GPU","t7_wide",0);
                    bool wantFsr=fsrOn && !Equals(getWide("fsr3_enabled"),false) && UseWideTemporal(choice,RenderResolution.SavedDlssMode(false,getWide));
                    bool available=dlssLayoutInstalled && ((wantDlss && dlssCapable) || (wantFsr && fsrLayoutInstalled)) &&
                        !Equals(getWide("hdr_allowed"),true) && !Equals(getWide("native_renderer"),false) &&
                        !Equals(getWide("framegen_enabled"),true) && !Equals(getWide("dlssg_enabled"),true) &&
                        Environment.GetEnvironmentVariable("RYGT_DLSS_GUEST_OUTPUT")!="0";
                    string wideMode=RenderResolution.SavedDlssMode(false,getWide);
                    if(wantFsr) {
                        int fps=choice==3?PreviousRaceFps(root):0;
                        int profile=ReadIntSetting("GPU","t7_profile",0);
                        int tier=profile;
                        if(choice==3 && profile==0) {
                            var device=PreviewAdapter(root);
                            tier=PreviewTier(device==null?0:(int)(device.LocalBytes>>30),Environment.ProcessorCount,(long)output.Width*output.Height,fps);
                        }
                        wideMode=WideQuality(choice,wideMode,fps,tier);
                    }
                    if(wideMode=="native" && Environment.GetEnvironmentVariable("RYGT_NATIVE_DLAA")=="0")available=false;
                    var scene=available?RenderResolution.DlssScene(output,RenderResolution.ResolveDlssMode(wideMode,output)):output;
                    string label=available?(wantDlss?(wideMode=="native"?"DLAA":"DLSS"):"FSR 3.1"):Translate("Native");
                    effective.Text=label+" · "+Translate("Scene")+" "+ResolutionText(scene)+"  "+Dark.Arrow+"  "+displayed;
                    if(!available && (wantFsr||wantDlss))effective.Text+=LocalText(" Temporal unavailable."," Temporal indisponível.");
                    return;
                }
                if (checker) {
                    effective.ForeColor = Dark.AccentText;
                    effective.Text = CheckerboardWarning + " " + Native4kGuide + " " + displayed;
                    return;
                }
                // FEAT-RT-041: the temporal DLSS or FSR 3.1 layout, as Play decides it: the plan sizes its
                // output at the chosen shape without refusing the upscaler, and the scene is below it.
                bool previewDlss = ReadSetting("GPU", "dlss_enabled", false) && !ReadSetting("GPU", "fsr_enabled", false);
                bool previewFsr = fsrLayoutInstalled && !previewDlss && ReadSetting("GPU", "fsr_enabled", false) &&
                                  ReadSetting("GPU", "fsr3_enabled", true);
                string chosenMode = nativeModes[native.SelectedIndex];
                bool layoutPreview = dlssLayoutInstalled && (!previewDlss || dlssCapable) && (SavedProMode() == "off" || (!gts && (SavedProMode() == "1080p" || (SavedProMode()=="custom" && !checker)))) &&
                    (previewDlss || previewFsr) && ReadSetting("GPU", "native_renderer", true) &&
                    !ReadSetting("GPU", "hdr_allowed", false) &&
                    Environment.GetEnvironmentVariable("RYGT_DLSS_GUEST_OUTPUT") != "0";
                var current = ReadGpuSettings(root, info);
                if (layoutPreview) {
                    current = new Dictionary<string, object>(current);
                    current["dlss_enabled"] = current["fsr_enabled"] = false;
                }
                // FIX-RT-048: what Play would refuse is announced here.
                var plan = planWith(chosenMode, current);
                effective.ForeColor = plan.Refusal != null ? Dark.AccentText : Dark.DimText;
                if (plan.Refusal != null) {
                    effective.Text = plan.Refusal + " " + displayed;
                    return;
                }
                if (layoutPreview && (plan.Scene.HasValue || chosenMode == "game")) {
                    var saved = ReadGpuSettings(root, info);
                    string preset = RenderResolution.SavedDlssMode(gts, k => saved.ContainsKey(k) ? saved[k] : null);
                    var dlssOutput = plan.Scene ?? RenderResolution.NativeSize(RenderResolution.Auto, output).Value;
                    var input = RenderResolution.DlssScene(dlssOutput, RenderResolution.ResolveDlssMode(preset, dlssOutput));
                    effective.Text = Translate("Scene") + " " + input.Width + " × " + input.Height + "  " + Dark.Arrow + "  " +
                        (previewFsr ? (preset == "native" ? "FSR 3.1 Native AA " : "FSR 3.1 ") :
                         preset == "native" ? "DLAA " : "DLSS ") + dlssOutput.Width + " × " + dlssOutput.Height +
                        "  " + Dark.Arrow + "  " + displayed;
                } else
                    effective.Text = (plan.Scene.HasValue ? Translate("Rendered at") + " " + plan.Scene.Value.Width + " × " + plan.Scene.Value.Height
                                                          : Translate("Game default render resolution")) + "  " + Dark.Arrow + "  " + displayed;
                if (plan.Kind == "stretched")
                    effective.Text += " Old method: the game's 16:9 picture is stretched over the " + place +
                                      (gts ? ", menus kept 16:9 and the race HUD unstretched" : "") +
                                      ": fewer pixels to draw, less sharp the wider the " + place + ".";
                if (plan.NativeMissing && plan.Kind.StartsWith("taller"))
                    effective.Text += " This renderer has no native scene taller than 16:9, so Native does not apply here.";
                if (plan.Kind == "taller")
                    effective.Text += " The race view fits the taller " + place + " from the 16:9 picture; menus stay 16:9.";
                else if (plan.Kind == "taller-ui")
                    effective.Text += " The race view fits the taller " + place +
                                      "; GT Sport's menus and HUD are stretched with the picture (about " +
                                      Math.Round((16.0 / 9 * output.Height / output.Width - 1) * 100) + "% taller).";
                else if (RenderResolution.IsWideOutput(output) && !plan.Wide)
                    effective.Text += " The 16:9 image is centered.";
            };
            refreshSceneChoice = showScene;
            Action saveScene = delegate {
                string mode = nativeModes[native.SelectedIndex];
                WriteSetting("GPU", "screen_aspect", shapes[shape.SelectedIndex]);
                WriteSetting("GPU", "screen_stretch", widePicture.SelectedIndex == 1);
                // The profile holds what the renderer reads by itself: GT Sport's wide scene, its
                // height and whether it is allocated wide. The launch writes them again if they differ.
                var plan = pagePlan(mode);
                SaveRenderMode(root, info, mode, plan.Wide || plan.Tall ? plan.Scene : RenderResolution.NativeSize(mode, selectedOutput()));
                if (gts && plan.SportPicture && plan.Kind == "stretched") WriteSetting("GPU", "wide_scene_alloc", false);
                legacyWide = false;
                if (gts && (plan.Wide || plan.Tall)) {
                    if (uiHiresBox != null) uiHiresBox.Checked = true;
                    if (rendererCombo != null) rendererCombo.SelectedIndex = 1;
                }
            };
            EventHandler shapeChanged = delegate {
                if (loading || shape.SelectedIndex < 0 || widePicture.SelectedIndex < 0) return;
                try { saveScene(); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
                showScene();
            };
            shape.SelectedIndexChanged += shapeChanged;
            widePicture.SelectedIndexChanged += shapeChanged;
            native.SelectedIndexChanged += delegate {
                if (loading || native.SelectedIndex < 0) return;
                try { saveScene(); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
                showScene();
            };
            customRender.Click += delegate {
                var output = selectedOutput();
                var picked = PickDimensions("Render resolution", RenderResolution.NativeSize(nativeModes[native.SelectedIndex], output) ?? output, true);
                if (!picked.HasValue) return;
                string mode = RenderResolution.ModeKey(picked.Value);
                if (!allModes.Contains(mode)) allModes.Add(mode);
                if (!nativeModes.Contains(mode)) { nativeModes.Add(mode); native.Items.Add(mode.Replace("x", " x ")); }
                native.SelectedIndex = nativeModes.IndexOf(mode);
            };

            var refreshRow = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 2, 0, 2), WrapContents = false };
            var refresh = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, FlatStyle = FlatStyle.Flat };
            refreshRow.Controls.Add(new Label { Text = "Refresh rate", AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) });
            refreshRow.Controls.Add(refresh);
            panel.Controls.Add(refreshRow);

            Action<int> fillRates = delegate (int wantedHz)
            {
                refresh.Items.Clear();
                refresh.Items.Add(desktopHz > 0 ? string.Format("{0} ({1} Hz)", Translate("Desktop"), desktopHz) : Translate("Desktop"));
                SortedSet<int> rates;
                if (modes.TryGetValue(keys[resolution.SelectedIndex], out rates))
                {
                    foreach (int hz in rates) refresh.Items.Add(hz + " Hz");
                }
                int index = refresh.Items.IndexOf(wantedHz + " Hz");
                refresh.SelectedIndex = wantedHz > 0 && index > 0 ? index : 0;
            };
            Action save = delegate
            {
                if (loading) return;
                try
                {
                    if (legacyWide || nativeModes[native.SelectedIndex] == RenderResolution.Auto) saveScene();
                    WriteSetting("GPU", "full_screen", screen.SelectedIndex != 0);
                    WriteSetting("GPU", "full_screen_mode", screen.SelectedIndex == 2 ? "Fullscreen" : "Borderless");
                    if (screen.SelectedIndex != 1) {
                        wanted = keys[resolution.SelectedIndex];
                        WriteSetting("GPU", "window_width", (int)(wanted >> 32));
                        WriteSetting("GPU", "window_height", (int)(uint)wanted);
                    }
                    WriteSetting("GPU", "fullscreen_refresh_rate",
                                 refresh.SelectedIndex > 0 ? int.Parse(((string)refresh.SelectedItem).Replace(" Hz", "")) : 0);
                }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            Action enable = delegate
            {
                // Borderless fullscreen always uses the desktop's mode.
                displaySizeRow.Caption = Translate(screen.SelectedIndex == 0 ? "Window size" : "Display resolution");
                resolution.Enabled = screen.SelectedIndex != 1;
                refresh.Enabled = screen.SelectedIndex == 2;
                customSize.Enabled = screen.SelectedIndex == 0;
                showScene();
            };
            fillRates(ReadIntSetting("GPU", "fullscreen_refresh_rate", 0));
            enable();
            screen.SelectedIndexChanged += delegate {
                loading = true;
                fillSizes(wanted);
                fillRates(0);
                native.Items[nativeModes.IndexOf(RenderResolution.Auto)] = autoLabel();
                loading = false;
                enable();
                save();
            };
            resolution.SelectedIndexChanged += delegate
            {
                if (loading) return;
                showScene();
                loading = true;
                int hz = refresh.SelectedIndex > 0 ? int.Parse(((string)refresh.SelectedItem).Replace(" Hz", "")) : 0;
                fillRates(hz);
                loading = false;
                save();
            };
            refresh.SelectedIndexChanged += delegate { save(); };
            loading = false;
        }

        // System memory (GPU.system_ram_gb): how much the game may use for things it can do
        // without. Picked from installed RAM the first time; the 16 GB profile keeps fewer freed GPU
        // images for reuse. GT Sport: both profiles retain the shader store, startup precompilation and
        // persistent pipeline cache. GT7: with 16 GB the driver's pipeline cache file (it grows past
        // 1 GB and is loaded whole, then copied again when saved) is off. Tokyo rain race, committed
        // memory: 32 GB setting ~11 GB average / 13.5 GB peak, 16 GB setting ~8.6 / 9.0 GB.
        void AddMemorySetting(TableLayoutPanel panel)
        {
            bool gts = target == GameKind.GTSport;
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 2), WrapContents = false };
            var label = new Label { Text = "System memory (RAM)", AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) };
            var ram = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, FlatStyle = FlatStyle.Flat };
            ram.Items.AddRange(new object[] { "16 GB (minimum)", "32 GB+ (recommended)" });
            int stored = ReadIntSetting("GPU", "system_ram_gb", 0);
            int gb = stored > 0 ? stored : InstalledRamGb();
            ram.SelectedIndex = gb >= 24 ? 1 : 0;
            Action apply = delegate
            {
                bool large = ram.SelectedIndex == 1;
                WriteSetting("GPU", "system_ram_gb", large ? 32 : 16);
                WriteSetting("Vulkan", "pipeline_cache_enabled", gts || large);
                WriteSetting("GPU", "image_recycle_mb", large ? 512 : 128);
            };
            if (stored == 0 || (gts && !ReadSetting("Vulkan", "pipeline_cache_enabled", true)))
            {
                try { apply(); } catch { }
            }
            ram.SelectedIndexChanged += delegate
            {
                try { apply(); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            row.Controls.Add(label);
            row.Controls.Add(ram);
            panel.Controls.Add(row);
        }

        /// "--game gts|gt7" anywhere in the arguments: that game (taken out of the arguments), or null.
        static GameKind? TakeGameArgument(ref string[] args)
        {
            var list = args.ToList();
            int at = list.IndexOf("--game");
            if (at < 0 || at + 1 >= list.Count) return null;
            var game = GameInfo.Parse(list[at + 1]);
            list.RemoveRange(at, 2);
            args = list.ToArray();
            return game;
        }

        // FIX-RT-320: use a stable shell identity across portable builds and updates.
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

        sealed class StartupLogo : Form
        {
            readonly Image logo;
            readonly Stopwatch clock = new Stopwatch();
            readonly System.Windows.Forms.Timer frames = new System.Windows.Forms.Timer { Interval = 16 };
            const int Duration = 1550;

            public StartupLogo(Image image)
            {
                logo = image;
                Text = LauncherVersion.Product;
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.CenterScreen;
                ShowInTaskbar = false;
                AutoScaleMode = AutoScaleMode.None;
                var area = Screen.FromPoint(Cursor.Position).WorkingArea;
                int width = Math.Min(620, Math.Min(area.Width * 3 / 4, area.Height * 3 / 2));
                ClientSize = new Size(width, width * 7 / 16);
                frames.Tick += delegate {
                    if (clock.ElapsedMilliseconds >= Duration || !PresentLogo()) Close();
                };
                Shown += delegate { clock.Start(); frames.Start(); };
                MouseDown += delegate { Close(); };
                KeyDown += delegate(object sender, KeyEventArgs e) {
                    if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) {
                        e.SuppressKeyPress = true;
                        Close();
                    }
                };
            }

            internal static float Alpha(long ms)
            {
                float t = Math.Max(0f, Math.Min(1f, Math.Min(ms / 475f, (Duration - ms) / 425f)));
                return t * t * (3f - 2f * t);
            }

            [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack=1)]
            struct Blend { public byte Op, Flags, Alpha, Format; }

            [System.Runtime.InteropServices.DllImport("user32.dll",SetLastError=true)]
            static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dst,ref Point origin,ref Size size,
                IntPtr source,ref Point offset,uint key,ref Blend blend,uint flags);
            [System.Runtime.InteropServices.DllImport("gdi32.dll")]
            static extern IntPtr CreateCompatibleDC(IntPtr device);
            [System.Runtime.InteropServices.DllImport("gdi32.dll")]
            static extern IntPtr SelectObject(IntPtr dc,IntPtr image);
            [System.Runtime.InteropServices.DllImport("gdi32.dll")]
            static extern bool DeleteObject(IntPtr value);
            [System.Runtime.InteropServices.DllImport("gdi32.dll")]
            static extern bool DeleteDC(IntPtr dc);
            IntPtr source, bitmap, previous;

            protected override CreateParams CreateParams {
                get { var p=base.CreateParams; p.ExStyle|=0x80000; return p; }
            }

            internal static Bitmap Surface(Image image,Size size)
            {
                var surface=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using(var g=Graphics.FromImage(surface)){
                    g.Clear(Color.Transparent);
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    float scale=Math.Min(size.Width*.72f/image.Width,size.Height*.67f/image.Height);
                    int w=Math.Max(1,(int)(image.Width*scale)),h=Math.Max(1,(int)(image.Height*scale));
                    g.DrawImage(image,new Rectangle((size.Width-w)/2,(size.Height-h)/2,w,h));
                }
                return surface;
            }

            bool PresentLogo()
            {
                if(source==IntPtr.Zero){
                    source=CreateCompatibleDC(IntPtr.Zero);
                    if(source==IntPtr.Zero)return false;
                    using(var frame=Surface(logo,ClientSize))bitmap=frame.GetHbitmap(Color.FromArgb(0));
                    previous=SelectObject(source,bitmap);
                    if(previous==IntPtr.Zero || previous==new IntPtr(-1))return false;
                }
                var pos=Location;
                var size=ClientSize;
                var offset=Point.Empty;
                var blend=new Blend {Alpha=(byte)Math.Round(255*Alpha(clock.ElapsedMilliseconds)),Format=1};
                return UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,source,ref offset,0,ref blend,2);
            }

            protected override void Dispose(bool disposing)
            {
                if(disposing){
                    frames.Dispose();
                    if(source!=IntPtr.Zero){
                        if(previous!=IntPtr.Zero && previous!=new IntPtr(-1))SelectObject(source,previous);
                        DeleteDC(source);
                        source=IntPtr.Zero;
                    }
                    if(bitmap!=IntPtr.Zero){DeleteObject(bitmap);bitmap=IntPtr.Zero;}
                }
                base.Dispose(disposing);
            }
        }

        static void ShowStartupLogo()
        {
            using (var logo = EmbeddedPicture("turismo7-logo.png")) {
                if (logo == null) return;
                using (var splash = new StartupLogo(logo)) splash.ShowDialog();
            }
        }

        static int RunLauncher(string[] args)
        {
            try { SetCurrentProcessExplicitAppUserModelID("Turismo7.Project.Launcher"); }
            catch (EntryPointNotFoundException) { }
            catch (DllNotFoundException) { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Portable: the tools' work folders (and anything else asking for a temporary folder) go
            // into the installation folder instead of AppData\Local\Temp; the tools delete theirs when done.
            try
            {
                string temp = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "temp");
                Directory.CreateDirectory(temp);
                Environment.SetEnvironmentVariable("TMP", temp);
                Environment.SetEnvironmentVariable("TEMP", temp);
            }
            catch { }
            if (args.Length == 2 && args[0] == "--allow-firewall")
            {
                // GT7: started elevated by the Online page's firewall button.
                try { return OnlinePlay.AddFirewallRules(args[1]); }
                catch { return 1; }
            }
            // An explicit --game still selects the target for launch, setup and snapshots.
            var forced = TakeGameArgument(ref args);
            if (args.Contains("--recomp-setup")) return RecompSetup(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'), args); // FEAT-RT-079
            if (args.Contains("--setup")) return new LoaderForm(forced, null).SetupWithoutWindow();
            if (args.Length == 2 && args[0] == "--prepare")
            {
                // Gives an already converted GTSport.exe the ryGT icon (GT7.exe its game's icon) and the Windows subsystem.
                try
                {
                    string exe = Path.GetFullPath(args[1]);
                    if (GameInfo.GT7.IsExeName(Path.GetFileName(exe))) GameExe.PrepareGt7(exe); // FEAT-RT-082: either name
                    else GameExe.Prepare(exe);
                    return 0;
                }
                catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
            }
            if ((args.Length == 2 || args.Length == 3) && args[0] == "--snapshot")
            {
                // Renders the window's contents to a PNG (for checking the layout); a third argument
                // picks the view: home, settings or controls, or a settings page (game, display,
                // graphics, shaders, advanced, about; GT7 also account and online), or GT7's Controls
                // page's keyboard or wheel tab.
                using (var form = new LoaderForm(forced, null))
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-4000, -4000);
                    form.ShowInTaskbar = false;
                    form.Show();
                    if (args.Length == 3)
                    {
                        int known = Array.IndexOf(new[] { "home", "settings", "controls" }, args[2]);
                        int tab = Array.IndexOf(new[] { "keyboard", "wheel" }, args[2]);
                        if (known >= 0) form.ShowPage(known);
                        else if (tab >= 0) { form.ShowPage(2); form.ShowControlsTab(tab + 1); }
                        else form.ShowSettings(char.ToUpperInvariant(args[2][0]) + args[2].Substring(1), false);
                    }
                    Application.DoEvents();
                    // The client area only: each part of the window drawn where it sits.
                    using (var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                    {
                        using (var g = Graphics.FromImage(image)) g.Clear(Dark.Back);
                        for (int i = form.Controls.Count - 1; i >= 0; --i)
                        {
                            var part = form.Controls[i];
                            if (part.Visible) part.DrawToBitmap(image, part.Bounds);
                        }
                        image.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    form.Close();
                }
                return 0;
            }
            if (args.Length == 2 && args[0] == "--snapshot-previews")
            {
                // The controller preview's layouts side by side as a PNG, some controls pressed.
                var kinds = new[] { PadKind.DualShock4, PadKind.DualSense, PadKind.Xbox, PadKind.Generic };
                using (var image = new Bitmap(420 * kinds.Length, 290))
                {
                    for (int i = 0; i < kinds.Length; ++i)
                    {
                        using (var preview = new ControllerPreview
                        {
                            Kind = kinds[i], Connected = i != 3, Caption = kinds[i].ToString(), Size = new Size(420, 290),
                            Cross = true, R1 = true, PadLeft = true, LX = -0.8f, RY = 0.6f, L2 = 0.5f, R2 = 1f
                        })
                        using (var tile = new Bitmap(420, 290))
                        {
                            preview.DrawToBitmap(tile, new Rectangle(0, 0, 420, 290));
                            using (var g = Graphics.FromImage(image)) g.DrawImage(tile, 420 * i, 0);
                        }
                    }
                    image.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                }
                return 0;
            }
            if (args.Length == 2 && (args[0] == "--snapshot-ports" || args[0] == "--snapshot-bindings" || args[0] == "--snapshot-wheel" ||
                                     args[0] == "--snapshot-obsolete"))
            {
                // The Controller ports, Button bindings, Steering wheel or obsolete settings window as a PNG
                // (nothing is saved).
                string root = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                using (Form form = args[0] == "--snapshot-ports"
                           ? (Form)new PortsForm("", null, (ports, names) => { })
                           : args[0] == "--snapshot-wheel"
                               ? (Form)new WheelForm(root, GameInfo.GTSport)
                               : args[0] == "--snapshot-obsolete"
                                   ? (Form)new ObsoleteSettingsDialog(ObsoleteSettings.Find(new Dictionary<string, object>
                                         { { "GPU", new Dictionary<string, object> { { "quality_preset", 2 } } } }))
                                   : new ControlsForm(root, 1, player => { }))
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-4000, -4000);
                    form.ShowInTaskbar = false;
                    form.Show();
                    Application.DoEvents();
                    // The wheel window shows live state from its probe; give it a moment to arrive.
                    var settle = DateTime.Now.AddMilliseconds(args[0] == "--snapshot-wheel" ? 2000 : 200);
                    while (DateTime.Now < settle) { Application.DoEvents(); Thread.Sleep(20); }
                    using (var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                    {
                        using (var g = Graphics.FromImage(image)) g.Clear(Dark.Back);
                        for (int i = form.Controls.Count - 1; i >= 0; --i)
                        {
                            var part = form.Controls[i];
                            if (part.Visible) part.DrawToBitmap(image, part.Bounds);
                        }
                        image.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    form.Close();
                }
                return 0;
            }
            autoPlay = args.Contains("--play"); // FEAT-RT-078
            if (!autoPlay && Environment.UserInteractive) ShowStartupLogo();
            var launcher = new LoaderForm(forced, null, false); // FIX-RT-076: --game opens that game
            mainForm = launcher; // FIX-RT-074: GameEnded closes it, hidden or not
            launcher.Shown += delegate { launcher.AnnounceRig(); }; // FIX-GT7-851
            Application.Run(launcher);
            return sessionExitCode; // FIX-RT-074: 0 unless RecompLauncher's game session ended otherwise
        }

        /// FEAT-RT-079: every line Set up logs, while --recomp-setup runs.
        static Action<string> logEcho;

        /// FEAT-RT-079: RecompLauncher's setup step (recomplauncher.json's prepare, RyGT #181), no window:
        /// RyGTLauncher.exe --recomp-setup --gts-game=<folder> --gts-update=<folder> --gt7-game=<folder>
        /// --gt7-update=<folder> --modules=<folder> --fonts=<folder>, each one only when the player picked it. For every
        /// game given a folder, the folders go into its <serial>.RyGT.ini (as the Game page saves them) and Set up runs as
        /// with --setup. It prints RecompLauncher's "progress <0..1> <text>" lines and Set up's log, the reason last on a
        /// failure, and exits with 0 when every game is set up.
        internal static int RecompSetup(string root, string[] args)
        {
            Func<string, string> arg = delegate (string name)
            {
                string prefix = "--" + name + "=";
                string found = args.FirstOrDefault(a => a.StartsWith(prefix, StringComparison.Ordinal));
                return found == null ? null : found.Substring(prefix.Length).Trim().Trim('"');
            };
            var games = new[] { GameInfo.GTSport, GameInfo.GT7 }.Where(g => !string.IsNullOrEmpty(arg(g.Key + "-game"))).ToList();
            if (games.Count == 0)
            {
                Console.WriteLine("No game folder was given. Pick your game's folder, then press Set Up again.");
                return 3;
            }
            string modules = arg("modules"), fonts = arg("fonts");
            for (int i = 0; i < games.Count; ++i)
            {
                var game = games[i];
                var settings = new Settings(game.IniPath(root));
                settings.Game = arg(game.Key + "-game");
                settings.Update = arg(game.Key + "-update") ?? "";
                if (modules != null) settings.Modules = modules;
                if (fonts != null) settings.Fonts = fonts;
                settings.Save();
                double from = (double)i / games.Count, span = 1.0 / games.Count;
                int steps = 0;
                string lastError = null;
                Console.WriteLine(Progress(from, "Setting up " + game.Short));
                logEcho = delegate (string line)
                {
                    if (line.StartsWith("== ", StringComparison.Ordinal))
                        Console.WriteLine(Progress(from + span * Math.Min(0.9, 0.1 * ++steps), game.Short + ": " + line.Substring(3)));
                    else
                    {
                        Console.WriteLine(line);
                        if (line.StartsWith("ERROR: ", StringComparison.Ordinal)) lastError = line.Substring(7);
                    }
                };
                int result;
                try { using (var form = new LoaderForm(game.Kind, null)) result = form.SetupWithoutWindow(); }
                finally { logEcho = null; }
                if (result != 0)
                {
                    Console.WriteLine(game.Short + " could not be set up" + (lastError != null ? ": " + lastError : ".") +
                                      " Its full log is logs\\" + game.TitleId + "\\setup.log.");
                    return 1;
                }
            }
            Console.WriteLine(Progress(1, games.Count == 1 ? games[0].Short + " is set up." : "Both games are set up."));
            return 0;
        }

        static string Progress(double fraction, string text)
        {
            return "progress " + fraction.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " " + text;
        }

        /// FIX-RT-074: the exit code the launcher returns, set when a game ends under RecompLauncher.
        internal static int sessionExitCode;
        static Form mainForm;
        /// FIX-RT-075: games started from this launcher that have not ended yet.
        static int runningGames;

        internal static void GameStarted()
        {
            Interlocked.Increment(ref runningGames);
            // FEAT-RT-078: started with --play, the launcher steps aside once its game runs.
            var main = mainForm;
            if (!autoPlay || main == null || !main.IsHandleCreated) return;
            try { main.BeginInvoke((MethodInvoker)delegate { if (main.Visible) main.WindowState = FormWindowState.Minimized; }); }
            catch (InvalidOperationException) { } // closed meanwhile
        }

        /// FEAT-RT-078: RyGTLauncher.exe --game gts|gt7 --play (RecompLauncher's Play, RyGT #181) starts the game without
        /// a click: the launcher presses Play itself, so the same checks, progress, messages and online play run as
        /// for a player's click. A game that isn't set up, or busy launcher, leaves the window as usual.
        internal static bool autoPlay;

        void AutoPlay()
        {
            if (play.Enabled)
            {
                AppendSetupLog(root, info.TitleId, "Started with --play: Play pressed for " + info.Short + ".");
                play.PerformClick();
            }
            else AppendSetupLog(root, info.TitleId, "Started with --play, but " + info.Short + " can't be played yet (" + status.Text + "); the launcher stays open.");
        }

        /// FIX-RT-075: under RecompLauncher, closing the launcher while a game it started runs only hides it: the
        /// launcher is what RecompLauncher watches, so it ends with the game (GameEnded), not before. Windows
        /// shutting down or the Task Manager still close it.
        internal static bool KeepRunningForGame(CloseReason reason)
        {
            return Updater.ManagedElsewhere && reason == CloseReason.UserClosing && Thread.VolatileRead(ref runningGames) > 0;
        }

        /// After a game's process ended (both games). Under RecompLauncher (RECOMPLAUNCHER=1, RyGT #181), which
        /// watches this launcher and not the game: the session's log at the top of logs (FIX-RT-073), then the
        /// launcher closes with the game's exit code, so a crash (an exception code such as 0xC0000005) shows
        /// RecompLauncher's crash report and a normal quit (0, as the game's window closing gives) returns to it.
        /// Started any other way, nothing: the launcher stays open.
        internal static void GameEnded(string root, GameInfo game, int exitCode)
        {
            if (Interlocked.Decrement(ref runningGames) < 0) Interlocked.Exchange(ref runningGames, 0); // FIX-RT-075
            if (!Updater.ManagedElsewhere) return;
            string ended = game.Short + " ended with exit code " + exitCode + " (0x" + exitCode.ToString("X8") + ").";
            AppendSetupLog(root, game.TitleId, ended + " The launcher closes with it for RecompLauncher; this session's logs are in logs\\" +
                                               LogFiles.LastSessionName + ".");
            // FIX-RT-166: last, so it is the newest .log under logs\, the one RecompLauncher's report quotes.
            try { LogFiles.WriteLastSession(root, game.TitleId, LauncherVersion.Banner + " (" + game.Short + ", " + game.TitleId + ")", ended); }
            catch (Exception e) { AppendSetupLog(root, game.TitleId, "Could not write logs\\" + LogFiles.LastSessionName + ": " + e.Message); }
            sessionExitCode = exitCode;
            var main = mainForm;
            if (main == null || !main.IsHandleCreated) return;
            try { main.BeginInvoke((Action)Application.Exit); }
            catch (InvalidOperationException) { } // closed meanwhile
        }


        CheckBox AddOption(TableLayoutPanel panel, string text, string sectionName, string key, bool fallback)
        {
            var box = new ToggleRow { Text = text, Checked = ReadSetting(sectionName, key, fallback) };
            box.CheckedChanged += delegate
            {
                try { WriteSetting(sectionName, key, box.Checked); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            panel.Controls.Add(box);
            return box;
        }


        Dictionary<string, object> LoadConfig()
        {
            if (!File.Exists(ConfigPath)) return new Dictionary<string, object>();
            var parsed = new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(File.ReadAllText(ConfigPath));
            return parsed as Dictionary<string, object> ?? new Dictionary<string, object>();
        }


        /// Add DLSS files: copies each of `names` found anywhere under `folder` (the SDKs keep them in
        /// bin\x64) into the dlss folder and says what was done. The upscaler is checked to be NVIDIA's
        /// 64-bit DLSS library, and the one it replaces is kept as a .bak (#61). FIX-RT-025: a file that
        /// can't be copied no longer stops the others; before, a refused nvngx_dlss.dll (the first name)
        /// left every file out and the result said none were found (RyGT issue 79).
        internal static string CopyDlssFiles(string folder, string[] names, string dlssDir)
        {
            int copied = 0;
            var problems = new List<string>();
            try { Directory.CreateDirectory(dlssDir); }
            catch (Exception e) { return "Could not make the dlss folder: " + e.Message; }
            foreach (var name in names)
            {
                try
                {
                    var found = Directory.GetFiles(folder, name, SearchOption.AllDirectories);
                    if (found.Length == 0) continue;
                    if (name == "nvngx_dlss.dll") InstallDlssLibrary(found[0], dlssDir);
                    else File.Copy(found[0], Path.Combine(dlssDir, name), true);
                    ++copied;
                }
                catch (Exception e) { problems.Add(name + ": " + e.Message); }
            }
            string result = copied == 0 && problems.Count == 0
                ? "No DLSS files were found in that folder."
                : "Copied " + copied + " DLSS file(s) into the dlss folder.";
            if (problems.Count != 0) result += "\r\n\r\nNot copied:\r\n" + string.Join("\r\n", problems);
            return result;
        }

        internal static void InstallDlssLibrary(string source, string directory)
        {
            if (!string.Equals(Path.GetFileName(source), "nvngx_dlss.dll", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Select the NVIDIA Super Resolution file named nvngx_dlss.dll.");
            using (var reader = new BinaryReader(File.OpenRead(source)))
            {
                if (reader.BaseStream.Length < 64 || reader.ReadUInt16() != 0x5a4d)
                    throw new InvalidDataException("The selected file is not a Windows DLL.");
                reader.BaseStream.Position = 0x3c;
                int pe = reader.ReadInt32();
                if (pe < 64 || pe > reader.BaseStream.Length - 26)
                    throw new InvalidDataException("The selected DLL has an invalid PE header.");
                reader.BaseStream.Position = pe;
                if (reader.ReadUInt32() != 0x4550 || reader.ReadUInt16() != 0x8664)
                    throw new InvalidDataException("DLSS requires a 64-bit Windows DLL.");
                reader.BaseStream.Position = pe + 22;
                if ((reader.ReadUInt16() & 0x2000) == 0 || reader.ReadUInt16() != 0x20b)
                    throw new InvalidDataException("DLSS requires a 64-bit Windows DLL.");
            }
            // FIX-RT-025: the version strings are read from the file itself, Windows' FileVersionInfo
            // only as a fallback (Wine Mono's left them empty under Proton, RyGT issue 79).
            var strings = PeVersionStrings.Read(source);
            string company, description;
            if (!strings.TryGetValue("CompanyName", out company) || !strings.TryGetValue("FileDescription", out description))
            {
                var version = FileVersionInfo.GetVersionInfo(source);
                company = version.CompanyName;
                description = version.FileDescription;
            }
            if ((company ?? "").IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) < 0 ||
                (description ?? "").IndexOf("DLSS", StringComparison.OrdinalIgnoreCase) < 0)
                throw new InvalidDataException("The selected file is not an NVIDIA DLSS library (company \"" + company +
                                               "\", description \"" + description + "\").");
            string destination = Path.Combine(directory, "nvngx_dlss.dll");
            if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase)) return;
            Directory.CreateDirectory(directory);
            string temporary = destination + ".install-" + Guid.NewGuid().ToString("N");
            try
            {
                File.Copy(source, temporary);
                if (File.Exists(destination))
                    File.Replace(temporary, destination, destination + "." + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + ".bak");
                else
                    File.Move(temporary, destination);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }


        readonly object logLock = new object();

        /// Lines for the log from before a game's folder was known (OldLaunchers.Retire at start).
        static readonly List<string> startupNotes = new List<string>();

        string setupLogPath;


        void Log(string line)
        {
            lock (logLock)
            {
                try
                {
                    // FEAT-GTS-290: the selected game's logs\setup.log; none while it has no folder.
                    if (setupLogPath == null && RootReady(target))
                    {
                        setupLogPath = LogFiles.Prepare(root, "setup.log", info.TitleId);
                        File.AppendAllText(setupLogPath, LauncherVersion.Banner + " (" + info.Short + ")" + Environment.NewLine);
                        // FEAT-GTS-291: what happened to an older launcher at start, in the first log written.
                        foreach (string note in startupNotes) File.AppendAllText(setupLogPath, note + Environment.NewLine);
                        startupNotes.Clear();
                    }
                    if (setupLogPath != null) File.AppendAllText(setupLogPath, line + Environment.NewLine);
                }
                catch { }
            }
            var echo = logEcho; // FEAT-RT-079: --recomp-setup prints what Set up does
            if (echo != null) echo(line);
            if (!IsHandleCreated || IsDisposed) return;
            if (InvokeRequired) { PostIfAlive(this, () => AppendLogText(line)); return; }
            AppendLogText(line);
        }


        // #357: a worker can complete before Show or while the user closes the window.
        internal static bool PostIfAlive(Control owner, Action update)
        {
            if (!owner.IsHandleCreated || owner.IsDisposed || owner.Disposing) return false;
            try
            {
                owner.BeginInvoke(new Action(delegate
                {
                    if (!owner.IsDisposed && !owner.Disposing && owner.IsHandleCreated) update();
                }));
                return true;
            }
            catch (InvalidOperationException) { return false; } // Handle disappeared during dispatch.
        }

        void AppendLogText(string line)
        {
            if (!IsDisposed && log != null && !log.IsDisposed) log.AppendText(line + Environment.NewLine);
        }

        void SetStatus(string text)
        {
            Log("== " + text);
            if (!IsHandleCreated) return;
            if (InvokeRequired) { PostIfAlive(this, () => SetStatusText(text)); return; }
            SetStatusText(text);
        }


        void SetStatusText(string text)
        {
            status.Text = Translate(text);
        }


        /// RyGTLauncher.exe --setup: the same set up without the window, from the folders in the game's <TitleId>.RyGT.ini.
        public int SetupWithoutWindow()
        {
            try { setupLogPath = LogFiles.Prepare(root, "setup.log", info.TitleId); RunSetup(); return 0; }
            catch (Exception e) { Log("ERROR: " + e.Message); return 1; }
        }


        static void FindFonts(string selected, out string font, out string font2)
        {
            if (!Directory.Exists(selected)) throw new Exception("Pick the fonts folder (the one holding font and font2).");
            if (Directory.Exists(Path.Combine(selected, "font")) && Directory.Exists(Path.Combine(selected, "font2")))
            {
                font = Path.Combine(selected, "font");
                font2 = Path.Combine(selected, "font2");
                return;
            }
            var parent = Directory.GetParent(selected);
            if (parent != null && Path.GetFileName(selected).Equals("font", StringComparison.OrdinalIgnoreCase) &&
                Directory.Exists(Path.Combine(parent.FullName, "font2")))
            {
                font = selected;
                font2 = Path.Combine(parent.FullName, "font2");
                return;
            }
            throw new Exception("The fonts folder needs font and font2 folders inside it.");
        }


        static string FindModule(string folder, string name)
        {
            if (!Directory.Exists(folder)) throw new Exception("Pick the system modules folder.");
            foreach (var extension in new[] { ".sprx", ".prx", ".elf" })
            {
                var hit = Directory.EnumerateFiles(folder, name + extension, SearchOption.AllDirectories).FirstOrDefault();
                if (hit != null) return hit;
            }
            return null;
        }


        static string FirstExisting(params string[] paths)
        {
            return paths.FirstOrDefault(File.Exists);
        }


        void Unwrap(string source, string destination, OfflinePatch offline = null, bool module173 = false)
        {
            var bytes = File.ReadAllBytes(source);
            byte[] elf;
            try
            {
                elf = Self.ToElf(bytes, Path.GetFileName(source));
                if (module173) Gt7Update173.NormalizeModule(elf);
                // FIX-RT-029: an ELF the converter can't read means the dump is not decrypted (RyGT#87).
                string problem = Self.HeaderProblem(elf);
                if (problem != null)
                    throw new NotDecryptedException(source, Path.GetFileName(source) + " is not a usable ELF: " + problem + ".");
                elf = Self.RelroToLoad(elf);
            }
            catch (NotDecryptedException e) { throw new NotDecryptedException(source, e.Message); }
            catch (DumpFileException e) { throw new DumpFileException(source, e.Message); }
            if (target == GameKind.GT7 && Path.GetFileName(source).Equals("eboot.bin", StringComparison.OrdinalIgnoreCase) && GameLayout.PatchKnownExecutable(elf))
                Log("Applied the verified CUSA24769 1.00 conversion fix.");
            if (offline != null)
            {
                elf = offline.ExtendLayout(elf);
                Log("Extended the executable's segments for the " + OfflinePatch.GroupName + " patch.");
            }
            File.WriteAllBytes(destination, elf);
            Log("Prepared " + Path.GetFileName(destination) + " from " + source);
        }


        int Run(string exe, string arguments, string directory)
        {
            Log("> " + Path.GetFileName(exe) + " " + arguments);
            var info = new ProcessStartInfo(exe, arguments)
            {
                WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            using (var process = new Process { StartInfo = info })
            {
                var lines = new List<string>();
                DataReceivedEventHandler collect = delegate (object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) return;
                    lock (lines) lines.Add(e.Data);
                    if (e.Data.StartsWith("FAIL") || e.Data.StartsWith("error") || e.Data.Contains("Exception")) Log(e.Data);
                };
                process.OutputDataReceived += collect;
                process.ErrorDataReceived += collect;
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();
                lock (lines) File.WriteAllLines(Path.Combine(directory, "convert.log"), lines);
                Log("Converter finished with exit code " + process.ExitCode + " (full output in convert\\" + Path.GetFileName(directory) + "\\convert.log).");
                return process.ExitCode;
            }
        }


        /// Whether two paths are the same file on disk (one a hard link of the other, or a link to it).
        static bool SameFile(string a, string b)
        {
            Native.FileIdentity first, second;
            return Native.Identify(a, out first) && Native.Identify(b, out second) &&
                   first.Volume == second.Volume && first.Index == second.Index;
        }


        /// The first of the game's folders that has `name` at its top: app0\<serial> in the installation (what Set up made;
        /// app0 in a folder set up before FEAT-GTS-291), the update, then the base game, in the order the game
        /// looks (FEAT-GTS-259).
        string GameFile(string name)
        {
            var folders = new List<string> { App0Layout.Top(root, info.TitleId) };
            if (settings.Update.Length > 0) folders.Add(settings.Update);
            if (settings.Game.Length > 0) folders.Add(settings.Game);
            foreach (var folder in folders)
            {
                string path = Path.Combine(folder, name);
                if (File.Exists(path)) return path;
            }
            return null;
        }

        /// FEAT-GT7-315: the title ID of the selected GT7 edition, TitleId when nothing says otherwise, and its update or null.
        string Gt7Edition(bool ready, out string update)
        {
            string edition = GameLayout.TitleId;
            update = null;
            try
            {
                string file = ready ? GameFile("sce_sys\\param.sfo") : null;
                if (file != null)
                {
                    var sfo = GameLayout.ReadSfo(file);
                    string id, value = GameLayout.UpdateLevel(sfo);
                    if (sfo.TryGetValue("TITLE_ID", out id) && GameLayout.IsTitle(id)) edition = id;
                    if (value != null) update = value.TrimStart('0');
                }
            }
            catch { }
            return edition;
        }


        /// Why a game file can't be used (missing, unreadable or a different size), or null.
        /// Opening it follows a symbolic link, unlike FileInfo.
        static string ReadProblem(string path, long expectedLength)
        {
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (expectedLength >= 0 && stream.Length != expectedLength)
                        return "has " + stream.Length + " bytes instead of " + expectedLength;
                }
                return null;
            }
            catch (FileNotFoundException) { return "is missing"; }
            catch (Exception e) { return "can't be read (" + e.Message.TrimEnd('.') + ")"; }
        }


        static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)));
        }


        // The portable installation keeps shaders in its shaders folder. Older folders kept them in
        // user\cache: a real folder there is moved to shaders once. Builds from 2026-10-18 to 10-20
        // made user\cache a link to one AppData folder shared by every RyGT folder; its shaders are
        // copied instead (the AppData folder stays for other RyGT folders still linked to it).
        static string OldSharedShaderCache
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "RyGT", "shader-cache");
            }
        }


        string ShaderFolder { get { return Path.Combine(root, "shaders"); } }


        bool OldShaderCacheExists()
        {
            return Directory.Exists(Path.Combine(root, "user", "cache"));
        }


        void UsePortableShaderCache()
        {
            string old = Path.Combine(root, "user", "cache");
            try
            {
                var info = new DirectoryInfo(old);
                if (info.Exists && (info.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    // File by file, skipping what an earlier run (perhaps closed halfway) already
                    // copied, so a second start picks up where the first stopped. A link to a
                    // shared folder that is gone is just removed.
                    if (Directory.Exists(old))
                    {
                        Log("Copying the shaders from the shared AppData folder into the shaders folder (once)...");
                        int copied = 0;
                        CopyShaders(old, ShaderFolder, ref copied);
                        Log("Copied " + copied + " shader files.");
                    }
                    Directory.Delete(old, false); // the link only, not the shared folder
                    Log("Shaders are kept in the shaders folder now. " + OldSharedShaderCache +
                        " can be deleted once no other installation uses it.");
                }
                else if (info.Exists)
                {
                    Log("Moving the shaders from user\\cache to the shaders folder (once)...");
                    if (!Directory.Exists(ShaderFolder)) Directory.Move(old, ShaderFolder);
                    else { MergeShaderCache(old, ShaderFolder, true); Directory.Delete(old, true); }
                }
                Directory.CreateDirectory(ShaderFolder);
            }
            catch (Exception e)
            {
                Log("Note: shader folder: " + e.Message);
                try { Directory.CreateDirectory(ShaderFolder); } catch { }
            }
        }


        // Copies a shader folder's files that the target doesn't have yet, with progress in the status
        // line. The driver's pipeline cache file (several GB, unused since FIX-165) stays behind.
        void CopyShaders(string source, string target, ref int copied)
        {
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(source))
            {
                string name = Path.GetFileName(file);
                if (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                    name.IndexOf(".vkpipelinecache", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                string destination = Path.Combine(target, name);
                if (File.Exists(destination)) continue;
                File.Copy(file, destination + ".part", true);
                File.Move(destination + ".part", destination);
                if (++copied % 2000 == 0) SetStatus("Copying your shaders into the shaders folder (once): " + copied + " files...");
            }
            foreach (var dir in Directory.GetDirectories(source))
                CopyShaders(dir, Path.Combine(target, Path.GetFileName(dir)), ref copied);
        }


        static void MergeShaderCache(string source, string target, bool move = true)
        {
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(source))
            {
                string name = Path.GetFileName(file);
                if (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;
                string destination = Path.Combine(target, name);
                if (!File.Exists(destination))
                {
                    if (move) File.Move(file, destination); else File.Copy(file, destination);
                }
                else if (name.EndsWith(".vkpipelinecache", StringComparison.OrdinalIgnoreCase) &&
                         new FileInfo(file).Length > new FileInfo(destination).Length)
                    File.Copy(file, destination, true);
            }
            foreach (var dir in Directory.GetDirectories(source))
                MergeShaderCache(dir, Path.Combine(target, Path.GetFileName(dir)), move);
        }


        internal static bool RendererReportedDeviceLoss(string logDirectory)
        {
            string path = Path.Combine(logDirectory, "stdout.log");
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                {
                    int count = (int)Math.Min(stream.Length, 1024 * 1024);
                    stream.Seek(-count, SeekOrigin.End);
                    byte[] bytes = new byte[count];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = stream.Read(bytes, read, bytes.Length - read);
                        if (n == 0) break;
                        read += n;
                    }
                    string tail = Encoding.UTF8.GetString(bytes, 0, read);
                    return tail.IndexOf("DIAG-243: the GPU device was lost", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           tail.IndexOf("VK_ERROR_DEVICE_LOST", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           tail.IndexOf("ErrorDeviceLost", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           tail.IndexOf("Device lost", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }


        /// FEAT-GTS-291: lines for a game's logs\<serial>\setup.log (it was setup.log in the runtime folder,
        /// which two games sharing the folder would both write).
        static void AppendSetupLog(string root, string serial, params string[] lines)
        {
            try
            {
                string logs = LogFiles.Folder(root, serial);
                Directory.CreateDirectory(logs);
                File.AppendAllLines(Path.Combine(logs, "setup.log"), lines);
            }
            catch { }
        }


        [STAThread]
        static int Main(string[] args)
        {
            try { return LaunchWithLock(args); }
            catch (Exception e)
            {
                string report = LauncherVersion.Banner + "  " + DateTime.UtcNow.ToString("u") +
                    Environment.NewLine + e.GetType().FullName + Environment.NewLine + e.StackTrace;
                string log = null;
                foreach (string parent in new[] { AppDomain.CurrentDomain.BaseDirectory,
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) })
                {
                    try
                    {
                        string folder = Path.Combine(parent, "Turismo7-logs");
                        Directory.CreateDirectory(folder);
                        string path = Path.Combine(folder, "launcher-error-" + Guid.NewGuid().ToString("N") + ".txt");
                        File.WriteAllText(path, report);
                        log = path;
                        break;
                    }
                    catch (Exception) { }
                }
                string message = "Launcher error (" + e.GetType().Name + "). " +
                    "Check the build output and folder permissions." + (log == null ? "" : "\n\nDetails in " + log);
                if (args.Any(a => a == "--setup" || a == "--recomp-setup" || a == "--allow-firewall" ||
                    a == "--prepare" || a.StartsWith("--snapshot", StringComparison.Ordinal)))
                    Console.Error.WriteLine(message);
                else MessageBox.Show(message, LauncherVersion.Product, MessageBoxButtons.OK, MessageBoxIcon.Error); // FIX-RT-315
                return 1;
            }
        }

        static int LaunchWithLock(string[] args)
        {
            // Read-only snapshots and the executable preparation helper do not open the launcher.
            bool helper = args.Length > 0 &&
                (args[0].StartsWith("--snapshot", StringComparison.Ordinal) || args[0] == "--prepare" ||
                 args[0] == "--allow-firewall"); // GT7's elevated firewall helper runs beside the launcher
            if (helper) return RunLauncher(args);

            // Hold the lock for the entire UI/setup lifetime. WaitOne is atomic across launches;
            // an abandoned lock from a crashed launcher can safely be acquired again.
            using (var instance = new Mutex(false, @"Local\Turismo7.Launcher.SingleInstance"))
            {
                bool owns;
                try { owns = instance.WaitOne(0, false); }
                catch (AbandonedMutexException) { owns = true; }
                if (!owns && args.Contains("--recomp-setup"))
                {
                    // FEAT-RT-079: RecompLauncher's setup step has no window; it shows this line.
                    Console.WriteLine("Turismo7 is open. Close it, then press Set Up again.");
                    return 2;
                }
                if (!owns)
                {
                    MessageBox.Show("Turismo7 is already running.\n\n" +
                        "Please close the existing launcher, then open Turismo7 again.",
                        LauncherVersion.Product, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 2;
                }
                try
                {
                    // FEAT-RT-186: repair an unfinished local update before reading or migrating settings.
                    string updateRoot = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                    bool recovery = string.Equals(Path.GetFileName(Application.ExecutablePath), ZipUpdater.RecoveryExe,
                                                  StringComparison.OrdinalIgnoreCase);
                    try
                    {
                        if (recovery)
                        {
                            if (!string.Equals(Path.GetFileName(updateRoot), "update", StringComparison.OrdinalIgnoreCase))
                                throw new InvalidOperationException("Open the recovery launcher from the installation's update folder.");
                            updateRoot = Path.GetDirectoryName(updateRoot);
                        }
                        if (ZipUpdater.Recover(updateRoot))
                        {
                            ZipUpdater.RestartPath = Path.Combine(updateRoot, Updater.LauncherExe);
                            return 0;
                        }
                        if (recovery)
                        {
                            if (MessageBox.Show("Restore the previous launcher and runtime? Your current saves and profiles will be kept.",
                                    LauncherVersion.Product, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) == DialogResult.OK)
                            {
                                ZipUpdater.RollBack(updateRoot, delegate { });
                                ZipUpdater.RestartPath = Path.Combine(updateRoot, Updater.LauncherExe);
                            }
                            return 0;
                        }
                    }
                    catch (Exception error)
                    {
                        MessageBox.Show("Could not recover the previous update." + Environment.NewLine + error.Message, LauncherVersion.Product);
                        return 2;
                    }
                    // FEAT-GTS-291: an older launcher (RyGTS.exe, RyGT7.exe) beside this one goes to <name>.old.
                    try { startupNotes.AddRange(OldLaunchers.Retire(AppDomain.CurrentDomain.BaseDirectory, Application.ExecutablePath)); }
                    catch { }
                    // FIX-RT-072: the settings files a package ships as defaults, where the player has none yet.
                    try { startupNotes.AddRange(PackagedDefaults.Restore(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'))); }
                    catch { }
                    // FEAT-RT-079: under RecompLauncher, this PC's Vulkan devices by name in its settings.
                    try { startupNotes.AddRange(RecompManifest.RefreshDevices(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'))); }
                    catch { }
                    return RunLauncher(args);
                }
                finally
                {
                    instance.ReleaseMutex();
                    if (ZipUpdater.RestartPath != null)
                        Process.Start(new ProcessStartInfo(ZipUpdater.RestartPath) {
                            WorkingDirectory = Path.GetDirectoryName(ZipUpdater.RestartPath), UseShellExecute = false
                        });
                }
            }
        }
    }
}
