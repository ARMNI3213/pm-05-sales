using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using Sales.Data;
using Sales.Security;

namespace Sales.Forms
{
    public class LoginForm : Form
    {
        private readonly TextBox txtLogin    = new TextBox { Width = 200 };
        private readonly TextBox txtPassword = new TextBox { Width = 200, UseSystemPasswordChar = true };
        private readonly Label   lblError    = new Label   { ForeColor = Color.DarkRed, AutoSize = true };

        public LoginForm()
        {
            Text = "Анализ продаж — вход в систему";
            Width = 380;
            Height = 260;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;

            var lblHead = new Label { Text = "Вход в систему", Font = new Font("Segoe UI", 12, FontStyle.Bold),
                                       AutoSize = true, Left = 130, Top = 15 };
            var l1 = new Label { Text = "Логин:",  Left = 30, Top = 60, AutoSize = true };
            var l2 = new Label { Text = "Пароль:", Left = 30, Top = 95, AutoSize = true };
            txtLogin.Left = 110; txtLogin.Top = 57;
            txtPassword.Left = 110; txtPassword.Top = 92;
            lblError.Left = 30; lblError.Top = 130;

            var btnOk = new Button { Text = "Войти",  Left = 110, Top = 165, Width = 100, DialogResult = DialogResult.None };
            var btnCancel = new Button { Text = "Отмена", Left = 220, Top = 165, Width = 90,  DialogResult = DialogResult.Cancel };

            btnOk.Click += (s, e) => TryLogin();
            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[] { lblHead, l1, l2, txtLogin, txtPassword, lblError, btnOk, btnCancel });
        }

        private void TryLogin()
        {
            lblError.Text = "";
            if (string.IsNullOrWhiteSpace(txtLogin.Text)) { lblError.Text = "Введите логин"; return; }

            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    var sql = @"SELECT u.user_id, u.password_salt, u.password_hash, u.full_name, u.is_active, r.role_name
                                FROM users u JOIN roles r ON u.role_id = r.role_id
                                WHERE u.login = @login";
                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@login", txtLogin.Text.Trim());
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) { lblError.Text = "Пользователь не найден"; return; }
                            if (Convert.ToInt32(rd["is_active"]) == 0) { lblError.Text = "Учётная запись заблокирована"; return; }

                            var salt = rd["password_salt"].ToString();
                            var hash = rd["password_hash"].ToString();
                            if (!PasswordHelper.VerifyPassword(txtPassword.Text, salt, hash))
                            { lblError.Text = "Неверный пароль"; return; }

                            AppSession.UserId   = Convert.ToInt32(rd["user_id"]);
                            AppSession.Login    = txtLogin.Text.Trim();
                            AppSession.FullName = rd["full_name"].ToString();
                            AppSession.Role     = rd["role_name"].ToString();
                        }
                    }
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex) { lblError.Text = "Ошибка БД: " + ex.Message; }
        }
    }
}
