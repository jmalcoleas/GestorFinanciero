using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Alta y edición de ingresos y gastos. Si escribes una categoría nueva, se crea al guardar.
    /// En un ingreso puedes indicar cuánto va directo a ahorros; el resto entra en la cuenta.
    /// </summary>
    internal sealed class TransactionDialog : Form
    {
        private readonly int _userId;
        private readonly FormGrid _grid = new FormGrid(280);
        private readonly ComboBox _type = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _category = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 100 };
        private readonly DateTimePicker _date = new DateTimePicker { Format = DateTimePickerFormat.Short };
        private readonly TextBox _amount = new TextBox();
        private readonly TextBox _savings = new TextBox { Text = "0" };
        private readonly Label _split = new Label { AutoSize = false, Height = 22, ForeColor = Theme.Current.MutedText };
        private readonly TextBox _description = new TextBox { MaxLength = 255 };

        public int CategoryId { get; private set; }
        public DateTime Date { get; private set; }
        public decimal Amount { get; private set; }
        public decimal Savings { get; private set; }
        public string Description { get; private set; }
        public bool IsIncome { get { return _type.SelectedIndex == 1; } }

        /// <param name="existing">Transacción a editar, o null para una nueva.</param>
        /// <param name="monthPrompt">Si no es null, el diálogo se usa como "ingreso principal" de ese mes (solo ingreso, con opción de omitir).</param>
        public TransactionDialog(int userId, TransactionRow existing, bool income, string categoryName, DateTime date,
            DateTime? monthPrompt = null)
        {
            _userId = userId;
            Text = monthPrompt.HasValue ? "Ingreso principal de " + Money.MonthName(monthPrompt.Value).ToLower(Money.Es)
                 : existing == null ? "Nuevo movimiento" : "Editar movimiento";
            Ui.SetUpDialog(this);

            _type.Items.AddRange(new object[] { "Gasto", "Ingreso" });
            _type.SelectedIndex = (monthPrompt.HasValue || (existing != null ? existing.IsIncome : income)) ? 1 : 0;
            _type.Enabled = !monthPrompt.HasValue;
            _type.SelectedIndexChanged += (s, e) => { _category.Text = ""; LoadCategories(); UpdateSavingsVisibility(); };

            if (monthPrompt.HasValue)
            {
                var intro = new Label
                {
                    Text = "Empieza el mes apuntando tu ingreso y cuánto de él va a ahorros. " +
                           "El resto quedará disponible para gastar.",
                    AutoSize = false,
                    Height = 50,
                    Anchor = AnchorStyles.Left | AnchorStyles.Right,
                    ForeColor = Theme.Current.MutedText
                };
                _grid.AddWide(intro);
            }
            _grid.AddRow("Tipo", _type);
            _grid.AddRow("Categoría", _category);
            _grid.AddRow("Fecha", _date);
            _grid.AddRow("Importe (€)", _amount);
            _grid.AddRow("De ello a ahorros (€)", _savings);
            _split.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _grid.AddHint(_split);
            _grid.AddRow("Descripción", _description);

            _amount.TextChanged += (s, e) =>
            {
                _grid.ClearError(_savings); // el máximo para ahorros depende del importe
                UpdateSplit();
            };
            _savings.TextChanged += (s, e) => UpdateSplit();

            var ok = Ui.PrimaryButton("Guardar");
            var cancel = Ui.SecondaryButton(monthPrompt.HasValue ? "Omitir este mes" : "Cancelar");
            ok.Click += (s, e) => Save();
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_grid);
            Controls.Add(Ui.ButtonBar(ok, cancel));
            AcceptButton = ok;
            CancelButton = cancel;

            LoadCategories();
            if (existing != null)
            {
                _category.Text = existing.CategoryName;
                _date.Value = existing.Date;
                _amount.Text = existing.Amount.ToString("0.00", Money.Es);
                _savings.Text = existing.Savings.ToString("0.00", Money.Es);
                _description.Text = existing.Description;
            }
            else
            {
                _category.Text = categoryName ?? (monthPrompt.HasValue ? "Salario" : "");
                _date.Value = date;
            }
            UpdateSavingsVisibility();
        }

        private void UpdateSavingsVisibility()
        {
            _grid.ShowRow(_savings, IsIncome);
            _split.Visible = IsIncome;
            UpdateSplit();
        }

        private void UpdateSplit()
        {
            decimal amount, savings = 0;
            if (!IsIncome) return;
            // Mientras se escribe no se riñe: lo que esté mal se explica al guardar.
            bool valid = Money.TryParse(_amount.Text, out amount) && Money.TryParse(_savings.Text, out savings) &&
                         savings >= 0 && savings <= amount;
            _split.Text = valid ? "A la cuenta: " + Money.Format(amount - savings) : "";
        }

        private void LoadCategories()
        {
            _category.Items.Clear();
            string type = IsIncome ? "income" : "expense";
            Ui.Guard(this, () =>
                _category.Items.AddRange(Repository.GetCategories(_userId, type).Select(c => (object)c.Name).ToArray()));
        }

        private void Save()
        {
            string category = _category.Text.Trim();
            decimal amount, savings = 0;
            if (category.Length == 0) { _grid.ShowError(_category, "Elige o escribe una categoría."); return; }
            if (!Validation.IsDate(_date.Value))
            {
                _grid.ShowError(_date, "La fecha debe estar entre " + Validation.MinDate.Year + " y " + Validation.MaxDate.Year + ".");
                return;
            }
            if (!Money.TryParse(_amount.Text, out amount) || amount <= 0 || amount > Money.Max)
            {
                _grid.ShowError(_amount, "El importe debe ser mayor que 0, por ejemplo 12,50.");
                return;
            }
            if (IsIncome && (!Money.TryParse(_savings.Text, out savings) || savings < 0 || savings > amount))
            {
                _grid.ShowError(_savings, "Debe ser un número entre 0 y el importe del ingreso.");
                return;
            }

            string type = IsIncome ? "income" : "expense";
            int categoryId = 0;
            if (!Ui.Guard(this, () => categoryId = Repository.GetOrCreateCategory(_userId, category, type))) return;

            CategoryId = categoryId;
            Date = _date.Value.Date;
            Amount = amount;
            Savings = IsIncome ? savings : 0;
            Description = _description.Text.Trim();
            DialogResult = DialogResult.OK;
        }
    }
}
