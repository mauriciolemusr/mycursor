using System;
using System.Drawing;
using System.Windows.Forms;

namespace MyCursor
{
    // Add or edit one game. The easiest way is "Pick the window": click it, switch to the game within
    // 5 seconds, and the window class and title are filled in. Only window text is read.
    public class GameDialog : Form
    {
        TextBox nameBox, classBox, titleBox;
        Button pickBtn, okBtn;
        Label status;
        Timer timer;
        int left;

        public GameEntry Result;

        public GameDialog(GameEntry existing)
        {
            Text = existing == null ? "Add a game or app" : "Edit game or app";
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12);

            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 2;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;

            pickBtn = new Button();
            pickBtn.Text = "Pick the window (5 seconds)";
            pickBtn.AutoSize = true;
            pickBtn.Click += OnPick;
            t.Controls.Add(pickBtn, 0, 0);
            t.SetColumnSpan(pickBtn, 2);

            status = new Label();
            status.AutoSize = true;
            status.MaximumSize = new Size(380, 0);
            status.ForeColor = Color.DimGray;
            status.Margin = new Padding(0, 6, 0, 8);
            status.Text = "Click the button, then switch to your game or app. Its window name is read after 5 seconds.";
            t.Controls.Add(status, 0, 1);
            t.SetColumnSpan(status, 2);

            nameBox = MakeRow(t, 2, "Label (any name you like)");
            titleBox = MakeRow(t, 3, "Window name");
            classBox = MakeRow(t, 4, "Window class (advanced, optional)");

            Label note = new Label();
            note.AutoSize = true;
            note.MaximumSize = new Size(380, 0);
            note.ForeColor = Color.DimGray;
            note.Margin = new Padding(0, 6, 0, 0);
            note.Text = "The window name is the text in the top bar of the window, for example \"Albion Online Client\". " +
                        "The cursor shows when the window in front has this text in its name. Use at least 3 letters. " +
                        "Shorten it if part of it changes, such as a server name. You can leave the class empty.";
            t.Controls.Add(note, 0, 5);
            t.SetColumnSpan(note, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Dock = DockStyle.Fill;
            buttons.Margin = new Padding(0, 10, 0, 0);
            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.AutoSize = true;
            cancel.DialogResult = DialogResult.Cancel;
            okBtn = new Button();
            okBtn.Text = "OK";
            okBtn.AutoSize = true;
            okBtn.Click += OnOk;
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(okBtn);
            t.Controls.Add(buttons, 0, 6);
            t.SetColumnSpan(buttons, 2);

            Controls.Add(t);
            AcceptButton = okBtn;
            CancelButton = cancel;

            if (existing != null)
            {
                nameBox.Text = existing.Name;
                titleBox.Text = existing.TitleContains;
                classBox.Text = existing.WindowClass;
            }

            timer = new Timer();
            timer.Interval = 1000;
            timer.Tick += OnTick;
        }

        static TextBox MakeRow(TableLayoutPanel t, int row, string label)
        {
            Label l = new Label();
            l.Text = label;
            l.AutoSize = true;
            l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(0, 6, 12, 6);
            TextBox b = new TextBox();
            b.Width = 220;
            b.Margin = new Padding(0, 3, 0, 3);
            b.MaxLength = 80;
            t.Controls.Add(l, 0, row);
            t.Controls.Add(b, 1, row);
            return b;
        }

        void OnPick(object sender, EventArgs e)
        {
            left = 5;
            pickBtn.Enabled = false;
            status.Text = "Switch to your game or app now... " + left;
            timer.Start();
        }

        void OnTick(object sender, EventArgs e)
        {
            left--;
            if (left > 0) { status.Text = "Switch to your game or app now... " + left; return; }
            timer.Stop();
            pickBtn.Enabled = true;
            string cls, title;
            if (!Native.GetForegroundInfo(out cls, out title) || title.Trim().Length == 0)
            {
                status.Text = "No window with a title was in front. Try again and click on the game.";
                return;
            }
            if (title.IndexOf("MyCursor", StringComparison.OrdinalIgnoreCase) >= 0 || title == Text)
            {
                status.Text = "That was this window. Click the button again, then switch to the game before the count ends.";
                return;
            }
            classBox.Text = cls;
            titleBox.Text = GameEntry.Clean(title);
            if (nameBox.Text.Trim().Length == 0) nameBox.Text = GameEntry.Clean(title);
            status.Text = "Picked: " + GameEntry.Clean(title) + ". Shorten the title if part of it changes.";
        }

        void OnOk(object sender, EventArgs e)
        {
            GameEntry g = new GameEntry(nameBox.Text, classBox.Text, titleBox.Text);
            if (g.Name.Length == 0) { status.Text = "Type a name."; nameBox.Focus(); return; }
            if (g.TitleContains.Length < 3) { status.Text = "The window name needs at least 3 letters, so the cursor does not show in other apps."; titleBox.Focus(); return; }
            Result = g;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && timer != null) { timer.Stop(); timer.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
