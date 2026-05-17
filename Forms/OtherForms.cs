using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using Sales.Data;
using Sales.Security;

namespace Sales.Forms
{
    // ============== CUSTOMERS ==============
    public class CustomersForm : Form
    {
        private readonly DataGridView grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AllowUserToAddRows = false, MultiSelect = false };

        public CustomersForm()
        {
            Text = "Клиенты"; Width = 950; Height = 550; StartPosition = FormStartPosition.CenterScreen;

            var pnl = new Panel { Dock = DockStyle.Top, Height = 50 };
            var btnNew = new Button { Text = "Новый клиент", Left = 10, Top = 13, Width = 130 };
            btnNew.Click += (s, e) => { new CustomerEditForm(0).ShowDialog(); Load_(); };
            var btnEdit = new Button { Text = "Редактировать", Left = 150, Top = 13, Width = 130 };
            btnEdit.Click += (s, e) => { if (grid.CurrentRow != null)
                { new CustomerEditForm(Convert.ToInt32(grid.CurrentRow.Cells["customer_id"].Value)).ShowDialog(); Load_(); } };
            var btnRefresh = new Button { Text = "Обновить", Left = 290, Top = 13, Width = 100 };
            btnRefresh.Click += (s, e) => Load_();
            pnl.Controls.AddRange(new Control[] { btnNew, btnEdit, btnRefresh });

            Controls.Add(grid); Controls.Add(pnl);
            Load += (s, e) => Load_();
        }

