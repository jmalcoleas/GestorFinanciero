using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>Página Mi mes: el selector de mes y tres apartados, Resumen, Movimientos y Presupuestos.</summary>
    internal sealed class IncomeExpensesPage : UserControl
    {
        private const int Gap = 12;

        private readonly User _user;
        private DateTime _month = FirstDay(DateTime.Today);
        private DateTime _loaded; // el mes que muestran las listas

        private readonly Label _lblMonth = new Label { Font = Ui.Title, AutoSize = false, Size = new Size(190, 34), TextAlign = ContentAlignment.MiddleCenter };
        private readonly SelectorOption _tabSummary = new SelectorOption("Resumen") { Checked = true };
        private readonly SelectorOption _tabTransactions = new SelectorOption("Movimientos");
        private readonly SelectorOption _tabBudgets = new SelectorOption("Presupuestos");
        private readonly Button _addExpense = Ui.PrimaryButton("Nuevo gasto");
        private readonly Button _addBudget = Ui.PrimaryButton("Nuevo presupuesto");

        // Resumen
        private readonly Label _lblAvailableCaption = new Label();
        private readonly Label _lblAvailable = new Label();
        private readonly ColorBar _spentBar = new ColorBar(Theme.Current.SidebarHover) { Height = 8, Margin = new Padding(0, 4, 8, 4) };
        private readonly Label _lblSpent = new AmountLabel();
        private readonly Label _lblAccount = new AmountLabel();
        private readonly Label _lblIncome = new Label();
        private readonly Label _lblExpenses = new Label();
        private readonly Label _lblMonthSavings = new Label();
        private readonly Label _lblPace = new Label();
        private readonly DataGridView _gridSummary = Ui.NewGrid();
        private readonly Button _seeAll = Ui.TextButton("Ver todos");
        private readonly EmptyState _emptySummary;

        // Movimientos
        private readonly DataGridView _gridTx = Ui.NewGrid();
        private readonly Button _editTx = Ui.SecondaryButton("Editar");
        private readonly Button _deleteTx = Ui.DangerButton("Eliminar");
        private readonly EmptyState _emptyTx;
        private Control _toolbarTx;

        // Presupuestos
        private readonly Label _lblStatusTitle = new Label();
        private readonly Label _lblStatusDetail = new Label();
        private readonly ColorBar _bar = new ColorBar();
        private readonly DataGridView _gridBudgets = Ui.NewGrid();
        private readonly Button _editBudget = Ui.SecondaryButton("Editar");
        private readonly Button _deleteBudget = Ui.DangerButton("Eliminar");
        private readonly EmptyState _emptyBudgets;
        private Control _toolbarBudgets, _statusPanel;

        public IncomeExpensesPage(User user)
        {
            _user = user;
            Dock = DockStyle.Fill;

            _emptySummary = new EmptyState("No hay presupuestos en este mes. Crea uno, por ejemplo «Cenas: 55\u00A0€», " +
                "y aquí verás cómo van tus gastos.", ActionButton("Crear presupuesto", AddBudget));
            _emptyTx = new EmptyState("No hay movimientos en este mes. Apunta un gasto o un ingreso y saldrá aquí.",
                ActionButton("Apuntar un gasto", () => AddTransaction(false, null)));
            _emptyBudgets = new EmptyState("No hay presupuestos en este mes. Crea uno nuevo o copia los del mes anterior.",
                ActionButton("Copiar los del mes anterior", CopyBudgets));

            var summary = BuildSummary();
            var transactions = BuildTransactions();
            var budgets = BuildBudgets();
            var host = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, Gap, 0, 0) };
            host.Controls.AddRange(new[] { summary, transactions, budgets });

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Selector.BarHeight));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(new Selector(_tabSummary, _tabTransactions, _tabBudgets), 0, 1);
            root.Controls.Add(host, 0, 2);
            Controls.Add(root);

            EventHandler show = (s, e) =>
            {
                summary.Visible = _tabSummary.Checked;
                transactions.Visible = _tabTransactions.Checked;
                budgets.Visible = _tabBudgets.Checked;
                // Un solo botón principal: en Presupuestos es Nuevo presupuesto.
                _addBudget.Visible = _tabBudgets.Checked;
                _addExpense.Visible = !_tabBudgets.Checked;
            };
            _tabSummary.CheckedChanged += show;
            _tabTransactions.CheckedChanged += show;
            _tabBudgets.CheckedChanged += show;
            show(this, EventArgs.Empty);
        }

        public void ShowMonth(DateTime month)
        {
            _month = FirstDay(month);
            Reload();
        }

        private static DateTime FirstDay(DateTime date)
        {
            return new DateTime(date.Year, date.Month, 1);
        }

        // ------------------------------------------------------------------ Construcción de la interfaz

        private static Button ActionButton(string text, Action action)
        {
            Button b = Ui.SecondaryButton(text);
            b.Click += (s, e) => action();
            return b;
        }

        private Control BuildHeader()
        {
            Button prev = ActionButton("‹", () => ShowMonth(_month.AddMonths(-1)));
            Button next = ActionButton("›", () => ShowMonth(_month.AddMonths(1)));
            Button current = ActionButton("Este mes", () => ShowMonth(DateTime.Today));
            prev.AccessibleName = "Mes anterior";
            next.AccessibleName = "Mes siguiente";

            var nav = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
            nav.Controls.AddRange(new Control[] { prev, _lblMonth, next, current });
            foreach (Control part in nav.Controls) part.Margin = new Padding(0, 0, 8, 0);

            _addExpense.Click += (s, e) => AddTransaction(false, null);
            _addBudget.Click += (s, e) => AddBudget();
            return Ui.Header(nav, ActionButton("Nuevo ingreso", () => AddTransaction(true, null)), _addExpense, _addBudget);
        }

        private Control BuildSummary()
        {
            // Las columnas 1 y 3 son el hueco entre tarjetas: así las cuatro pequeñas miden lo mismo.
            var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 2, Margin = Padding.Empty };
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Gap));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Gap));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            Control main = Ui.HighlightCard(_lblAvailableCaption, _lblAvailable, _spentBar, _lblSpent, _lblAccount);
            AddCard(cards, main, 0, 0);
            cards.SetRowSpan(main, 2);
            AddCard(cards, Ui.Card("Ingresos", _lblIncome, Theme.Current.Good), 2, 0);
            AddCard(cards, Ui.Card("Gastos", _lblExpenses, Theme.Current.Bad), 4, 0);
            AddCard(cards, Ui.Card("A ahorros", _lblMonthSavings, Theme.Current.Savings), 2, 1);
            AddCard(cards, Ui.Card("Tu ritmo", _lblPace, Theme.Current.Text), 4, 1);

            _gridSummary.ColumnHeadersVisible = false;
            _gridSummary.TabStop = false; // con el teclado se va a Ver todos, que tiene la lista completa
            _gridSummary.RowTemplate.Height = 44;
            _gridSummary.DefaultCellStyle.SelectionBackColor = Theme.Current.Card; // aquí no se elige nada
            Ui.AddGridColumns(_gridSummary, "Destino", "Uso", "Gastado", "Estado");
            _gridSummary.Columns[1].FillWeight = 130;
            _gridSummary.Columns[1].MinimumWidth = 140;
            _gridSummary.Columns[2].MinimumWidth = Ui.MoneyWidth * 2;
            _seeAll.AccessibleName = "Ver todos los presupuestos";
            _seeAll.Click += (s, e) => KeepFocus(() => _tabBudgets.Checked = true);

            var card = NewCard();
            card.Controls.Add(_gridSummary);
            card.Controls.Add(_emptySummary);
            card.Controls.Add(Ui.Header(new Label { Text = "Presupuestos", Font = Ui.CardFigure, AutoSize = true }, _seeAll));

            var view = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            view.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            view.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.HighlightRowHeight));
            view.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            view.Controls.Add(cards, 0, 0);
            view.Controls.Add(card, 0, 1);
            return view;
        }

        private static void AddCard(TableLayoutPanel cards, Control card, int column, int row)
        {
            card.Margin = new Padding(0, 0, 0, Gap);
            cards.Controls.Add(card, column, row);
        }

        private static CardPanel NewCard()
        {
            return new CardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(16, 8, 16, 12) };
        }

        private Control BuildTransactions()
        {
            _editTx.Click += (s, e) => EditTransaction();
            _deleteTx.Click += (s, e) => DeleteTransaction();
            SetUpList(_gridTx, EditTransaction, DeleteTransaction, _editTx, _deleteTx);
            Ui.AddGridColumns(_gridTx, "Fecha", "Descripción", "Categoría", "A ahorros", "Importe");

            var card = NewCard();
            _toolbarTx = Ui.Toolbar(_editTx, _deleteTx);
            card.Controls.Add(_gridTx);
            card.Controls.Add(_emptyTx);
            card.Controls.Add(_toolbarTx);
            return card;
        }

        private Control BuildBudgets()
        {
            _editBudget.Click += (s, e) => EditBudget();
            _deleteBudget.Click += (s, e) => DeleteBudget();
            SetUpList(_gridBudgets, EditBudget, DeleteBudget, _editBudget, _deleteBudget);
            Ui.AddGridColumns(_gridBudgets, "Destino", "Presupuesto", "Gastado", "Restante", "Uso", "Estado");

            var card = NewCard();
            _toolbarBudgets = Ui.Toolbar(_editBudget, _deleteBudget,
                ActionButton("Apuntar gasto", () => AddTransaction(false, SelectedBudget())),
                ActionButton("Copiar del mes anterior", CopyBudgets));
            card.Controls.Add(_gridBudgets);
            card.Controls.Add(_emptyBudgets);
            card.Controls.Add(_toolbarBudgets);

            _statusPanel = BuildStatusPanel();
            var view = new Panel { Dock = DockStyle.Fill };
            view.Controls.Add(card);
            view.Controls.Add(_statusPanel);
            return view;
        }

        /// <summary>Editar y Eliminar solo se activan con una fila elegida. En la tabla, Intro edita y Supr elimina.</summary>
        private static void SetUpList(DataGridView grid, Action edit, Action delete, params Button[] forSelection)
        {
            EventHandler update = (s, e) => { foreach (Button b in forSelection) b.Enabled = grid.SelectedRows.Count > 0; };
            grid.SelectionChanged += update;
            update(grid, EventArgs.Empty);
            grid.Enter += (s, e) =>
            {
                // Al llegar con el teclado se elige una fila que esté a la vista. Con el ratón, la elige el clic.
                if (grid.SelectedRows.Count > 0 || grid.CurrentRow == null || MouseButtons != MouseButtons.None) return;
                int top = grid.FirstDisplayedScrollingRowIndex;
                SelectRow(grid, grid.CurrentRow.Displayed || top < 0 ? grid.CurrentRow.Index : top);
            };
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) edit(); };
            grid.KeyDown += (s, e) =>
            {
                if (grid.SelectedRows.Count == 0 || e.Modifiers != Keys.None || (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Delete)) return;
                e.Handled = true;
                if (e.KeyCode == Keys.Enter) edit(); else delete();
            };
        }

        private static void SelectRow(DataGridView grid, int index)
        {
            grid.CurrentCell = grid.Rows[index].Cells[0];
            grid.Rows[index].Selected = true;
        }

        /// <summary>
        /// Vuelve a llenar una lista. Si es la del mismo mes, conserva la fila elegida, o la de al lado si se eliminó,
        /// y el sitio por el que iba.
        /// </summary>
        private static void Refill(DataGridView grid, bool sameMonth, Func<object, int> idOf, Action fill)
        {
            int index = sameMonth && grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Index : -1;
            int id = index < 0 ? 0 : idOf(grid.Rows[index].Tag);
            int top = sameMonth && grid.DisplayedRowCount(false) > 0 ? grid.FirstDisplayedScrollingRowIndex : 0;

            grid.Rows.Clear();
            fill();
            grid.ClearSelection();
            if (grid.RowCount == 0) return;
            if (top > 0) grid.FirstDisplayedScrollingRowIndex = Math.Min(top, grid.RowCount - 1);
            if (index < 0) return;
            DataGridViewRow same = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => idOf(r.Tag) == id);
            SelectRow(grid, same == null ? Math.Min(index, grid.RowCount - 1) : same.Index);
        }

        /// <summary>
        /// Hace un cambio en la página sin perder el foco. Si el control que lo tenía se oculta o se desactiva, pasa a la
        /// lista o al botón que se ve; Windows lo llevaría a «Mes anterior» o lo dejaría en el control oculto.
        /// </summary>
        private void KeepFocus(Action change)
        {
            Form form = FindForm();
            Control before = form != null && form.ActiveControl == this ? ActiveControl : null;
            change();
            if (before == null) return;
            var options = new[] { before, _gridTx, _gridBudgets, _emptySummary.Button, _emptyTx.Button, _emptyBudgets.Button,
                _tabSummary, _tabTransactions, _tabBudgets };
            Control target = options.FirstOrDefault(c => c.Visible && c.Enabled);
            if (target != null && target != ActiveControl) target.Select();
        }

        private Control BuildStatusPanel()
        {
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _lblStatusTitle.Font = Ui.CardFigure;
            _lblStatusTitle.Dock = _bar.Dock = _lblStatusDetail.Dock = DockStyle.Fill;
            _lblStatusTitle.Margin = _lblStatusDetail.Margin = Padding.Empty;
            _bar.Margin = new Padding(0, 3, 0, 3);
            _lblStatusDetail.ForeColor = Theme.Current.MutedText;
            content.Controls.Add(_lblStatusTitle, 0, 0);
            content.Controls.Add(_bar, 0, 1);
            content.Controls.Add(_lblStatusDetail, 0, 2);

            var card = NewCard();
            card.Controls.Add(content);
            // Un panel alrededor deja el hueco hasta la tarjeta de debajo.
            var space = new Panel { Dock = DockStyle.Top, Height = 100 + Gap, Padding = new Padding(0, 0, 0, Gap) };
            space.Controls.Add(card);
            return space;
        }

        // ------------------------------------------------------------------ Datos

        public void Reload()
        {
            KeepFocus(LoadMonth);
        }

        private void LoadMonth()
        {
            _lblMonth.Text = Money.MonthName(_month);
            Ui.Guard(this, () =>
            {
                int y = _month.Year, m = _month.Month;

                decimal account, totalSavings, income, savings, expenses;
                Repository.GetTotals(_user.Id, out account, out totalSavings);
                Repository.GetSummary(_user.Id, y, m, out income, out savings, out expenses);
                decimal toSpend = income - savings;
                _lblAvailableCaption.Text = Indicator.AvailableCaption(toSpend - expenses, _month, DateTime.Today);
                _lblAvailable.Text = Money.Format(toSpend - expenses);
                double? spentRatio = Indicator.SpentRatio(toSpend, expenses);
                _spentBar.Visible = _lblSpent.Visible = spentRatio.HasValue;
                _spentBar.Set(spentRatio ?? 0, -1, Theme.Current.Highlight); // siempre del mismo color: no es otro semáforo
                _lblSpent.Text = "Has gastado " + Money.Format(expenses) + " de " + Money.Format(toSpend);
                // El total no es solo del mes que se ve: si no se dice, parece que no cuadra con la cifra de arriba.
                _lblAccount.Text = "En la cuenta, con todos los meses: " + Money.Format(account);
                _lblIncome.Text = Money.Format(income);
                _lblExpenses.Text = Money.Format(expenses);
                _lblMonthSavings.Text = Money.Format(savings);

                var budgets = Repository.GetBudgets(_user.Id, y, m);
                var items = Repository.GetTransactions(_user.Id, y, m);
                bool sameMonth = _loaded == _month;
                _loaded = _month;
                FillSummary(budgets);
                UpdateStatus(budgets);
                Refill(_gridBudgets, sameMonth, row => ((BudgetRow)row).CategoryId, () => FillBudgets(budgets));
                Refill(_gridTx, sameMonth, row => ((TransactionRow)row).Id, () => FillTransactions(items));
                _gridBudgets.Visible = _toolbarBudgets.Visible = _statusPanel.Visible = budgets.Count > 0;
                _emptyBudgets.Visible = budgets.Count == 0;
                _gridTx.Visible = _toolbarTx.Visible = items.Count > 0;
                _emptyTx.Visible = items.Count == 0;
            });
        }

        private static string StatusText(Level level)
        {
            return level == Level.Over ? "Excedido" : level == Level.Warning ? "Casi agotado" : "Bien";
        }

        private void FillSummary(List<BudgetRow> budgets)
        {
            _gridSummary.Rows.Clear();
            foreach (BudgetRow b in Indicator.WorstFirst(budgets))
            {
                Level level = Indicator.ForCategory(b.Amount, b.Spent);
                DataGridViewRow row = _gridSummary.Rows[_gridSummary.Rows.Add(b.CategoryName, b.Ratio.ToString("P0", Money.Es),
                    Money.Format(b.Spent) + " de " + Money.Format(b.Amount), StatusText(level))];
                Ui.SetBar(row.Cells[1], b.Ratio, Theme.Current.OfLevel(level));
                Ui.ColorText(row.Cells[2], Theme.Current.MutedText);
                Ui.SetTag(row.Cells[3], Theme.Current.OfLevel(level));
            }
            _gridSummary.ClearSelection();
            _gridSummary.Visible = _seeAll.Visible = budgets.Count > 0;
            _emptySummary.Visible = budgets.Count == 0;
        }

        private void FillBudgets(List<BudgetRow> budgets)
        {
            foreach (BudgetRow b in budgets)
            {
                Level level = Indicator.ForCategory(b.Amount, b.Spent);
                int i = _gridBudgets.Rows.Add(b.CategoryName, Money.Format(b.Amount), Money.Format(b.Spent),
                    Money.Format(b.Remaining), b.Ratio.ToString("P0", Money.Es), StatusText(level));

                DataGridViewRow row = _gridBudgets.Rows[i];
                row.Tag = b;
                if (b.Remaining < 0) Ui.ColorText(row.Cells[3], Theme.Current.Bad);
                Ui.SetTag(row.Cells[5], Theme.Current.OfLevel(level));
            }
        }

        private void FillTransactions(List<TransactionRow> items)
        {
            foreach (TransactionRow t in items)
            {
                int i = _gridTx.Rows.Add(t.Date.ToString("dd/MM/yyyy"), t.Description, t.CategoryName,
                    t.IsIncome && t.Savings > 0 ? Money.Format(t.Savings) : "",
                    (t.IsIncome ? "+" : "−") + Money.Format(t.Amount));
                DataGridViewRow row = _gridTx.Rows[i];
                row.Tag = t;
                Ui.ColorText(row.Cells[4], t.IsIncome ? Theme.Current.Good : Theme.Current.Bad);
            }
        }

        private void UpdateStatus(List<BudgetRow> budgets)
        {
            DateTime today = DateTime.Today;
            decimal totalBudget = budgets.Sum(b => b.Amount);
            decimal spent = budgets.Sum(b => b.Spent);
            Level level = Indicator.Overall(totalBudget, spent, _month, today);
            double expected = Indicator.ExpectedRatio(_month, today);
            bool closed = Indicator.IsClosed(_month, today);
            Color color = Theme.Current.OfLevel(level);

            _lblPace.Text = Indicator.PaceText(budgets, _month, today);
            _lblPace.ForeColor = _lblStatusTitle.ForeColor = color;
            if (level == Level.None) return; // sin presupuestos, el semáforo no se muestra

            if (level == Level.Good)
                _lblStatusTitle.Text = closed && Indicator.MonthSuccess(budgets) ? "Mes cumplido" : closed ? "En total, no te pasaste"
                    : Indicator.IsFuture(_month, today) ? "Este mes aún no ha empezado" : "Vas bien con tus gastos";
            else if (level == Level.Warning)
                _lblStatusTitle.Text = "Ojo: vas algo por encima del ritmo del mes";
            else
                _lblStatusTitle.Text = spent > totalBudget ? "Te has pasado del presupuesto" : "Estás gastando demasiado rápido";

            double ratio = (double)(spent / totalBudget);
            _bar.Set(ratio, closed ? -1 : expected, color);

            string detail = string.Format("Has gastado {0} de {1} ({2}). ",
                Money.Format(spent), Money.Format(totalBudget), ratio.ToString("P0", Money.Es));
            if (!closed)
                detail += string.Format("Llevas {0} del mes{1}.", expected.ToString("P0", Money.Es),
                    expected > 0 && expected < 1 ? " (la marca de la barra)" : ""); // en los extremos no hay marca
            _lblStatusDetail.Text = detail;
        }

        // ------------------------------------------------------------------ Acciones

        private BudgetRow SelectedBudget()
        {
            return _gridBudgets.SelectedRows.Count == 0 ? null : _gridBudgets.SelectedRows[0].Tag as BudgetRow;
        }

        private TransactionRow SelectedTransaction()
        {
            return _gridTx.SelectedRows.Count == 0 ? null : _gridTx.SelectedRows[0].Tag as TransactionRow;
        }

        private DateTime DefaultDate()
        {
            DateTime today = DateTime.Today;
            return today.Year == _month.Year && today.Month == _month.Month ? today : _month;
        }

        private void AddBudget()
        {
            using (var dlg = new BudgetDialog(_user.Id, null, _month))
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    if (Ui.Guard(this, () => Repository.SaveBudget(_user.Id, dlg.CategoryId, _month.Year, _month.Month, dlg.Amount)))
                        Reload();
        }

        private void EditBudget()
        {
            BudgetRow b = SelectedBudget();
            if (b == null) return;
            using (var dlg = new BudgetDialog(_user.Id, b, _month))
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    if (Ui.Guard(this, () => Repository.SaveBudget(_user.Id, b.CategoryId, _month.Year, _month.Month, dlg.Amount)))
                        Reload();
        }

        private void DeleteBudget()
        {
            BudgetRow b = SelectedBudget();
            if (b == null) return;
            if (!Ui.Confirm(this, "Eliminar presupuesto", "¿Eliminar el presupuesto «" + b.CategoryName +
                    "»?\nLos gastos apuntados no se borran.", "Eliminar presupuesto", true)) return;
            if (Ui.Guard(this, () => Repository.DeleteBudget(_user.Id, b.Id))) Reload();
        }

        private void CopyBudgets()
        {
            DateTime prev = _month.AddMonths(-1);
            int copied = 0;
            if (!Ui.Guard(this, () => copied = Repository.CopyBudgets(_user.Id, prev.Year, prev.Month, _month.Year, _month.Month)))
                return;
            Ui.Inform(this, "Copiar presupuestos",
                copied == 0
                    ? "No había presupuestos nuevos que copiar de " + Money.MonthName(prev) + "."
                    : (copied == 1 ? "Se copió 1 presupuesto de " : "Se copiaron " + copied + " presupuestos de ") + Money.MonthName(prev) + ".");
            Reload();
        }

        private void AddTransaction(bool income, BudgetRow forBudget)
        {
            using (var dlg = new TransactionDialog(_user.Id, null, income,
                forBudget == null ? null : forBudget.CategoryName, DefaultDate()))
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    if (Ui.Guard(this, () => Repository.AddTransaction(_user.Id, dlg.CategoryId, dlg.Date, dlg.Amount, dlg.Savings, dlg.Description)))
                        ShowMonth(dlg.Date); // si se guardó en otro mes, se salta a él
        }

        private void EditTransaction()
        {
            TransactionRow t = SelectedTransaction();
            if (t == null) return;
            using (var dlg = new TransactionDialog(_user.Id, t, t.IsIncome, null, t.Date))
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    if (Ui.Guard(this, () => Repository.UpdateTransaction(_user.Id, t.Id, dlg.CategoryId, dlg.Date, dlg.Amount, dlg.Savings, dlg.Description)))
                        ShowMonth(dlg.Date); // si se guardó en otro mes, se salta a él
        }

        private void DeleteTransaction()
        {
            TransactionRow t = SelectedTransaction();
            if (t == null) return;
            string action = t.IsIncome ? "Eliminar ingreso" : "Eliminar gasto";
            if (!Ui.Confirm(this, action, "¿Eliminar «" + (string.IsNullOrEmpty(t.Description) ? t.CategoryName : t.Description) +
                    "» por " + Money.Format(t.Amount) + "?", action, true)) return;
            if (Ui.Guard(this, () => Repository.DeleteTransaction(_user.Id, t.Id))) Reload();
        }
    }
}
