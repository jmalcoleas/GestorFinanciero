using System;
using System.Data.SQLite;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace GestorFinancieroApp.Data
{
    /// <summary>
    /// Registro local en datos\registro.log. Solo apunta cuándo y en qué parte del programa pasó algo.
    /// No guarda el texto original de los errores, porque puede llevar rutas o datos escritos por el usuario,
    /// y nadie debe pasarle nombres, correos, importes ni descripciones.
    /// </summary>
    internal static class AppLog
    {
        private const long MaxBytes = 256 * 1024;
        private static readonly object Sync = new object();

        private static string FilePath
        {
            get
            {
                string dir = Db.DatabasePath == null
                    ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "datos")
                    : Path.GetDirectoryName(Db.DatabasePath);
                return Path.Combine(dir, "registro.log");
            }
        }

        /// <param name="text">Texto fijo escrito en el código, nunca datos del usuario.</param>
        public static void Info(string text)
        {
            Write("AVISO  " + text);
        }

        public static void Error(string where, Exception ex)
        {
            Write("ERROR  " + where + Environment.NewLine + Describe(ex));
        }

        /// <summary>Tipo de error, código y métodos por los que pasó. Sin mensajes ni rutas de archivos.</summary>
        internal static string Describe(Exception ex)
        {
            var sb = new StringBuilder();
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                sb.Append("    ").Append(e.GetType().FullName)
                  .Append(" (0x").Append(e.HResult.ToString("X8", CultureInfo.InvariantCulture)).Append(")");
                var sqlite = e as SQLiteException;
                if (sqlite != null) sb.Append(" SQLite: ").Append(sqlite.ResultCode);
                sb.AppendLine();

                StackFrame[] frames = new StackTrace(e, false).GetFrames();
                if (frames == null) continue;
                foreach (StackFrame frame in frames)
                {
                    MethodBase m = frame.GetMethod();
                    if (m == null) continue;
                    sb.Append("      en ").Append(m.DeclaringType == null ? "" : m.DeclaringType.FullName + ".")
                      .AppendLine(m.Name);
                }
            }
            return sb.ToString().TrimEnd();
        }

        private static void Write(string entry)
        {
            // Un fallo al escribir el registro nunca debe estropear lo que el usuario está haciendo.
            try
            {
                lock (Sync)
                {
                    string path = FilePath;
                    var info = new FileInfo(path);
                    if (info.Exists && info.Length > MaxBytes)
                    {
                        string previous = Path.ChangeExtension(path, ".anterior.log");
                        File.Delete(previous);
                        File.Move(path, previous);
                    }
                    string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                    string version = Assembly.GetExecutingAssembly().GetName().Version.ToString();
                    File.AppendAllText(path, stamp + "  v" + version + "  " + entry + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
