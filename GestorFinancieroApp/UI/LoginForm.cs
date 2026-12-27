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
        private readonly FormGrid _grid = new FormGrid(260);
        private readonly TextBox _name = new TextBox { MaxLength = Validation.MaxName };
        private readonly TextBox _email = new TextBox { MaxLength = Validation.MaxEmail };
        private readonly TextBox _pass = new TextBox { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly TextBox _pass2 = new TextBox { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly TextBox _balance = new TextBox { Text = "0" };
        private readonly TextBox _savings = new TextBox { Text = "0" };
        private Button _submit, _toggle, _forgot;
        private readonly AttemptLabel _error = new AttemptLabel();
        private bool _registerMode;

        public User User { get; private set; }

        public LoginForm()
        {
            Text = "Gestor Financiero";
            Icon = Ui.AppIcon;
            Font = Ui.Base;
            BackColor = Theme.Current.Background;
            ForeColor = Theme.Current.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            WindowsTheme.FollowTitleBar(this);

            var title = new Label
            {
                Text = "Gestor Financiero",
                Font = Ui.Title,
                ForeColor = Theme.Current.Primary,
                AutoSize = true,
                Dock = DockStyle.Top,
                Padding = new Padding(14, 12, 16, 0)
            };

            _grid.AddRow("Nombre", _name);
            _grid.AddRow("Correo", _email);
            _grid.AddRow("Contraseña", _pass);
            _grid.AddRow("Repite contraseña", _pass2);
            _grid.AddRow("Dinero en la cuenta (€)", _balance);
            _grid.AddRow("Dinero ahorrado (€)", _savings);
            _forgot = Ui.TextButton("He olvidado mi correo o mi contraseña");
            _grid.AddWide(_error);

            _submit = Ui.PrimaryButton("Entrar");
            _toggle = Ui.TextButton("¿No tienes cuenta? Crear una");
            _submit.Click += (s, e) => Submit();
            _toggle.Click += (s, e) => SetMode(!_registerMode);
            _forgot.Click += (s, e) => RecoverAccount();
            _error.WaitingChanged += (s, e) => _submit.Enabled = !_error.Waiting;
            foreach (TextBox box in new[] { _name, _email, _pass, _pass2, _balance, _savings })
                box.TextChanged += (s, e) => _error.ClearError();
            _pass.TextChanged += (s, e) => _grid.ClearError(_pass2); // si no coincidían, puede que ahora sí

            // El orden de alta importa: lo último añadido se acopla primero.
            Control actions = BuildActions();
            var card = new CardPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Location = new Point(24, 24) };
            card.Margin = Padding.Empty; // el mismo fondo por los cuatro lados
            card.Padding = new Padding(8); // para que el contenido no tape las esquinas redondeadas
            card.Controls.Add(_grid);
            card.Controls.Add(actions);
            card.Controls.Add(title);
            Padding = new Padding(24);
            Controls.Add(card);
            _grid.TabIndex = 0;
            actions.TabIndex = 1;
            AcceptButton = _submit;
            SetMode(false);
        }

        /// <summary>
        /// Los botones de texto empiezan donde las etiquetas y el principal termina donde los campos, para que todo
        /// quede en los mismos dos márgenes.
        /// </summary>
        private Control BuildActions()
        {
            var actions = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 2, RowCount = 2 };
            actions.Padding = new Padding(_grid.Padding.Left - AppButton.TextInset, 0, _grid.Padding.Right, 12);
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            actions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _forgot.Margin = _toggle.Margin = _submit.Margin = new Padding(0, 4, 0, 4);
            _forgot.Anchor = _toggle.Anchor = AnchorStyles.Left;
            _submit.Anchor = AnchorStyles.Right;
            actions.Controls.Add(_forgot, 0, 0);
            actions.SetColumnSpan(_forgot, 2);
            actions.Controls.Add(_toggle, 0, 1);
            actions.Controls.Add(_submit, 1, 1);
            // Con el tabulador, después de la contraseña va Entrar.
            _submit.TabIndex = 0;
            _toggle.TabIndex = 1;
            _forgot.TabIndex = 2;
            return actions;
        }

        private void SetMode(bool register)
        {
            _registerMode = register;
            _grid.ShowRow(_name, register);
            _grid.ShowRow(_pass2, register);
            _grid.ShowRow(_balance, register);
            _grid.ShowRow(_savings, register);
            _forgot.Visible = !register;
            _error.Visible = !register; // al crear la cuenta, cada error sale en su campo
            _submit.Text = register ? "Crear cuenta" : "Entrar";
            _toggle.Text = register ? "Ya tengo cuenta" : "¿No tienes cuenta? Crear una";
            _pass.Clear();
            _pass2.Clear();
            _grid.ClearError(_email);
            _grid.ClearError(_pass); // si ya estaba vacía, vaciarla no quita su error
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
                _grid.ShowError(_email, "Escribe un correo como ana@ejemplo.com.");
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
            if (name.Length == 0) { _grid.ShowError(_name, "Escribe tu nombre."); return; }
            if (pass.Length < Validation.MinPassword)
            {
                _grid.ShowError(_pass, "Pon al menos " + Validation.MinPassword + " caracteres.");
                return;
            }
            if (pass != _pass2.Text) { _grid.ShowError(_pass2, "Las contraseñas no coinciden."); return; }

            decimal balance, savings;
            if (!Ui.ReadBalance(_grid, _balance, out balance) || !Ui.ReadBalance(_grid, _savings, out savings)) return;

            User created = null;
            string problem = null;
            Cursor.Current = Cursors.WaitCursor;
            bool ok = Ui.Guard(this, () =>
            {
                try { created = Repository.CreateUser(name, email, PasswordHasher.Hash(pass), balance, savings); }
                catch (UserException ex) { problem = ex.Message; } // por ejemplo, un correo que ya tiene cuenta
            });
            Cursor.Current = Cursors.Default;
            if (problem != null) _grid.ShowError(_email, problem);
            if (!ok || created == null) return;

            User = created;
            DialogResult = DialogResult.OK;
        }
    }
}
