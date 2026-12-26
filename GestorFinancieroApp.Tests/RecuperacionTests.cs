using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.Security;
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
            Assert.IsTrue(Repository.SaveRecoveryCode(user.Id, codigo, true));
            return codigo;
        }

        [TestMethod]
        public void MostrarUnCodigo_NoLoActivaHastaGuardarlo()
        {
            User ana = NuevoUsuario("ana@test.local");
            string codigo = Repository.NewRecoveryCode();
            Assert.IsFalse(Repository.HasRecoveryCode(ana.Id));
            Assert.IsNull(Repository.FindUserByRecoveryCode(codigo));

            Assert.IsTrue(Repository.SaveRecoveryCode(ana.Id, codigo, false));
            Assert.IsTrue(Repository.HasRecoveryCode(ana.Id));
            Assert.AreEqual(ana.Id, Repository.FindUserByRecoveryCode(codigo).Id);
        }

        [TestMethod]
        public void ConDosVentanasAbiertas_ValeElPrimerCodigoConfirmado()
        {
            User ana = NuevoUsuario("ana@test.local");
            string primero = Repository.NewRecoveryCode(), segundo = Repository.NewRecoveryCode();

            Assert.IsTrue(Repository.SaveRecoveryCode(ana.Id, primero, false));
            Assert.IsFalse(Repository.SaveRecoveryCode(ana.Id, segundo, false));
            Assert.AreEqual(ana.Id, Repository.FindUserByRecoveryCode(primero).Id);
            Assert.IsNull(Repository.FindUserByRecoveryCode(segundo));
        }

        [TestMethod]
        public void UnCodigoMalFormado_NoSeGuarda()
        {
            User ana = NuevoUsuario("ana@test.local");
            Assert.Throws<ArgumentException>(() => Repository.SaveRecoveryCode(ana.Id, "K7QF", true));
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

        [TestMethod]
        public void CrearOtroCodigo_AnulaElAnterior()
        {
            User ana = NuevoUsuario("ana@test.local");
            string primero = DarCodigo(ana);
            string segundo = DarCodigo(ana);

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
            Repository.SaveRecoveryCode(ana.Id, "K7QF-9M2X-4TRB-W8HN-3PCD", false);

            var salen = new Queue<string>(new[] { "K7QF-2222-2222-2222-2222", "ABCD-2222-2222-2222-2222" });
            Assert.AreEqual("ABCD-2222-2222-2222-2222", Repository.NewRecoveryCode(salen.Dequeue));
        }

        [TestMethod]
        public void UnaCuentaQueNoExiste_NoRecibeCodigo()
        {
            Assert.Throws<UserException>(() => Repository.SaveRecoveryCode(999, "K7QF-9M2X-4TRB-W8HN-3PCD", false));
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
