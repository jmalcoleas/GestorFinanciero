using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.Security;
using GestorFinancieroApp.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GestorFinancieroApp.Tests
{
    [TestClass]
    public class FormatoDelCodigoTests
    {
        [TestMethod]
        public void LosCodigos_TienenSuFormaYNoSeRepiten()
        {
            var vistos = new HashSet<string>();
            for (int i = 0; i < 1000; i++)
            {
                string codigo = RecoveryCode.Generate();
                Assert.IsTrue(Regex.IsMatch(codigo, "^[2-9A-HJ-NP-Z]{4}(-[2-9A-HJ-NP-Z]{4}){4}$"), codigo);
                Assert.IsTrue(vistos.Add(codigo));
            }
        }

        [TestMethod]
        [DataRow("K7QF-9M2X-4TRB-W8HN-3PCD")]
        [DataRow("k7qf9m2x4trbw8hn3pcd")]
        [DataRow("K7QF–9M2X—4TRB‑W8HN−3PCD")] // guiones de Word y de páginas web
        [DataRow("\"K7QF.9M2X.4TRB.W8HN.3PCD\"\u200B")]
        [DataRow("  K7QF 9M2X 4TRB\tW8HN - 3PCD \r\n")]
        public void SePuedeEscribirDeVariasFormas(string escrito)
        {
            string id, secreto;
            Assert.IsTrue(RecoveryCode.TryParse(escrito, out id, out secreto));
            Assert.AreEqual("K7QF", id);
            Assert.AreEqual("9M2X4TRBW8HN3PCD", secreto);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("----")]
        [DataRow("K7QF-9M2X-4TRB-W8HN-3PC")]   // falta uno
        [DataRow("K7QF-9M2X-4TRB-W8HN-3PCDE")] // sobra uno
        [DataRow("K7QF-9M2X-4TRB-W8HN-3PC0")]  // el 0 no se usa
        [DataRow("K7QF-9M2X-4TRB-W8HN-3PC'")]
        public void LoQueNoTieneFormaDeCodigo_SeRechaza(string escrito)
        {
            string id, secreto;
            Assert.IsFalse(RecoveryCode.TryParse(escrito, out id, out secreto));
        }

        [TestMethod]
        [DataRow("K7QF-9M2X\r\n4TRB-W8HN\r\n3PCD")]
        [DataRow("\r\nK7QF-9M2X-4TRB-W8HN-3PCD\r\n")]
        [DataRow("K7QF\n9M2X\n4TRB\n\nW8HN\n3PCD")]
        public void PegadoEnVariasLineas_SeJuntaEnUna(string pegado)
        {
            string junto = RecoverAccountDialog.JoinLines(pegado), id, secreto;
            Assert.IsFalse(junto.Contains("\n") || junto.Contains("\r"));
            Assert.IsTrue(RecoveryCode.TryParse(junto, out id, out secreto));
            Assert.AreEqual("K7QF9M2X4TRBW8HN3PCD", id + secreto);
        }
    }

    [TestClass]
    public class CodigoDeRecuperacionTests : ConDatosTemporales
    {
        private static string Leer(string sql)
        {
            using (var cn = new SQLiteConnection(Db.ConnectionString))
            using (var cmd = new SQLiteCommand(sql, cn))
            {
                cn.Open();
                return cmd.ExecuteScalar() as string;
            }
        }

        private static string DarCodigo(User user)
        {
            string codigo = Repository.NewRecoveryCode();
            Assert.IsTrue(Repository.SaveRecoveryCode(user.Id, codigo, Repository.PasswordHashOf(user.Id)));
            return codigo;
        }

        [TestMethod]
        public void MostrarUnCodigo_NoLoActivaHastaGuardarlo()
        {
            User ana = NuevoUsuario("ana@test.local");
            string codigo = Repository.NewRecoveryCode();
            Assert.IsFalse(Repository.HasRecoveryCode(ana.Id));
            Assert.IsNull(Repository.FindUserByRecoveryCode(codigo));

            Assert.IsTrue(Repository.SaveRecoveryCode(ana.Id, codigo, "hash"));
            Assert.IsTrue(Repository.HasRecoveryCode(ana.Id));
            Assert.AreEqual(ana.Id, Repository.FindUserByRecoveryCode(codigo).Id);
        }

        [TestMethod]
        public void ConDosVentanasAbiertas_ValeElPrimerCodigoConfirmado()
        {
            User ana = NuevoUsuario("ana@test.local");
            string primero = Repository.NewRecoveryCode(), segundo = Repository.NewRecoveryCode();

            Assert.IsTrue(Repository.SaveRecoveryCode(ana.Id, primero, "hash"));
            Assert.IsFalse(Repository.SaveRecoveryCode(ana.Id, segundo, "hash"));
            Assert.AreEqual(ana.Id, Repository.FindUserByRecoveryCode(primero).Id);
            Assert.IsNull(Repository.FindUserByRecoveryCode(segundo));
        }

        [TestMethod]
        public void UnCuadroAbiertoAntesDeRecuperarLaCuenta_YaNoActivaSuCodigo()
        {
            User ana = NuevoUsuario("ana@test.local");
            string olvidado = Repository.NewRecoveryCode();
            Assert.IsNotNull(Repository.RecoverAccount(DarCodigo(ana), "otroHash"));

            Assert.IsFalse(Repository.SaveRecoveryCode(ana.Id, olvidado, "hash"));
            Assert.IsFalse(Repository.HasRecoveryCode(ana.Id));
        }

        [TestMethod]
        public void UnCodigoMalFormado_NoSeGuarda()
        {
            User ana = NuevoUsuario("ana@test.local");
            Assert.Throws<ArgumentException>(() => Repository.SaveRecoveryCode(ana.Id, "K7QF", "hash"));
            Assert.IsFalse(Repository.HasRecoveryCode(ana.Id));
        }

        [TestMethod]
        public void TenerCodigo_EsDeCadaCuenta()
        {
            User ana = NuevoUsuario("ana@test.local"), luis = NuevoUsuario("luis@test.local");
            DarCodigo(ana);
            Assert.IsTrue(Repository.HasRecoveryCode(ana.Id));
            Assert.IsFalse(Repository.HasRecoveryCode(luis.Id));
        }

        [TestMethod]
        public void ElCodigo_EncuentraSuCuentaYSoloSuCuenta()
        {
            User ana = NuevoUsuario("ana@test.local"), luis = NuevoUsuario("luis@test.local");
            string deAna = DarCodigo(ana), deLuis = DarCodigo(luis);

            User encontrada = Repository.FindUserByRecoveryCode(deAna.ToLowerInvariant());
            Assert.AreEqual(ana.Id, encontrada.Id);
            Assert.AreEqual("ana@test.local", encontrada.Email);
            Assert.AreEqual(luis.Id, Repository.FindUserByRecoveryCode(deLuis).Id);

            // El identificador de una cuenta con el secreto de la otra no abre ninguna.
            Assert.IsNull(Repository.FindUserByRecoveryCode(deAna.Substring(0, 4) + deLuis.Substring(4)));
        }

        [TestMethod]
        public void UnCodigoIncorrecto_NoSirve()
        {
            User ana = NuevoUsuario("ana@test.local");
            string codigo = DarCodigo(ana);
            string cambiado = codigo.Substring(0, codigo.Length - 1) + (codigo.EndsWith("2") ? "3" : "2");

            Assert.IsNull(Repository.FindUserByRecoveryCode(cambiado));
            Assert.IsNull(Repository.FindUserByRecoveryCode("no es un código"));
        }

        [TestMethod]
        public void SinCodigo_NoSePuedeRecuperar()
        {
            NuevoUsuario("ana@test.local");
            NuevoUsuario("luis@test.local"); // dos cuentas sin código no chocan entre sí

            Assert.IsNull(Repository.FindUserByRecoveryCode("K7QF-9M2X-4TRB-W8HN-3PCD"));
        }

        private static User ConContrasena(string email, string contrasena)
        {
            return Repository.CreateUser("Prueba", email, PasswordHasher.Hash(contrasena), 1000m, 700m);
        }

        [TestMethod]
        public void SinLaContrasenaActual_NoSePuedeCrearOtroCodigo()
        {
            User ana = ConContrasena("ana@test.local", "claveDeAna1");
            string codigo = DarCodigo(ana);

            Assert.IsFalse(Repository.ReplaceRecoveryCode(ana.Id, Repository.NewRecoveryCode(), "otraClave1"));
            Assert.AreEqual(ana.Id, Repository.FindUserByRecoveryCode(codigo).Id);
        }

        [TestMethod]
        public void LaContrasenaActual_SeCompruebaEnSuCuenta()
        {
            User ana = ConContrasena("ana@test.local", "claveDeAna1"), luis = ConContrasena("luis@test.local", "claveDeLuis1");
            Assert.IsTrue(Repository.CheckPassword(ana.Id, "claveDeAna1"));
            Assert.IsFalse(Repository.CheckPassword(luis.Id, "claveDeAna1"));
            Assert.IsFalse(Repository.CheckPassword(999, "claveDeAna1"));
        }

        [TestMethod]
        public void RecuperarLaCuenta_CambiaLaContrasenaConservaLosDatosYGastaElCodigo()
        {
            User ana = ConContrasena("ana@test.local", "claveDeAna1"), luis = NuevoUsuario("luis@test.local");
            Repository.AddTransaction(ana.Id, Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense"), Dia, 20m, 0m, "Cena");
            string codigo = DarCodigo(ana);

            User recuperada = Repository.RecoverAccount(codigo, PasswordHasher.Hash("claveNueva1"));
            Assert.AreEqual(ana.Id, recuperada.Id);
            Assert.AreEqual("ana@test.local", recuperada.Email);
            Assert.IsNull(recuperada.PasswordHash);
            Assert.IsTrue(Repository.CheckPassword(ana.Id, "claveNueva1"));
            Assert.IsFalse(Repository.CheckPassword(ana.Id, "claveDeAna1"));
            Assert.AreEqual("hash", Repository.FindUserByEmail("luis@test.local").PasswordHash);

            decimal cuenta, ahorros;
            Repository.GetTotals(ana.Id, out cuenta, out ahorros);
            Assert.AreEqual(980m, cuenta);
            Assert.AreEqual(700m, ahorros);

            // El código queda gastado y la app ofrecerá otro.
            Assert.IsFalse(Repository.HasRecoveryCode(ana.Id));
            Assert.IsNull(Repository.RecoverAccount(codigo, "otroHash"));
            Assert.IsTrue(Repository.CheckPassword(ana.Id, "claveNueva1"));
        }

        [TestMethod]
        public void RecuperarConUnCodigoQueNoVale_NoCambiaNada()
        {
            User ana = NuevoUsuario("ana@test.local");
            string codigo = DarCodigo(ana);

            Assert.IsNull(Repository.RecoverAccount(codigo.Substring(0, 5) + "2222-2222-2222-2222", "otroHash"));
            Assert.AreEqual("hash", Repository.FindUserByEmail("ana@test.local").PasswordHash);
            Assert.IsTrue(Repository.HasRecoveryCode(ana.Id));
        }

        [TestMethod]
        public void UnaCuentaDesactivada_NoSePuedeRecuperar()
        {
            User ana = NuevoUsuario("ana@test.local");
            string codigo = DarCodigo(ana);
            Sql(Db.DatabasePath, "UPDATE users SET is_active = 0");

            Assert.IsNull(Repository.RecoverAccount(codigo, "otroHash"));
            Assert.AreEqual("hash", Leer("SELECT password_hash FROM users"));
        }

        [TestMethod]
        [DataRow("NULL")]
        [DataRow("''")]
        [DataRow("'roto'")]
        public void UnIdentificadorSinSecreto_NoCuentaComoCodigoYSePuedeSustituir(string secreto)
        {
            User ana = NuevoUsuario("ana@test.local");
            Sql(Db.DatabasePath, "UPDATE users SET recovery_id = 'K7QF', recovery_hash = " + secreto);

            Assert.IsFalse(Repository.HasRecoveryCode(ana.Id));
            Assert.AreEqual(ana.Id, Repository.FindUserByRecoveryCode(DarCodigo(ana)).Id);
        }

        [TestMethod]
        public void RecuperarUnaCopia_VuelveAlCodigoDeEntonces()
        {
            User ana = NuevoUsuario("ana@test.local");
            string antiguo = DarCodigo(ana), copia = Path.Combine(Dir, "copia.db");
            Backups.Create(copia);
            Assert.IsNotNull(Repository.RecoverAccount(antiguo, "otroHash"));

            Backups.Restore(copia);
            Assert.AreEqual(ana.Id, Repository.FindUserByRecoveryCode(antiguo).Id);
        }

        [TestMethod]
        public void CrearOtroCodigo_AnulaElAnterior()
        {
            User ana = ConContrasena("ana@test.local", "claveDeAna1");
            string primero = DarCodigo(ana), segundo = Repository.NewRecoveryCode();
            Assert.IsTrue(Repository.ReplaceRecoveryCode(ana.Id, segundo, "claveDeAna1"));

            Assert.IsNull(Repository.FindUserByRecoveryCode(primero));
            Assert.AreEqual(ana.Id, Repository.FindUserByRecoveryCode(segundo).Id);
        }

        [TestMethod]
        public void ElSecreto_SeGuardaProtegidoComoLaContrasena()
        {
            User ana = NuevoUsuario("ana@test.local");
            string codigo = DarCodigo(ana);
            string id, secreto;
            RecoveryCode.TryParse(codigo, out id, out secreto);

            string guardado = Leer("SELECT recovery_hash FROM users");
            Assert.AreEqual(id, Leer("SELECT recovery_id FROM users"));
            Assert.IsTrue(guardado.StartsWith("v1$600000$", StringComparison.Ordinal));

            string archivo = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(Db.DatabasePath));
            Assert.IsFalse(archivo.Contains(secreto));
            Assert.IsFalse(archivo.Contains(codigo));
        }

        [TestMethod]
        public void SiElIdentificadorYaExiste_SeGeneraOtro()
        {
            User ana = NuevoUsuario("ana@test.local");
            Repository.SaveRecoveryCode(ana.Id, "K7QF-9M2X-4TRB-W8HN-3PCD", "hash");

            var salen = new Queue<string>(new[] { "K7QF-2222-2222-2222-2222", "ABCD-2222-2222-2222-2222" });
            Assert.AreEqual("ABCD-2222-2222-2222-2222", Repository.NewRecoveryCode(salen.Dequeue));
        }

        [TestMethod]
        public void UnaCuentaQueNoExiste_NoRecibeCodigo()
        {
            Assert.IsFalse(Repository.SaveRecoveryCode(999, "K7QF-9M2X-4TRB-W8HN-3PCD", "hash"));
        }

        [TestMethod]
        [DataRow(0)] // como la dejó la versión 1.0.0
        [DataRow(1)]
        public void UnaBaseAnterior_SeActualizaConCopiaYSinPerderDatos(int version)
        {
            User ana = NuevoUsuario("ana@test.local");
            Repository.AddTransaction(ana.Id, Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense"), Dia, 20m, 0m, "Cena");
            Sql(Db.DatabasePath, "DROP INDEX ux_users_recovery_id; ALTER TABLE users DROP COLUMN recovery_id; " +
                                 "ALTER TABLE users DROP COLUMN recovery_hash; PRAGMA user_version = " + version);
            byte[] antes = File.ReadAllBytes(Db.DatabasePath);

            Db.Initialize(Dir);

            Assert.AreEqual(Migrations.LatestVersion, Migrations.ReadVersion(Db.ConnectionString));
            string copia = Directory.GetFiles(Path.Combine(Dir, "copias")).Single();
            CollectionAssert.AreEqual(antes, File.ReadAllBytes(copia));

            decimal cuenta, ahorros;
            Repository.GetTotals(ana.Id, out cuenta, out ahorros);
            Assert.AreEqual(980m, cuenta);
            Assert.AreEqual(700m, ahorros);
            Assert.AreEqual("hash", Repository.FindUserByEmail("ana@test.local").PasswordHash);
            Assert.IsNull(Leer("SELECT recovery_id FROM users"));
        }
    }
}