        private void Load_()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                using (var da = new MySqlDataAdapter(
                    "SELECT customer_id, full_name, phone, email, customer_type, address FROM customers ORDER BY full_name", conn))
                { var dt = new DataTable(); da.Fill(dt); grid.DataSource = dt; }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }
    }

    public class CustomerEditForm : Form
    {
        private readonly int _id;
        private readonly TextBox txtName = new TextBox { Width = 280 };
        private readonly TextBox txtPhone = new TextBox { Width = 280 };
        private readonly TextBox txtEmail = new TextBox { Width = 280 };
        private readonly ComboBox cboType = new ComboBox { Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox txtAddress = new TextBox { Width = 280, Multiline = true, Height = 50 };

        public CustomerEditForm(int customerId)
        {
            _id = customerId;
            Text = customerId == 0 ? "Новый клиент" : "Редактирование клиента";
            Width = 460; Height = 360;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false; MinimizeBox = false;

            int t = 20;
            Controls.Add(new Label { Text = "ФИО / Название:", Left = 20, Top = t + 3, AutoSize = true });
            txtName.Left = 140; txtName.Top = t; Controls.Add(txtName); t += 35;
            Controls.Add(new Label { Text = "Телефон:", Left = 20, Top = t + 3, AutoSize = true });
            txtPhone.Left = 140; txtPhone.Top = t; Controls.Add(txtPhone); t += 35;
            Controls.Add(new Label { Text = "Email:", Left = 20, Top = t + 3, AutoSize = true });
            txtEmail.Left = 140; txtEmail.Top = t; Controls.Add(txtEmail); t += 35;
            Controls.Add(new Label { Text = "Тип:", Left = 20, Top = t + 3, AutoSize = true });
            cboType.Left = 140; cboType.Top = t;
            cboType.Items.AddRange(new object[] { "individual", "company" });
            cboType.SelectedIndex = 0;
            Controls.Add(cboType); t += 35;
            Controls.Add(new Label { Text = "Адрес:", Left = 20, Top = t + 3, AutoSize = true });
            txtAddress.Left = 140; txtAddress.Top = t; Controls.Add(txtAddress);

            var btnOk = new Button { Text = "Сохранить", Left = 140, Top = 270, Width = 120 };
            btnOk.Click += (s, e) => Save();
            var btnCancel = new Button { Text = "Отмена", Left = 270, Top = 270, Width = 100, DialogResult = DialogResult.Cancel };
            Controls.Add(btnOk); Controls.Add(btnCancel);

            Load += (s, e) => { if (_id != 0) LoadData(); };
        }

        private void LoadData()
        {
            using (var conn = DBConnection.GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand("SELECT * FROM customers WHERE customer_id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", _id);
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            txtName.Text    = rd["full_name"].ToString();
                            txtPhone.Text   = rd["phone"]?.ToString();
                            txtEmail.Text   = rd["email"]?.ToString();
                            cboType.SelectedItem = rd["customer_type"].ToString();
                            txtAddress.Text = rd["address"]?.ToString();
                        }
                    }
                }
            }
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text)) { MessageBox.Show("Введите ФИО/название"); return; }
            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    if (_id == 0)
                    {
                        using (var cmd = new MySqlCommand("sp_register_customer", conn) { CommandType = CommandType.StoredProcedure })
                        {
                            cmd.Parameters.AddWithValue("@p_full_name",     txtName.Text.Trim());
                            cmd.Parameters.AddWithValue("@p_phone",         (object)txtPhone.Text ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@p_email",         string.IsNullOrWhiteSpace(txtEmail.Text) ? DBNull.Value : (object)txtEmail.Text);
                            cmd.Parameters.AddWithValue("@p_customer_type", cboType.SelectedItem.ToString());
                            cmd.Parameters.AddWithValue("@p_address",       (object)txtAddress.Text ?? DBNull.Value);
                            var outId = new MySqlParameter("@p_new_id", MySqlDbType.Int32) { Direction = ParameterDirection.Output };
                            cmd.Parameters.Add(outId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (var cmd = new MySqlCommand(
                            "UPDATE customers SET full_name=@n, phone=@p, email=@e, customer_type=@t, address=@a WHERE customer_id=@id", conn))
                        {
                            cmd.Parameters.AddWithValue("@n", txtName.Text.Trim());
                            cmd.Parameters.AddWithValue("@p", (object)txtPhone.Text ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@e", string.IsNullOrWhiteSpace(txtEmail.Text) ? DBNull.Value : (object)txtEmail.Text);
                            cmd.Parameters.AddWithValue("@t", cboType.SelectedItem.ToString());
                            cmd.Parameters.AddWithValue("@a", (object)txtAddress.Text ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@id", _id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (MySqlException ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }

    // ============== PRODUCTS ==============
    public class ProductsForm : Form
    {
        private readonly DataGridView grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AllowUserToAddRows = false, MultiSelect = false };

        public ProductsForm()
        {
            Text = "Товары и услуги"; Width = 950; Height = 550; StartPosition = FormStartPosition.CenterScreen;

            var pnl = new Panel { Dock = DockStyle.Top, Height = 50 };
            if (AppSession.IsAdmin)
            {
                var btnNew = new Button { Text = "Новый", Left = 10, Top = 13, Width = 100 };
                btnNew.Click += (s, e) => { new ProductEditForm(0).ShowDialog(); Load_(); };
                var btnEdit = new Button { Text = "Редактировать", Left = 120, Top = 13, Width = 130 };
                btnEdit.Click += (s, e) => { if (grid.CurrentRow != null)
                    { new ProductEditForm(Convert.ToInt32(grid.CurrentRow.Cells["product_id"].Value)).ShowDialog(); Load_(); } };
                pnl.Controls.AddRange(new Control[] { btnNew, btnEdit });
            }
            var btnRefresh = new Button { Text = "Обновить", Left = 260, Top = 13, Width = 100 };
            btnRefresh.Click += (s, e) => Load_();
            pnl.Controls.Add(btnRefresh);

            Controls.Add(grid); Controls.Add(pnl);
            Load += (s, e) => Load_();
        }

        private void Load_()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                using (var da = new MySqlDataAdapter(
                    @"SELECT p.product_id, c.name AS category, p.name, p.price, p.unit, p.is_service, p.in_stock
                      FROM products p JOIN categories c ON p.category_id = c.category_id
                      ORDER BY c.name, p.name", conn))
                { var dt = new DataTable(); da.Fill(dt); grid.DataSource = dt; }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }
    }

    public class ProductEditForm : Form
    {
        private readonly int _id;
        private readonly ComboBox cboCat = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox txtName = new TextBox { Width = 250 };
        private readonly NumericUpDown numPrice = new NumericUpDown { Width = 120, Maximum = 9999999, DecimalPlaces = 2 };
        private readonly TextBox txtUnit = new TextBox { Width = 80, Text = "шт" };
        private readonly CheckBox chkService = new CheckBox { Text = "Услуга", AutoSize = true };
        private readonly NumericUpDown numStock = new NumericUpDown { Width = 120, Maximum = 999999 };

        public ProductEditForm(int productId)
        {
            _id = productId;
            Text = productId == 0 ? "Новый товар/услуга" : "Редактирование";
            Width = 460; Height = 340;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false; MinimizeBox = false;

            int t = 20;
            Controls.Add(new Label { Text = "Категория:", Left = 20, Top = t + 3, AutoSize = true });
            cboCat.Left = 130; cboCat.Top = t; Controls.Add(cboCat); t += 35;
            Controls.Add(new Label { Text = "Наименование:", Left = 20, Top = t + 3, AutoSize = true });
            txtName.Left = 130; txtName.Top = t; Controls.Add(txtName); t += 35;
            Controls.Add(new Label { Text = "Цена:", Left = 20, Top = t + 3, AutoSize = true });
            numPrice.Left = 130; numPrice.Top = t; Controls.Add(numPrice); t += 35;
            Controls.Add(new Label { Text = "Ед. изм:", Left = 20, Top = t + 3, AutoSize = true });
            txtUnit.Left = 130; txtUnit.Top = t; Controls.Add(txtUnit); t += 35;
            chkService.Left = 130; chkService.Top = t; Controls.Add(chkService); t += 35;
            Controls.Add(new Label { Text = "Остаток:", Left = 20, Top = t + 3, AutoSize = true });
            numStock.Left = 130; numStock.Top = t; Controls.Add(numStock);

            var btnOk = new Button { Text = "Сохранить", Left = 130, Top = 250, Width = 120 };
            btnOk.Click += (s, e) => Save();
            var btnCancel = new Button { Text = "Отмена", Left = 260, Top = 250, Width = 100, DialogResult = DialogResult.Cancel };
            Controls.Add(btnOk); Controls.Add(btnCancel);

            Load += (s, e) => { LoadCategories(); if (_id != 0) LoadData(); };
        }

        private void LoadCategories()
        {
            using (var conn = DBConnection.GetConnection())
            using (var da = new MySqlDataAdapter("SELECT category_id, name FROM categories ORDER BY name", conn))
            {
                var dt = new DataTable(); da.Fill(dt);
                cboCat.DataSource = dt;
                cboCat.DisplayMember = "name";
                cboCat.ValueMember   = "category_id";
            }
        }

        private void LoadData()
        {
            using (var conn = DBConnection.GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand("SELECT * FROM products WHERE product_id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", _id);
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            cboCat.SelectedValue = Convert.ToInt32(rd["category_id"]);
                            txtName.Text = rd["name"].ToString();
                            numPrice.Value = Convert.ToDecimal(rd["price"]);
                            txtUnit.Text = rd["unit"].ToString();
                            chkService.Checked = Convert.ToInt32(rd["is_service"]) == 1;
                            numStock.Value = Convert.ToInt32(rd["in_stock"]);
                        }
                    }
                }
            }
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text)) { MessageBox.Show("Введите название"); return; }
            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    string sql = _id == 0
                        ? "INSERT INTO products(category_id, name, price, unit, is_service, in_stock) VALUES (@c, @n, @p, @u, @s, @st)"
                        : "UPDATE products SET category_id=@c, name=@n, price=@p, unit=@u, is_service=@s, in_stock=@st WHERE product_id=@id";
                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@c",  Convert.ToInt32(cboCat.SelectedValue));
                        cmd.Parameters.AddWithValue("@n",  txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@p",  numPrice.Value);
                        cmd.Parameters.AddWithValue("@u",  txtUnit.Text.Trim());
                        cmd.Parameters.AddWithValue("@s",  chkService.Checked ? 1 : 0);
                        cmd.Parameters.AddWithValue("@st", (int)numStock.Value);
                        if (_id != 0) cmd.Parameters.AddWithValue("@id", _id);
                        cmd.ExecuteNonQuery();
                    }
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (MySqlException ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }

    // ============== CATEGORIES (admin only) ==============
    public class CategoriesForm : Form
    {
        private readonly DataGridView grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };

        public CategoriesForm()
        {
            Text = "Категории"; Width = 700; Height = 450; StartPosition = FormStartPosition.CenterScreen;
            var pnl = new Panel { Dock = DockStyle.Top, Height = 50 };
            var btnRefresh = new Button { Text = "Обновить", Left = 10, Top = 13, Width = 100 };
            btnRefresh.Click += (s, e) => Load_();
            pnl.Controls.Add(btnRefresh);
            Controls.Add(grid); Controls.Add(pnl);
            Load += (s, e) => Load_();
        }
        private void Load_()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                using (var da = new MySqlDataAdapter("SELECT * FROM categories ORDER BY name", conn))
                { var dt = new DataTable(); da.Fill(dt); grid.DataSource = dt; }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }
    }

    // ============== USERS (admin only) ==============
    public class UsersForm : Form
    {
        private readonly DataGridView grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AllowUserToAddRows = false };

        public UsersForm()
        {
            Text = "Пользователи"; Width = 900; Height = 500; StartPosition = FormStartPosition.CenterScreen;
            var pnl = new Panel { Dock = DockStyle.Top, Height = 50 };
            var btnNew = new Button { Text = "Новый пользователь", Left = 10, Top = 13, Width = 160 };
            btnNew.Click += (s, e) => { new UserEditForm().ShowDialog(); Load_(); };
            var btnRefresh = new Button { Text = "Обновить", Left = 180, Top = 13, Width = 100 };
            btnRefresh.Click += (s, e) => Load_();
            pnl.Controls.AddRange(new Control[] { btnNew, btnRefresh });
            Controls.Add(grid); Controls.Add(pnl);
            Load += (s, e) => Load_();
        }

        private void Load_()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                using (var da = new MySqlDataAdapter(
                    @"SELECT u.user_id, u.login, u.full_name, u.email, r.role_name, u.is_active, u.created_at
                      FROM users u JOIN roles r ON u.role_id = r.role_id ORDER BY u.login", conn))
                { var dt = new DataTable(); da.Fill(dt); grid.DataSource = dt; }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }
    }

    public class UserEditForm : Form
    {
        private readonly TextBox txtLogin = new TextBox { Width = 250 };
        private readonly TextBox txtPassword = new TextBox { Width = 250, UseSystemPasswordChar = true };
        private readonly TextBox txtName = new TextBox { Width = 250 };
        private readonly TextBox txtEmail = new TextBox { Width = 250 };
        private readonly ComboBox cboRole = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };

        public UserEditForm()
        {
            Text = "Регистрация пользователя"; Width = 460; Height = 320;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false; MinimizeBox = false;

            int t = 20;
            Controls.Add(new Label { Text = "Логин:",   Left = 20, Top = t + 3, AutoSize = true }); txtLogin.Left = 130; txtLogin.Top = t; Controls.Add(txtLogin); t += 35;
            Controls.Add(new Label { Text = "Пароль:",  Left = 20, Top = t + 3, AutoSize = true }); txtPassword.Left = 130; txtPassword.Top = t; Controls.Add(txtPassword); t += 35;
            Controls.Add(new Label { Text = "ФИО:",     Left = 20, Top = t + 3, AutoSize = true }); txtName.Left = 130; txtName.Top = t; Controls.Add(txtName); t += 35;
            Controls.Add(new Label { Text = "Email:",   Left = 20, Top = t + 3, AutoSize = true }); txtEmail.Left = 130; txtEmail.Top = t; Controls.Add(txtEmail); t += 35;
            Controls.Add(new Label { Text = "Роль:",    Left = 20, Top = t + 3, AutoSize = true }); cboRole.Left = 130; cboRole.Top = t; Controls.Add(cboRole);

            var btnOk = new Button { Text = "Создать", Left = 130, Top = 230, Width = 120 };
            btnOk.Click += (s, e) => Save();
            var btnCancel = new Button { Text = "Отмена", Left = 260, Top = 230, Width = 100, DialogResult = DialogResult.Cancel };
            Controls.Add(btnOk); Controls.Add(btnCancel);

            Load += (s, e) => LoadRoles();
        }

        private void LoadRoles()
        {
            using (var conn = DBConnection.GetConnection())
            using (var da = new MySqlDataAdapter("SELECT role_id, role_name FROM roles ORDER BY role_id", conn))
            {
                var dt = new DataTable(); da.Fill(dt);
                cboRole.DataSource = dt;
                cboRole.DisplayMember = "role_name";
                cboRole.ValueMember   = "role_id";
            }
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
            { MessageBox.Show("Заполните логин и пароль"); return; }

            try
            {
                var salt = PasswordHelper.GenerateSalt();
                var hash = PasswordHelper.HashPassword(txtPassword.Text, salt);

                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("sp_register_user", conn) { CommandType = CommandType.StoredProcedure })
                    {
                        cmd.Parameters.AddWithValue("@p_login",     txtLogin.Text.Trim());
                        cmd.Parameters.AddWithValue("@p_salt",      salt);
                        cmd.Parameters.AddWithValue("@p_hash",      hash);
                        cmd.Parameters.AddWithValue("@p_full_name", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@p_email",     txtEmail.Text.Trim());
                        cmd.Parameters.AddWithValue("@p_role_id",   Convert.ToInt32(cboRole.SelectedValue));
                        var outId = new MySqlParameter("@p_new_id", MySqlDbType.Int32) { Direction = ParameterDirection.Output };
                        cmd.Parameters.Add(outId);
                        cmd.ExecuteNonQuery();
                        MessageBox.Show($"Пользователь создан, ID = {outId.Value}", "Успех");
                    }
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (MySqlException ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }

    // ============== REPORTS ==============
    public class ReportsForm : Form
    {
        private readonly DataGridView grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false };
        private readonly ComboBox cboReport = new ComboBox { Width = 350, DropDownStyle = ComboBoxStyle.DropDownList };

        public ReportsForm()
        {
            Text = "Отчёты по продажам"; Width = 950; Height = 550; StartPosition = FormStartPosition.CenterScreen;
            var pnl = new Panel { Dock = DockStyle.Top, Height = 50 };
            pnl.Controls.Add(new Label { Text = "Отчёт:", Left = 10, Top = 18, AutoSize = true });
            cboReport.Left = 60; cboReport.Top = 14;
            cboReport.Items.AddRange(new object[] {
                "Продажи по категориям (агрегат)",
                "Активные менеджеры (GROUP BY HAVING)",
                "Заказы без позиций (LEFT JOIN IS NULL)"
            });
            cboReport.SelectedIndex = 0;
            cboReport.SelectedIndexChanged += (s, e) => Load_();
            pnl.Controls.Add(cboReport);

            var btnRefresh = new Button { Text = "Обновить", Left = 420, Top = 13, Width = 100 };
            btnRefresh.Click += (s, e) => Load_();
            pnl.Controls.Add(btnRefresh);

            Controls.Add(grid); Controls.Add(pnl);
            Load += (s, e) => Load_();
        }

        private void Load_()
        {
            string sql;
            switch (cboReport.SelectedIndex)
            {
                case 1: sql = @"SELECT u.full_name AS manager, COUNT(o.order_id) AS orders_cnt, SUM(o.total_amount) AS revenue
                                FROM users u LEFT JOIN orders o ON u.user_id = o.manager_id
                                WHERE u.role_id = 2
                                GROUP BY u.user_id, u.full_name
                                HAVING COUNT(o.order_id) > 0
                                ORDER BY revenue DESC"; break;
                case 2: sql = @"SELECT o.order_id, o.order_date, o.status, c.full_name AS customer
                                FROM orders o JOIN customers c ON o.customer_id = c.customer_id
                                LEFT JOIN order_items oi ON o.order_id = oi.order_id
                                WHERE oi.item_id IS NULL"; break;
                default: sql = "SELECT * FROM v_sales_by_category"; break;
            }
            try
            {
                using (var conn = DBConnection.GetConnection())
                using (var da = new MySqlDataAdapter(sql, conn))
                { var dt = new DataTable(); da.Fill(dt); grid.DataSource = dt; }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }
    }
}
