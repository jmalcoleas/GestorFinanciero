using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>Marco de la aplicación: barra lateral y las páginas.</summary>
    internal sealed class MainForm : Form
    {
        private readonly User _user;
        private readonly IncomeExpensesPage _incomePage;
        private readonly SavingsPage _savingsPage;
        private readonly SettingsPage _settingsPage;
        private readonly SidebarButton _navIncome = new SidebarButton("Mi mes", "\uE787");
        private readonly SidebarButton _navSavings = new SidebarButton("Ahorros", "\uE825");
        private readonly SidebarButton _navSettings = new SidebarButton("Ajustes", "\uE713");

        public bool LoggedOut { get; private set; }

        public MainForm(User user)
        {
            _user = user;
            Text = "Gestor Financiero";
            Icon = Ui.AppIcon;
            Font = Ui.Base;
            ClientSize = new Size(1120, 720);
            MinimumSize = new Size(1020, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Current.Background;
            ForeColor = Theme.Current.Text;
            WindowsTheme.FollowTitleBar(this);

            _incomePage = new IncomeExpensesPage(user);
            _savingsPage = new SavingsPage(user);
            _savingsPage.FocusReleased += () => _navSavings.Select();
            _settingsPage = new SettingsPage(user);
            _settingsPage.SessionEnded += () => { LoggedOut = true; Close(); };

            var host = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(24, 16, 24, 24) };
            host.Controls.Add(_incomePage);
            host.Controls.Add(_savingsPage);
            host.Controls.Add(_settingsPage);

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(BuildSidebar(), 0, 0);
            root.Controls.Add(host, 1, 0);
            Controls.Add(root);

            ShowPage(_incomePage);

            Shown += (s, e) =>
            {
                _incomePage.Reload();
                OfferRecoveryCode();
                PromptMonthlyIncome();
                CheckCelebrations();
            };
        }

        // ------------------------------------------------------------------ Construcción de la interfaz

        private Control BuildSidebar()
        {
            var bar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Current.Sidebar, Margin = Padding.Empty };

            var hello = new Panel { Dock = DockStyle.Top, Height = 74 };
            hello.Controls.Add(new Avatar(_user.Name) { Bounds = new Rectangle(16, 20, 34, 34) });
            hello.Controls.Add(new Label
            {
                Text = "Hola, " + _user.Name,
                Font = Ui.Strong,
                ForeColor = Theme.Current.SidebarText,
                Bounds = new Rectangle(58, 16, 138, 42), // sitio para dos líneas
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true, // un nombre muy largo se recorta; entero está en Ajustes
                UseMnemonic = false
            });

            _navIncome.Dock = _navSavings.Dock = DockStyle.Top;
            _navSettings.Dock = DockStyle.Bottom;
            _navIncome.Click += (s, e) => ShowPage(_incomePage);
            _navSavings.Click += (s, e) => ShowPage(_savingsPage);
            _navSettings.Click += (s, e) => ShowPage(_settingsPage);

            // Lo último añadido se acopla primero. El tabulador va de arriba abajo.
            bar.Padding = new Padding(0, 0, 0, 12);
            bar.Controls.Add(_navSavings);
            bar.Controls.Add(_navIncome);
            bar.Controls.Add(hello);
            bar.Controls.Add(_navSettings);
            _navIncome.TabIndex = 0;
            _navSavings.TabIndex = 1;
            _navSettings.TabIndex = 2;
            return bar;
        }

        // ------------------------------------------------------------------ Navegación y datos

        private void ShowPage(Control page)
        {
            _incomePage.Visible = page == _incomePage;
            _savingsPage.Visible = page == _savingsPage;
            _settingsPage.Visible = page == _settingsPage;
            _navIncome.Active = page == _incomePage;
            _navSavings.Active = page == _savingsPage;
            _navSettings.Active = page == _settingsPage;
            if (!IsHandleCreated) return;
            if (page == _incomePage) _incomePage.Reload();
            if (page == _savingsPage) _savingsPage.Reload();
        }

        /// <summary>Muestra un código de recuperación a las cuentas que aún no tienen uno, sean nuevas o antiguas.</summary>
        private void OfferRecoveryCode()
        {
            string code = null, passwordHash = null;
            if (!Ui.Guard(this, () =>
            {
                if (Repository.HasRecoveryCode(_user.Id)) return;
                passwordHash = Repository.PasswordHashOf(_user.Id);
                code = Repository.NewRecoveryCode();
            }) || code == null) return;
            using (var dlg = new RecoveryCodeDialog(code, false, () => Repository.SaveRecoveryCode(_user.Id, code, passwordHash)))
                dlg.ShowDialog(this);
        }

        /// <summary>
        /// Al abrir la app, si este mes aún no hay ningún ingreso, lo primero que se pide es el ingreso principal.
        /// Si se omite, no se vuelve a preguntar ese mes.
        /// </summary>
        private void PromptMonthlyIncome()
        {
            DateTime now = DateTime.Today;
            var thisMonth = new DateTime(now.Year, now.Month, 1);
            decimal income = 0, savings, expenses;
            bool skipped = false;
            if (!Ui.Guard(this, () =>
            {
                Repository.GetSummary(_user.Id, thisMonth.Year, thisMonth.Month, out income, out savings, out expenses);
                skipped = Repository.IsIncomePromptSkipped(_user.Id, thisMonth.Year, thisMonth.Month);
            })) return;
            if (income > 0 || skipped) return;

            using (var dlg = new TransactionDialog(_user.Id, null, true, null, now, thisMonth))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    Ui.Guard(this, () => Repository.AddTransaction(
                        _user.Id, dlg.CategoryId, dlg.Date, dlg.Amount, dlg.Savings, dlg.Description));
                else
                    Ui.Guard(this, () => Repository.SkipIncomePrompt(_user.Id, thisMonth.Year, thisMonth.Month));
            }
            _incomePage.ShowMonth(thisMonth);
        }

        private void CheckCelebrations()
        {
            var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            for (int back = 3; back >= 1; back--)
            {
                DateTime m = thisMonth.AddMonths(-back);
                List<BudgetRow> budgets = null;
                bool done = false;
                if (!Ui.Guard(this, () =>
                {
                    done = Repository.IsCelebrated(_user.Id, m.Year, m.Month);
                    if (!done) budgets = Repository.GetBudgets(_user.Id, m.Year, m.Month);
                })) return;
                if (done || !Indicator.MonthSuccess(budgets)) continue;

                if (!Ui.Guard(this, () => Repository.MarkCelebrated(_user.Id, m.Year, m.Month))) return;
                using (var f = new CelebrationForm(_user.Name, m, budgets)) f.ShowDialog(this);
            }
        }
    }
}
