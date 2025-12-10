using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Text;

namespace IssueTrackingWinForms
{
    public enum UserRole
    {
        Admin,
        Librarian,
        Reader
    }

    public class AuthUser
    {
        public int Id { get; set; }
        public Guid SessionToken { get; set; }
        public string Login { get; set; } = "";
        public string PasswordHash { get; set; } = "";   // было Password
        public UserRole Role { get; set; }
    }


    public static class AuthService
    {
        public static List<AuthUser> Users = new List<AuthUser>
    {
        new AuthUser { Id = 1, Login = "admin", PasswordHash = HashPassword("admin"), Role = UserRole.Admin },
        new AuthUser { Id = 2, Login = "lib",   PasswordHash = HashPassword("lib"),   Role = UserRole.Librarian },
        new AuthUser { Id = 3, Login = "user",  PasswordHash = HashPassword("user"),  Role = UserRole.Reader }
    };

        public static string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in bytes)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static AuthUser Login(string login, string password)
        {
            string hash = HashPassword(password);
            AuthUser user = Users.FirstOrDefault(u => u.Login == login && u.PasswordHash == hash);
            if (user != null)
                user.SessionToken = Guid.NewGuid();  // выдали токен сеанса
            return user;
        }

    }


    public partial class LoginForm : Form
    {
        private TextBox txtLogin;
        private TextBox txtPassword;
        private Button btnLogin;

        public AuthUser LoggedInUser { get; private set; }

        public LoginForm()
        {
            InitializeComponentCustom();
        }

        private void InitializeComponentCustom()
        {
            this.Text = "Вход";
            this.Width = 300;
            this.Height = 180;
            this.StartPosition = FormStartPosition.CenterScreen;

            txtLogin = new TextBox { Left = 20, Top = 20, Width = 240 };
            txtPassword = new TextBox { Left = 20, Top = 60, Width = 240, UseSystemPasswordChar = true };
            btnLogin = new Button { Left = 20, Top = 100, Width = 240, Text = "Войти" };
            btnLogin.Click += BtnLogin_Click;

            this.Controls.Add(new Label { Left = 20, Top = 0, Text = "Логин" });
            this.Controls.Add(txtLogin);
            this.Controls.Add(new Label { Left = 20, Top = 40, Text = "Пароль" });
            this.Controls.Add(txtPassword);
            this.Controls.Add(btnLogin);

            Button btnRegister = new Button { Left = 20, Top = 130, Width = 240, Text = "Регистрация" };
            btnRegister.Click += BtnRegister_Click;
            this.Controls.Add(btnRegister);
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            AuthUser user = AuthService.Login(txtLogin.Text.Trim(), txtPassword.Text);
            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль");
                return;
            }

            LoggedInUser = user;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            using (RegistrationForm reg = new RegistrationForm())
            {
                reg.ShowDialog(this);
            }
        }
    }
}

