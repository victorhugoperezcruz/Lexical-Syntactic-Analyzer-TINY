namespace TinyAnalyzer.Core;

/// <summary>
/// Convierte expresiones regulares en notación infija a notación postfija
/// (expansión de rangos, concatenación explícita '&amp;' y Shunting-Yard).
/// </summary>
public static class RegexConverter
{
    public static string ConvertirRegexAPostfija(string regex)
    {
        if (string.IsNullOrWhiteSpace(regex))
            throw new ArgumentException("La expresión regular no puede estar vacía.");

        string conRangos = ExpandirRangos(regex.Trim());
        string conConcat = InsertarConcatenacion(conRangos);
        return InfixToPostfix(conConcat);
    }

    public static string ExpandirRangos(string regex)
    {
        var resultado = new List<char>();
        for (int i = 0; i < regex.Length; i++)
        {
            if (regex[i] == '[')
            {
                int fin = i + 1;
                while (fin < regex.Length && regex[fin] != ']')
                    fin++;

                if (fin >= regex.Length)
                    throw new FormatException("Rango de caracteres sin cerrar ('[' sin ']').");

                string contenido = regex.Substring(i + 1, fin - i - 1);
                if (string.IsNullOrEmpty(contenido))
                    throw new FormatException("El rango de caracteres '[]' está vacío.");

                string expansion = ExpandirContenidoRango(contenido);
                resultado.Add('(');
                for (int j = 0; j < expansion.Length; j++)
                    resultado.Add(expansion[j]);
                resultado.Add(')');
                i = fin;
            }
            else
            {
                resultado.Add(regex[i]);
            }
        }
        return new string(resultado.ToArray());
    }

    public static string ExpandirContenidoRango(string contenido)
    {
        var resultado = new List<char>();
        for (int i = 0; i < contenido.Length; i++)
        {
            if (i + 2 < contenido.Length && contenido[i + 1] == '-')
            {
                char inicio = contenido[i];
                char fin = contenido[i + 2];
                if (inicio > fin)
                    throw new FormatException($"Rango invertido inválido: '{inicio}-{fin}'.");

                for (char c = inicio; c <= fin; c++)
                {
                    if (resultado.Count > 0)
                        resultado.Add('|');
                    resultado.Add(c);
                }
                i += 2;
            }
            else
            {
                if (resultado.Count > 0)
                    resultado.Add('|');
                resultado.Add(contenido[i]);
            }
        }
        return new string(resultado.ToArray());
    }

    public static string InsertarConcatenacion(string regex)
    {
        var resultado = new List<char>();
        for (int i = 0; i < regex.Length; i++)
        {
            char c1 = regex[i];
            resultado.Add(c1);
            if (i + 1 < regex.Length)
            {
                char c2 = regex[i + 1];
                if ((EsOperando(c1) || c1 == ')' || c1 == '*' || c1 == '+' || c1 == '?')
                    && (EsOperando(c2) || c2 == '('))
                {
                    resultado.Add('&');
                }
            }
        }
        return new string(resultado.ToArray());
    }

    public static bool EsOperando(char c) => !EsOperador(c) && c != '(' && c != ')';

    public static int Precedencia(char op) => op switch
    {
        '*' or '+' or '?' => 3,
        '&' => 2,
        '|' => 1,
        _ => 0
    };

    public static bool EsOperador(char c) => c is '|' or '&' or '*' or '+' or '?';

    public static string InfixToPostfix(string regex)
    {
        var pila = new Stack<char>();
        var salida = new List<char>();

        foreach (char token in regex)
        {
            if (EsOperando(token))
            {
                salida.Add(token);
            }
            else if (token == '(')
            {
                pila.Push(token);
            }
            else if (token == ')')
            {
                while (pila.Count > 0 && pila.Peek() != '(')
                    salida.Add(pila.Pop());

                if (pila.Count == 0)
                    throw new FormatException("Paréntesis desbalanceados.");

                pila.Pop();
            }
            else if (EsOperador(token))
            {
                while (pila.Count > 0 && EsOperador(pila.Peek()) &&
                       Precedencia(pila.Peek()) >= Precedencia(token))
                {
                    salida.Add(pila.Pop());
                }
                pila.Push(token);
            }
            else
            {
                throw new FormatException($"Carácter inválido: '{token}'.");
            }
        }

        while (pila.Count > 0)
        {
            if (pila.Peek() == '(')
                throw new FormatException("Paréntesis desbalanceados.");
            salida.Add(pila.Pop());
        }

        return new string(salida.ToArray());
    }
}
