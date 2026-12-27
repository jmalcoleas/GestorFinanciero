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
    /// En un gasto se ve, mientras se escribe, cuánto quedaría en su mes.
    /// </summary>
    internal sealed class TransactionDialog : Form
    {
        private const int InputWidth = 300;

        private readonly int _userId;
        private readonly TransactionRow _existing;
        private readonly bool _isMonthPrompt;
        private readonly FormGrid _grid = new FormGrid(InputWidth);
        private readonly DropList _type = new DropList(false);
        private readonly DropList _category = new DropList(true) { MaxLength = 100 };
        private readonly DateBox _date = new DateBox();
        private readonly TextBox _amount = new TextBox();
        private readonly TextBox _savings = new TextBox { Text = "0" };
        // Ocupa su sitio aunque esté vacía, para que los demás campos no se muevan al escribir. Solo pasa a una segunda
        // línea con importes muy grandes.
        private readonly Label _result = new Label
        {
            AutoSize = true,
            MinimumSize = new Size(0, Ui.Base.Height + 6), // una línea entera
            MaximumSize = new Size(InputWidth, 0),
            ForeColor = Theme.Current.MutedText
        };
        private readonly TextBox _description = new TextBox { MaxLength = 255 };

        // Lo que queda en el último mes consultado, para no leer la base de datos con cada tecla.
        private DateTime? _availableMonth;
        private decimal? _available;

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
            _existing = existing;
            _isMonthPrompt = monthPrompt.HasValue;
            if (_isMonthPrompt) Text = "Ingreso principal de " + Money.MonthName(monthPrompt.Value).ToLower(Money.Es);
            Ui.SetUpDialog(this);

            _type.Items.AddRange(new object[] { "Gasto", "Ingreso" });
            _type.SelectedIndex = (monthPrompt.HasValue || (existing != null ? existing.IsIncome : income)) ? 1 : 0;
            _type.Enabled = !monthPrompt.HasValue;
            _type.SelectedIndexChanged += (s, e) => { _category.Text = ""; LoadCategories(); UpdateType(); };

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
            // El importe va primero: es lo que siempre hay que escribir, y el cursor empieza en él.
            _grid.AddRow("Importe (€)", _amount);
            _grid.AddRow("De ello a ahorros (€)", _savings);
            _grid.AddHint(_result);
            _grid.AddRow("Tipo", _type);
            _grid.AddRow("Categoría", _category);
            _grid.AddRow("Fecha", _date);
            _grid.AddRow("Descripción", _description);

            _amount.TextChanged += (s, e) =>
            {
                _grid.ClearError(_savings); // el máximo para ahorros depende del importe
                UpdateResult();
            };
            _savings.TextChanged += (s, e) => UpdateResult();
            _date.TextChanged += (s, e) => UpdateResult(); // lo que queda es el del mes de la fecha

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
                _date.SetDate(existing.Date);
                _amount.Text = existing.Amount.ToString("0.00", Money.Es);
                _savings.Text = existing.Savings.ToString("0.00", Money.Es);
                _description.Text = existing.Description;
            }
            else
            {
                _category.Text = categoryName ?? (monthPrompt.HasValue ? "Salario" : "");
                _date.SetDate(date);
            }
            UpdateType();
        }

        private void UpdateType()
        {
            if (!_isMonthPrompt) Text = (_existing == null ? "Nuevo " : "Editar ") + (IsIncome ? "ingreso" : "gasto");
            _grid.ShowRow(_savings, IsIncome);
            UpdateResult();
        }

        // Mientras se escribe no se riñe: si algo está mal, la línea se queda vacía y se explica al guardar.
        private void UpdateResult()
        {
            _result.Text = IsIncome ? IncomeResult() : ExpenseResult();
        }

        private string IncomeResult()
        {
            decimal amount, savings = 0;
            bool valid = Money.TryParse(_amount.Text, out amount) && Money.TryParse(_savings.Text, out savings) &&
                         savings >= 0 && savings <= amount;
            return valid ? "A la cuenta: " + Money.Format(amount - savings) : "";
        }

        private string ExpenseResult()
        {
            decimal amount;
            DateTime date;
            if (!Money.TryParse(_amount.Text, out amount) || amount <= 0 || amount > Money.Max) return "";
            if (!_date.TryRead(out date) || !Validation.IsDate(date)) return "";
            decimal? available = AvailableIn(date);
            if (!available.HasValue) return "";
            return Indicator.AfterExpenseText(
                Indicator.AvailableAfterExpense(available.Value, amount, date, _existing), date, DateTime.Today);
        }

        /// <summary>Lo que queda en el mes de una fecha, o null si no se ha podido leer.</summary>
        private decimal? AvailableIn(DateTime date)
        {
            var month = new DateTime(date.Year, date.Month, 1);
            if (_availableMonth == month) return _available;
            _availableMonth = month;
            _available = null;
            try
            {
                decimal income, savings, expenses;
                Repository.GetSummary(_userId, month.Year, month.Month, out income, out savings, out expenses);
                _available = income - savings - expenses;
            }
            catch (Exception ex)
            {
                // Es solo una ayuda: sin ella se puede guardar igual, así que no se interrumpe con un aviso. Tampoco se
                // repite la lectura con cada tecla, porque si los datos están ocupados cada intento haría esperar.
                AppLog.Error("Calcular lo que quedaría", ex);
            }
            return _available;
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
            DateTime date;
            decimal amount, savings = 0;
            // En el orden en que se ven los campos.
            if (!Ui.ReadAmount(_grid, _amount, "El importe debe ser mayor que 0, por ejemplo 1.200,50.", out amount)) return;
            if (IsIncome && (!Money.TryParse(_savings.Text, out savings) || savings < 0 || savings > amount))
            {
                _grid.ShowError(_savings, "Debe ser un número entre 0 y el importe del ingreso, escrito como 1.200,50.");
                return;
            }
            if (category.Length == 0) { _grid.ShowError(_category, "Elige o escribe una categoría."); return; }
            if (!_date.TryRead(out date)) { _grid.ShowError(_date, "Escribe una fecha que exista, con día, mes y año, por ejemplo 27/12/2026."); return; }
            if (!Validation.IsDate(date))
            {
                _grid.ShowError(_date, "La fecha debe estar entre " + Validation.MinDate.Year + " y " + Validation.MaxDate.Year + ".");
                return;
            }

            string type = IsIncome ? "income" : "expense";
            int categoryId = 0;
            if (!Ui.Guard(this, () => categoryId = Repository.GetOrCreateCategory(_userId, category, type))) return;

            CategoryId = categoryId;
            Date = date;
            Amount = amount;
            Savings = IsIncome ? savings : 0;
            Description = _description.Text.Trim();
            DialogResult = DialogResult.OK;
        }
    }
}
