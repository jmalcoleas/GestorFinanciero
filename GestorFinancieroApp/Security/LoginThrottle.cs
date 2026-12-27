using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace GestorFinancieroApp.Security
{
    /// <summary>
    /// Frena a quien prueba contraseñas o códigos: tras 5 fallos hay que esperar 30 segundos, y cada fallo
    /// posterior dobla la espera hasta un máximo de 15 minutos.
    /// Se suman los fallos de todas las cuentas, para que cambiar de correo no sirva para saltárselo. Acertar solo
    /// borra los de esa cuenta: así nadie pone el contador a cero entrando en la suya. Todos se olvidan tras
    /// tres horas sin ninguno nuevo, para que las erratas de otro día no hagan esperar. Con menos tiempo, parar y
    /// volver a empezar permitiría más intentos que cumplir las esperas.
    /// Vive en memoria: al cerrar la aplicación se reinicia.
    /// </summary>
    internal sealed class LoginThrottle
    {
        public const int FreeAttempts = 5;
        private static readonly TimeSpan FirstWait = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan Memory = TimeSpan.FromHours(3);

        // Cronómetro y no la hora de Windows, que se puede cambiar para saltarse la espera.
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        /// <summary>Contador único: se conserva al cerrar sesión y volver al login.</summary>
        public static readonly LoginThrottle Current = new LoginThrottle(() => Clock.Elapsed);

        private readonly Func<TimeSpan> _now;
        private readonly Dictionary<string, int> _failures = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private TimeSpan _lockedUntil, _lastFailure;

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

        /// <param name="account">Correo o código con el que se ha probado. Solo se guarda en memoria.</param>
        public void Failed(string account)
        {
            if (_now() - _lastFailure >= Memory) _failures.Clear();
            _lastFailure = _now();

            int previous;
            _failures.TryGetValue(account, out previous);
            _failures[account] = previous + 1;

            int total = _failures.Values.Sum();
            if (total < FreeAttempts) return;

            int doublings = Math.Min(total - FreeAttempts, 10);
            double seconds = Math.Min(FirstWait.TotalSeconds * Math.Pow(2, doublings), MaxWait.TotalSeconds);
            _lockedUntil = _now() + TimeSpan.FromSeconds(seconds);
        }

        public void Succeeded(string account)
        {
            _failures.Remove(account);
        }

        /// <summary>Lo que falta en minutos y segundos, para la cuenta atrás: "0:30", "2:05".</summary>
        public static string CountdownText(TimeSpan left)
        {
            int seconds = (int)Math.Ceiling(left.TotalSeconds);
            return (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }
    }
}
