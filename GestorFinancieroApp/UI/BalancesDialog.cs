using System;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>Corrige los saldos con los que empezaste (dinero en cuenta y ahorros).</summary>
    internal sealed class BalancesDialog : Form
    {
        private readonly FormGrid _grid = new FormGrid(220);
        private readonly TextBox _balance = new TextBox();
        private readonly TextBox _savings = new TextBox();

        public decimal InitialBalance { get; private set; }
        public decimal InitialSavings { get; private set; }

        public BalancesDialog(User user)
        {
            Text = "Saldos de partida";
            Ui.SetUpDialog(this);

            _balance.Text = user.InitialBalance.ToString("0.00", Money.Es);
            _savings.Text = user.InitialSavings.ToString("0.00", Money.Es);

            var hint = new Label
            {
                Text = "Es el dinero con el que empezaste. A estos saldos se suman los ingresos " +
                       "y se restan los gastos que apuntes.",
                AutoSize = false,
                Height = 50,
                Width = 360,
                ForeColor = Theme.Current.MutedText
            };
            _grid.AddWide(hint);
            _grid.AddRow("Dinero en la cuenta (€)", _balance);
            _grid.AddRow("Dinero ahorrado (€)", _savings);

            var ok = Ui.PrimaryButton("Guardar");
            var cancel = Ui.SecondaryButton("Cancelar");
            ok.Click += (s, e) => Save();
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_grid);
            Controls.Add(Ui.ButtonBar(ok, cancel));
            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void Save()
        {
            decimal balance, savings;
            if (!Ui.ReadBalance(_grid, _balance, out balance) || !Ui.ReadBalance(_grid, _savings, out savings)) return;
            InitialBalance = balance;
            InitialSavings = savings;
            DialogResult = DialogResult.OK;
        }
    }
}
