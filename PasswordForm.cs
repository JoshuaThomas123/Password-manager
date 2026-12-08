using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PasswordManager.Data;
using PasswordManager.Models;

namespace PasswordManager
{
    public class PasswordForm : Form
    {
        private const string Mask = "••••••••••••";

        private readonly PasswordRepository _repo;
        private List<PasswordEntry> _entries = new List<PasswordEntry>();
        private string? _revealedId; // the one row whose password is showing

        private TextBox searchBox;
        private Button addButton;
        private DataGridView grid;   // replaces the old ListBox
        private Label countLabel;
        private readonly System.Windows.Forms.Timer messageTimer = new System.Windows.Forms.Timer { Interval = 2000 };

        public PasswordForm()
        {
            Text = "Password Manager";
            Width = 1100;
            Height = 700;
            MinimumSize = new Size(760, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            Font = Theme.Body;

            _repo = new PasswordRepository();

            // Body: everything under the blue header, with space around the edges.
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32, 24, 32, 24) };

            // Toolbar: search on the left, "Add password" on the right.
            var toolbar = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(0, 0, 0, 16) };
            searchBox = new TextBox { Dock = DockStyle.Left, Width = 380, PlaceholderText = "Search domain or username" };
            searchBox.TextChanged += (s, e) => ShowEntries();
            addButton = new Button { Text = "+  Add password", Dock = DockStyle.Right, Width = 160 };
            Theme.Primary(addButton);
            addButton.Click += Add_Click;
            toolbar.Controls.Add(searchBox);
            toolbar.Controls.Add(addButton);

            // Footer: "5 passwords saved", and short messages like "Password copied".
            countLabel = new Label { Dock = DockStyle.Bottom, Height = 36, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.MutedText, Font = Theme.Small };
            messageTimer.Tick += (s, e) => { messageTimer.Stop(); UpdateCount(); };

            grid = BuildGrid();

            // Order matters for docking: the Fill control goes in first.
            body.Controls.Add(grid);
            body.Controls.Add(countLabel);
            body.Controls.Add(toolbar);
            Controls.Add(body);
            Controls.Add(Theme.Header("Password manager"));

