using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace MyCursor
{
    // Shows the current cursor on a dark mock game scene, so changes are visible at once.
    class PreviewPanel : Panel
    {
        public Bitmap Sprite;
        public int OpacityPercent = 100;

        public PreviewPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        public static void PaintScene(Graphics g, Rectangle r)
        {
            using (System.Drawing.Drawing2D.LinearGradientBrush b = new System.Drawing.Drawing2D.LinearGradientBrush(
                r, Color.FromArgb(46, 58, 44), Color.FromArgb(24, 28, 22), 90f))
                g.FillRectangle(b, r);
            using (Pen p = new Pen(Color.FromArgb(40, 255, 255, 255)))
            {
                for (int x = r.Left - (r.Height / 2); x < r.Right; x += 38)
                    g.DrawLine(p, x, r.Bottom, x + r.Height / 2, r.Top);
            }
            using (Brush b = new SolidBrush(Color.FromArgb(70, 20, 20, 16)))
            {
                g.FillEllipse(b, r.Left + r.Width * 0.12f, r.Top + r.Height * 0.55f, 90, 34);
                g.FillEllipse(b, r.Left + r.Width * 0.70f, r.Top + r.Height * 0.25f, 120, 46);
            }
            using (Brush b = new SolidBrush(Color.FromArgb(120, 150, 118, 70)))
                g.FillRectangle(b, r.Left + r.Width * 0.22f, r.Top + r.Height * 0.30f, 28, 28);
        }

        public static void DrawSprite(Graphics g, Bitmap sprite, int opacityPercent, float cx, float cy)
        {
            if (sprite == null) return;
            ColorMatrix m = new ColorMatrix();
            m.Matrix33 = Math.Max(0, Math.Min(100, opacityPercent)) / 100f;
            using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetColorMatrix(m);
                Rectangle dst = new Rectangle((int)Math.Round(cx - sprite.Width / 2f), (int)Math.Round(cy - sprite.Height / 2f),
                                              sprite.Width, sprite.Height);
                g.DrawImage(sprite, dst, 0, 0, sprite.Width, sprite.Height, GraphicsUnit.Pixel, ia);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = ClientRectangle;
            PaintScene(e.Graphics, r);
            DrawSprite(e.Graphics, Sprite, OpacityPercent, r.Width / 2f, r.Height / 2f);
            using (Pen p = new Pen(Color.FromArgb(90, 0, 0, 0)))
                e.Graphics.DrawRectangle(p, 0, 0, r.Width - 1, r.Height - 1);
        }
    }

    public class SettingsForm : Form
    {
        readonly TrayApp app;
        readonly Settings s;
        bool loading;

        PreviewPanel preview;
        TabControl tabs;
        CheckBox cursorOnBox, startupBox, everywhereBox;
        ComboBox shapeBox;
        TrackBar sizeBar, thickBar, fillBar, opacityBar;
        Label sizeVal, thickVal, fillVal, opacityVal;
        Button colorBtn, outlineColorBtn, imageBtn, addBtn, editBtn, removeBtn;
        TextBox hexBox, imageBox;
        CheckBox outlineBox;
        CheckedListBox gameList;
        Label hint, gamesHint, gameDetail;

        static readonly string[] ShapeNames = { "Ring", "Dot", "Crosshair", "Custom image (PNG)" };
        static readonly Color[] Presets =
        {
            Color.FromArgb(255, 61, 165), Color.FromArgb(255, 64, 64), Color.FromArgb(255, 160, 40),
            Color.FromArgb(255, 230, 60), Color.FromArgb(90, 230, 90), Color.FromArgb(40, 220, 220),
            Color.FromArgb(70, 140, 255), Color.FromArgb(170, 100, 255), Color.White
        };

        public SettingsForm(TrayApp owner)
        {
            app = owner;
            s = owner.Current.Clone();
            Text = "MyCursor settings";
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12);
            ShowInTaskbar = true;
            if (owner.Sprite != null) Icon = SafeIcon(owner.Sprite);
            Build();
            LoadControls();
            app.StateChanged += OnAppState;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            app.StateChanged -= OnAppState;
            base.OnFormClosed(e);
        }

        // The tray menu changed the on/off switch or the test mode. Follow it.
        void OnAppState(object sender, EventArgs e)
        {
            s.Enabled = app.Current.Enabled;
            loading = true;
            try
            {
                cursorOnBox.Checked = app.CursorEnabled;
                everywhereBox.Checked = app.ShowEverywhere;
            }
            finally { loading = false; }
        }

        public void SelectGame(int index)
        {
            if (index >= 0 && index < gameList.Items.Count) gameList.SelectedIndex = index;
        }

        public void SelectTab(int index)
        {
            if (index >= 0 && index < tabs.TabCount) tabs.SelectedIndex = index;
        }

        static Icon SafeIcon(Bitmap sprite)
        {
            using (Bitmap small = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.Clear(Color.Transparent);
                    float scale = Math.Min(30f / sprite.Width, 30f / sprite.Height);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(sprite, (32 - sprite.Width * scale) / 2f, (32 - sprite.Height * scale) / 2f,
                                sprite.Width * scale, sprite.Height * scale);
                }
                IntPtr h = small.GetHicon();
                Icon clone = (Icon)Icon.FromHandle(h).Clone();
                Native.DestroyIcon(h);
                return clone;
            }
        }

        TrackBar MakeBar(int min, int max)
        {
            TrackBar t = new TrackBar();
            t.Minimum = min;
            t.Maximum = max;
            t.TickStyle = TickStyle.None;
            t.AutoSize = false;
            t.Height = 26;
            t.Width = 250;
            t.ValueChanged += OnChanged;
            return t;
        }

        void Build()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.ColumnCount = 1;
            root.AutoSize = true;
            root.AutoSizeMode = AutoSizeMode.GrowAndShrink;

            preview = new PreviewPanel();
            preview.Width = 470;
            preview.Height = 150;
            preview.Margin = new Padding(0, 0, 0, 8);
            root.Controls.Add(preview, 0, 0);

            cursorOnBox = new CheckBox();
            cursorOnBox.Text = "Show my cursor automatically when a game or app from the list is in front";
            cursorOnBox.AutoSize = true;
            cursorOnBox.Font = new Font(Font, FontStyle.Bold);
            cursorOnBox.Margin = new Padding(0, 0, 0, 8);
            cursorOnBox.CheckedChanged += delegate { if (!loading) { s.Enabled = cursorOnBox.Checked; app.CursorEnabled = cursorOnBox.Checked; } };
            root.Controls.Add(cursorOnBox, 0, 1);

            tabs = new TabControl();
            tabs.Width = 470;
            tabs.Height = 392;
            tabs.Margin = new Padding(0, 0, 0, 6);
            TabPage cursorPage = new TabPage("Cursor");
            cursorPage.Padding = new Padding(8);
            cursorPage.UseVisualStyleBackColor = true;
            TabPage gamesPage = new TabPage("Games and apps");
            gamesPage.Padding = new Padding(8);
            gamesPage.UseVisualStyleBackColor = true;
            tabs.TabPages.Add(cursorPage);
            tabs.TabPages.Add(gamesPage);
            cursorPage.Controls.Add(BuildCursorTab());
            gamesPage.Controls.Add(BuildGamesTab());
            root.Controls.Add(tabs, 0, 2);

            startupBox = new CheckBox();
            startupBox.Text = "Start with Windows";
            startupBox.AutoSize = true;
            startupBox.CheckedChanged += delegate { if (!loading) { if (!app.SetStartup(startupBox.Checked)) { loading = true; startupBox.Checked = Startup.IsEnabled(); loading = false; } } };
            root.Controls.Add(startupBox, 0, 3);

            everywhereBox = new CheckBox();
            everywhereBox.Text = "Test mode: show the cursor in every window";
            everywhereBox.AutoSize = true;
            everywhereBox.CheckedChanged += delegate { if (!loading) app.ShowEverywhere = everywhereBox.Checked; };
            root.Controls.Add(everywhereBox, 0, 4);

            hint = new Label();
            hint.AutoSize = true;
            hint.MaximumSize = new Size(460, 0);
            hint.ForeColor = Color.DimGray;
            hint.Margin = new Padding(0, 6, 0, 0);
            root.Controls.Add(hint, 0, 5);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Dock = DockStyle.Fill;
            buttons.Margin = new Padding(0, 8, 0, 0);
            Button close = new Button();
            close.Text = "Close";
            close.AutoSize = true;
            close.Click += delegate { Close(); };
            Button reset = new Button();
            reset.Text = "Reset cursor to default";
            reset.AutoSize = true;
            reset.Click += OnReset;
            buttons.Controls.Add(close);
            buttons.Controls.Add(reset);
            root.Controls.Add(buttons, 0, 6);

            Controls.Add(root);
            AcceptButton = close;
        }

        Control BuildCursorTab()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 3;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));

            shapeBox = new ComboBox();
            shapeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            shapeBox.Items.AddRange(ShapeNames);
            shapeBox.Width = 250;
            shapeBox.SelectedIndexChanged += OnShapeChanged;
            AddRow(t, 0, "Shape", shapeBox, null);

            sizeBar = MakeBar(Settings.MinSize, Settings.MaxSize);
            sizeVal = new Label();
            AddRow(t, 1, "Size", sizeBar, sizeVal);

            thickBar = MakeBar(Settings.MinThickness, Settings.MaxThickness);
            thickVal = new Label();
            AddRow(t, 2, "Thickness", thickBar, thickVal);

            fillBar = MakeBar(0, 100);
            fillVal = new Label();
            AddRow(t, 3, "Ring fill", fillBar, fillVal);

            opacityBar = MakeBar(10, 100);
            opacityVal = new Label();
            AddRow(t, 4, "Opacity", opacityBar, opacityVal);

            FlowLayoutPanel colorRow = new FlowLayoutPanel();
            colorRow.AutoSize = true;
            colorRow.WrapContents = false;
            colorBtn = new Button();
            colorBtn.Width = 38;
            colorBtn.Height = 24;
            colorBtn.FlatStyle = FlatStyle.Flat;
            colorBtn.Click += delegate { PickColor(false); };
            hexBox = new TextBox();
            hexBox.Width = 76;
            hexBox.MaxLength = 7;
            hexBox.Leave += OnHexCommitted;
            hexBox.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { OnHexCommitted(o, e); e.SuppressKeyPress = true; } };
            colorRow.Controls.Add(colorBtn);
            colorRow.Controls.Add(hexBox);
            AddRow(t, 5, "Color", colorRow, null);

            FlowLayoutPanel swatches = new FlowLayoutPanel();
            swatches.AutoSize = true;
            swatches.WrapContents = false;
            foreach (Color c in Presets)
            {
                Button b = new Button();
                b.Width = 24;
                b.Height = 24;
                b.Margin = new Padding(2, 2, 2, 2);
                b.FlatStyle = FlatStyle.Flat;
                b.BackColor = c;
                Color captured = c;
                b.Click += delegate { s.CursorColor = captured; LoadControls(); Push(); };
                swatches.Controls.Add(b);
            }
            AddRow(t, 6, "Presets", swatches, null);

            FlowLayoutPanel outlineRow = new FlowLayoutPanel();
            outlineRow.AutoSize = true;
            outlineRow.WrapContents = false;
            outlineBox = new CheckBox();
            outlineBox.Text = "Outline";
            outlineBox.AutoSize = true;
            outlineBox.CheckedChanged += OnChanged;
            outlineColorBtn = new Button();
            outlineColorBtn.Width = 38;
            outlineColorBtn.Height = 24;
            outlineColorBtn.FlatStyle = FlatStyle.Flat;
            outlineColorBtn.Click += delegate { PickColor(true); };
            outlineRow.Controls.Add(outlineBox);
            outlineRow.Controls.Add(outlineColorBtn);
            AddRow(t, 7, "Edge", outlineRow, null);

            FlowLayoutPanel imageRow = new FlowLayoutPanel();
            imageRow.AutoSize = true;
            imageRow.WrapContents = false;
            imageBox = new TextBox();
            imageBox.Width = 190;
            imageBox.ReadOnly = true;
            imageBtn = new Button();
            imageBtn.Text = "Browse...";
            imageBtn.AutoSize = true;
            imageBtn.Click += OnBrowse;
            imageRow.Controls.Add(imageBox);
            imageRow.Controls.Add(imageBtn);
            AddRow(t, 8, "Image", imageRow, null);
            return t;
        }

        Control BuildGamesTab()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 2;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;

            Label intro = new Label();
            intro.AutoSize = true;
            intro.MaximumSize = new Size(440, 0);
            intro.Text = "Your cursor shows while the window in front matches a checked entry. Untick an entry to pause it. " +
                         "The cursor never shows in a window that is not in the list.";
            intro.Margin = new Padding(0, 0, 0, 8);
            t.Controls.Add(intro, 0, 0);
            t.SetColumnSpan(intro, 2);

            gameList = new CheckedListBox();
            gameList.Width = 330;
            gameList.Height = 170;
            gameList.CheckOnClick = true;
            gameList.IntegralHeight = false;
            gameList.HorizontalScrollbar = false;
            gameList.ItemCheck += OnGameChecked;
            gameList.SelectedIndexChanged += delegate { UpdateGameButtons(); };
            gameList.DoubleClick += delegate { EditGame(); };
            gameList.Margin = new Padding(0, 0, 8, 0);
            t.Controls.Add(gameList, 0, 1);

            FlowLayoutPanel side = new FlowLayoutPanel();
            side.FlowDirection = FlowDirection.TopDown;
            side.AutoSize = true;
            side.WrapContents = false;
            addBtn = new Button();
            addBtn.Text = "Add...";
            addBtn.Width = 100;
            addBtn.Click += delegate { AddGame(); };
            editBtn = new Button();
            editBtn.Text = "Edit...";
            editBtn.Width = 100;
            editBtn.Click += delegate { EditGame(); };
            removeBtn = new Button();
            removeBtn.Text = "Remove";
            removeBtn.Width = 100;
            removeBtn.Click += delegate { RemoveGame(); };
            side.Controls.Add(addBtn);
            side.Controls.Add(editBtn);
            side.Controls.Add(removeBtn);
            t.Controls.Add(side, 1, 1);

            gameDetail = new Label();
            gameDetail.AutoSize = true;
            gameDetail.MaximumSize = new Size(440, 0);
            gameDetail.Margin = new Padding(0, 6, 0, 0);
            t.Controls.Add(gameDetail, 0, 2);
            t.SetColumnSpan(gameDetail, 2);

            gamesHint = new Label();
            gamesHint.AutoSize = true;
            gamesHint.MaximumSize = new Size(440, 0);
            gamesHint.ForeColor = Color.DimGray;
            gamesHint.Margin = new Padding(0, 8, 0, 0);
            gamesHint.Text = "To add a game or app: click \"Add...\", click \"Pick the window\", then switch to the game or app. " +
                             "The tool reads the window title and class. It never opens the game.";
            t.Controls.Add(gamesHint, 0, 3);
            t.SetColumnSpan(gamesHint, 2);
            return t;
        }

        static void AddRow(TableLayoutPanel t, int row, string label, Control c, Control value)
        {
            Label l = new Label();
            l.Text = label;
            l.AutoSize = true;
            l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(0, 6, 12, 6);
            c.Margin = new Padding(0, 3, 0, 3);
            t.Controls.Add(l, 0, row);
            t.Controls.Add(c, 1, row);
            if (value != null)
            {
                value.AutoSize = true;
                value.Anchor = AnchorStyles.Left;
                t.Controls.Add(value, 2, row);
            }
        }

        string Describe(GameEntry g)
        {
            string detail = g.TitleContains.Length > 0 ? "Title contains: " + g.TitleContains : "";
            if (g.WindowClass.Length > 0) detail += (detail.Length > 0 ? "    " : "") + "Window class: " + g.WindowClass;
            return detail;
        }

        void FillGameList(int select)
        {
            bool was = loading;
            loading = true;
            try
            {
                gameList.Items.Clear();
                for (int i = 0; i < s.Games.Count; i++) gameList.Items.Add(s.Games[i].Name, s.Games[i].Enabled);
                if (select >= 0 && select < gameList.Items.Count) gameList.SelectedIndex = select;
            }
            finally { loading = was; }
            UpdateGameButtons();
        }

        void UpdateGameButtons()
        {
            bool one = gameList.SelectedIndex >= 0;
            editBtn.Enabled = one;
            removeBtn.Enabled = one;
            addBtn.Enabled = s.Games.Count < Settings.MaxGames;
            gameDetail.Text = one && gameList.SelectedIndex < s.Games.Count ? Describe(s.Games[gameList.SelectedIndex]) : "Select an entry to see how it is matched.";
        }

        void OnGameChecked(object sender, ItemCheckEventArgs e)
        {
            if (loading || e.Index < 0 || e.Index >= s.Games.Count) return;
            s.Games[e.Index].Enabled = e.NewValue == CheckState.Checked;
            Push();
        }

        bool Duplicate(GameEntry g, int ignore)
        {
            for (int i = 0; i < s.Games.Count; i++)
            {
                if (i == ignore) continue;
                GameEntry o = s.Games[i];
                if (string.Equals(o.WindowClass, g.WindowClass, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(o.TitleContains, g.TitleContains, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        void AddGame()
        {
            using (GameDialog d = new GameDialog(null))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (Duplicate(d.Result, -1)) { MessageBox.Show(this, "That game or app is already in the list.", Text); return; }
                s.Games.Add(d.Result);
                FillGameList(s.Games.Count - 1);
                Push();
            }
        }

        void EditGame()
        {
            int i = gameList.SelectedIndex;
            if (i < 0 || i >= s.Games.Count) return;
            using (GameDialog d = new GameDialog(s.Games[i]))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (Duplicate(d.Result, i)) { MessageBox.Show(this, "That game or app is already in the list.", Text); return; }
                d.Result.Enabled = s.Games[i].Enabled;
                s.Games[i] = d.Result;
                FillGameList(i);
                Push();
            }
        }

        void RemoveGame()
        {
            int i = gameList.SelectedIndex;
            if (i < 0 || i >= s.Games.Count) return;
            s.Games.RemoveAt(i);
            FillGameList(Math.Min(i, s.Games.Count - 1));
            Push();
        }

        // Puts the values of 's' into every control, without sending changes back.
        void LoadControls()
        {
            loading = true;
            try
            {
                cursorOnBox.Checked = s.Enabled;
                shapeBox.SelectedIndex = (int)s.Shape;
                sizeBar.Value = Clamp(s.Size, sizeBar);
                thickBar.Value = Clamp(s.Thickness, thickBar);
                fillBar.Value = Clamp(s.FillPercent, fillBar);
                opacityBar.Value = Clamp(s.OpacityPercent, opacityBar);
                colorBtn.BackColor = s.CursorColor;
                outlineColorBtn.BackColor = s.OutlineColor;
                hexBox.Text = Settings.ColorToHex(s.CursorColor);
                outlineBox.Checked = s.Outline;
                imageBox.Text = s.ImagePath;
                startupBox.Checked = Startup.IsEnabled();
                everywhereBox.Checked = app.ShowEverywhere;
                UpdateLabelsAndEnabled();
            }
            finally { loading = false; }
            FillGameList(gameList.SelectedIndex);
        }

        static int Clamp(int v, TrackBar b) { return Math.Max(b.Minimum, Math.Min(b.Maximum, v)); }

        void UpdateLabelsAndEnabled()
        {
            sizeVal.Text = sizeBar.Value + " px";
            thickVal.Text = thickBar.Value + " px";
            fillVal.Text = fillBar.Value + "%";
            opacityVal.Text = opacityBar.Value + "%";
            bool ring = s.Shape == CursorShape.Ring, cross = s.Shape == CursorShape.Crosshair;
            bool image = s.Shape == CursorShape.Image, dot = s.Shape == CursorShape.Dot;
            thickBar.Enabled = ring || cross;
            fillBar.Enabled = ring;
            colorBtn.Enabled = hexBox.Enabled = !image;
            outlineBox.Enabled = outlineColorBtn.Enabled = !image;
            imageBtn.Enabled = image;
            imageBox.Enabled = image;
            string msg = "Changes apply at once and are saved for the next start.";
            if (image) msg = "Pick a PNG with a transparent background. The middle of the picture sits on your pointer. " + msg;
            if (dot) msg = "A small dot is easy to see and hides little of the game. " + msg;
            hint.Text = msg;
        }

        void OnShapeChanged(object sender, EventArgs e)
        {
            if (loading) return;
            CursorShape shape = (CursorShape)shapeBox.SelectedIndex;
            // Each shape starts at a size that suits it. The user can change it after.
            s.ApplyShapeDefaults(shape);
            LoadControls();
            Push();
        }

        void OnChanged(object sender, EventArgs e)
        {
            if (loading) return;
            s.Size = sizeBar.Value;
            s.Thickness = thickBar.Value;
            s.FillPercent = fillBar.Value;
            s.OpacityPercent = opacityBar.Value;
            s.Outline = outlineBox.Checked;
            UpdateLabelsAndEnabled();
            Push();
        }

        void OnHexCommitted(object sender, EventArgs e)
        {
            Color c;
            if (Settings.TryParseColor(hexBox.Text, out c)) { s.CursorColor = c; LoadControls(); Push(); }
            else hexBox.Text = Settings.ColorToHex(s.CursorColor);
        }

        void PickColor(bool outline)
        {
            using (ColorDialog d = new ColorDialog())
            {
                d.FullOpen = true;
                d.Color = outline ? s.OutlineColor : s.CursorColor;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (outline) s.OutlineColor = d.Color; else s.CursorColor = d.Color;
                LoadControls();
                Push();
            }
        }

        void OnBrowse(object sender, EventArgs e)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "PNG image (*.png)|*.png";
                d.Title = "Choose a cursor image";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                s.ImagePath = d.FileName;
                LoadControls();
                Push();
            }
        }

        // Resets the look of the cursor. The game list and the on/off switch stay as they are.
        void OnReset(object sender, EventArgs e)
        {
            Settings d = new Settings();
            s.Shape = d.Shape; s.Size = d.Size; s.Thickness = d.Thickness; s.CursorColor = d.CursorColor;
            s.Outline = d.Outline; s.OutlineColor = d.OutlineColor; s.FillPercent = d.FillPercent;
            s.OpacityPercent = d.OpacityPercent; s.ImagePath = d.ImagePath;
            LoadControls();
            Push();
        }

        void Push()
        {
            app.Apply(s);
            preview.Sprite = app.Sprite;
            preview.OpacityPercent = s.OpacityPercent;
            preview.Invalidate();
            if (s.Shape == CursorShape.Image && CursorRenderer.LastImageError.Length > 0)
                hint.Text = CursorRenderer.LastImageError + " A ring is shown instead.";
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            preview.Sprite = app.Sprite;
            preview.OpacityPercent = s.OpacityPercent;
            preview.Invalidate();
        }
    }
}
