using System;
using System.Drawing;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.Security;

namespace GestorFinancieroApp.UI
{
    internal sealed class LoginForm : Form
    {
        private readonly TextBox _name = new TextBox { MaxLength = Validation.MaxName };
        private readonly TextBox _email = new TextBox { MaxLength = Validation.MaxEmail };
        private readonly TextBox _pass = new TextBox { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly TextBox _pass2 = new TextBox { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly TextBox _balance = new TextBox { Text = "0" };
        private readonly TextBox _savings = new TextBox { Text = "0" };
        private Label _nameLabel, _pass2Label, _balanceLabel, _savingsLabel, _title;
        private Button _submit, _toggle;

        // Los avisos salen aquí, debajo de los campos. El alto es fijo para que la ventana no salte.
        private readonly Label _error = new Label { AutoSize = false, Height = 44, ForeColor = Indicator.Bad };
        private readonly Timer _countdown = new Timer { Interval = 200 };
        private bool _registerMode;

        public User User { get; private set; }

        public LoginForm()
        {
            Text = "Gestor Financiero";
            Icon = Ui.AppIcon;
            Font = Ui.Base;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            _title = new Label
            {
                Text = "Gestor Financiero",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Ui.Accent,
                AutoSize = true,
                Dock = DockStyle.Top,
                Padding = new Padding(16, 16, 16, 0)
            };

            var grid = Ui.NewFormGrid(240);
            _nameLabel = Ui.AddRow(grid, "Nombre", _name);
            Ui.AddRow(grid, "Correo", _email);
            Ui.AddRow(grid, "Contraseña", _pass);
            _pass2Label = Ui.AddRow(grid, "Repite contraseña", _pass2);
            _balanceLabel = Ui.AddRow(grid, "Dinero en la cuenta (€)", _balance);
            _savingsLabel = Ui.AddRow(grid, "Dinero ahorrado (€)", _savings);
            _error.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _error.Margin = new Padding(0, 6, 0, 0);
            grid.Controls.Add(_error, 0, grid.RowCount++);
            grid.SetColumnSpan(_error, 2);

            _submit = Ui.PrimaryButton("Entrar");
            _toggle = new Button
            {
                Text = "¿No tienes cuenta? Crear una",
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Ui.Accent
            };
            _toggle.FlatAppearance.BorderSize = 0;
            _submit.Click += (s, e) => Submit();
            _toggle.Click += (s, e) => SetMode(!_registerMode);
            _countdown.Tick += (s, e) => UpdateWait();
            foreach (TextBox box in new[] { _name, _email, _pass, _pass2, _balance, _savings })
                box.TextChanged += (s, e) => { if (!_countdown.Enabled) _error.Text = ""; };

            // El orden de alta importa: lo último añadido se acopla primero.
            Controls.Add(grid);
            Controls.Add(Ui.ButtonBar(_submit, _toggle));
            Controls.Add(_title);
            AcceptButton = _submit;
            SetMode(false);
        }

        private void SetMode(bool register)
        {
            _registerMode = register;
            _name.Visible = _nameLabel.Visible = register;
            _pass2.Visible = _pass2Label.Visible = register;
            _balance.Visible = _balanceLabel.Visible = register;
            _savings.Visible = _savingsLabel.Visible = register;
            _submit.Text = register ? "Crear cuenta" : "Entrar";
            _toggle.Text = register ? "Ya tengo cuenta" : "¿No tienes cuenta? Crear una";
            _pass.Clear();
            _pass2.Clear();
            _error.Text = "";
            UpdateWait();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _countdown.Dispose();
            base.Dispose(disposing);
        }

        private void ShowError(string message, Control field)
        {
            _error.Text = message;
            field.Focus();
        }

        /// <summary>
        /// Mientras dura la espera por contraseñas incorrectas, muestra la cuenta atrás y desactiva Entrar.
        /// Crear una cuenta sigue siendo posible.
        /// </summary>
        private void UpdateWait()
        {
            TimeSpan left = LoginThrottle.Current.Remaining;
            bool waiting = !_registerMode && left > TimeSpan.Zero;
            if (waiting)
                _error.Text = "Demasiados intentos incorrectos.\nPodrás volver a probar en " + LoginThrottle.CountdownText(left) + ".";
            else if (_countdown.Enabled)
                _error.Text = "";
            _submit.Enabled = !waiting;
            _countdown.Enabled = waiting;
        }

        private void Submit()
        {
            string email = _email.Text.Trim().ToLowerInvariant();
            string pass = _pass.Text;

            if (!Validation.IsEmail(email))
            {
                ShowError("Escribe un correo válido.", _email);
                return;
            }

            if (_registerMode) Register(email, pass);
            else Login(email, pass);
        }

        private void Login(string email, string pass)
        {
            LoginThrottle throttle = LoginThrottle.Current;
            if (throttle.Remaining > TimeSpan.Zero)
            {
                UpdateWait();
                return;
            }

            User found = null;
            bool valid = false;
            Cursor.Current = Cursors.WaitCursor;
            bool ok = Ui.Guard(this, () =>
            {
                found = Repository.FindUserByEmail(email);
                // Si el correo no existe se comprueba igual contra una de relleno, para que tarde lo mismo.
                valid = PasswordHasher.Verify(pass, found == null ? PasswordHasher.Dummy : found.PasswordHash) && found != null;
            });
            Cursor.Current = Cursors.Default;
            if (!ok) return;

            // Mismo mensaje si falla el correo o la contraseña, para no revelar cuál de los dos es.
            if (!valid)
            {
                throttle.Failed();
                if (throttle.Remaining > TimeSpan.Zero) AppLog.Info("Espera activada por varias contraseñas incorrectas");
                _pass.Clear();
                ShowError("Correo o contraseña incorrectos.", _pass);
                UpdateWait();
                return;
            }

            throttle.Succeeded();
            UpgradePassword(found, pass);
            found.PasswordHash = null;
            User = found;
            DialogResult = DialogResult.OK;
        }

        /// <summary>
        /// Las cuentas creadas con una protección más débil se renuevan al entrar, con la misma contraseña.
        /// Si no se puede guardar, se entra igualmente y se intentará la próxima vez.
        /// </summary>
        private static void UpgradePassword(User user, string pass)
        {
            if (!PasswordHasher.NeedsUpgrade(user.PasswordHash)) return;
            try
            {
                Repository.UpdatePasswordHash(user.Id, PasswordHasher.Hash(pass));
            }
            catch (Exception ex)
            {
                AppLog.Error("Renovar la protección de la contraseña", ex);
            }
        }

        private void Register(string email, string pass)
        {
            string name = _name.Text.Trim();
            if (name.Length == 0) { ShowError("Escribe tu nombre.", _name); return; }
            if (pass.Length < 8) { ShowError("La contraseña debe tener al menos 8 caracteres.", _pass); return; }
            if (pass != _pass2.Text) { ShowError("Las contraseñas no coinciden.", _pass2); return; }

            decimal balance, savings;
            if (!Money.TryParse(_balance.Text, out balance) || balance < 0 || balance > Money.Max ||
                !Money.TryParse(_savings.Text, out savings) || savings < 0 || savings > Money.Max)
            {
                ShowError("El dinero en la cuenta y el ahorrado deben ser números de 0 o más (pon 0 si no tienes).", _balance);
                return;
            }

            User created = null;
            string problem = null;
            Cursor.Current = Cursors.WaitCursor;
            bool ok = Ui.Guard(this, () =>
            {
                try { created = Repository.CreateUser(name, email, PasswordHasher.Hash(pass), balance, savings); }
                catch (UserException ex) { problem = ex.Message; } // por ejemplo, un correo que ya tiene cuenta
            });
            Cursor.Current = Cursors.Default;
            if (problem != null) ShowError(problem, _email);
            if (!ok || created == null) return;

            User = created;
            DialogResult = DialogResult.OK;
        }
    }
}