            LoadPasswords();
        }

        private DataGridView BuildGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Theme.Line,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 42,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
            };
            g.RowTemplate.Height = 56;

            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.HeaderRow;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.MutedText;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.HeaderRow;
            g.ColumnHeadersDefaultCellStyle.Font = Theme.BodyBold;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(12, 0, 0, 0);

            g.DefaultCellStyle.ForeColor = Theme.Text;
            g.DefaultCellStyle.SelectionBackColor = Theme.Selected;
            g.DefaultCellStyle.SelectionForeColor = Theme.Text;
            g.DefaultCellStyle.Padding = new Padding(12, 0, 0, 0);

            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "Domain", HeaderText = "Web domain", FillWeight = 120, DefaultCellStyle = { Font = Theme.BodyBold } });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "Username", HeaderText = "Username", FillWeight = 140 });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "Password", HeaderText = "Password", FillWeight = 110, DefaultCellStyle = { Font = Theme.Mono } });
            g.Columns.Add(ActionColumn("Show", Theme.Accent));
            g.Columns.Add(ActionColumn("Copy", Theme.Accent));
            g.Columns.Add(ActionColumn("Edit", Theme.Accent));
            g.Columns.Add(ActionColumn("Delete", Theme.Danger));

            foreach (DataGridViewColumn c in g.Columns)
                c.SortMode = DataGridViewColumnSortMode.NotSortable;

            g.CellContentClick += Grid_CellContentClick;
            return g;
        }

        // A narrow column of clickable text, e.g. "Edit" on every row.
        private static DataGridViewLinkColumn ActionColumn(string name, Color color)
        {
            return new DataGridViewLinkColumn
            {
                Name = name,
                HeaderText = "",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 72,
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkColor = color,
                ActiveLinkColor = color,
                VisitedLinkColor = color,
                TrackVisitedState = false
            };
        }

        // Fetch from MongoDB, then draw.
        private void LoadPasswords()
        {
            _entries = _repo.GetAll();
            ShowEntries();
        }

        // Draw the rows that match the search box.
        private void ShowEntries()
        {
            string q = searchBox.Text.Trim().ToLowerInvariant();
            var matches = _entries
                .Where(x => q == "" || x.WebDomain.ToLowerInvariant().Contains(q) || x.Username.ToLowerInvariant().Contains(q))
                .ToList();

            grid.Rows.Clear();
            foreach (var entry in matches)
            {
                bool revealed = entry.Id == _revealedId;
                int i = grid.Rows.Add(entry.WebDomain, entry.Username, revealed ? entry.Password : Mask,
                                      revealed ? "Hide" : "Show", "Copy", "Edit", "Delete");
                grid.Rows[i].Tag = entry;
            }
            grid.ClearSelection();
            UpdateCount();
        }

        private void UpdateCount()
        {
            int total = _entries.Count;
            int shown = grid.Rows.Count;

            if (total == 0)
                countLabel.Text = "No passwords saved yet. Use Add password to save your first login.";
            else if (searchBox.Text.Trim() != "")
                countLabel.Text = shown == 0 ? "No matching passwords" : $"Showing {shown} of {total}";
            else
                countLabel.Text = total == 1 ? "1 password saved" : $"{total} passwords saved";
        }

        private void ShowMessage(string message)
        {
            countLabel.Text = message;
            messageTimer.Stop();
            messageTimer.Start();
        }

        private void Grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || grid.Rows[e.RowIndex].Tag is not PasswordEntry entry)
                return;

            switch (grid.Columns[e.ColumnIndex].Name)
            {
                case "Show":
                    _revealedId = entry.Id == _revealedId ? null : entry.Id;
                    ShowEntries();
                    break;
                case "Copy":
                    Clipboard.SetText(entry.Password);
                    ShowMessage("Password copied");
                    break;
                case "Edit":
                    Edit_Click(entry);
                    break;
                case "Delete":
                    Delete_Click(entry);
                    break;
            }
        }

        private void Add_Click(object? sender, EventArgs e)
        {
            using var dialog = new EntryDialog();
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            _repo.Add(dialog.Entry);
            LoadPasswords();
            ShowMessage("Password added");
        }

        private void Edit_Click(PasswordEntry entry)
        {
            using var dialog = new EntryDialog(entry);
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            _repo.Update(dialog.Entry);
            LoadPasswords();
            ShowMessage("Changes saved");
        }

        private void Delete_Click(PasswordEntry entry)
        {
            var answer = MessageBox.Show(
                $"Delete the saved login for {entry.Username} on {entry.WebDomain}?\n\nThis can't be undone.",
                "Delete password",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes)
                return;

            _repo.DeleteById(entry.Id!);
            if (_revealedId == entry.Id) _revealedId = null;
            LoadPasswords();
            ShowMessage("Password deleted");
        }
    }

    // The "Add password" / "Edit password" pop-up from the design.
    // The three text boxes used to sit on the main window; they live here now.
    public class EntryDialog : Form
    {
        private readonly TextBox webBox;
        private readonly TextBox userBox;
        private readonly TextBox passBox;
        private readonly Label errorLabel;

        public PasswordEntry Entry { get; }

        public EntryDialog(PasswordEntry? existing = null)
        {
            bool editing = existing != null;
            Entry = new PasswordEntry
            {
                Id = existing?.Id,
                WebDomain = existing?.WebDomain ?? "",
                Username = existing?.Username ?? "",
                Password = existing?.Password ?? ""
            };

            Text = editing ? "Edit password" : "Add password";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = Theme.Body;
            ClientSize = new Size(440, 380);

            int left = 24, width = 392;
            int startY = 24;
            int verticalSpacing = 66;

            var webLabel = new Label { Text = "Web domain", Font = Theme.BodyBold, Left = left, Top = startY, Width = width };
            webBox = new TextBox { Left = left, Top = startY + 24, Width = width, PlaceholderText = "example.com", Text = Entry.WebDomain };

            var userY = startY + verticalSpacing;
            var userLabel = new Label { Text = "Username", Font = Theme.BodyBold, Left = left, Top = userY, Width = width };
            userBox = new TextBox { Left = left, Top = userY + 24, Width = width, PlaceholderText = "Username or email", Text = Entry.Username };

            var passY = userY + verticalSpacing;
            var passLabel = new Label { Text = "Password", Font = Theme.BodyBold, Left = left, Top = passY, Width = width };
            passBox = new TextBox { Left = left, Top = passY + 24, Width = width, Font = Theme.Mono, UseSystemPasswordChar = true, Text = Entry.Password };

            var showPass = new CheckBox { Text = "Show password", Left = left, Top = passY + 56, Width = 200, ForeColor = Theme.MutedText };
            showPass.CheckedChanged += (s, e) => passBox.UseSystemPasswordChar = !showPass.Checked;

            errorLabel = new Label { Left = left, Top = passY + 88, Width = width, Height = 22, ForeColor = Theme.Danger, Font = Theme.Small };

            var cancelButton = new Button { Text = "Cancel", Left = 200, Top = 316, Width = 96, Height = 40, DialogResult = DialogResult.Cancel };
            Theme.Secondary(cancelButton);

            var saveButton = new Button { Text = editing ? "Save changes" : "Add password", Left = 304, Top = 316, Width = 112, Height = 40 };
            Theme.Primary(saveButton);
            saveButton.Click += Save_Click;

            AcceptButton = saveButton;
            CancelButton = cancelButton;

            Controls.AddRange(new Control[] { webLabel, webBox, userLabel, userBox, passLabel, passBox, showPass, errorLabel, cancelButton, saveButton });
        }

        private void Save_Click(object? sender, EventArgs e)
        {
            string domain = CleanDomain(webBox.Text);
            string username = userBox.Text.Trim();

            if (domain == "" || username == "" || passBox.Text == "")
            {
                errorLabel.Text = "Enter a web domain, username and password.";
                return;
            }

            Entry.WebDomain = domain;
            Entry.Username = username;
            Entry.Password = passBox.Text;
            DialogResult = DialogResult.OK; // closes the pop-up
        }

        // "https://www.GitHub.com/login" -> "github.com"
        private static string CleanDomain(string value)
        {
            string d = value.Trim().ToLowerInvariant();
            int scheme = d.IndexOf("://", StringComparison.Ordinal);
            if (scheme >= 0) d = d.Substring(scheme + 3);
            if (d.StartsWith("www.")) d = d.Substring(4);
            int end = d.IndexOfAny(new[] { '/', '?', '#' });
            return end >= 0 ? d.Substring(0, end) : d;
        }
    }

    // Colours and fonts shared by every window, taken from the new design.
    internal static class Theme
    {
        public static readonly Color Accent = ColorTranslator.FromHtml("#0B3BF0");
        public static readonly Color AccentHover = ColorTranslator.FromHtml("#082BB5");
        public static readonly Color Background = ColorTranslator.FromHtml("#F3F5F9");
        public static readonly Color HeaderRow = ColorTranslator.FromHtml("#F8F9FC");
        public static readonly Color Border = ColorTranslator.FromHtml("#DDE2EA");
        public static readonly Color Line = ColorTranslator.FromHtml("#E7EAF0");
        public static readonly Color Selected = ColorTranslator.FromHtml("#E8EDFF");
        public static readonly Color Text = ColorTranslator.FromHtml("#111827");
        public static readonly Color MutedText = ColorTranslator.FromHtml("#4B5563");
        public static readonly Color Danger = ColorTranslator.FromHtml("#B42318");

        public static readonly Font Body = new Font("Segoe UI", 10F);
        public static readonly Font BodyBold = new Font("Segoe UI Semibold", 10F);
        public static readonly Font Small = new Font("Segoe UI", 9F);
        public static readonly Font Title = new Font("Segoe UI Semibold", 15F);
        public static readonly Font Mono = new Font("Consolas", 10F);

        // Blue filled button, like "Add password" in the design.
        public static void Primary(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = AccentHover;
            b.BackColor = Accent;
            b.ForeColor = Color.White;
            b.Font = BodyBold;
            b.Cursor = Cursors.Hand;
        }

        // White outlined button, like "Cancel".
        public static void Secondary(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#8A94A6");
            b.FlatAppearance.MouseOverBackColor = Background;
            b.BackColor = Color.White;
            b.ForeColor = Text;
            b.Font = BodyBold;
            b.Cursor = Cursors.Hand;
        }

        // The blue bar across the top of a window.
        public static Panel Header(string title)
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Accent, Padding = new Padding(32, 0, 32, 0) };
            header.Controls.Add(new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.White,
                Font = Title
            });
            return header;
        }
    }
}