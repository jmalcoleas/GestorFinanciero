using System;
using System.Globalization;
using System.Security.Cryptography;

namespace GestorFinancieroApp.Security
{
    /// <summary>
    /// Protección de contraseñas con PBKDF2-SHA256 y sal aleatoria por usuario. No se puede deshacer:
    /// de lo guardado no se obtiene la contraseña.
    /// Formato guardado: v1$iteraciones$sal$hash (Base64).
    /// </summary>
    internal static class PasswordHasher
    {
        // Recomendación de OWASP para PBKDF2-SHA256. Al subirla, las cuentas se actualizan solas al entrar.
        private const int Iterations = 600000;
        private const int MaxIterations = 10000000; // evita que un dato manipulado bloquee la aplicación
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public static string Hash(string password)
        {
            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            byte[] hash = Derive(password, salt, Iterations);
            return "v1$" + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(stored)) return false;
            string[] parts = stored.Split('$');
            int iterations = ReadIterations(parts);
            if (iterations < 1 || iterations > MaxIterations) return false;

            byte[] salt, expected;
            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException) { return false; }
            if (salt.Length < 8 || expected.Length != HashSize) return false;

            byte[] actual = Derive(password, salt, iterations);
            // Comparación en tiempo constante.
            int diff = actual.Length ^ expected.Length;
            for (int i = 0; i < actual.Length && i < expected.Length; i++) diff |= actual[i] ^ expected[i];
            return diff == 0;
        }

        /// <summary>Valor de relleno con el mismo coste que uno real. Ninguna contraseña conocida coincide.</summary>
        public static readonly string Dummy = "v1$" + Iterations + "$" +
            Convert.ToBase64String(new byte[SaltSize]) + "$" + Convert.ToBase64String(new byte[HashSize]);

        /// <summary>Indica si se guardó con menos iteraciones que las actuales y conviene renovarla.</summary>
        public static bool NeedsUpgrade(string stored)
        {
            return ReadIterations((stored ?? "").Split('$')) < Iterations;
        }

        private static int ReadIterations(string[] parts)
        {
            int iterations;
            return parts.Length == 4 && parts[0] == "v1" &&
                   int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) ? iterations : 0;
        }

        private static byte[] Derive(string password, byte[] salt, int iterations)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                return kdf.GetBytes(HashSize);
        }
    }
}
