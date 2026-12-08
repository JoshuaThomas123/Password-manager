using System;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using PasswordManager.Data;

namespace PasswordManager
{
    // Stored in MongoDB. Only a salted hash is kept, never the master password itself.
    public class MasterPassword
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public string Hash { get; set; } = "";
        public string Salt { get; set; } = "";
    }

    // The window you must get past before the password list opens.
    // First run: create a master password. After that: enter it to unlock.
    public class Requirement : Form
    {
        private const int MinLength = 8;
        private const int Iterations = 100_000;

        private readonly PasswordRepository _repo;
        private readonly MasterPassword? _master;

        private readonly TextBox passBox;
        private readonly TextBox? confirmBox;
        private readonly Label errorLabel;

        public Requirement()
        {
            _repo = new PasswordRepository();
            _master = _repo.GetMasterPassword();
            bool firstRun = _master == null;

            Text = "Password Manager";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = Theme.Body;
            ClientSize = new Size(420, firstRun ? 340 : 300);

            int left = 32, width = 356;
            int y = 64 + 28;

            var heading = new Label
            {
                Text = firstRun ? "Create a master password" : "Enter your master password",
                Font = Theme.BodyBold,
                ForeColor = Theme.Text,
                Left = left,
                Top = y,
                Width = width,
                Height = 24
            };
            y += 28;

            var hint = new Label
            {
                Text = firstRun ? $"You'll need it every time you open the app. Use at least {MinLength} characters."
                                : "Your saved passwords are locked until you do.",
                ForeColor = Theme.MutedText,
                Font = Theme.Small,
                Left = left,
                Top = y,
                Width = width,
                Height = 36
            };
            y += 46;

            passBox = new TextBox { Left = left, Top = y, Width = width, UseSystemPasswordChar = true, PlaceholderText = "Master password" };
            y += 40;

            if (firstRun)
            {
                confirmBox = new TextBox { Left = left, Top = y, Width = width, UseSystemPasswordChar = true, PlaceholderText = "Type it again" };
                y += 40;
            }

            errorLabel = new Label { Left = left, Top = y, Width = width, Height = 22, ForeColor = Theme.Danger, Font = Theme.Small };
            y += 30;

            var unlockButton = new Button { Text = firstRun ? "Create and open" : "Unlock", Left = left, Top = y, Width = width, Height = 40 };
            Theme.Primary(unlockButton);
            unlockButton.Click += Unlock_Click;
            AcceptButton = unlockButton;

            Controls.Add(heading);
            Controls.Add(hint);
            Controls.Add(passBox);
            if (confirmBox != null) Controls.Add(confirmBox);
            Controls.Add(errorLabel);
            Controls.Add(unlockButton);
            Controls.Add(Theme.Header("Password manager"));
        }

        private void Unlock_Click(object? sender, EventArgs e)
        {
            if (_master == null)
            {
                // First run: check and save a new master password.
                if (passBox.Text.Length < MinLength)
                {
                    errorLabel.Text = $"Use at least {MinLength} characters.";
                    return;
                }
                if (passBox.Text != confirmBox!.Text)
                {
                    errorLabel.Text = "The two passwords don't match.";
                    return;
                }

                byte[] salt = RandomNumberGenerator.GetBytes(16);
                _repo.SaveMasterPassword(new MasterPassword
                {
                    Salt = Convert.ToBase64String(salt),
                    Hash = Convert.ToBase64String(HashPassword(passBox.Text, salt))
                });
                DialogResult = DialogResult.OK; // closes this window
                return;
            }

            // Later runs: compare against the stored hash.
            byte[] storedSalt = Convert.FromBase64String(_master.Salt);
            byte[] storedHash = Convert.FromBase64String(_master.Hash);

            if (CryptographicOperations.FixedTimeEquals(HashPassword(passBox.Text, storedSalt), storedHash))
            {
                DialogResult = DialogResult.OK;
            }
            else
            {
                errorLabel.Text = "Incorrect password. Try again.";
                passBox.Clear();
                passBox.Focus();
            }
        }

        private static byte[] HashPassword(string password, byte[] salt)
        {
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        }
    }
}