using System;
using System.Windows.Forms;

namespace IssueTrackingWinForms
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (LoginForm login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK || login.LoggedInUser == null)
                    return;

                Application.Run(new MainForm(login.LoggedInUser));
            }
        }
    }
}



