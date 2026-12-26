using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using GestorFinancieroApp.Logic;

namespace GestorFinancieroApp.Data
{
    /// <summary>Un cambio de la base de datos, identificado por el número de versión al que lleva.</summary>
    internal sealed class Migration
    {
        public Migration(int version, Action<SQLiteConnection, SQLiteTransaction> apply)
        {
            Version = version;
            Apply = apply;
        }

        public int Version { get; private set; }
        public Action<SQLiteConnection, SQLiteTransaction> Apply { get; private set; }
    }

    /// <summary>
    /// Actualiza la base de datos por versiones (PRAGMA user_version). Antes de cambiar una base existente
    /// guarda una copia en datos\copias, y cada migración va en su propia transacción: si falla, esa
    /// migración se deshace entera y los datos quedan como estaban.
    /// schema.sql define la versión 1 y no se modifica: los cambios nuevos se añaden a la lista All.
    /// </summary>
    internal static class Migrations
    {
        private static readonly Migration[] All =
        {
            new Migration(1, (cn, tx) => { }), // Versión base: la que crea schema.sql.
            new Migration(2, AddRecoveryCode)
        };

        // Código de recuperación: qué cuenta es (legible) y su secreto protegido. Las cuentas que ya existen
        // quedan sin código hasta que se les cree uno.
        private static void AddRecoveryCode(SQLiteConnection cn, SQLiteTransaction tx)
        {
            Execute(cn, tx, "ALTER TABLE users ADD COLUMN recovery_id TEXT");
            Execute(cn, tx, "ALTER TABLE users ADD COLUMN recovery_hash TEXT");
            Execute(cn, tx, "CREATE UNIQUE INDEX ux_users_recovery_id ON users (recovery_id)");
        }

        private static void Execute(SQLiteConnection cn, SQLiteTransaction tx, string sql)
        {
            using (var cmd = new SQLiteCommand(sql, cn, tx)) cmd.ExecuteNonQuery();
        }

        public static int LatestVersion { get { return All.Max(m => m.Version); } }

        /// <returns>La ruta de la copia creada, o null si no hizo falta ninguna.</returns>
        public static string Run(string connectionString, string databasePath, bool isNewDatabase)
        {
            return Run(connectionString, databasePath, isNewDatabase, All);
        }

        internal static string Run(string connectionString, string databasePath, bool isNewDatabase,
            IEnumerable<Migration> migrations)
        {
            List<Migration> ordered = migrations.OrderBy(m => m.Version).ToList();
            int latest = ordered.Count == 0 ? 0 : ordered.Last().Version;

            int current = ReadVersion(connectionString);
            RequireSupported(current, latest);
            if (current == latest) return null;

            // La copia se hace con la conexión cerrada, para que el archivo esté completo.
            string backup = isNewDatabase ? null : Backup(databasePath, current);

            using (var cn = new SQLiteConnection(connectionString))
            {
                cn.Open();
                foreach (Migration migration in ordered.Where(m => m.Version > current))
                {
                    try
                    {
                        using (var tx = cn.BeginTransaction())
                        {
                            migration.Apply(cn, tx);
                            using (var cmd = new SQLiteCommand(
                                "PRAGMA user_version = " + migration.Version.ToString(CultureInfo.InvariantCulture), cn, tx))
                                cmd.ExecuteNonQuery();
                            tx.Commit();
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new UserException(
                            "No se pudieron actualizar los datos a la versión " + migration.Version + ". " +
                            "No se ha perdido nada." +
                            (backup == null ? "" : "\nHay una copia de seguridad en:\n" + backup), ex);
                    }
                }
            }
            return backup;
        }

        internal static void RequireSupported(int version)
        {
            RequireSupported(version, LatestVersion);
        }

        private static void RequireSupported(int version, int latest)
        {
            if (version > latest)
                throw new UserException(
                    "Estos datos se crearon con una versión más nueva de la aplicación.\n" +
                    "Actualiza el programa antes de abrirlos.");
        }

        internal static int ReadVersion(string connectionString)
        {
            using (var cn = new SQLiteConnection(connectionString))
            using (var cmd = new SQLiteCommand("PRAGMA user_version", cn))
            {
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        private static string Backup(string databasePath, int version)
        {
            string dir = Path.Combine(Path.GetDirectoryName(databasePath), "copias");
            Directory.CreateDirectory(dir);

            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string target = Path.Combine(dir, "gestor-v" + version + "-" + stamp + ".db");
            File.Copy(databasePath, target, false);
            return target;
        }
    }
}
