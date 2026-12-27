using System;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>Página de ahorros: lo ahorrado en total y lo aportado en el mes actual.</summary>
    internal sealed class SavingsPage : UserControl
    {
        private readonly User _user;
        private readonly Label _lblTotal = new Label();
        private readonly Label _lblMonth = new Label();
        // Empieza oculta: solo se enseña cuando se ha leído que no hay ahorros.
        private readonly CardPanel _emptyCard = new CardPanel { Visible = false, Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(16, 8, 16, 12) };

        /// <summary>El botón que tenía el foco se ha ocultado y en la página no queda nada que elegir.</summary>
        public event Action FocusReleased;

        public SavingsPage(User user)
        {
            _user = user;
            Dock = DockStyle.Fill;

            Control main = Ui.HighlightCard(new Label { Text = "Has ahorrado" }, _lblTotal, _lblMonth);
            main.Margin = new Padding(0, 0, 0, 12);

            Button add = Ui.SecondaryButton("Apuntar un ingreso");
            add.Click += (s, e) => AddIncome();
            _emptyCard.Controls.Add(new EmptyState("Aún no tienes ahorros. Cuando apuntes un ingreso, escribe qué parte va a ahorros " +
                "y la verás aquí.", add) { Visible = true });

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 168)); // la misma altura que en Mi mes
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(main, 0, 0);
            root.Controls.Add(_emptyCard, 0, 1);
            Controls.Add(root);
            Controls.Add(Ui.Header(Ui.PageTitle("Ahorros")));
        }

        public void Reload()
        {
            DateTime month = DateTime.Today;
            Ui.Guard(this, () =>
            {
                decimal account, total, income, savings, expenses;
                Repository.GetTotals(_user.Id, out account, out total);
                Repository.GetSummary(_user.Id, month.Year, month.Month, out income, out savings, out expenses);
                _lblTotal.Text = Money.Format(total);
                _lblMonth.Text = "Este mes: " + (savings > 0 ? "+" : "") + Money.Format(savings);
                ShowEmpty(total == 0);
            });
        }

        /// <summary>Muestra u oculta la frase. Si el foco estaba en su botón, lo suelta.</summary>
        private void ShowEmpty(bool empty)
        {
            bool loseFocus = !empty && ActiveControl != null;
            _emptyCard.Visible = empty;
            if (!loseFocus) return;
            Form form = FindForm();
            bool active = form != null && form.ActiveControl == this;
            ActiveControl = null;
            if (active && FocusReleased != null) FocusReleased();
        }

        private void AddIncome()
        {
            using (var dlg = new TransactionDialog(_user.Id, null, true, null, DateTime.Today))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (!Ui.Guard(this, () => Repository.AddTransaction(_user.Id, dlg.CategoryId, dlg.Date, dlg.Amount, dlg.Savings, dlg.Description)))
                    return;
                Reload();
                // Si nada va a ahorros, esta página no cambia: sin el aviso parecería que no se ha guardado.
                // Se dice el mes porque Mi mes puede estar en otro.
                if (dlg.Savings == 0)
                    Ui.Inform(this, "Guardado", "Lo tienes en Mi mes, en " + Money.MonthName(dlg.Date).ToLower(Money.Es) +
                        ". No lleva nada a ahorros, así que aquí no cambia nada.");
            }
        }
    }
}
