using System;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using GestorFinancieroApp.Data;
using GestorFinancieroApp.Logic;
using GestorFinancieroApp.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GestorFinancieroApp.Tests
{
    /// <summary>Base con una carpeta de datos temporal y datos inventados.</summary>
    public abstract class ConDatosTemporales
    {
        protected string Dir;
        protected static readonly DateTime Dia = new DateTime(2026, 10, 2);

        [TestInitialize]
        public void SetUp()
        {
            Dir = Path.Combine(Path.GetTempPath(), "gf-tests-" + Guid.NewGuid().ToString("N"));
            Db.Initialize(Dir);
        }

        [TestCleanup]
        public void TearDown()
        {
            Directory.Delete(Dir, true);
        }

        internal static User NuevoUsuario(string email)
        {
            return Repository.CreateUser("Prueba", email, "hash", 1000m, 700m);
        }

        protected static void Sql(string path, string sql)
        {
            using (var cn = new SQLiteConnection(Db.BuildConnectionString(path)))
            using (var cmd = new SQLiteCommand(sql, cn))
            {
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }

    [TestClass]
    public class LoginThrottleTests
    {
        private TimeSpan _now;
        private LoginThrottle _throttle;

        [TestInitialize]
        public void SetUp()
        {
            _now = TimeSpan.FromHours(1);
            _throttle = new LoginThrottle(() => _now);
        }

        private void Fallar(int veces, string cuenta = "ana@test.local")
        {
            for (int i = 0; i < veces; i++) _throttle.Failed(cuenta);
        }

        [TestMethod]
        public void CuatroFallos_NoHacenEsperar()
        {
            Fallar(4);
            Assert.AreEqual(TimeSpan.Zero, _throttle.Remaining);
        }

        [TestMethod]
        public void QuintoFallo_HaceEsperar30SegundosYLuegoDejaProbar()
        {
            Fallar(5);
            Assert.AreEqual(TimeSpan.FromSeconds(30), _throttle.Remaining);

            _now += TimeSpan.FromSeconds(30);
            Assert.AreEqual(TimeSpan.Zero, _throttle.Remaining);
        }

        [TestMethod]
        public void CadaFalloPosterior_DoblaLaEsperaHasta15Minutos()
        {
            Fallar(6);
            Assert.AreEqual(TimeSpan.FromSeconds(60), _throttle.Remaining);
            Fallar(100);
            Assert.AreEqual(TimeSpan.FromMinutes(15), _throttle.Remaining);
        }

        [TestMethod]
        public void EntrarBien_PoneLaCuentaACero()
        {
            Fallar(4);
            _throttle.Succeeded("Ana@test.local");
            Fallar(4);
            Assert.AreEqual(TimeSpan.Zero, _throttle.Remaining);
        }

        [TestMethod]
        public void EntrarEnOtraCuenta_NoBorraLosFallosDeEsta()
        {
            Fallar(4);
            _throttle.Succeeded("luis@test.local");
            Fallar(1);
            Assert.AreEqual(TimeSpan.FromSeconds(30), _throttle.Remaining);
        }

        [TestMethod]
        public void TrasTresHorasSinFallos_SeOlvidan()
        {
            Fallar(4);
            _now += TimeSpan.FromMinutes(179);
            Fallar(1);
            Assert.AreEqual(TimeSpan.FromSeconds(30), _throttle.Remaining);

            _now += TimeSpan.FromHours(3);
            Fallar(4);
            Assert.AreEqual(TimeSpan.Zero, _throttle.Remaining);
        }

        [TestMethod]
        public void CambiarDeCorreoODeCodigo_NoEvitaLaEspera()
        {
            Fallar(2);
            Fallar(2, "luis@test.local");
            Fallar(1, "código K7QF");
            Assert.AreEqual(TimeSpan.FromSeconds(30), _throttle.Remaining);
        }

        [TestMethod]
        [DataRow(0.2, "0:01")]
        [DataRow(30, "0:30")]
        [DataRow(60, "1:00")]
        [DataRow(125, "2:05")]
        [DataRow(900, "15:00")]
        public void LaCuentaAtras_SeMuestraEnMinutosYSegundos(double segundos, string esperado)
        {
            Assert.AreEqual(esperado, LoginThrottle.CountdownText(TimeSpan.FromSeconds(segundos)));
        }
    }

    [TestClass]
    public class ProteccionDeContrasenasTests : ConDatosTemporales
    {
        // Contraseña "claveAntigua1" protegida con las 100.000 iteraciones de la versión 1.0.0.
        private static string HashAntiguo()
        {
            byte[] salt = Enumerable.Range(1, 16).Select(i => (byte)i).ToArray();
            using (var kdf = new System.Security.Cryptography.Rfc2898DeriveBytes("claveAntigua1", salt, 100000,
                System.Security.Cryptography.HashAlgorithmName.SHA256))
                return "v1$100000$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(kdf.GetBytes(32));
        }

        [TestMethod]
        public void ContrasenaAntigua_SigueValiendoYSeRenueva()
        {
            string antiguo = HashAntiguo();
            Assert.IsTrue(PasswordHasher.Verify("claveAntigua1", antiguo));
            Assert.IsTrue(PasswordHasher.NeedsUpgrade(antiguo));

            User user = Repository.CreateUser("Prueba", "a@test.local", antiguo, 0m, 0m);
            Repository.UpdatePasswordHash(user.Id, antiguo, PasswordHasher.Hash("claveAntigua1"));

            string nuevo = Repository.FindUserByEmail("a@test.local").PasswordHash;
            Assert.IsTrue(nuevo.StartsWith("v1$600000$", StringComparison.Ordinal));
            Assert.IsFalse(PasswordHasher.NeedsUpgrade(nuevo));
            Assert.IsTrue(PasswordHasher.Verify("claveAntigua1", nuevo));
        }

        [TestMethod]
        public void RenovarLaProteccion_NoPisaUnaContrasenaCambiadaEntretanto()
        {
            User user = NuevoUsuario("a@test.local");
            Repository.UpdatePasswordHash(user.Id, "hash", "nueva");
            Repository.UpdatePasswordHash(user.Id, "hash", "antigua renovada");
            Assert.AreEqual("nueva", Repository.PasswordHashOf(user.Id));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("v1$0$AAAA$AAAA")]
        [DataRow("v1$-5$AAAA$AAAA")]
        [DataRow("v1$2000000000$AAAAAAAAAAAAAAAAAAAAAA==$AAAA")]
        [DataRow("v1$600000$no-es-base64$AAAA")]
        [DataRow("v1$600000$AAAAAAAAAAAAAAAAAAAAAA==$")]
        public void DatosManipulados_NuncaDejanEntrar(string guardado)
        {
            Assert.IsFalse(PasswordHasher.Verify("", guardado));
            Assert.IsFalse(PasswordHasher.Verify("clave", guardado));
        }
    }

    [TestClass]
    public class ValidacionAlGuardarTests : ConDatosTemporales
    {
        [TestMethod]
        public void NoSePuedeUsarLaCategoriaDeOtraCuenta()
        {
            User ana = NuevoUsuario("ana@test.local"), luis = NuevoUsuario("luis@test.local");
            int deLuis = Repository.GetOrCreateCategory(luis.Id, "Cenas", "expense");
            int deAna = Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense");
            Repository.AddTransaction(ana.Id, deAna, Dia, 10m, 0m, "");
            int id = Repository.GetTransactions(ana.Id, 2026, 10).Single().Id;

            Assert.Throws<UserException>(() => Repository.AddTransaction(ana.Id, deLuis, Dia, 10m, 0m, ""));
            Assert.Throws<UserException>(() => Repository.UpdateTransaction(ana.Id, id, deLuis, Dia, 10m, 0m, ""));
            Assert.Throws<UserException>(() => Repository.SaveBudget(ana.Id, deLuis, 2026, 10, 50m));
        }

        [TestMethod]
        public void NoSePuedenTocarLosMovimientosDeOtraCuenta()
        {
            User ana = NuevoUsuario("ana@test.local"), luis = NuevoUsuario("luis@test.local");
            int deAna = Repository.GetOrCreateCategory(ana.Id, "Cenas", "expense");
            int deLuis = Repository.GetOrCreateCategory(luis.Id, "Cenas", "expense");
            Repository.AddTransaction(luis.Id, deLuis, Dia, 10m, 0m, "");
            int id = Repository.GetTransactions(luis.Id, 2026, 10).Single().Id;

            Assert.Throws<UserException>(() => Repository.UpdateTransaction(ana.Id, id, deAna, Dia, 99m, 0m, ""));
            Repository.DeleteTransaction(ana.Id, id);

            Assert.AreEqual(10m, Repository.GetTransactions(luis.Id, 2026, 10).Single().Amount);
            Assert.AreEqual(0, Repository.GetTransactions(ana.Id, 2026, 10).Count);
        }

        [TestMethod]
        public void ImportesYFechasIncorrectos_NoSeGuardan()
        {
            User u = NuevoUsuario("ana@test.local");
            int gasto = Repository.GetOrCreateCategory(u.Id, "Cenas", "expense");
            int ingreso = Repository.GetOrCreateCategory(u.Id, "Salario", "income");

            foreach (decimal malo in new[] { 0m, -5m, 1.234m, Money.Max + 1 })
            {
                Assert.Throws<UserException>(() => Repository.AddTransaction(u.Id, gasto, Dia, malo, 0m, ""));
                Assert.Throws<UserException>(() => Repository.SaveBudget(u.Id, gasto, 2026, 10, malo));
            }
            Assert.Throws<UserException>(() => Repository.AddTransaction(u.Id, ingreso, Dia, 100m, 101m, ""));
            Assert.Throws<UserException>(() => Repository.AddTransaction(u.Id, ingreso, Dia, 100m, -1m, ""));
            Assert.Throws<UserException>(() => Repository.AddTransaction(u.Id, gasto, Dia, 100m, 10m, ""));
            Assert.Throws<UserException>(() => Repository.AddTransaction(u.Id, gasto, new DateTime(1753, 1, 1), 10m, 0m, ""));
            Assert.Throws<UserException>(() => Repository.AddTransaction(u.Id, gasto, Dia, 10m, 0m, new string('x', 256)));
            Assert.Throws<UserException>(() => Repository.SaveBudget(u.Id, ingreso, 2026, 10, 50m));
            Assert.Throws<UserException>(() => Repository.SaveBudget(u.Id, gasto, 2026, 13, 50m));
            Assert.Throws<UserException>(() => Repository.UpdateInitialBalances(u.Id, -1m, 0m));
            Assert.Throws<UserException>(() => Repository.GetOrCreateCategory(u.Id, "  ", "expense"));

            Assert.AreEqual(0, Repository.GetTransactions(u.Id, 2026, 10).Count);
            Assert.AreEqual(0, Repository.GetBudgets(u.Id, 2026, 10).Count);
        }

        [TestMethod]
        public void CuentasIncorrectasORepetidas_SeRechazan()
        {
            NuevoUsuario("ana@test.local");
            Assert.Throws<UserException>(() => NuevoUsuario("ANA@test.local"));
            Assert.Throws<UserException>(() => NuevoUsuario("sin-arroba"));
            Assert.Throws<UserException>(() => NuevoUsuario("ana@test.local\n"));
            Assert.Throws<UserException>(() => Repository.CreateUser(" ", "b@test.local", "hash", 0m, 0m));
        }

        [TestMethod]
        public void TextoConSql_SeGuardaComoTexto()
        {
            const string raro = "'); DROP TABLE users; --";
            User u = NuevoUsuario("ana@test.local");
            Repository.AddTransaction(u.Id, Repository.GetOrCreateCategory(u.Id, raro, "expense"), Dia, 10m, 0m, raro);

            TransactionRow t = Repository.GetTransactions(u.Id, 2026, 10).Single();
            Assert.AreEqual(raro, t.Description);
            Assert.AreEqual(raro, t.CategoryName);
            Assert.IsTrue(Repository.EmailExists("ana@test.local"));
            Assert.IsNull(Repository.FindUserByEmail("' OR 1=1 --"));
        }
    }

    [TestClass]
    public class CopiasDeSeguridadTests : ConDatosTemporales
    {
        private string Copia { get { return Path.Combine(Dir, "fuera", "copia.db"); } }

        private User _user;

        [TestInitialize]
        public void Datos()
        {
            Directory.CreateDirectory(Path.Combine(Dir, "fuera"));
            _user = NuevoUsuario("ana@test.local");
            Apuntar(20m);
        }

        private void Apuntar(decimal importe)
        {
            Repository.AddTransaction(_user.Id, Repository.GetOrCreateCategory(_user.Id, "Cenas", "expense"), Dia, importe, 0m, "Cena");
        }

        private decimal Cuenta()
        {
            decimal cuenta, ahorros;
            Repository.GetTotals(_user.Id, out cuenta, out ahorros);
            return cuenta;
        }

        private void NadaHaCambiado()
        {
            Assert.AreEqual(980m, Cuenta());
            Assert.IsFalse(Directory.Exists(Path.Combine(Dir, "copias")));
            CollectionAssert.AreEqual(new[] { "gestor.db" },
                Directory.GetFiles(Dir, "gestor.db*").Select(Path.GetFileName).ToArray());
        }

        [TestMethod]
        public void HacerYRecuperar_DevuelveLosDatosYGuardaLosQueHabia()
        {
            Backups.Create(Copia);
            byte[] antes = File.ReadAllBytes(Copia);
            Apuntar(500m);
            Assert.AreEqual(480m, Cuenta());

            string guardados = Backups.Restore(Copia);
            Assert.AreEqual(980m, Cuenta());
            CollectionAssert.AreEqual(antes, File.ReadAllBytes(Copia), "La copia no debe modificarse");

            // Y se puede deshacer con los datos que se guardaron.
            Backups.Restore(guardados);
            Assert.AreEqual(480m, Cuenta());
        }

        [TestMethod]
        public void HacerDosVeces_SustituyeLaCopiaAnterior()
        {
            Backups.Create(Copia);
            Apuntar(500m);
            Backups.Create(Copia);
            Apuntar(1m);

            Backups.Restore(Copia);
            Assert.AreEqual(480m, Cuenta());
            Assert.AreEqual(1, Directory.GetFiles(Path.GetDirectoryName(Copia)).Length);
        }

        [TestMethod]
        public void CopiaDeLaVersion1_SeActualizaAlRecuperarla()
        {
            Backups.Create(Copia);
            // Las tablas de la versión 1 no tenían el código de recuperación.
            Sql(Copia, "DROP INDEX ux_users_recovery_id; ALTER TABLE users DROP COLUMN recovery_id; " +
                       "ALTER TABLE users DROP COLUMN recovery_hash; PRAGMA user_version = 0");

            Backups.Restore(Copia);
            Assert.AreEqual(Migrations.LatestVersion, Migrations.ReadVersion(Db.ConnectionString));
            Assert.AreEqual(980m, Cuenta());
        }

        [TestMethod]
        public void ArchivoQueNoEsUnaCopia_SeRechazaSinTocarNada()
        {
            File.WriteAllText(Copia, "esto no es una base de datos, solo es un texto cualquiera");
            Assert.Throws<UserException>(() => Backups.Restore(Copia));

            File.Delete(Copia);
            Sql(Copia, "CREATE TABLE otra (x TEXT)");
            Assert.Throws<UserException>(() => Backups.Restore(Copia));
            Assert.Throws<UserException>(() => Backups.Restore(Copia + ".no-existe"));
            Assert.Throws<UserException>(() => Backups.Restore(Db.DatabasePath));
            Assert.Throws<UserException>(() => Backups.Create(Db.DatabasePath));
            NadaHaCambiado();
        }

        [TestMethod]
        public void CopiaDanada_SeRechazaSinTocarNada()
        {
            Backups.Create(Copia);
            byte[] bytes = File.ReadAllBytes(Copia);
            for (int i = 4096; i < bytes.Length; i++) bytes[i] = 0xAB;
            File.WriteAllBytes(Copia, bytes);

            Assert.Throws<UserException>(() => Backups.Restore(Copia));
            NadaHaCambiado();
        }

        [TestMethod]
        [DataRow("PRAGMA user_version = 99")]
        [DataRow("CREATE TRIGGER t AFTER INSERT ON users BEGIN DELETE FROM transactions; END")]
        [DataRow("DELETE FROM transactions; DELETE FROM budgets; DELETE FROM categories; DELETE FROM users")]
        [DataRow("DROP INDEX ux_users_recovery_id")]
        [DataRow("DROP INDEX ux_users_recovery_id; CREATE INDEX ux_users_recovery_id ON users (recovery_id)")]
        [DataRow("ALTER TABLE users DROP COLUMN recovery_hash")]
        [DataRow("DROP INDEX ux_users_recovery_id; ALTER TABLE users DROP COLUMN recovery_id; ALTER TABLE users DROP COLUMN recovery_hash")]
        public void CopiaMasNuevaManipuladaOVacia_SeRechazaSinTocarNada(string cambio)
        {
            Backups.Create(Copia);
            Sql(Copia, cambio);

            Assert.Throws<UserException>(() => Backups.Restore(Copia));
            NadaHaCambiado();
        }

        [TestMethod]
        public void SiLosDatosEstanEnUso_SeConservanAlFallar()
        {
            Backups.Create(Copia);
            using (File.Open(Db.DatabasePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.Throws<IOException>(() => Backups.Restore(Copia));

            Assert.AreEqual(980m, Cuenta());
        }

        [TestMethod]
        public void DatosActualesDanados_SePuedeRecuperarUnaCopia()
        {
            Backups.Create(Copia);
            File.WriteAllText(Db.DatabasePath, "archivo estropeado que ya no es una base de datos de ningún tipo");
            Exception error = Assert.Throws<Exception>(() => Db.Initialize(Dir));
            Assert.IsTrue(ErrorMessages.IsDamagedFile(error));

            Backups.Restore(Copia);
            Db.Initialize(Dir);
            Assert.AreEqual(980m, Cuenta());
        }
    }

    [TestClass]
    public class ErroresYRegistroTests : ConDatosTemporales
    {
        private string Registro { get { return Path.Combine(Dir, "registro.log"); } }

        [TestMethod]
        public void LosMensajes_NoMuestranDetallesTecnicos()
        {
            var errores = new Exception[]
            {
                new SQLiteException(SQLiteErrorCode.Busy, "SECRETO"), new SQLiteException(SQLiteErrorCode.Full, "SECRETO"),
                new SQLiteException(SQLiteErrorCode.Constraint, "SECRETO"), new SQLiteException(SQLiteErrorCode.Error, "SECRETO"),
                new IOException("SECRETO"), new UnauthorizedAccessException("SECRETO"), new NullReferenceException("SECRETO")
            };
            foreach (Exception e in errores)
            {
                string mensaje = ErrorMessages.For(e);
                Assert.IsFalse(mensaje.Contains("SECRETO"), e.GetType().Name);
                Assert.IsTrue(mensaje.Length > 20);
            }
            Assert.AreEqual("Texto para el usuario", ErrorMessages.For(new UserException("Texto para el usuario")));
        }

        [TestMethod]
        public void ElRegistro_ApuntaElErrorSinDatosPersonales()
        {
            try { throw new IOException(@"No se pudo abrir C:\Users\Ana\nomina 1.500,00 €", new FormatException("ana@test.local")); }
            catch (IOException ex) { AppLog.Error("Prueba", ex); }

            string texto = File.ReadAllText(Registro);
            StringAssert.Contains(texto, "System.IO.IOException");
            StringAssert.Contains(texto, "System.FormatException");
            StringAssert.Contains(texto, "ElRegistro_ApuntaElErrorSinDatosPersonales");
            foreach (string privado in new[] { "Ana", "1.500", "ana@test.local", "C:\\" })
                Assert.IsFalse(texto.Contains(privado), privado);
        }

        [TestMethod]
        public void ElRegistro_NoCreceSinLimite()
        {
            File.WriteAllText(Registro, new string('x', 300 * 1024));
            AppLog.Info("Prueba");

            Assert.IsTrue(new FileInfo(Registro).Length < 1024);
            Assert.IsTrue(File.Exists(Path.Combine(Dir, "registro.anterior.log")));
        }

        [TestMethod]
        public void SiNoSePuedeEscribirElRegistro_LaAppSigue()
        {
            using (File.Open(Registro, FileMode.Create, FileAccess.Write, FileShare.None))
                AppLog.Info("Prueba");
        }
    }
}
