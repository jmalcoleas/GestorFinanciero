using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>Marco de la aplicación: barra lateral, selector de mes y las páginas.</summary>
    internal sealed class MainForm : Form
    {
        private readonly User _user;
        private DateTime _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        private readonly Label _lblPage = new Label();
        private readonly Label _lblMonth = new Label();
        private readonly IncomeExpensesPage _incomePage;
        private readonly SavingsPage _savingsPage;
        private readonly SettingsPage _settingsPage;
        private readonly SidebarButton _navIncome = new SidebarButton("Mi mes");
        private readonly SidebarButton _navSavings = new SidebarButton("Ahorros");
        private readonly SidebarButton _navSettings = new SidebarButton("Ajustes");
        private readonly FlowLayoutPanel _monthNav = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, WrapContents = false, Margin = Padding.Empty };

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

            _incomePage = new IncomeExpensesPage(user);
            _savingsPage = new SavingsPage(user);
            _settingsPage = new SettingsPage(user);
            _settingsPage.SessionEnded += () => { LoggedOut = true; Close(); };
            _incomePage.MonthRequested += month => { _month = month; RefreshAll(); };

            var host = new Panel { Dock = DockStyle.Fill };
            host.Controls.Add(_incomePage);
            host.Controls.Add(_savingsPage);
            host.Controls.Add(_settingsPage);

            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(12) };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.Controls.Add(BuildHeader(), 0, 0);
            content.Controls.Add(host, 0, 1);

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(BuildSidebar(), 0, 0);
            root.Controls.Add(content, 1, 0);
            Controls.Add(root);

            ShowPage(_incomePage);

            Shown += (s, e) =>
            {
                RefreshAll();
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

        private Control BuildHeader()
        {
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // el título no se mueve al ocultar el mes

            _lblPage.Font = Ui.Title;
            _lblPage.AutoSize = true;
            _lblPage.Anchor = AnchorStyles.Left;

            var prev = Ui.SecondaryButton("◀");
            var next = Ui.SecondaryButton("▶");
            var today = Ui.SecondaryButton("Hoy");
            prev.Click += (s, e) => { _month = _month.AddMonths(-1); RefreshAll(); };
            next.Click += (s, e) => { _month = _month.AddMonths(1); RefreshAll(); };
            today.Click += (s, e) =>
            {
                _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                RefreshAll();
            };
            _lblMonth.Font = Ui.CardFigure;
            _lblMonth.AutoSize = false;
            _lblMonth.Width = 180;
            _lblMonth.Height = 40; // como los botones con su margen, para que queden a la misma altura
            _lblMonth.TextAlign = ContentAlignment.MiddleCenter;

            _monthNav.Controls.AddRange(new Control[] { prev, _lblMonth, next, today });

            header.Controls.Add(_lblPage, 0, 0);
            header.Controls.Add(_monthNav, 1, 0);
            return header;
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

            _lblPage.Text = page == _incomePage ? _navIncome.Text : page == _savingsPage ? _navSavings.Text : _navSettings.Text;
            // Los ajustes no dependen del mes. El foco sale antes, para que el teclado no cambie un mes que no se ve.
            if (page == _settingsPage && _monthNav.ContainsFocus) _navSettings.Focus();
            _monthNav.Visible = page != _settingsPage;
            if (IsHandleCreated && page != _settingsPage) RefreshAll();
        }

        private void RefreshAll()
        {
            _lblMonth.Text = Money.MonthName(_month);
            _incomePage.ShowMonth(_month);
            _savingsPage.ShowMonth(_month);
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

            _month = thisMonth;
            using (var dlg = new TransactionDialog(_user.Id, null, true, null, now, thisMonth))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    Ui.Guard(this, () => Repository.AddTransaction(
                        _user.Id, dlg.CategoryId, dlg.Date, dlg.Amount, dlg.Savings, dlg.Description));
                else
                    Ui.Guard(this, () => Repository.SkipIncomePrompt(_user.Id, thisMonth.Year, thisMonth.Month));
            }
            RefreshAll();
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
