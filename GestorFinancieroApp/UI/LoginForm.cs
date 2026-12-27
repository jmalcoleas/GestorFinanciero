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
        private Button _submit, _toggle, _forgot;
        private readonly AttemptLabel _error = new AttemptLabel();
        private bool _registerMode;

        public User User { get; private set; }

        public LoginForm()
        {
            Text = "Gestor Financiero";
            Icon = Ui.AppIcon;
            Font = Ui.Base;
            BackColor = Theme.Current.Card;
            ForeColor = Theme.Current.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            _title = new Label
            {
                Text = "Gestor Financiero",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Theme.Current.Primary,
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
            _forgot = LinkButton("He olvidado mi correo o mi contraseña");
            Ui.AddWide(grid, _error);

            _submit = Ui.PrimaryButton("Entrar");
            _toggle = LinkButton("¿No tienes cuenta? Crear una");
            _submit.Click += (s, e) => Submit();
            _toggle.Click += (s, e) => SetMode(!_registerMode);
            _forgot.Click += (s, e) => RecoverAccount();
            _error.WaitingChanged += (s, e) => _submit.Enabled = !_error.Waiting;
            foreach (TextBox box in new[] { _name, _email, _pass, _pass2, _balance, _savings })
                box.TextChanged += (s, e) => _error.ClearError();

            // El orden de alta importa: lo último añadido se acopla primero.
            var forgotBar = Ui.ButtonBar(_forgot);
            forgotBar.FlowDirection = FlowDirection.LeftToRight;
            forgotBar.Padding = new Padding(12, 0, 12, 0);
            var buttons = Ui.ButtonBar(_submit, _toggle);
            Controls.Add(grid);
            Controls.Add(forgotBar);
            Controls.Add(buttons);
            Controls.Add(_title);
            // Con el tabulador, después de la contraseña va Entrar.
            grid.TabIndex = 0;
            buttons.TabIndex = 1;
            forgotBar.TabIndex = 2;
            AcceptButton = _submit;
            SetMode(false);
        }

        private static Button LinkButton(string text)
        {
            var b = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, ForeColor = Theme.Current.Primary };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void SetMode(bool register)
        {
            _registerMode = register;
            _name.Visible = _nameLabel.Visible = register;
            _pass2.Visible = _pass2Label.Visible = register;
            _balance.Visible = _balanceLabel.Visible = register;
            _savings.Visible = _savingsLabel.Visible = register;
            _forgot.Visible = !register;
            _submit.Text = register ? "Crear cuenta" : "Entrar";
            _toggle.Text = register ? "Ya tengo cuenta" : "¿No tienes cuenta? Crear una";
            _pass.Clear();
            _pass2.Clear();
            _error.Text = "";
            _error.Applies = !register; // durante la espera se puede crear una cuenta, pero no entrar
        }

        /// <summary>Con el código de recuperación se entra directamente. Si se cancela tras ver el correo, queda escrito.</summary>
        private void RecoverAccount()
        {
            using (var dlg = new RecoverAccountDialog())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    User = dlg.User;
                    DialogResult = DialogResult.OK;
                    return;
                }
                if (dlg.Email.Length > 0)
                {
                    _email.Text = dlg.Email;
                    _pass.Focus();
                }
            }
            _error.UpdateWait(); // los fallos del código cuentan para la misma espera
        }

        private void Submit()
        {
            string email = _email.Text.Trim().ToLowerInvariant();
            string pass = _pass.Text;

            if (!Validation.IsEmail(email))
            {
                _error.ShowError("Escribe un correo válido.", _email);
                return;
            }

            if (_registerMode) Register(email, pass);
            else Login(email, pass);
        }

        private void Login(string email, string pass)
        {
            _error.UpdateWait();
            if (_error.Waiting) return;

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
                _pass.Clear();
                _error.Fail(email, "Correo o contraseña incorrectos.", _pass);
                return;
            }

            LoginThrottle.Current.Succeeded(email);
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
                Repository.UpdatePasswordHash(user.Id, user.PasswordHash, PasswordHasher.Hash(pass));
            }
            catch (Exception ex)
            {
                AppLog.Error("Renovar la protección de la contraseña", ex);
            }
        }

        private void Register(string email, string pass)
        {
            string name = _name.Text.Trim();
            if (name.Length == 0) { _error.ShowError("Escribe tu nombre.", _name); return; }
            if (pass.Length < Validation.MinPassword)
            {
                _error.ShowError("La contraseña debe tener al menos " + Validation.MinPassword + " caracteres.", _pass);
                return;
            }
            if (pass != _pass2.Text) { _error.ShowError("Las contraseñas no coinciden.", _pass2); return; }

            decimal balance, savings;
            if (!Money.TryParse(_balance.Text, out balance) || balance < 0 || balance > Money.Max ||
                !Money.TryParse(_savings.Text, out savings) || savings < 0 || savings > Money.Max)
            {
                _error.ShowError("El dinero en la cuenta y el ahorrado deben ser números de 0 o más (pon 0 si no tienes).", _balance);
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
            if (problem != null) _error.ShowError(problem, _email);
            if (!ok || created == null) return;

            User = created;
            DialogResult = DialogResult.OK;
        }
    }
}
