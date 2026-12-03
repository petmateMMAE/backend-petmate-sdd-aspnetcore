using System.Globalization;
using System.Text;

namespace PetMate.Application.Moderation;

/// <summary>
/// Filtro propio de groserías en español (México). Azure Content Safety no cubre las groserías comunes, así que esta lista corre
/// antes y no depende de la red: un texto con una grosería se rechaza aunque el proveedor esté caído.
/// Compara palabras completas (no frases pegadas a otras) tras quitar acentos, pasar a minúsculas, cambiar cifras y símbolos parecidos
/// a letras (<c>pu7o</c>, <c>p@ndejo</c>) y reducir letras repetidas (<c>puuuto</c>). «perra» y «perro» no están: son animales.
/// </summary>
public static class ProfanityFilter
{
    // shortcut: lista fija y corta; ampliarla es agregar una palabra aquí (ya normalizada: sin acentos y sin letras repetidas).
    private static readonly HashSet<string> Words = new(StringComparer.Ordinal)
    {
        "pendejo", "pendeja", "pendejos", "pendejas", "pendejada", "pendejadas",
        "puto", "puta", "putos", "putas", "putada", "putamadre",
        "verga", "vergas", "vergon", "vergota",
        "chinga", "chingar", "chingado", "chingada", "chingados", "chingadas", "chingadera", "chingaderas", "chingatumadre", "chingue", "chinguen",
        "cabron", "cabrona", "cabrones", "cabronas",
        "mierda", "mierdas",
        "culero", "culera", "culeros", "culeras", "culo",
        "pinche", "pinches",
        "joto", "jotos", "marica", "maricon", "maricones",
        "mamada", "mamadas", "mamon", "mamona",
        "cagada", "cagadas", "cagar",
        "carajo", "joder", "jodido", "jodida", "gilipollas", "follar",
        "imbecil", "imbeciles", "estupido", "estupida", "idiota", "idiotas",
        "zorra", "zorras", "malparido", "malparida", "hijueputa", "hdp", "ptm", "ctm",
    };

    // Frases de varias palabras: se buscan sobre el texto sin espacios para que «hijo de puta» y «hijodeputa» coincidan.
    private static readonly string[] Phrases = ["hijodeputa", "hijodetuputamadre", "tuputamadre", "vetealaverga", "vetealachingada"];

    /// <summary>Verdadero si el texto contiene alguna grosería de la lista.</summary>
    public static bool Contains(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = Normalize(text);
        var compact = new StringBuilder();
        foreach (var token in Tokens(normalized))
        {
            if (Words.Contains(token))
            {
                return true;
            }

            compact.Append(token);
        }

        var joined = compact.ToString();
        return Phrases.Any(p => joined.Contains(p, StringComparison.Ordinal));
    }

    private static IEnumerable<string> Tokens(string normalized)
    {
        var current = new StringBuilder();
        foreach (var c in normalized)
        {
            if (char.IsLetter(c))
            {
                // Reduce letras repetidas: «puuuto» -> «puto».
                if (current.Length == 0 || current[^1] != c)
                {
                    current.Append(c);
                }
            }
            else if (current.Length > 0)
            {
                yield return current.ToString();
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }

    private static string Normalize(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            sb.Append(c switch
            {
                '0' => 'o',
                '1' or '!' => 'i',
                '3' => 'e',
                '4' or '@' => 'a',
                '5' or '$' => 's',
                '7' => 't',
                _ => c,
            });
        }

        return sb.ToString();
    }
}
