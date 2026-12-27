using System;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.Security;

namespace GestorFinancieroApp.UI
{
    /// <summary>
    /// Aviso en rojo debajo de los campos donde se escribe una contraseña o un código. Mientras dura la espera
    /// por varios fallos muestra la cuenta atrás, que es la misma en todas las pantallas.
    /// </summary>
    internal sealed class AttemptLabel : Label
    {
        private readonly Timer _timer = new Timer { Interval = 200 };
        private bool _applies = true;

        public AttemptLabel()
        {
            // El alto es fijo para que la ventana no salte.
            AutoSize = false;
            Height = 44;
            ForeColor = Indicator.Bad;
            Anchor = AnchorStyles.Left | AnchorStyles.Right;
            Margin = new Padding(0, 6, 0, 0);
            _timer.Tick += (s, e) => UpdateWait();
        }

        /// <summary>Se lanza al empezar y al terminar la espera, para desactivar o activar el botón.</summary>
        public event EventHandler WaitingChanged;

        public bool Waiting { get; private set; }

        /// <summary>false donde no hay que esperar, como al crear una cuenta.</summary>
        public bool Applies
        {
            set
            {
                _applies = value;
                UpdateWait();
            }
        }

        public void ShowError(string message, Control field)
        {
            Text = message;
            field.Focus();
        }

        public void ClearError()
        {
            if (!Waiting) Text = "";
        }

        /// <summary>Apunta un fallo de la cuenta o el código indicados, muestra el aviso y empieza la espera si toca.</summary>
        public void Fail(string account, string message, Control field)
        {
            LoginThrottle.Current.Failed(account);
            if (LoginThrottle.Current.Remaining > TimeSpan.Zero) AppLog.Info("Espera activada por varios intentos incorrectos");
            ShowError(message, field);
            UpdateWait();
        }

        public void UpdateWait()
        {
            TimeSpan left = LoginThrottle.Current.Remaining;
            bool waiting = _applies && left > TimeSpan.Zero;
            if (waiting)
                Text = "Demasiados intentos incorrectos.\nPodrás volver a probar en " + LoginThrottle.CountdownText(left) + ".";
            else if (Waiting)
                Text = "";

            _timer.Enabled = waiting;
            if (waiting == Waiting) return;
            Waiting = waiting;
            if (WaitingChanged != null) WaitingChanged(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
