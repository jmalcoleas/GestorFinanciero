using System.Security.Cryptography;
using System.Text;

namespace GestorFinancieroApp.Security
{
    /// <summary>
    /// Código para volver a entrar en una cuenta sin saber el correo ni la contraseña: 20 caracteres al azar
    /// en grupos de 4. Los 4 primeros solo dicen de qué cuenta es y se guardan legibles. Los otros 16 son el
    /// secreto (80 bits) y se guardan protegidos con PasswordHasher.
    /// </summary>
    internal static class RecoveryCode
    {
        // 32 caracteres, sin 0, 1, I ni O, que se confunden al copiarlos a mano.
        private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        private const int IdLength = 4;
        private const int Length = 20;
        private const int GroupSize = 4;

        /// <summary>Crea un código nuevo, listo para mostrar: XXXX-XXXX-XXXX-XXXX-XXXX.</summary>
        public static string Generate()
        {
            byte[] random = new byte[Length];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(random);

            var text = new StringBuilder();
            for (int i = 0; i < Length; i++)
            {
                if (i > 0 && i % GroupSize == 0) text.Append('-');
                text.Append(Alphabet[random[i] % Alphabet.Length]); // 256 es múltiplo de 32: todos salen por igual
            }
            return text.ToString();
        }

        /// <summary>
        /// Separa un código en sus dos partes. Acepta minúsculas, y no tiene en cuenta espacios, guiones ni otros signos.
        /// </summary>
        /// <returns>false si no tiene la forma de un código.</returns>
        public static bool TryParse(string text, out string id, out string secret)
        {
            id = secret = null;
            var clean = new StringBuilder();
            foreach (char c in (text ?? "").ToUpperInvariant())
            {
                if (!char.IsLetterOrDigit(c)) continue; // Word, por ejemplo, cambia el guion por otro más largo
                if (Alphabet.IndexOf(c) < 0 || clean.Length == Length) return false;
                clean.Append(c);
            }
            if (clean.Length != Length) return false;

            id = clean.ToString(0, IdLength);
            secret = clean.ToString(IdLength, Length - IdLength);
            return true;
        }
    }
}
