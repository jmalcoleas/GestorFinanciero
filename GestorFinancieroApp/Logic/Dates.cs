using System;
using System.Globalization;

namespace GestorFinancieroApp.Logic
{
    /// <summary>Fechas escritas por el usuario y días que enseña el calendario.</summary>
    internal static class Dates
    {
        private static readonly string[] Formats = { "d/M/yyyy", "d/M/yy", "ddMMyyyy" };
        private static readonly CultureInfo Culture = NewCulture();

        public static string Format(DateTime date) { return date.ToString("dd/MM/yyyy", Culture); }

        /// <summary>Por ejemplo, "domingo, 27 de diciembre de 2026". Es lo que lee el lector de pantalla.</summary>
        public static string LongFormat(DateTime date) { return date.ToString("dddd, d 'de' MMMM 'de' yyyy", Money.Es); }

        /// <summary>
        /// Acepta "27/12/2026", "27-12-2026", "27.12.2026", "27/12/26" y "27122026". Primero va siempre el día.
        /// No comprueba si está entre los años que admite la app: eso lo hace Validation.IsDate.
        /// </summary>
        public static bool TryParse(string text, out DateTime date)
        {
            string s = (text ?? "").Trim().Replace('-', '/').Replace('.', '/');
            return DateTime.TryParseExact(s, Formats, Culture, DateTimeStyles.None, out date);
        }

        /// <summary>El lunes con el que empieza la hoja de un mes, que puede ser del mes anterior.</summary>
        public static DateTime FirstShown(DateTime month)
        {
            var first = new DateTime(month.Year, month.Month, 1);
            return first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        }

        /// <summary>La fecha más cercana que admite la app.</summary>
        public static DateTime Clamp(DateTime date)
        {
            return date < Validation.MinDate ? Validation.MinDate : date > Validation.MaxDate ? Validation.MaxDate : date.Date;
        }

        // Un año de dos cifras es siempre de este siglo: la app empieza en 2000.
        private static CultureInfo NewCulture()
        {
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.DateTimeFormat.Calendar = new GregorianCalendar { TwoDigitYearMax = 2099 };
            return culture;
        }
    }
}
