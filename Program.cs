using System;
using System.Windows.Forms;

namespace PasswordManager
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            try
            {
                // NEW: ask for the master password before opening the app.
                using (var login = new Requirement())
                {
                    if (login.ShowDialog() != DialogResult.OK)
                        return;
                }

                Application.Run(new PasswordForm());
            }
            catch (TimeoutException)
            {
                MessageBox.Show(
                    "Couldn't connect to MongoDB at localhost:27017.\n\nStart it with: docker compose up -d",
                    "Password Manager",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}