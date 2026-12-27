using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using GestorFinancieroApp.Data;

namespace GestorFinancieroApp.Logic
{
    internal enum Level { None, Good, Warning, Over }

    /// <summary>Reglas del semáforo de gastos y utilidades de formato.</summary>
    internal static class Indicator
    {
        /// <summary>Por categoría: rojo si te pasas, ámbar si has gastado el 80 % o más.</summary>
        public static Level ForCategory(decimal budget, decimal spent)
        {
            if (spent > budget) return Level.Over;
            if (budget > 0 && spent >= budget * 0.8m) return Level.Warning;
            return Level.Good;
        }

        /// <summary>Qué fracción del mes "debería" llevarse gastada: 0 si no ha empezado, 1 si ya terminó.</summary>
        public static double ExpectedRatio(DateTime month, DateTime today)
        {
            var start = new DateTime(month.Year, month.Month, 1);
            if (today.Date >= start.AddMonths(1)) return 1;
            if (today.Date < start) return 0;
            return today.Day / (double)DateTime.DaysInMonth(month.Year, month.Month);
        }

        public static bool IsClosed(DateTime month, DateTime today)
        {
            return today.Date >= new DateTime(month.Year, month.Month, 1).AddMonths(1);
        }

        public static bool IsFuture(DateTime month, DateTime today)
        {
            return today.Date < new DateTime(month.Year, month.Month, 1);
        }

        /// <summary>Etiqueta de la cifra principal: lo que queda del mes, o que se ha gastado más de lo que había.</summary>
        public static string AvailableCaption(decimal available, DateTime month, DateTime today)
        {
            if (IsClosed(month, today)) return available < 0 ? "Te pasaste ese mes" : "Te quedaron ese mes";
            string when = IsFuture(month, today) ? " ese mes" : " este mes";
            return (available < 0 ? "Te has pasado" : "Te quedan") + when;
        }

        /// <summary>
        /// Parte gastada de lo que había para gastar en el mes, es decir, los ingresos menos lo que va a ahorros. Pasa de 1
        /// si se ha gastado más. Null si no había nada para gastar: sin ingresos, o si todo va a ahorros.
        /// </summary>
        public static double? SpentRatio(decimal toSpend, decimal spent)
        {
            return toSpend > 0 ? (double)(spent / toSpend) : (double?)null;
        }

        /// <summary>Lo que quedaría en el mes de un gasto después de apuntarlo.</summary>
        /// <param name="available">Lo que queda ahora en el mes de la fecha.</param>
        /// <param name="previous">
        /// El movimiento que se está editando, tal como está guardado, o null si es nuevo. Si es de ese mes ya está
        /// contado en lo que queda, así que primero se deshace. Puede ser un ingreso que se está cambiando a gasto.
        /// </param>
        public static decimal AvailableAfterExpense(decimal available, decimal expense, DateTime date, TransactionRow previous)
        {
            if (previous != null && SameMonth(previous.Date, date))
                available -= previous.IsIncome ? previous.Amount - previous.Savings : -previous.Amount;
            return available - expense;
        }

        /// <summary>Lo anterior en una frase. Si el gasto no es del mes actual, dice de qué mes habla, y el año si es otro.</summary>
        public static string AfterExpenseText(decimal left, DateTime date, DateTime today)
        {
            string when = SameMonth(date, today) ? " este mes" : " en " + date.ToString(date.Year == today.Year ? "MMMM" : "MMMM yyyy", Money.Es);
            return (left < 0 ? "Te pasarás " : "Te quedarán ") + Money.Format(Math.Abs(left)) + when;
        }

        private static bool SameMonth(DateTime a, DateTime b)
        {
            return a.Year == b.Year && a.Month == b.Month;
        }

        /// <summary>Global del mes: compara lo gastado con el ritmo esperado, y con el total presupuestado.</summary>
        public static Level Overall(decimal budget, decimal spent, DateTime month, DateTime today)
        {
            if (budget <= 0) return Level.None;
            if (spent > budget) return Level.Over;
            double diff = (double)(spent / budget) - ExpectedRatio(month, today);
            if (diff > 0.25) return Level.Over;
            if (diff > 0.10) return Level.Warning;
            return Level.Good;
        }

        /// <summary>El semáforo del mes en pocas palabras, para la tarjeta «Tu ritmo».</summary>
        public static string PaceText(IList<BudgetRow> budgets, DateTime month, DateTime today)
        {
            decimal budget = budgets.Sum(b => b.Amount), spent = budgets.Sum(b => b.Spent);
            switch (Overall(budget, spent, month, today))
            {
                case Level.Good:
                    if (IsFuture(month, today)) return "Aún no ha empezado";
                    if (!IsClosed(month, today)) return "Vas bien";
                    return MonthSuccess(budgets) ? "Mes cumplido" : "Bien en total";
                case Level.Warning: return "Vas algo rápido";
                case Level.Over: return spent > budget ? "Te has pasado" : "Vas muy rápido";
                default: return "Sin presupuestos";
            }
        }

        /// <summary>Primero los presupuestos que están peor.</summary>
        public static List<BudgetRow> WorstFirst(IEnumerable<BudgetRow> budgets)
        {
            return budgets.OrderByDescending(b => b.Ratio).ThenBy(b => b.CategoryName, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>El mes se cumple si hay presupuestos y ninguno se ha excedido.</summary>
        public static bool MonthSuccess(IList<BudgetRow> budgets)
        {
            return budgets.Count > 0 && budgets.All(b => b.Spent <= b.Amount);
        }
    }

    internal static class Money
    {
        public static readonly CultureInfo Es = new CultureInfo("es-ES");
        public const decimal Max = 99999999.99m; // límite de DECIMAL(10,2)

        // Miles bien puestos: grupos de tres cifras, como en 1.200 o 1.200.000,50.
        private static readonly Regex Thousands = new Regex(@"^[1-9][0-9]{0,2}(\.[0-9]{3})+(,[0-9]*)?$");

        public static string Format(decimal v) { return v.ToString("C2", Es); }

        public static string MonthName(DateTime d)
        {
            string s = d.ToString("MMMM yyyy", Es);
            return char.ToUpper(s[0], Es) + s.Substring(1);
        }

        /// <summary>
        /// Acepta "55", "55,5", "55.5", "1.200" (mil doscientos) y "1.200,50". Con puntos y coma a la vez, los puntos
        /// tienen que separar miles: "1,200.50" se rechaza, para no guardar 1,20 sin avisar.
        /// </summary>
        public static bool TryParse(string text, out decimal value)
        {
            string s = (text ?? "").Replace("€", "").Trim();
            value = 0;
            if (Thousands.IsMatch(s)) s = s.Replace(".", "");
            else if (s.Contains(".") && s.Contains(",")) return false;
            else s = s.Replace('.', ',');
            if (decimal.TryParse(s, NumberStyles.AllowDecimalPoint, Es, out value))
            {
                value = Math.Round(value, 2, MidpointRounding.AwayFromZero);
                return true;
            }
            return false;
        }
    }
}
