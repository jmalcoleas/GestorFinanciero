using System;
using System.Text.RegularExpressions;

namespace GestorFinancieroApp.Logic
{
    /// <summary>Error previsto cuyo mensaje se puede enseñar tal cual: está escrito para el usuario.</summary>
    internal sealed class UserException : InvalidOperationException
    {
        public UserException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>
    /// Reglas que deben cumplir los datos antes de guardarse. Las pantallas ya avisan al pulsar Guardar;
    /// esta es la última comprobación, para que nada incorrecto llegue a la base de datos.
    /// </summary>
    internal static class Validation
    {
        public const int MaxName = 100;
        public const int MaxEmail = 150;
        public const int MaxDescription = 255;
        public const int MinPassword = 8;
        public static readonly DateTime MinDate = new DateTime(2000, 1, 1);
        public static readonly DateTime MaxDate = new DateTime(2100, 12, 31);

        public static bool IsEmail(string email)
        {
            return email != null && email.Length <= MaxEmail &&
                   Regex.IsMatch(email, @"\A[^@\s]+@[^@\s]+\.[^@\s]+\z");
        }

        public static void Email(string email)
        {
            if (!IsEmail(email)) throw new UserException("Escribe un correo válido.");
        }

        public static void Name(string name, string what)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxName)
                throw new UserException(what + " debe tener entre 1 y " + MaxName + " caracteres.");
        }

        public static void Description(string description)
        {
            if (description != null && description.Trim().Length > MaxDescription)
                throw new UserException("La descripción no puede superar " + MaxDescription + " caracteres.");
        }

        public static bool IsDate(DateTime date)
        {
            return date.Date >= MinDate && date.Date <= MaxDate;
        }

        public static void Date(DateTime date)
        {
            if (!IsDate(date))
                throw new UserException("La fecha debe estar entre " + MinDate.Year + " y " + MaxDate.Year + ".");
        }

        public static void Month(int year, int month)
        {
            if (month < 1 || month > 12 || year < MinDate.Year || year > MaxDate.Year)
                throw new UserException("El mes elegido no es válido.");
        }

        /// <summary>Importe de un movimiento o presupuesto: mayor que 0.</summary>
        public static void Amount(decimal amount)
        {
            if (amount <= 0 || amount > Money.Max || !HasTwoDecimals(amount))
                throw new UserException("El importe debe ser mayor que 0, por ejemplo 1.200,50.");
        }

        /// <summary>Saldo de partida: 0 o más.</summary>
        public static void Balance(decimal amount)
        {
            if (amount < 0 || amount > Money.Max || !HasTwoDecimals(amount))
                throw new UserException("Los saldos deben ser números de 0 o más.");
        }

        /// <summary>Parte de un ingreso que va a ahorros. En un gasto solo puede ser 0.</summary>
        public static void Savings(decimal savings, decimal amount, bool isIncome)
        {
            if (savings < 0 || savings > amount || !HasTwoDecimals(savings))
                throw new UserException("Lo que va a ahorros debe estar entre 0 y el importe del ingreso.");
            if (!isIncome && savings != 0)
                throw new UserException("Un gasto no puede llevar una parte a ahorros.");
        }

        private static bool HasTwoDecimals(decimal value)
        {
            return decimal.Round(value, 2) == value;
        }
    }
}
