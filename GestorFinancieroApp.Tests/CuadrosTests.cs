using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GestorFinancieroApp.Tests
{
    [TestClass]
    public class CuadrosTests : ConDatosTemporales
    {
        [TestMethod]
        public void AlVolverDeCrearCuentaAEntrar_NoQuedaNingunError()
        {
            using (var login = new LoginForm())
            {
                Mostrar(login);
                Boton(login, "¿No tienes cuenta? Crear una").PerformClick();
                Campo(login, "Nombre").Text = "Ana";
                Campo(login, "Correo").Text = "ana@test.local";
                Boton(login, "Crear cuenta").PerformClick();
                FormGrid filas = Todos(login).OfType<FormGrid>().Single();
                Assert.AreNotEqual("", filas.ErrorOf(Campo(login, "Contraseña")));

                Boton(login, "Ya tengo cuenta").PerformClick();
                foreach (string campo in new[] { "Correo", "Contraseña" })
                    Assert.AreEqual("", filas.ErrorOf(Campo(login, campo)), campo);
            }
        }

        [TestMethod]
        [DataRow(1999, 12, 31)]
        [DataRow(2101, 1, 1)]
        public void UnaFechaFueraDeRango_SeAvisaEnSuCampoYNoCreaLaCategoria(int año, int mes, int dia)
        {
            User ana = NuevoUsuario("ana@test.local");
            int antes = Repository.GetCategories(ana.Id, "expense").Count;
            using (var cuadro = new TransactionDialog(ana.Id, null, false, "Categoría inventada", new DateTime(año, mes, dia)))
            {
                Mostrar(cuadro);
                Campo(cuadro, "Importe (€)").Text = "12";
                Boton(cuadro, "Guardar").PerformClick();

                FormGrid filas = Todos(cuadro).OfType<FormGrid>().Single();
                var fecha = Todos(cuadro).OfType<DateBox>().Single();
                Assert.AreEqual("La fecha debe estar entre 2000 y 2100.", filas.ErrorOf(fecha));
                Assert.AreEqual(DialogResult.None, cuadro.DialogResult);
                Assert.AreEqual(antes, Repository.GetCategories(ana.Id, "expense").Count);

                fecha.SetDate(new DateTime(2026, 5, 4));
                Assert.AreEqual("", filas.ErrorOf(fecha));
            }
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("31/4/2026")]
        [DataRow("mañana")]
        public void UnaFechaQueNoExiste_SeAvisaEnSuCampoYNoGuarda(string texto)
        {
            User ana = NuevoUsuario("ana@test.local");
            int antes = Repository.GetCategories(ana.Id, "expense").Count;
            using (var cuadro = new TransactionDialog(ana.Id, null, false, "Categoría inventada", DateTime.Today))
            {
                Mostrar(cuadro);
                Campo(cuadro, "Importe (€)").Text = "12";
                var fecha = Todos(cuadro).OfType<DateBox>().Single();
                fecha.Text = texto;
                Boton(cuadro, "Guardar").PerformClick();
                StringAssert.StartsWith(Todos(cuadro).OfType<FormGrid>().Single().ErrorOf(fecha), "Escribe una fecha que exista");
                Assert.AreEqual(DialogResult.None, cuadro.DialogResult);
                Assert.AreEqual(antes, Repository.GetCategories(ana.Id, "expense").Count);
            }
        }

        [TestMethod]
        [DataRow(false, "Nuevo gasto", "Nuevo ingreso")]
        [DataRow(true, "Nuevo ingreso", "Nuevo gasto")]
        public void ElFormulario_EmpiezaPorElImporteYSuTituloDiceQueEs(bool ingreso, string titulo, string alCambiarElTipo)
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var cuadro = new TransactionDialog(ana.Id, null, ingreso, null, DateTime.Today))
            {
                Mostrar(cuadro);
                Assert.AreEqual(titulo, cuadro.Text);
                TextBox importe = Campo(cuadro, "Importe (€)");
                Assert.AreSame(importe, cuadro.ActiveControl);
                Control[] campos = Todos(cuadro).OfType<FieldFrame>().Where(f => f.Visible).OrderBy(f => f.Top).ToArray();
                Assert.IsTrue(campos[0].Contains(importe), "El importe no es el primer campo.");
                CollectionAssert.AreEqual(campos, campos.OrderBy(f => f.TabIndex).ToArray(), "El tabulador no sigue el orden que se ve.");

                Tipo(cuadro).SelectedIndex = ingreso ? 0 : 1;
                Assert.AreEqual(alCambiarElTipo, cuadro.Text);
                Assert.AreEqual(!ingreso, Campo(cuadro, "De ello a ahorros (€)").Visible);
            }
        }

        [TestMethod]
        public void AlEditarYEnElIngresoPrincipal_ElTituloTambienLoDice()
        {
            User ana = ConUnGasto();
            TransactionRow gasto = Repository.GetTransactions(ana.Id, DateTime.Today.Year, DateTime.Today.Month).Single();
            using (var cuadro = new TransactionDialog(ana.Id, gasto, false, null, gasto.Date)) Assert.AreEqual("Editar gasto", cuadro.Text);
            using (var cuadro = new TransactionDialog(ana.Id, null, true, null, new DateTime(2026, 5, 4), new DateTime(2026, 5, 1)))
                Assert.AreEqual("Ingreso principal de mayo 2026", cuadro.Text);
        }

        [TestMethod]
        public void AlEscribirUnGasto_SeVeLoQueQuedariaEnElMesDeSuFecha()
        {
            User ana = NuevoUsuario("ana@test.local");
            int salario = Repository.GetOrCreateCategory(ana.Id, "Salario", "income"), cenas = Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense");
            DateTime hoy = DateTime.Today, mesPasado = hoy.AddMonths(-1);
            Repository.AddTransaction(ana.Id, salario, hoy, 1000, 300, "");
            Repository.AddTransaction(ana.Id, cenas, hoy, 200, 0, "");
            Repository.AddTransaction(ana.Id, salario, mesPasado, 100, 0, "");
            string enElPasado = " en " + mesPasado.ToString(mesPasado.Year == hoy.Year ? "MMMM" : "MMMM yyyy", Money.Es);

            using (var cuadro = new TransactionDialog(ana.Id, null, false, null, hoy))
            {
                Mostrar(cuadro);
                TextBox importe = Campo(cuadro, "Importe (€)");
                Assert.IsNull(Resultado(cuadro)); // sin importe no hay nada que decir
                int alto = cuadro.Height;
                importe.Text = "150";
                Assert.AreEqual("Te quedarán " + Money.Format(350) + " este mes", Resultado(cuadro));
                Assert.AreEqual(alto, cuadro.Height, "Los campos se mueven al escribir.");
                Todos(cuadro).OfType<DateBox>().Single().SetDate(mesPasado);
                Assert.AreEqual("Te pasarás " + Money.Format(50) + enElPasado, Resultado(cuadro));

                foreach (string mal in new[] { "", "0", "hola", "1.2.3", "100.000.000" })
                {
                    importe.Text = mal;
                    Assert.IsNull(Resultado(cuadro), mal);
                }
                importe.Text = "20";
                Todos(cuadro).OfType<DateBox>().Single().Text = "31/2/2026";
                Assert.IsNull(Resultado(cuadro));

                Tipo(cuadro).SelectedIndex = 1;
                Assert.AreEqual("A la cuenta: " + Money.Format(20), Resultado(cuadro));
            }

            TransactionRow gasto = Repository.GetTransactions(ana.Id, hoy.Year, hoy.Month).Single(t => !t.IsIncome);
            using (var cuadro = new TransactionDialog(ana.Id, gasto, false, null, gasto.Date))
            {
                Mostrar(cuadro);
                Assert.AreEqual("Te quedarán " + Money.Format(500) + " este mes", Resultado(cuadro)); // lo mismo que sin abrirlo
                Campo(cuadro, "Importe (€)").Text = "250";
                Assert.AreEqual("Te quedarán " + Money.Format(450) + " este mes", Resultado(cuadro));
                Todos(cuadro).OfType<DateBox>().Single().SetDate(mesPasado);
                Assert.AreEqual("Te pasarás " + Money.Format(150) + enElPasado, Resultado(cuadro));
            }
        }

        [TestMethod]
        public void EnLosCuadrosConCampos_ElBotonPrincipalTerminaDondeLosCampos()
        {
            User ana = NuevoUsuario("ana@test.local");
            foreach (Form nuevo in new Form[]
            {
                new TransactionDialog(ana.Id, null, false, null, DateTime.Today), new BudgetDialog(ana.Id, null, DateTime.Today),
                new BalancesDialog(ana), new CurrentPasswordDialog(ana, "Prueba", "Explicación"), new RecoverAccountDialog(),
                new RecoveryCodeDialog("ABCD-EFGH-JKLM-NPQR-STUV", false, () => true)
            })
                using (nuevo)
                {
                    Mostrar(nuevo);
                    Button principal = Todos(nuevo).OfType<AppButton>().Single(b => b.Visible && b.Kind == ButtonKind.Primary);
                    FieldFrame campo = Todos(nuevo).OfType<FieldFrame>().First(f => f.Visible);
                    Assert.AreEqual(Derecha(campo, nuevo), Derecha(principal, nuevo), nuevo.Text);
                    foreach (Button b in Todos(nuevo).OfType<Button>().Where(b => b.Visible))
                        Assert.IsTrue(b.Left >= 0, nuevo.Text + ": " + b.Text);
                }
        }

        [TestMethod]
        public void EnCopiasDeSeguridad_ElBotonTerminaDondeElContenido()
        {
            using (var cuadro = new BackupDialog())
            {
                Mostrar(cuadro);
                Label raya = Todos(cuadro).OfType<Label>().Single(l => l.Height == 1);
                Assert.AreEqual(Derecha(raya, cuadro), Derecha(Boton(cuadro, "Cerrar"), cuadro));
            }
        }

        [TestMethod]
        public void ConUnMesLargoDeOtroAño_LosCamposNoSeMueven()
        {
            User ana = NuevoUsuario("ana@test.local");
            int salario = Repository.GetOrCreateCategory(ana.Id, "Salario", "income");
            var fecha = new DateTime(2025, 9, 1);
            using (var cuadro = new TransactionDialog(ana.Id, null, false, null, fecha))
            {
                Mostrar(cuadro);
                int alto = cuadro.Height;
                Campo(cuadro, "Importe (€)").Text = "8888,88";
                StringAssert.StartsWith(Resultado(cuadro), "Te pasarás");
                Assert.AreEqual(alto, cuadro.Height);
            }
            Repository.AddTransaction(ana.Id, salario, fecha, 8889.88m, 0, "");
            using (var cuadro = new TransactionDialog(ana.Id, null, false, null, fecha))
            {
                Mostrar(cuadro);
                int alto = cuadro.Height;
                Campo(cuadro, "Importe (€)").Text = "1";
                Assert.AreEqual("Te quedarán " + Money.Format(8888.88m) + " en septiembre 2025", Resultado(cuadro));
                Assert.AreEqual(alto, cuadro.Height);
            }
        }

        [TestMethod]
        public void AlGuardarVacio_SeAvisaPrimeroDelImporte()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var cuadro = new TransactionDialog(ana.Id, null, false, null, DateTime.Today))
            {
                Mostrar(cuadro);
                FormGrid filas = Todos(cuadro).OfType<FormGrid>().Single();
                DropList categoria = Todos(cuadro).OfType<DropList>().Single(l => l.AccessibleName == "Categoría");
                Boton(cuadro, "Guardar").PerformClick();
                Assert.AreNotEqual("", filas.ErrorOf(Campo(cuadro, "Importe (€)")));
                Assert.AreEqual("", filas.ErrorOf(categoria));
                Campo(cuadro, "Importe (€)").Text = "12";
                Boton(cuadro, "Guardar").PerformClick();
                Assert.AreNotEqual("", filas.ErrorOf(categoria));
            }
        }

        [TestMethod]
        public void SiNoSePuedeLeerLoQueQueda_LaLineaSeQuedaVaciaSinAvisar()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var cuadro = new TransactionDialog(ana.Id, null, false, null, DateTime.Today))
            {
                Mostrar(cuadro);
                Sql(Db.DatabasePath, "DROP TABLE transactions"); // la base de datos es temporal
                int ventanas = Application.OpenForms.Count;
                Campo(cuadro, "Importe (€)").Text = "12";
                Assert.IsNull(Resultado(cuadro));
                Assert.AreEqual(ventanas, Application.OpenForms.Count);
            }
        }

        [TestMethod]
        public void ElFormulario_NoCortaImportesGrandes()
        {
            User ana = NuevoUsuario("ana@test.local");
            int cenas = Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense");
            var fecha = new DateTime(2025, 9, 1); // el mes con el nombre más largo, y con su año
            Repository.AddTransaction(ana.Id, cenas, fecha, Money.Max, 0, "");
            using (var cuadro = new TransactionDialog(ana.Id, null, false, null, fecha))
            {
                Mostrar(cuadro);
                Campo(cuadro, "Importe (€)").Text = "99999999,99";
                Label linea = Todos(cuadro).OfType<Label>().Single(l => l.Visible && l.Text.StartsWith("Te pasarás"));
                Assert.IsTrue(linea.Right <= linea.Parent.ClientSize.Width && linea.Bottom <= linea.Parent.ClientSize.Height, linea.Bounds.ToString());
            }
        }

        private static int Derecha(Control c, Form cuadro)
        {
            return cuadro.PointToClient(c.PointToScreen(new Point(c.Width, 0))).X;
        }

        private static DropList Tipo(Control cuadro)
        {
            return Todos(cuadro).OfType<DropList>().Single(l => l.AccessibleName == "Tipo");
        }

        /// <summary>La línea de debajo del importe, o null si está vacía.</summary>
        private static string Resultado(Control cuadro)
        {
            return Todos(cuadro).OfType<Label>().Where(l => l.Visible).Select(l => l.Text)
                .SingleOrDefault(t => t.StartsWith("Te quedarán") || t.StartsWith("Te pasarás") || t.StartsWith("A la cuenta"));
        }

        [TestMethod]
        public void LaBarraLateral_AbreUnaSolaPaginaYSoloMiMesTieneMes()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var ventana = new MainForm(ana))
            {
                Mostrar(ventana); // sin atender mensajes no salen los avisos del inicio
                foreach (string pagina in new[] { "Ahorros", "Ajustes", "Mi mes" })
                {
                    Boton(ventana, pagina).PerformClick();
                    Assert.AreEqual(1, Todos(ventana).OfType<UserControl>().Count(p => p.Visible), pagina);
                    Assert.AreEqual(pagina, Todos(ventana).OfType<SidebarButton>().Single(b => b.Active).Text);
                    string titulo = pagina == "Mi mes" ? Money.MonthName(DateTime.Today) : pagina;
                    Assert.IsTrue(Todos(ventana).OfType<Label>().Any(l => l.Visible && l.Text == titulo), "Título de " + pagina);
                    Assert.AreEqual(pagina == "Mi mes", Boton(ventana, "Este mes").Visible);
                }
            }
        }

        [TestMethod]
        public void AlVolverDeAjustes_SeConservaElMesYSeReleenLosSaldos()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var ventana = new MainForm(ana))
            {
                Mostrar(ventana);
                Boton(ventana, "Mi mes").PerformClick();
                Boton(ventana, "‹").PerformClick();
                string mes = Money.MonthName(DateTime.Today.AddMonths(-1));
                Boton(ventana, "Ajustes").PerformClick();
                Repository.UpdateInitialBalances(ana.Id, 4321.5m, 987.65m);

                Boton(ventana, "Ahorros").PerformClick();
                foreach (string texto in new[] { "Ahorros", Money.Format(987.65m) })
                    Assert.IsTrue(Todos(ventana).OfType<Label>().Any(l => l.Visible && l.Text == texto), texto);
                Boton(ventana, "Mi mes").PerformClick();
                foreach (string texto in new[] { mes, "En la cuenta, con todos los meses: " + Money.Format(4321.5m) })
                    Assert.IsTrue(Todos(ventana).OfType<Label>().Any(l => l.Visible && l.Text == texto), texto);
            }
        }

        private static SavingsPage AbrirAhorros(MainForm ventana)
        {
            Mostrar(ventana);
            Boton(ventana, "Ahorros").PerformClick();
            return Todos(ventana).OfType<SavingsPage>().Single();
        }

        private static string[] Textos(Control pagina)
        {
            return Todos(pagina).OfType<Label>().Where(l => l.Visible).Select(l => l.Text).ToArray();
        }

        [TestMethod]
        public void Ahorros_MuestraElTotalYSoloLoAportadoEsteMes()
        {
            User ana = NuevoUsuario("ana@test.local"); // empieza con 700 € ahorrados
            int salario = Repository.GetOrCreateCategory(ana.Id, "Salario", "income");
            using (var ventana = new MainForm(ana))
            {
                SavingsPage pagina = AbrirAhorros(ventana);
                CollectionAssert.AreEquivalent(new[] { "Ahorros", "Has ahorrado", Money.Format(700), "Este mes: " + Money.Format(0) }, Textos(pagina));

                Repository.AddTransaction(ana.Id, salario, DateTime.Today.AddMonths(-1), 1000, 100, "");
                Repository.AddTransaction(ana.Id, salario, DateTime.Today, 1000, 300, "");
                pagina.Reload();
                CollectionAssert.AreEquivalent(new[] { "Ahorros", "Has ahorrado", Money.Format(1100), "Este mes: +" + Money.Format(300) }, Textos(pagina));
                Assert.AreEqual(0, Todos(pagina).OfType<Button>().Count(b => b.Visible));
            }
        }

        [TestMethod]
        public void SinAhorros_SaleUnaFraseConSuBotonHastaTenerlos()
        {
            User ana = NuevoUsuario("ana@test.local");
            Repository.UpdateInitialBalances(ana.Id, 1000, 0);
            using (var ventana = new MainForm(ana))
            {
                SavingsPage pagina = AbrirAhorros(ventana);
                Assert.IsTrue(Todos(pagina).OfType<EmptyState>().Single().Visible);
                Button apuntar = Boton(ventana, "Apuntar un ingreso");
                Assert.IsTrue(apuntar.Visible);
                apuntar.Select();

                int salario = Repository.GetOrCreateCategory(ana.Id, "Salario", "income");
                Repository.AddTransaction(ana.Id, salario, DateTime.Today, 1000, 1, "");
                pagina.Reload();
                Assert.IsFalse(apuntar.Visible);
                Assert.AreSame(Boton(ventana, "Ahorros"), ventana.ActiveControl); // el foco no se queda en algo oculto
            }
        }

        [TestMethod]
        [DataRow("Ingreso", "300", 1, false)]
        [DataRow("Ingreso", "0", 1, true)]
        [DataRow("Gasto", "0", 1, true)]
        [DataRow("Ingreso", null, 0, false)] // se cancela
        public void ApuntarUnIngresoDesdeAhorros_GuardaUnaVezYAvisaSiNadaVaAAhorros(string tipo, string aAhorros, int guardados, bool avisa)
        {
            User ana = NuevoUsuario("ana@test.local");
            Repository.UpdateInitialBalances(ana.Id, 1000, 0);
            DateTime mesPasado = DateTime.Today.AddMonths(-1);
            // La página sola: la ventana principal abriría sus avisos del inicio.
            using (var ventana = new Form { Size = new Size(1000, 600) })
            using (var pagina = new SavingsPage(ana))
            using (var reloj = new Timer { Interval = 50 })
            {
                string aviso = null;
                bool relleno = false;
                Exception fallo = null;
                reloj.Tick += (s, e) =>
                {
                    Form abierto = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal);
                    if (abierto == null) return;
                    // Pase lo que pase se cierra el cuadro: si siguiera abierto, la prueba no acabaría nunca.
                    try
                    {
                        if (abierto is NoticeDialog) aviso = abierto.AccessibleDescription; // el mensaje
                        if (abierto is NoticeDialog || relleno) { abierto.Close(); return; }
                        relleno = true;
                        if (aAhorros == null) { Boton(abierto, "Cancelar").PerformClick(); return; }
                        ComboBox[] listas = Todos(abierto).OfType<ComboBox>().ToArray();
                        Assert.AreEqual("Ingreso", listas.Single(l => l.AccessibleName == "Tipo").Text);
                        listas.Single(l => l.AccessibleName == "Tipo").Text = tipo;
                        listas.Single(l => l.AccessibleName == "Categoría").Text = "Varios";
                        Todos(abierto).OfType<DateBox>().Single().SetDate(mesPasado);
                        Campo(abierto, "Importe (€)").Text = "1.200";
                        Campo(abierto, "De ello a ahorros (€)").Text = aAhorros;
                        Boton(abierto, "Guardar").PerformClick();
                    }
                    catch (Exception ex)
                    {
                        fallo = ex;
                        abierto.Close();
                    }
                };
                ventana.Controls.Add(pagina);
                Mostrar(ventana);
                Assert.IsFalse(Boton(pagina, "Apuntar un ingreso").Visible, "Antes de leer los datos no se dice que no hay ahorros");
                pagina.Reload();
                reloj.Start();
                Boton(pagina, "Apuntar un ingreso").PerformClick();
                reloj.Stop();

                Assert.IsNull(fallo, Convert.ToString(fallo));
                Assert.AreEqual(guardados, Repository.GetTransactions(ana.Id, mesPasado.Year, mesPasado.Month).Count);
                Assert.AreEqual(avisa, aviso != null);
                if (avisa) StringAssert.Contains(aviso, Money.MonthName(mesPasado).ToLower(Money.Es));
                Assert.AreEqual(aAhorros != "300", Boton(pagina, "Apuntar un ingreso").Visible);
            }
        }

        [TestMethod]
        public void Ahorros_MuestraLosImportesMasGrandesEnteros()
        {
            User ana = NuevoUsuario("ana@test.local");
            Repository.UpdateInitialBalances(ana.Id, 0, Money.Max);
            int salario = Repository.GetOrCreateCategory(ana.Id, "Salario", "income");
            Repository.AddTransaction(ana.Id, salario, DateTime.Today, Money.Max, Money.Max, "");
            using (var ventana = new MainForm(ana))
            {
                SavingsPage pagina = AbrirAhorros(ventana);
                ventana.Size = ventana.MinimumSize;
                Label[] importes = Todos(pagina).OfType<Label>().Where(l => l.Visible && l.Text.Contains("€")).ToArray();
                Assert.AreEqual(2, importes.Length);
                foreach (Label l in importes)
                    Assert.IsTrue(l.PreferredWidth <= l.Width && l.Right <= l.Parent.ClientSize.Width, l.Text + ": " + l.Bounds);
            }
        }

        private static MainForm AbrirMiMes(User user, string apartado)
        {
            var ventana = new MainForm(user);
            Mostrar(ventana);
            Boton(ventana, "Mi mes").PerformClick();
            Todos(ventana).OfType<SelectorOption>().Single(o => o.Text == apartado).PerformClick();
            return ventana;
        }

        private static User ConUnGasto()
        {
            User ana = NuevoUsuario("ana@test.local");
            int cenas = Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense");
            Repository.AddTransaction(ana.Id, cenas, DateTime.Today, 12.5m, 0, "Pizza");
            Repository.SaveBudget(ana.Id, cenas, DateTime.Today.Year, DateTime.Today.Month, 50);
            return ana;
        }

        [TestMethod]
        [DataRow("Movimientos")]
        [DataRow("Presupuestos")]
        public void EditarYEliminar_SoloConUnaFilaElegida(string apartado)
        {
            using (MainForm ventana = AbrirMiMes(ConUnGasto(), apartado))
            {
                DataGridView tabla = Todos(ventana).OfType<DataGridView>().Single(g => g.Visible);
                Button[] botones = Todos(ventana).OfType<Button>().Where(b => b.Visible && (b.Text == "Editar" || b.Text == "Eliminar")).ToArray();
                Assert.AreEqual(2, botones.Length);
                Assert.AreEqual(0, tabla.SelectedRows.Count);
                Assert.IsTrue(botones.All(b => !b.Enabled));
                tabla.Rows[0].Selected = true;
                Assert.IsTrue(botones.All(b => b.Enabled));
            }
        }

        [TestMethod]
        [DataRow("Resumen", "Nuevo gasto")]
        [DataRow("Movimientos", "Nuevo gasto")]
        [DataRow("Presupuestos", "Nuevo presupuesto")]
        public void CadaApartado_TieneUnSoloBotonPrincipal(string apartado, string principal)
        {
            using (MainForm ventana = AbrirMiMes(ConUnGasto(), apartado))
            {
                string[] visibles = Todos(ventana).OfType<AppButton>().Where(b => b.Visible && b.Kind == ButtonKind.Primary).Select(b => b.Text).ToArray();
                CollectionAssert.AreEqual(new[] { principal }, visibles);
                Assert.AreEqual(1, Todos(ventana).OfType<DataGridView>().Count(g => g.Visible));
            }
        }

        [TestMethod]
        [DataRow("Resumen", "Crear presupuesto")]
        [DataRow("Movimientos", "Apuntar un gasto")]
        [DataRow("Presupuestos", "Copiar los del mes anterior")]
        public void SinDatos_SaleUnaFraseConSuBotonYNoUnaTablaVacia(string apartado, string boton)
        {
            using (MainForm ventana = AbrirMiMes(NuevoUsuario("ana@test.local"), apartado))
            {
                Assert.AreEqual(0, Todos(ventana).OfType<DataGridView>().Count(g => g.Visible));
                Assert.AreEqual(1, Todos(ventana).OfType<EmptyState>().Count(e => e.Visible));
                Assert.IsTrue(Boton(ventana, boton).Visible);
            }
        }

        private static User ConMuchosGastos(int cuantos)
        {
            User ana = NuevoUsuario("ana@test.local");
            int cenas = Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense");
            for (int i = 0; i < cuantos; i++) Repository.AddTransaction(ana.Id, cenas, DateTime.Today, i + 1, 0, "Gasto " + i);
            return ana;
        }

        private static IncomeExpensesPage Pagina(MainForm ventana)
        {
            return Todos(ventana).OfType<IncomeExpensesPage>().Single();
        }

        private static DataGridView Tabla(MainForm ventana)
        {
            return Todos(ventana).OfType<DataGridView>().Single(g => g.Visible);
        }

        private static Button BotonVisible(MainForm ventana, string texto)
        {
            return Todos(ventana).OfType<Button>().Single(b => b.Visible && b.Text == texto);
        }

        [TestMethod]
        public void AlEntrarEnUnaListaDesplazada_SeEligeUnaFilaQueSeVe()
        {
            using (MainForm ventana = AbrirMiMes(ConMuchosGastos(60), "Movimientos"))
            {
                DataGridView tabla = Tabla(ventana);
                tabla.FirstDisplayedScrollingRowIndex = 30;
                tabla.Select();
                Assert.AreEqual(1, tabla.SelectedRows.Count);
                Assert.IsTrue(tabla.SelectedRows[0].Displayed, "Fila " + tabla.SelectedRows[0].Index);
            }
        }

        [TestMethod]
        public void AlRecargar_SeConservanLaFilaElegidaYElFoco()
        {
            User ana = ConMuchosGastos(60);
            using (MainForm ventana = AbrirMiMes(ana, "Movimientos"))
            {
                DataGridView tabla = Tabla(ventana);
                IncomeExpensesPage pagina = Pagina(ventana);
                Button editar = BotonVisible(ventana, "Editar");
                tabla.CurrentCell = tabla.Rows[40].Cells[0];
                var elegido = (TransactionRow)tabla.SelectedRows[0].Tag;
                editar.Select();

                pagina.Reload();
                Assert.AreEqual(elegido.Id, ((TransactionRow)tabla.SelectedRows[0].Tag).Id);
                Assert.IsTrue(tabla.SelectedRows[0].Displayed);
                Assert.AreSame((Control)editar, pagina.ActiveControl);

                // Si se eliminó, se elige la que ocupa su lugar.
                Repository.DeleteTransaction(ana.Id, elegido.Id);
                pagina.Reload();
                Assert.AreEqual(40, tabla.SelectedRows[0].Index);

                // En otro mes no queda nada elegido.
                Repository.AddTransaction(ana.Id, elegido.CategoryId, DateTime.Today.AddMonths(-1), 5, 0, "");
                Button anterior = Boton(ventana, "‹");
                anterior.Select();
                anterior.PerformClick();
                Assert.AreEqual(1, tabla.RowCount);
                Assert.AreEqual(0, tabla.SelectedRows.Count);
                Assert.IsFalse(editar.Enabled);
            }
        }

        [TestMethod]
        public void SiSeOcultaElBotonConElFoco_PasaAAlgoQueSeVe()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (MainForm ventana = AbrirMiMes(ana, "Movimientos"))
            {
                IncomeExpensesPage pagina = Pagina(ventana);
                Button apuntar = BotonVisible(ventana, "Apuntar un gasto");
                apuntar.Select();
                int cenas = Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense");
                Repository.AddTransaction(ana.Id, cenas, DateTime.Today, 5, 0, "");
                Repository.SaveBudget(ana.Id, cenas, DateTime.Today.Year, DateTime.Today.Month, 50);
                pagina.Reload();
                Assert.AreSame((Control)Tabla(ventana), pagina.ActiveControl);

                Repository.DeleteTransaction(ana.Id, ((TransactionRow)Tabla(ventana).Rows[0].Tag).Id);
                pagina.Reload();
                Assert.AreSame((Control)apuntar, pagina.ActiveControl);

                Todos(ventana).OfType<SelectorOption>().Single(o => o.Text == "Resumen").PerformClick();
                Button verTodos = BotonVisible(ventana, "Ver todos");
                verTodos.Select();
                verTodos.PerformClick();
                Assert.IsTrue(Todos(ventana).OfType<SelectorOption>().Single(o => o.Text == "Presupuestos").Checked);
                Assert.AreSame((Control)Tabla(ventana), pagina.ActiveControl);
            }
        }

        [TestMethod]
        [DataRow(Keys.Delete, "Eliminar gasto", 0)]
        [DataRow(Keys.Delete, "Cancelar", 1)]
        [DataRow(Keys.Enter, "Cancelar", 1)]
        public void ConElTeclado_SuprEliminaEIntroEdita(Keys tecla, string boton, int quedan)
        {
            User ana = ConUnGasto();
            // La página sola: la ventana principal abriría sus avisos del inicio.
            using (var ventana = new Form { Size = new Size(1000, 600) })
            using (var pagina = new IncomeExpensesPage(ana))
            using (var reloj = new Timer { Interval = 50 })
            {
                Type cuadro = null;
                reloj.Tick += (s, e) =>
                {
                    Form abierto = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal);
                    if (abierto == null) return;
                    Button b = cuadro == null ? Todos(abierto).OfType<Button>().FirstOrDefault(x => x.Text == boton) : null;
                    cuadro = cuadro ?? abierto.GetType();
                    if (b == null) abierto.Close(); else b.PerformClick();
                };
                ventana.Controls.Add(pagina);
                Mostrar(ventana);
                pagina.Reload();
                Todos(pagina).OfType<SelectorOption>().Single(o => o.Text == "Movimientos").PerformClick();
                DataGridView tabla = Todos(pagina).OfType<DataGridView>().Single(g => g.Visible);
                tabla.Rows[0].Selected = true;
                reloj.Start();
                typeof(DataGridView).GetMethod("OnKeyDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(tabla, new object[] { new KeyEventArgs(tecla) });
                Assert.AreEqual(tecla == Keys.Enter ? typeof(TransactionDialog) : typeof(NoticeDialog), cuadro);
                Assert.AreEqual(quedan, Repository.GetTransactions(ana.Id, DateTime.Today.Year, DateTime.Today.Month).Count);
            }
        }

        [TestMethod]
        [DataRow("Resumen")]
        [DataRow("Movimientos")]
        [DataRow("Presupuestos")]
        public void EnLasListas_LosImportesMasGrandesNoSeCortan(string apartado)
        {
            User ana = NuevoUsuario("ana@test.local");
            int piso = Repository.GetOrCreateCategory(ana.Id, "Piso", "expense"), salario = Repository.GetOrCreateCategory(ana.Id, "Salario", "income");
            Repository.AddTransaction(ana.Id, piso, DateTime.Today, Money.Max, 0, "");
            Repository.AddTransaction(ana.Id, salario, DateTime.Today, Money.Max, Money.Max, "");
            Repository.SaveBudget(ana.Id, piso, DateTime.Today.Year, DateTime.Today.Month, Money.Max);
            using (MainForm ventana = AbrirMiMes(ana, apartado))
            {
                ventana.Size = ventana.MinimumSize;
                DataGridView tabla = Tabla(ventana);
                foreach (DataGridViewColumn c in tabla.Columns)
                    if (tabla.Rows.Cast<DataGridViewRow>().Any(r => Convert.ToString(r.Cells[c.Index].Value).Contains("€")))
                        Assert.IsTrue(c.Width >= c.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells, true), c.HeaderText + ": " + c.Width);
                Assert.IsTrue(tabla.Columns.Cast<DataGridViewColumn>().Sum(c => c.Width) <= tabla.ClientSize.Width, "Las columnas no caben");
            }
        }

        [TestMethod]
        public void ElResumen_MuestraLosImportesMasGrandesEnteros()
        {
            User ana = ConUnGasto();
            int salario = Repository.GetOrCreateCategory(ana.Id, "Salario", "income"), piso = Repository.GetOrCreateCategory(ana.Id, "Piso", "expense");
            Repository.UpdateInitialBalances(ana.Id, 0, 0);
            for (int i = 0; i < 2; i++) // solo un ingreso va a ahorros: así sale la barra, y la cifra principal es negativa y enorme
            {
                Repository.AddTransaction(ana.Id, salario, DateTime.Today, 88888888.88m, i * 88888888.88m, "");
                Repository.AddTransaction(ana.Id, piso, DateTime.Today, 88888888.88m, 0, "");
            }
            using (MainForm ventana = AbrirMiMes(ana, "Resumen"))
            {
                ventana.Size = ventana.MinimumSize;
                IncomeExpensesPage pagina = Todos(ventana).OfType<IncomeExpensesPage>().Single();
                Label[] importes = Todos(pagina).OfType<Label>().Where(l => l.Visible && l.Text.Contains("€")).ToArray();
                Assert.AreEqual(6, importes.Length);
                foreach (Label l in importes) CabeEntero(l);
                Assert.AreEqual(2, importes.Count(l => l is AmountLabel), "Las dos frases no deben partir su importe.");
            }
        }

        // Las frases de la tarjeta destacada pueden ocupar dos líneas.
        private static void CabeEntero(Label l)
        {
            Size texto = l.GetPreferredSize(new Size(l.Width, 0));
            Assert.IsTrue(texto.Width <= l.Width && texto.Height <= l.Height && l.Parent.ClientRectangle.Contains(l.Bounds),
                l.Text + ": " + texto + " en " + l.Bounds + " de " + l.Parent.ClientSize);
        }

        [TestMethod]
        [DataRow(1500, 300, 787.5, "Has gastado 787,50 € de 1.200,00 €")]
        [DataRow(1000, 0, 0, "Has gastado 0,00 € de 1.000,00 €")]
        [DataRow(100, 0, 150, "Has gastado 150,00 € de 100,00 €")]
        [DataRow(0, 0, 50, null)] // sin ingresos
        [DataRow(100, 100, 50, null)] // todo va a ahorros
        public void LaBarraDeConsumo_SaleSoloSiHabiaDineroParaGastar(double ingreso, double aAhorros, double gasto, string frase)
        {
            User ana = NuevoUsuario("ana@test.local");
            int salario = Repository.GetOrCreateCategory(ana.Id, "Salario", "income"), piso = Repository.GetOrCreateCategory(ana.Id, "Piso", "expense");
            if (ingreso > 0) Repository.AddTransaction(ana.Id, salario, DateTime.Today, (decimal)ingreso, (decimal)aAhorros, "");
            if (gasto > 0) Repository.AddTransaction(ana.Id, piso, DateTime.Today, (decimal)gasto, 0, "");
            using (MainForm ventana = AbrirMiMes(ana, "Resumen"))
            {
                // Sin presupuestos, la única barra que puede verse es la de la tarjeta destacada.
                Assert.AreEqual(frase == null ? 0 : 1, Todos(ventana).OfType<ColorBar>().Count(b => b.Visible));
                Assert.AreEqual(frase, Todos(ventana).OfType<Label>().Where(l => l.Visible && l.Text.StartsWith("Has gastado"))
                    .Select(l => l.Text.Replace('\u00A0', ' ')).SingleOrDefault());
            }
        }

        [TestMethod]
        public void LaBarraDeConsumo_SiempreEsDelMismoColor()
        {
            foreach (decimal gasto in new[] { 60m, 200m })
            {
                User ana = NuevoUsuario("ana" + gasto + "@test.local");
                Repository.AddTransaction(ana.Id, Repository.GetOrCreateCategory(ana.Id, "Salario", "income"), DateTime.Today, 100, 0, "");
                Repository.AddTransaction(ana.Id, Repository.GetOrCreateCategory(ana.Id, "Piso", "expense"), DateTime.Today, gasto, 0, "");
                using (MainForm ventana = AbrirMiMes(ana, "Resumen"))
                {
                    ColorBar barra = Todos(ventana).OfType<ColorBar>().Single(b => b.Visible);
                    using (var imagen = new Bitmap(barra.Width, barra.Height))
                    {
                        barra.DrawToBitmap(imagen, new Rectangle(Point.Empty, barra.Size));
                        Assert.AreEqual(Theme.Current.Highlight.ToArgb(), imagen.GetPixel(barra.Width / 2, 4).ToArgb());
                        Color final = gasto > 100 ? Theme.Current.Highlight : Theme.Current.SidebarHover;
                        Assert.AreEqual(final.ToArgb(), imagen.GetPixel(barra.Width * 9 / 10, 4).ToArgb());
                    }
                }
            }
        }

        [TestMethod]
        public void Movimientos_DistingueIngresosYGastosPorElSignoYElColor()
        {
            User ana = ConUnGasto();
            Repository.AddTransaction(ana.Id, Repository.GetOrCreateCategory(ana.Id, "Salario", "income"), DateTime.Today, 100, 20, "Nómina");
            using (MainForm ventana = AbrirMiMes(ana, "Movimientos"))
            {
                DataGridView tabla = Tabla(ventana);
                CollectionAssert.AreEqual(new[] { "Fecha", "Descripción", "Categoría", "A ahorros", "Importe" },
                    tabla.Columns.Cast<DataGridViewColumn>().Select(c => c.HeaderText).ToArray());
                foreach (DataGridViewRow fila in tabla.Rows)
                {
                    bool ingreso = (string)fila.Cells[1].Value == "Nómina";
                    Assert.AreEqual(ingreso ? "20,00 €" : "", ((string)fila.Cells[3].Value).Replace('\u00A0', ' '));
                    Assert.AreEqual(ingreso ? "+100,00 €" : "−12,50 €", ((string)fila.Cells[4].Value).Replace('\u00A0', ' '));
                    Assert.AreEqual(ingreso ? Theme.Current.Good : Theme.Current.Bad, fila.Cells[4].InheritedStyle.ForeColor);
                }
            }
        }

        [TestMethod]
        [DataRow("100000000", "El máximo es 99.999.999,99 €.")]
        [DataRow("0", "Mal")]
        [DataRow("99999999,99", "")]
        public void UnImporteDemasiadoGrande_DiceElMaximo(string texto, string error)
        {
            using (var campo = new TextBox { Text = texto })
            using (var filas = new FormGrid(200))
            {
                filas.AddRow("Importe (€)", campo);
                decimal valor;
                Assert.AreEqual(error.Length == 0, Ui.ReadAmount(filas, campo, "Mal", out valor));
                Assert.AreEqual(error, filas.ErrorOf(campo).Replace('\u00A0', ' '));
            }
        }

        [TestMethod]
        public void LosBotonesDelMes_CabenEnteros()
        {
            using (var ventana = new MainForm(NuevoUsuario("ana@test.local")))
            {
                Mostrar(ventana);
                foreach (string texto in new[] { "‹", "›", "Este mes" })
                {
                    Button boton = Boton(ventana, texto);
                    Assert.IsTrue(boton.Parent.ClientRectangle.Contains(boton.Bounds), texto + ": " + boton.Bounds + " en " + boton.Parent.ClientRectangle);
                    Assert.IsTrue(boton.Parent.Parent.ClientRectangle.Contains(boton.Parent.Bounds), "El grupo del mes no cabe en la cabecera.");
                }
            }
        }

        [TestMethod]
        [DataRow("Mercedes")]
        [DataRow("Montserrat")]
        [DataRow("Guillermo")]
        [DataRow("Juan Carlos")]
        [DataRow("María Fernanda")]
        public void ElSaludo_NoRecortaNombresCorrientes(string nombre)
        {
            User ana = NuevoUsuario("ana@test.local");
            ana.Name = nombre;
            using (var ventana = new MainForm(ana))
            {
                Mostrar(ventana);
                Label saludo = Todos(ventana).OfType<Label>().Single(l => l.Text == "Hola, " + nombre);
                Size texto = TextRenderer.MeasureText(saludo.Text, saludo.Font, new Size(saludo.Width, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                Assert.IsTrue(texto.Width <= saludo.Width && texto.Height <= saludo.Height, texto + " en " + saludo.Size);
            }
        }

        [TestMethod]
        public void Ajustes_MuestraElPerfilYCierraLaSesion()
        {
            User ana = NuevoUsuario("ana@test.local");
            using (var ventana = new MainForm(ana))
            {
                Mostrar(ventana);
                Boton(ventana, "Ajustes").PerformClick();
                SettingsPage ajustes = Todos(ventana).OfType<SettingsPage>().Single();
                foreach (string texto in new[] { ana.Name, "ana@test.local" })
                    Assert.IsTrue(Todos(ajustes).OfType<Label>().Any(l => l.Text == texto), texto);
                foreach (string accion in new[] { "Corregir saldos", "Crear código nuevo", "Hacer o recuperar copias" })
                    Assert.IsTrue(Boton(ajustes, accion).Enabled, accion);

                Button[] botones = Todos(ajustes).OfType<Button>().ToArray();
                Assert.AreEqual(1, botones.Select(b => b.Width).Distinct().Count(), "Los botones deben tener el mismo ancho.");
                Assert.AreEqual(1, botones.Select(b => b.PointToScreen(Point.Empty).X).Distinct().Count(), "Y quedar en columna.");
                Assert.IsTrue(botones.All(b => TextRenderer.MeasureText(b.Text, b.Font).Width < b.Width), "Ningún texto se corta.");

                Boton(ajustes, "Cerrar sesión").PerformClick();
                Assert.IsTrue(ventana.LoggedOut);
            }
        }

        [TestMethod]
        [DataRow("ana", "A")]
        [DataRow("  ángel", "Á")]
        [DataRow("🙂 Ana", "🙂")]
        [DataRow("\u200Bana", "A")]
        [DataRow("", "?")]
        public void LaInicial_SaleDelNombre(string nombre, string inicial)
        {
            Assert.AreEqual(inicial, Avatar.InitialOf(nombre));
        }

        private static void Mostrar(Form f)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-4000, 0);
            f.ShowInTaskbar = false;
            f.Show();
        }

        private static IEnumerable<Control> Todos(Control c)
        {
            return c.Controls.Cast<Control>().SelectMany(h => new[] { h }.Concat(Todos(h)));
        }

        private static Button Boton(Control c, string texto)
        {
            return Todos(c).OfType<Button>().Single(b => b.Text == texto);
        }

        private static TextBox Campo(Control c, string nombre)
        {
            return Todos(c).OfType<TextBox>().Single(t => t.AccessibleName == nombre);
        }
    }
}
