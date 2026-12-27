using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.Security;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Volver a entrar con el código de recuperación, en dos pasos: escribir el código y, si es correcto, ver el
    /// correo y poner una contraseña nueva. El código solo se gasta al guardar la contraseña.
    /// </summary>
    internal sealed class RecoverAccountDialog : Form
    {
        private const int TextWidth = 420;

        private readonly FormGrid _grid = new FormGrid(280);
        private readonly CodeInput _code = new CodeInput { MaxLength = 100, CharacterCasing = CharacterCasing.Upper };
        private readonly TextBox _email = new TextBox { ReadOnly = true };
        private readonly TextBox _pass = new TextBox { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly TextBox _pass2 = new TextBox { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly Label _intro = Ui.Paragraph("", Theme.Current.Text, TextWidth);
        private readonly Label _note = Ui.Paragraph(
            "Al guardar, este código deja de valer y te daremos otro. Si solo habías olvidado el correo, pulsa Cancelar " +
            "y entra con tu contraseña de siempre: el código seguirá valiendo.", Theme.Current.MutedText, TextWidth);
        private readonly AttemptLabel _error = new AttemptLabel();
        private readonly Button _next = Ui.PrimaryButton("Continuar");
        private bool _codeAccepted;

        /// <summary>La cuenta recuperada, si se ha guardado la contraseña nueva.</summary>
        public User User { get; private set; }

        /// <summary>El correo de la cuenta, si el código era correcto, aunque después se cancele.</summary>
        public string Email { get { return _email.Text; } }

        public RecoverAccountDialog()
        {
            Text = "Recuperar la cuenta";
            Ui.SetUpDialog(this);

            _grid.AddWide(_intro);
            _grid.AddRow("Código", _code);
            _grid.AddRow("Tu correo", _email);
            _grid.AddRow("Contraseña nueva", _pass);
            _grid.AddRow("Repite contraseña", _pass2);
            _grid.AddWide(_note);
            _grid.AddWide(_error);

            var cancel = Ui.SecondaryButton("Cancelar");
            cancel.DialogResult = DialogResult.Cancel;
            _next.Click += (s, e) => { if (_codeAccepted) SavePassword(); else CheckCode(); };
            foreach (TextBox box in new[] { _code, _pass, _pass2 }) box.TextChanged += (s, e) => _error.ClearError();
            _pass.TextChanged += (s, e) => _grid.ClearError(_pass2); // si no coincidían, puede que ahora sí
            _error.WaitingChanged += (s, e) => _next.Enabled = !_error.Waiting;

            Controls.Add(_grid);
            Controls.Add(Ui.ButtonBar(_next, cancel));
            AcceptButton = _next;
            CancelButton = cancel;
            ShowStep(false);
        }

        private void ShowStep(bool codeAccepted)
        {
            _codeAccepted = codeAccepted;
            _intro.Text = codeAccepted
                ? "El código es correcto. Pon una contraseña nueva para entrar. Tus datos no cambian."
                : "Escribe el código de recuperación que guardaste. Da igual si usas mayúsculas, minúsculas o guiones.";
            _grid.ShowRow(_code, !codeAccepted);
            _grid.ShowRow(_email, codeAccepted);
            _grid.ShowRow(_pass, codeAccepted);
            _grid.ShowRow(_pass2, codeAccepted);
            _note.Visible = codeAccepted;
            _next.Text = codeAccepted ? "Guardar y entrar" : "Continuar";
            _error.Applies = !codeAccepted;
            ActiveControl = codeAccepted ? _pass : _code;
        }

        private void CheckCode()
        {
            string id, secret;
            if (!RecoveryCode.TryParse(_code.Text, out id, out secret))
            {
                // Falta o sobra algo: no se ha llegado a probar, así que no cuenta como intento.
                _grid.ShowError(_code, "El código tiene 20 letras y números, sin 0, 1, I ni O. Revisa que esté completo.");
                return;
            }
            _error.UpdateWait();
            if (_error.Waiting) return;

            string code = _code.Text;
            User found = null;
            Cursor.Current = Cursors.WaitCursor;
            bool ok = Ui.Guard(this, () => found = Repository.FindUserByRecoveryCode(code));
            Cursor.Current = Cursors.Default;
            if (!ok) return;

            string attempt = "código " + id;
            if (found == null)
            {
                // Mismo mensaje si no existe, está mal escrito o ya se ha gastado.
                _error.Fail(attempt, "Ese código no es correcto o ya no vale.", _code);
                return;
            }
            LoginThrottle.Current.Succeeded(attempt);
            LoginThrottle.Current.Succeeded(found.Email);
            _email.Text = found.Email;
            ShowStep(true);
        }

        private void SavePassword()
        {
            string pass = _pass.Text;
            if (pass.Length < Validation.MinPassword)
            {
                _grid.ShowError(_pass, "Pon al menos " + Validation.MinPassword + " caracteres.");
                return;
            }
            if (pass != _pass2.Text) { _grid.ShowError(_pass2, "Las contraseñas no coinciden."); return; }

            string code = _code.Text;
            User recovered = null;
            Cursor.Current = Cursors.WaitCursor;
            bool ok = Ui.Guard(this, () => recovered = Repository.RecoverAccount(code, PasswordHasher.Hash(pass)));
            Cursor.Current = Cursors.Default;
            if (!ok) return;

            if (recovered == null) // se ha gastado o cambiado desde otra ventana mientras tanto
            {
                _pass.Clear();
                _pass2.Clear();
                _email.Clear();
                ShowStep(false);
                _error.ShowError("Ese código ya no vale. No se ha cambiado nada.", _code);
                return;
            }
            AppLog.Info("Contraseña cambiada con un código de recuperación");
            User = recovered;
            DialogResult = DialogResult.OK;
        }

        /// <summary>Junta en una línea un código copiado en varias: Windows solo pegaría la primera.</summary>
        internal static string JoinLines(string pasted)
        {
            return string.Join(" ", pasted.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
        }

        private sealed class CodeInput : TextBox
        {
            private const int WmPaste = 0x0302;

            protected override void WndProc(ref Message m)
            {
                if (m.Msg != WmPaste)
                {
                    base.WndProc(ref m);
                    return;
                }
                string text;
                try { text = Clipboard.GetText(); }
                catch (ExternalException) { return; } // otro programa tiene ocupado el portapapeles
                text = JoinLines(text);
                int room = MaxLength - (TextLength - SelectionLength);
                if (text.Length > 0 && room > 0) Paste(text.Length > room ? text.Substring(0, room) : text);
            }
        }
    }
}
