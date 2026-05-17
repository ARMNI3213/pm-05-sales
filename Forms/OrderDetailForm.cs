using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using Sales.Data;

namespace Sales.Forms
{
    public class OrderDetailForm : Form
    {
        private readonly int _orderId;
        private readonly DataGridView grid = new DataGridView();
        private readonly Label lblInfo = new Label { AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
        private readonly ComboBox cboProduct = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown numQty = new NumericUpDown { Width = 80, Minimum = 1, Maximum = 1000, Value = 1 };
        private readonly ComboBox cboNewStatus = new ComboBox { Width = 140 };

        public OrderDetailForm(int orderId)
        {
            _orderId = orderId;
            Text = $"Заказ №{orderId} — детали";
            Width = 900;
            Height = 600;
            StartPosition = FormStartPosition.CenterScreen;

            lblInfo.Left = 15; lblInfo.Top = 15;
            Controls.Add(lblInfo);

            Controls.Add(new Label { Text = "Товар:", Left = 15, Top = 60, AutoSize = true });
            cboProduct.Left = 70; cboProduct.Top = 57; Controls.Add(cboProduct);

            Controls.Add(new Label { Text = "Кол-во:", Left = 340, Top = 60, AutoSize = true });
            numQty.Left = 400; numQty.Top = 57; Controls.Add(numQty);

            var btnAdd = new Button { Text = "Добавить позицию", Left = 500, Top = 56, Width = 160 };
            btnAdd.Click += (s, e) => AddItem();
            Controls.Add(btnAdd);

            grid.Left = 15; grid.Top = 100; grid.Width = 850; grid.Height = 320;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.AllowUserToAddRows = false;
            Controls.Add(grid);

            Controls.Add(new Label { Text = "Сменить статус на:", Left = 15, Top = 440, AutoSize = true });
            cboNewStatus.Left = 130; cboNewStatus.Top = 437;
            cboNewStatus.Items.AddRange(new object[] { "paid", "shipped", "completed", "cancelled" });
            Controls.Add(cboNewStatus);

            var btnStatus = new Button { Text = "Сменить статус", Left = 280, Top = 436, Width = 140 };
            btnStatus.Click += (s, e) => ChangeStatus();
            Controls.Add(btnStatus);

            var btnClose = new Button { Text = "Закрыть", Left = 700, Top = 436, Width = 100, DialogResult = DialogResult.OK };
            Controls.Add(btnClose);

            Load += (s, e) => { LoadProducts(); LoadInfo(); LoadItems(); };
        }

        private void LoadProducts()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                using (var da = new MySqlDataAdapter(
                    "SELECT product_id, CONCAT(name, ' (', price, ' руб., остаток: ', in_stock, ')') AS display FROM products ORDER BY name", conn))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    cboProduct.DataSource = dt;
                    cboProduct.DisplayMember = "display";
                    cboProduct.ValueMember   = "product_id";
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }

        private void LoadInfo()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(
                        "SELECT * FROM v_orders_full WHERE order_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", _orderId);
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                                lblInfo.Text = $"Клиент: {rd["customer_name"]} | Менеджер: {rd["manager_name"]} | Статус: {rd["status"]} | Сумма: {rd["total_amount"]} руб.";
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }

        private void LoadItems()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                using (var da = new MySqlDataAdapter(
                    @"SELECT oi.item_id, p.name AS product, oi.quantity, oi.unit_price, oi.subtotal
                      FROM order_items oi JOIN products p ON oi.product_id = p.product_id
                      WHERE oi.order_id = @id", conn))
                {
                    da.SelectCommand.Parameters.AddWithValue("@id", _orderId);
                    var dt = new DataTable();
                    da.Fill(dt);
                    grid.DataSource = dt;
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }

        private void AddItem()
        {
            if (cboProduct.SelectedValue == null) return;
            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("sp_add_order_item", conn) { CommandType = CommandType.StoredProcedure })
                    {
                        cmd.Parameters.AddWithValue("@p_order_id",   _orderId);
                        cmd.Parameters.AddWithValue("@p_product_id", Convert.ToInt32(cboProduct.SelectedValue));
                        cmd.Parameters.AddWithValue("@p_quantity",   (int)numQty.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadInfo(); LoadItems(); LoadProducts();
            }
            catch (MySqlException ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void ChangeStatus()
        {
            if (cboNewStatus.SelectedItem == null) return;
            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("sp_change_order_status", conn) { CommandType = CommandType.StoredProcedure })
                    {
                        cmd.Parameters.AddWithValue("@p_order_id",   _orderId);
                        cmd.Parameters.AddWithValue("@p_new_status", cboNewStatus.SelectedItem.ToString());
                        cmd.Parameters.AddWithValue("@p_user_id",    AppSession.UserId);
                        cmd.Parameters.AddWithValue("@p_note",       "Смена через приложение");
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadInfo();
            }
            catch (MySqlException ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }
}
