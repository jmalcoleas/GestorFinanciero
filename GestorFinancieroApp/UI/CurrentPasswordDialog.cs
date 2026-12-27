using System.Drawing;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Security;

namespace GestorFinancieroApp.UI
{
    /// <summary>Pide la contraseña actual antes de un cambio delicado, con la misma espera que el login.</summary>
    internal sealed class CurrentPasswordDialog : Form
    {
        private readonly User _user;
        private readonly TextBox _pass = new TextBox { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly AttemptLabel _error = new AttemptLabel();

        public string Password { get; private set; }

        public CurrentPasswordDialog(User user, string title, string explanation)
        {
            _user = user;
            Text = title;
            Font = Ui.Base;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var grid = Ui.NewFormGrid(260);
            Ui.AddWide(grid, Ui.Paragraph(explanation, SystemColors.ControlText, 390));
            Ui.AddRow(grid, "Contraseña actual", _pass);
            Ui.AddWide(grid, _error);

            var next = Ui.PrimaryButton("Continuar");
            var cancel = Ui.SecondaryButton("Cancelar");
            next.Click += (s, e) => Check();
            cancel.DialogResult = DialogResult.Cancel;
            _pass.TextChanged += (s, e) => _error.ClearError();
            _error.WaitingChanged += (s, e) => next.Enabled = !_error.Waiting;

            Controls.Add(grid);
            Controls.Add(Ui.ButtonBar(next, cancel));
            AcceptButton = next;
            CancelButton = cancel;
            _error.UpdateWait();
        }

        private void Check()
        {
            _error.UpdateWait();
            if (_error.Waiting) return;

            string pass = _pass.Text;
            bool valid = false;
            Cursor.Current = Cursors.WaitCursor;
            bool ok = Ui.Guard(this, () => valid = Repository.CheckPassword(_user.Id, pass));
            Cursor.Current = Cursors.Default;
            if (!ok) return;

            if (!valid)
            {
                _pass.Clear();
                _error.Fail(_user.Email, "La contraseña no es correcta.", _pass);
                return;
            }
            LoginThrottle.Current.Succeeded(_user.Email);
            Password = pass;
            DialogResult = DialogResult.OK;
        }
    }
}
