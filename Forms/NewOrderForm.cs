using System;
using System.Data;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using Sales.Data;

namespace Sales.Forms
{
    public class NewOrderForm : Form
    {
        private readonly ComboBox cboCustomer = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DateTimePicker dtpDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy HH:mm" };
        private readonly NumericUpDown numDiscount = new NumericUpDown { Width = 80, Minimum = 0, Maximum = 100, DecimalPlaces = 2 };
        private readonly TextBox txtNote = new TextBox { Width = 300, Multiline = true, Height = 60 };

        public NewOrderForm()
        {
            Text = "Новый заказ";
            Width = 480;
            Height = 360;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false; MinimizeBox = false;

            Controls.Add(new Label { Text = "Клиент:",   Left = 20, Top = 20, AutoSize = true });
            cboCustomer.Left = 130; cboCustomer.Top = 17; Controls.Add(cboCustomer);

            Controls.Add(new Label { Text = "Дата:",     Left = 20, Top = 60, AutoSize = true });
            dtpDate.Left = 130; dtpDate.Top = 57; dtpDate.Value = DateTime.Now; Controls.Add(dtpDate);

            Controls.Add(new Label { Text = "Скидка %:", Left = 20, Top = 100, AutoSize = true });
            numDiscount.Left = 130; numDiscount.Top = 97; Controls.Add(numDiscount);

            Controls.Add(new Label { Text = "Заметка:",  Left = 20, Top = 140, AutoSize = true });
            txtNote.Left = 130; txtNote.Top = 137; Controls.Add(txtNote);

            var btnOk = new Button { Text = "Создать", Left = 130, Top = 230, Width = 120 };
            btnOk.Click += (s, e) => Save();
            var btnCancel = new Button { Text = "Отмена", Left = 260, Top = 230, Width = 100, DialogResult = DialogResult.Cancel };
            Controls.Add(btnOk); Controls.Add(btnCancel);
            CancelButton = btnCancel;

            Load += (s, e) => LoadCustomers();
        }

        private void LoadCustomers()
        {
            try
            {
                using (var conn = DBConnection.GetConnection())
                using (var da = new MySqlDataAdapter("SELECT customer_id, full_name FROM customers ORDER BY full_name", conn))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    cboCustomer.DataSource = dt;
                    cboCustomer.DisplayMember = "full_name";
                    cboCustomer.ValueMember   = "customer_id";
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
        }

        private void Save()
        {
            if (cboCustomer.SelectedValue == null) { MessageBox.Show("Выберите клиента"); return; }

            try
            {
                using (var conn = DBConnection.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("sp_create_order", conn) { CommandType = CommandType.StoredProcedure })
                    {
                        cmd.Parameters.AddWithValue("@p_customer_id",      Convert.ToInt32(cboCustomer.SelectedValue));
                        cmd.Parameters.AddWithValue("@p_manager_id",       AppSession.UserId);
                        cmd.Parameters.AddWithValue("@p_order_date",       dtpDate.Value);
                        cmd.Parameters.AddWithValue("@p_discount_percent", numDiscount.Value);
                        cmd.Parameters.AddWithValue("@p_note",             txtNote.Text);
                        var outId = new MySqlParameter("@p_new_id", MySqlDbType.Int32) { Direction = ParameterDirection.Output };
                        cmd.Parameters.Add(outId);
                        cmd.ExecuteNonQuery();

                        MessageBox.Show($"Заказ создан, ID = {outId.Value}\nТеперь добавьте позиции через «Открыть».", "Успех");
                    }
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (MySqlException ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }
}
