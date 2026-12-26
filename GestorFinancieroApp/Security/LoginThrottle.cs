using System;
using System.Diagnostics;

namespace GestorFinancieroApp.Security
{
    /// <summary>
    /// Frena a quien prueba contraseñas: tras 5 fallos seguidos hay que esperar 30 segundos, y cada fallo
    /// posterior dobla la espera hasta un máximo de 15 minutos. Entrar bien pone la cuenta a cero.
    /// Cuenta todos los correos juntos, para que cambiar de correo no sirva para saltárselo.
    /// Vive en memoria: al cerrar la aplicación se reinicia.
    /// </summary>
    internal sealed class LoginThrottle
    {
        public const int FreeAttempts = 5;
        private static readonly TimeSpan FirstWait = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(15);

        // Cronómetro y no la hora de Windows, que se puede cambiar para saltarse la espera.
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        /// <summary>Contador único: se conserva al cerrar sesión y volver al login.</summary>
        public static readonly LoginThrottle Current = new LoginThrottle(() => Clock.Elapsed);

        private readonly Func<TimeSpan> _now;
        private int _failures;
        private TimeSpan _lockedUntil;

        public LoginThrottle(Func<TimeSpan> now)
        {
            _now = now;
        }

        /// <summary>Lo que falta para poder intentarlo; cero si no hay que esperar.</summary>
        public TimeSpan Remaining
        {
            get
            {
                TimeSpan left = _lockedUntil - _now();
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        public void Failed()
        {
            _failures++;
            if (_failures < FreeAttempts) return;

            int doublings = Math.Min(_failures - FreeAttempts, 10);
            double seconds = Math.Min(FirstWait.TotalSeconds * Math.Pow(2, doublings), MaxWait.TotalSeconds);
            _lockedUntil = _now() + TimeSpan.FromSeconds(seconds);
        }

        public void Succeeded()
        {
            _failures = 0;
            _lockedUntil = TimeSpan.Zero;
        }

        /// <summary>La espera en palabras: "30 segundos", "2 minutos".</summary>
        public static string WaitText(TimeSpan wait)
        {
            int seconds = (int)Math.Ceiling(wait.TotalSeconds);
            if (seconds < 60) return seconds == 1 ? "1 segundo" : seconds + " segundos";
            int minutes = (int)Math.Ceiling(seconds / 60.0);
            return minutes == 1 ? "1 minuto" : minutes + " minutos";
        }
    }
}
