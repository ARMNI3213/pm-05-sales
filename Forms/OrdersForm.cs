using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using Sales.Data;

namespace Sales.Forms
{
    public class OrdersForm : Form
    {
        private readonly DataGridView grid = new DataGridView();
        private readonly ComboBox cboStatus = new ComboBox();

        public OrdersForm()
        {
            Text = "Заказы";
            Width = 1100;
            Height = 600;
            StartPosition = FormStartPosition.CenterScreen;

            var pnl = new Panel { Dock = DockStyle.Top, Height = 50 };
            pnl.Controls.Add(new Label { Text = "Статус:", Left = 10, Top = 18, AutoSize = true });
            cboStatus.Left = 70; cboStatus.Top = 14; cboStatus.Width = 160;
            cboStatus.Items.AddRange(new object[] { "Все", "created", "paid", "shipped", "completed", "cancelled" });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += (s, e) => Load_();
            pnl.Controls.Add(cboStatus);

            var btnRefresh = new Button { Text = "Обновить", Left = 240, Top = 13, Width = 100 };
            btnRefresh.Click += (s, e) => Load_();
            pnl.Controls.Add(btnRefresh);

            var btnNew = new Button { Text = "Новый заказ", Left = 350, Top = 13, Width = 130 };
            btnNew.Click += (s, e) => {
                if (!AppSession.IsManager && !AppSession.IsAdmin)
                { MessageBox.Show("Создавать заказы могут только менеджеры", "Нет прав"); return; }
                new NewOrderForm().ShowDialog(); Load_();
            };
            pnl.Controls.Add(btnNew);

            var btnOpen = new Button { Text = "Открыть", Left = 490, Top = 13, Width = 100 };
            btnOpen.Click += (s, e) => OpenSelected();
            pnl.Controls.Add(btnOpen);

            var btnDel = new Button { Text = "Удалить", Left = 600, Top = 13, Width = 100, ForeColor = Color.DarkRed };
            btnDel.Click += (s, e) => DeleteSelected();
            pnl.Controls.Add(btnDel);

            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.AllowUserToAddRows = false;
            grid.CellDoubleClick += (s, e) => OpenSelected();

            Controls.Add(grid);
            Controls.Add(pnl);

            Load += (s, e) => Load_();
        }

        private void Load_()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    var sql = "SELECT order_id, order_date, status, customer_name, manager_name, total_amount, discount_percent FROM v_orders_full";
                    if (cboStatus.SelectedIndex > 0)
                        sql += " WHERE status = @st";
                    sql += " ORDER BY order_date DESC";

                    using (var da = new MySqlDataAdapter(sql, conn))
                    {
                        if (cboStatus.SelectedIndex > 0)
                            da.SelectCommand.Parameters.AddWithValue("@st", cboStatus.SelectedItem.ToString());
                        var dt = new DataTable();
                        da.Fill(dt);
                        grid.DataSource = dt;
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }

        private void OpenSelected()
        {
            if (grid.CurrentRow == null) return;
            var id = Convert.ToInt32(grid.CurrentRow.Cells["order_id"].Value);
            new OrderDetailForm(id).ShowDialog();
            Load_();
        }

        private void DeleteSelected()
        {
            if (grid.CurrentRow == null) return;
            if (!AppSession.IsAdmin) { MessageBox.Show("Удалять заказы может только администратор"); return; }
            var id = Convert.ToInt32(grid.CurrentRow.Cells["order_id"].Value);
            if (MessageBox.Show($"Удалить заказ №{id}? Это удалит все позиции и историю.", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("DELETE FROM orders WHERE order_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                Load_();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }
}
