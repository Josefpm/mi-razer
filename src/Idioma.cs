// Español o inglés: se elige al compilar (compilar.ps1 crea los dos programas).
// Spanish or English: chosen at build time (compilar.ps1 builds both programs).
using System.Text.RegularExpressions;

static class Idioma
{
    public static string T(string es, string en)
    {
#if INGLES
        return en;
#else
        return es;
#endif
    }

    // En la ventana, los textos van como [[español|inglés]].
    public static string Elegir(string xaml)
    {
        return Regex.Replace(xaml, @"\[\[(.*?)\|(.*?)\]\]", delegate(Match m) { return T(m.Groups[1].Value, m.Groups[2].Value); });
    }
}