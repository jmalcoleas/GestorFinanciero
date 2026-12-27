using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GestorFinancieroApp.Tests
{
    [TestClass]
    public class IndicatorTests
    {
        [TestMethod]
        [DataRow(100, 45, 50, false, "Vas bien")]
        [DataRow(100, 45, 65, false, "Vas algo rápido")]
        [DataRow(100, 45, 80, false, "Vas muy rápido")]
        [DataRow(100, 45, 101, false, "Te has pasado")]
        [DataRow(100, 45, 90, true, "Mes cumplido")]
        [DataRow(40, 60, 90, true, "Bien en total")]
        [DataRow(0, 0, 0, false, "Sin presupuestos")]
        public void TuRitmo_ResumeElSemaforoEnPocasPalabras(int cenas, int ocio, int gastadoEnCenas, bool cerrado, string esperado)
        {
            // El día 15 de un mes de 30 debería llevarse gastada la mitad. El presupuesto total es la suma de los dos.
            var presupuestos = new List<BudgetRow>();
            if (cenas > 0) presupuestos.Add(new BudgetRow { CategoryName = "Cenas", Amount = cenas, Spent = gastadoEnCenas });
            if (cerrado && ocio > 0) presupuestos.Add(new BudgetRow { CategoryName = "Ocio", Amount = ocio });
            var hoy = cerrado ? new DateTime(2026, 5, 1) : new DateTime(2026, 4, 15);
            Assert.AreEqual(esperado, Indicator.PaceText(presupuestos, new DateTime(2026, 4, 1), hoy));
        }

        [TestMethod]
        [DataRow(10, "2026-04-15", "Te quedan este mes")]
        [DataRow(-10, "2026-04-15", "Te has pasado este mes")]
        [DataRow(0, "2026-05-01", "Te quedaron ese mes")]
        [DataRow(-10, "2026-05-01", "Te pasaste ese mes")]
        [DataRow(10, "2026-03-31", "Te quedan ese mes")]
        public void LaCifraPrincipal_SeExplicaSegunElMesYElSigno(int queda, string hoy, string esperado)
        {
            Assert.AreEqual(esperado, Indicator.AvailableCaption(queda, new DateTime(2026, 4, 1), DateTime.Parse(hoy)));
        }

        [TestMethod]
        public void TuRitmo_NoDiceQueVasBienSiElMesNoHaEmpezado()
        {
            var presupuestos = new List<BudgetRow> { new BudgetRow { CategoryName = "Cenas", Amount = 50 } };
            Assert.AreEqual("Aún no ha empezado", Indicator.PaceText(presupuestos, new DateTime(2026, 5, 1), new DateTime(2026, 4, 30)));
        }

        [TestMethod]
        public void EnElResumen_VanPrimeroLosPresupuestosQueEstanPeor()
        {
            var orden = Indicator.WorstFirst(new[]
            {
                new BudgetRow { CategoryName = "Ocio", Amount = 100, Spent = 50 },
                new BudgetRow { CategoryName = "Cenas", Amount = 10, Spent = 12 },
                new BudgetRow { CategoryName = "Casa", Amount = 200, Spent = 100 },
                new BudgetRow { CategoryName = "Transporte", Amount = 80, Spent = 70 }
            });
            CollectionAssert.AreEqual(new[] { "Cenas", "Transporte", "Casa", "Ocio" }, orden.Select(b => b.CategoryName).ToArray());
        }

        [TestMethod]
        [DataRow(1200, 787.5, 0.65625)]
        [DataRow(1200, 0, 0.0)]
        [DataRow(100, 150, 1.5)]
        [DataRow(0, 50, null)]
        [DataRow(0, 0, null)]
        public void Consumo_ComparaLoGastadoConLoQueHabiaParaGastar(double paraGastar, double gastado, double? esperado)
        {
            Assert.AreEqual(esperado, Indicator.SpentRatio((decimal)paraGastar, (decimal)gastado));
        }

        private static readonly DateTime Octubre = new DateTime(2026, 10, 1);

        [TestMethod]
        public void Categoria_CambiaDeColorAl80PorCientoYAlPasarse()
        {
            Assert.AreEqual(Level.Good, Indicator.ForCategory(100m, 79.99m));
            Assert.AreEqual(Level.Warning, Indicator.ForCategory(100m, 80m));
            Assert.AreEqual(Level.Warning, Indicator.ForCategory(100m, 100m));
            Assert.AreEqual(Level.Over, Indicator.ForCategory(100m, 100.01m));
        }

        [TestMethod]
        public void Mes_ComparaElGastoConElRitmoDelMes()
        {
            var mitad = new DateTime(2026, 10, 15); // 15/31 del mes: unos 48 puntos.

            Assert.AreEqual(Level.None, Indicator.Overall(0m, 0m, Octubre, mitad));
            Assert.AreEqual(Level.Good, Indicator.Overall(100m, 50m, Octubre, mitad));
            Assert.AreEqual(Level.Warning, Indicator.Overall(100m, 65m, Octubre, mitad));
            Assert.AreEqual(Level.Over, Indicator.Overall(100m, 80m, Octubre, mitad));
            Assert.AreEqual(Level.Over, Indicator.Overall(100m, 101m, Octubre, new DateTime(2026, 11, 2)));
        }

        [TestMethod]
        // Quedan 400,00 € en octubre, contando ya el movimiento guardado, si lo hay.
        [DataRow(null, 0, 0, 0, 150, 250)] // nuevo
        [DataRow(null, 0, 0, 0, 450, -50)] // nuevo y no llega
        [DataRow("expense", 10, 100, 0, 150, 350)] // se cambia el importe: los 100 de antes no cuentan dos veces
        [DataRow("expense", 10, 100, 0, 100, 400)] // sin cambios
        [DataRow("expense", 9, 100, 0, 150, 250)] // venía de septiembre: octubre no lo tenía contado
        [DataRow("income", 10, 300, 50, 150, 0)] // era un ingreso con parte a ahorros
        public void LoQueQuedaria_DescuentaElMovimientoQueSeEdita(string tipo, int mes, int importe, int aAhorros, int gasto, int esperado)
        {
            TransactionRow anterior = tipo == null ? null
                : new TransactionRow { Type = tipo, Date = new DateTime(2026, mes, 3), Amount = importe, Savings = aAhorros };
            Assert.AreEqual(esperado, Indicator.AvailableAfterExpense(400, gasto, new DateTime(2026, 10, 31), anterior));
        }

        [TestMethod]
        public void LoQueQuedaria_ElMismoMesDeOtroAñoNoCuenta()
        {
            var anterior = new TransactionRow { Type = "expense", Date = new DateTime(2025, 10, 3), Amount = 100 };
            Assert.AreEqual(250, Indicator.AvailableAfterExpense(400, 150, new DateTime(2026, 10, 3), anterior));
        }

        [TestMethod]
        [DataRow(367.5, 2026, 10, "Te quedarán 367,50 € este mes")]
        [DataRow(0.0, 2026, 10, "Te quedarán 0,00 € este mes")]
        [DataRow(-32.5, 2026, 10, "Te pasarás 32,50 € este mes")]
        [DataRow(120.0, 2026, 9, "Te quedarán 120,00 € en septiembre")]
        [DataRow(-5.0, 2027, 1, "Te pasarás 5,00 € en enero 2027")]
        [DataRow(80.0, 2025, 10, "Te quedarán 80,00 € en octubre 2025")]
        public void LoQueQuedaria_DiceDeQueMesHabla(double queda, int año, int mes, string frase)
        {
            string texto = Indicator.AfterExpenseText((decimal)queda, new DateTime(año, mes, 1), new DateTime(2026, 10, 15));
            Assert.AreEqual(frase, texto.Replace('\u00A0', ' ')); // el espacio de antes del € es especial
        }

        [TestMethod]
        public void MesCumplido_ExigeQueNingunPresupuestoSeExceda()
        {
            var bien = new BudgetRow { Amount = 55m, Spent = 55m };
            var mal = new BudgetRow { Amount = 55m, Spent = 55.01m };

            Assert.IsFalse(Indicator.MonthSuccess(new List<BudgetRow>()));
            Assert.IsTrue(Indicator.MonthSuccess(new[] { bien }));
            Assert.IsFalse(Indicator.MonthSuccess(new[] { bien, mal }));
        }
    }

    [TestClass]
    public class MoneyTests
    {
        [TestMethod]
        [DataRow("55", 55.0)]
        [DataRow("55,5", 55.5)]
        [DataRow("55.5", 55.5)]
        [DataRow("1.200,50", 1200.5)]
        [DataRow("1.200", 1200.0)]
        [DataRow("1.200 €", 1200.0)]
        [DataRow("12.345", 12345.0)]
        [DataRow("1.200.000", 1200000.0)]
        [DataRow("99.999.999,99", 99999999.99)]
        [DataRow("0.500", 0.5)]
        [DataRow("1200.50", 1200.5)]
        [DataRow("1200.500", 1200.5)]
        [DataRow("12,345", 12.35)]
        [DataRow("20 €", 20.0)]
        public void TryParse_AceptaLosFormatosHabituales(string texto, double esperado)
        {
            decimal valor;
            Assert.IsTrue(Money.TryParse(texto, out valor));
            Assert.AreEqual((decimal)esperado, valor);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("abc")]
        [DataRow("-5")]
        [DataRow("1,200.50")]
        [DataRow("1.20,50")]
        [DataRow("1.200.00")]
        public void TryParse_RechazaLoQueNoEsUnImporte(string texto)
        {
            decimal valor;
            Assert.IsFalse(Money.TryParse(texto, out valor));
        }
    }

    [TestClass]
    public class PasswordHasherTests
    {
        [TestMethod]
        public void Verify_SoloAceptaLaContrasenaCorrecta()
        {
            string hash = PasswordHasher.Hash("claveSegura1");

            Assert.IsTrue(PasswordHasher.Verify("claveSegura1", hash));
            Assert.IsFalse(PasswordHasher.Verify("otraClave", hash));
            Assert.IsFalse(PasswordHasher.Verify("claveSegura1", "hash_provisional"));
        }

        [TestMethod]
        public void Hash_UsaUnaSalDistintaCadaVez()
        {
            Assert.AreNotEqual(PasswordHasher.Hash("igual"), PasswordHasher.Hash("igual"));
        }
    }

    [TestClass]
    public class ReglasDelDineroTests
    {
        private string _dir;

        [TestInitialize]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "gf-tests-" + Guid.NewGuid().ToString("N"));
            Db.Initialize(_dir);
        }

        [TestCleanup]
        public void TearDown()
        {
            Directory.Delete(_dir, true);
        }

        [TestMethod]
        public void EjemploDelReadme_CuadraAlCentimo()
        {
            User user = Repository.CreateUser("Prueba", "prueba@test.local", "hash", 1000m, 700m);
            int salario = Repository.GetOrCreateCategory(user.Id, "Salario", "income");
            int cenas = Repository.GetOrCreateCategory(user.Id, "Cenas", "expense");
            var dia = new DateTime(2026, 10, 2);

            Repository.AddTransaction(user.Id, salario, dia, 170m, 60m, "Ingreso");
            Repository.AddTransaction(user.Id, cenas, dia, 20m, 0m, "Cena");

            decimal cuenta, ahorros, ingresos, aAhorros, gastos;
            Repository.GetTotals(user.Id, out cuenta, out ahorros);
            Repository.GetSummary(user.Id, 2026, 10, out ingresos, out aAhorros, out gastos);

            Assert.AreEqual(1090m, cuenta);
            Assert.AreEqual(760m, ahorros);
            Assert.AreEqual(90m, ingresos - aAhorros - gastos);
        }
    }
}
