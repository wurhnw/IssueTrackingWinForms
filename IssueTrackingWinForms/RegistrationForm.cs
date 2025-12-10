using System;
using System.Windows.Forms;

namespace IssueTrackingWinForms
{
    public partial class RegistrationForm : Form
    {
        private TextBox txtLogin;
        private TextBox txtPassword;
        private ComboBox cbRole;
        private Button btnRegister;
        private Button btnCancel;

        public RegistrationForm()
        {
            InitializeComponentCustom();
        }

        private void InitializeComponentCustom()
        {
            this.Text = "Регистрация пользователя";
            this.Width = 320;
            this.Height = 230;
            this.StartPosition = FormStartPosition.CenterParent;

            txtLogin = new TextBox { Left = 20, Top = 30, Width = 260 };
            txtPassword = new TextBox { Left = 20, Top = 80, Width = 260, UseSystemPasswordChar = true };
            cbRole = new ComboBox { Left = 20, Top = 130, Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            cbRole.Items.Add(UserRole.Admin);
            cbRole.Items.Add(UserRole.Librarian);
            cbRole.Items.Add(UserRole.Reader);
            cbRole.SelectedIndex = 2; // по умолчанию Reader

            btnRegister = new Button { Left = 20, Top = 170, Width = 120, Text = "Зарегистрировать" };
            btnCancel = new Button { Left = 160, Top = 170, Width = 120, Text = "Отмена" };

            btnRegister.Click += BtnRegister_Click;
            btnCancel.Click += delegate { this.Close(); };

            this.Controls.Add(new Label { Left = 20, Top = 10, Text = "Логин" });
            this.Controls.Add(txtLogin);
            this.Controls.Add(new Label { Left = 20, Top = 60, Text = "Пароль" });
            this.Controls.Add(txtPassword);
            this.Controls.Add(new Label { Left = 20, Top = 110, Text = "Роль" });
            this.Controls.Add(cbRole);
            this.Controls.Add(btnRegister);
            this.Controls.Add(btnCancel);
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password) || cbRole.SelectedItem == null)
            {
                MessageBox.Show("Заполните логин, пароль и роль.");
                return;
            }

            // проверка, что логин ещё не занят
            foreach (var u in AuthService.Users)
            {
                if (u.Login == login)
                {
                    MessageBox.Show("Пользователь с таким логином уже существует.");
                    return;
                }
            }

            int newId = AuthService.Users.Count == 0 ? 1 : AuthService.Users[AuthService.Users.Count - 1].Id + 1;

            AuthUser newUser = new AuthUser
            {
                Id = newId,
                Login = login,
                PasswordHash = AuthService.HashPassword(password),
                Role = (UserRole)cbRole.SelectedItem
            };

            AuthService.Users.Add(newUser);   // добавили в «таблицу пользователей»[web:112]

            MessageBox.Show("Пользователь зарегистрирован.");
            this.Close();
        }
    }
}
