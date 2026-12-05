namespace Akim.Utils
{
    /// <summary>
    /// Türkçe'ye duyarlı büyük harf.
    ///
    /// ToUpperInvariant() "i" harfini "I" yapar; Türkçe'de doğrusu "İ".
    /// "Devre Mahallesi" -> "DEVRE MAHALLESI" çıkıyordu. Kültür nesnesine
    /// (tr-TR) güvenmiyoruz: IL2CPP derlemesinde kültür verisi kırpılabiliyor
    /// ve cihazda sessizce invariant davranışa düşüyor.
    /// </summary>
    public static class Tr
    {
        public static string Upper(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            var buffer = new System.Text.StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                switch (c)
                {
                    case 'i': buffer.Append('İ'); break;
                    case 'ı': buffer.Append('I'); break;
                    default: buffer.Append(char.ToUpperInvariant(c)); break;
                }
            }
            return buffer.ToString();
        }
    }
}
