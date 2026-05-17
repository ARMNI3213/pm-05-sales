using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sales.Forms
{
    public class MainForm : Form
    {
        public MainForm()
        {
            Text = $"Анализ продаж — {AppSession.FullName} [{AppSession.Role}]";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterScreen;

            var menu = new MenuStrip();

            var miOrders = new ToolStripMenuItem("Заказы");
            miOrders.Click += (s, e) => new OrdersForm().ShowDialog();
            menu.Items.Add(miOrders);

            var miCustomers = new ToolStripMenuItem("Клиенты");
            miCustomers.Click += (s, e) => new CustomersForm().ShowDialog();
            menu.Items.Add(miCustomers);

            var miProducts = new ToolStripMenuItem("Товары/Услуги");
            miProducts.Click += (s, e) => new ProductsForm().ShowDialog();
            menu.Items.Add(miProducts);

            var miReports = new ToolStripMenuItem("Отчёты");
            miReports.Click += (s, e) => new ReportsForm().ShowDialog();
            menu.Items.Add(miReports);

            if (AppSession.IsAdmin)
            {
                var miAdmin = new ToolStripMenuItem("Администрирование");
                var miCats  = new ToolStripMenuItem("Категории");
                var miUsers = new ToolStripMenuItem("Пользователи");
                miCats.Click  += (s, e) => new CategoriesForm().ShowDialog();
                miUsers.Click += (s, e) => new UsersForm().ShowDialog();
                miAdmin.DropDownItems.Add(miCats);
                miAdmin.DropDownItems.Add(miUsers);
                menu.Items.Add(miAdmin);
            }

            var miExit = new ToolStripMenuItem("Выход");
            miExit.Click += (s, e) => Application.Exit();
            menu.Items.Add(miExit);

            MainMenuStrip = menu;
            Controls.Add(menu);

            var status = new StatusStrip();
            status.Items.Add(new ToolStripStatusLabel($"Вошёл: {AppSession.FullName} | Роль: {AppSession.Role}"));
            Controls.Add(status);

            var welcome = new Label
            {
                Text = "Информационная система «Анализ продаж»\n\nВыберите раздел в меню сверху.",
                Font = new Font("Segoe UI", 14, FontStyle.Regular),
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.DimGray
            };
            Controls.Add(welcome);
        }
    }
}
