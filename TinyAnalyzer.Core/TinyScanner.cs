namespace TinyAnalyzer.Core;

public class Token
{
    public int Indice { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Lexema { get; set; } = string.Empty;
    public int Linea { get; set; }
    public int Columna { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public bool EsError => Tipo == "Error léxico";
}

public class TinyScanner
{
    private readonly Dictionary<string, string> palabrasReservadas = new()
    {
        { "if", "if" }, { "then", "then" }, { "else", "else" }, { "end", "end" },
        { "repeat", "repeat" }, { "until", "until" }, { "read", "read" }, { "write", "write" }
    };

    public List<Token> Clasificar(string sourceCode, string idRegex, string numRegex)
    {
        var tokens = new List<Token>();
        if (string.IsNullOrEmpty(sourceCode))
            return tokens;

        var afdIdentificador = ConstruirAFDDesdeRegex(idRegex);
        var afdNumero = ConstruirAFDDesdeRegex(numRegex);

        int posicion = 0;
        int linea = 1;
        int columna = 1;
        int indice = 1;

        while (posicion < sourceCode.Length)
        {
            char actual = sourceCode[posicion];

            if (char.IsWhiteSpace(actual))
            {
                if (actual == '\n')
                {
                    linea++;
                    columna = 1;
                }
                else if (actual != '\r')
                {
                    columna++;
                }
                posicion++;
                continue;
            }

            int inicioLinea = linea;
            int inicioColumna = columna;

            if (char.IsLetter(actual))
            {
                int inicio = posicion;
                while (posicion < sourceCode.Length && (char.IsLetterOrDigit(sourceCode[posicion]) || sourceCode[posicion] == '_'))
                {
                    posicion++;
                    columna++;
                }

                string lexema = sourceCode.Substring(inicio, posicion - inicio);

                if (palabrasReservadas.TryGetValue(lexema, out var reservada))
                {
                    tokens.Add(new Token
                    {
                        Indice = indice++,
                        Tipo = reservada,
                        Lexema = lexema,
                        Linea = inicioLinea,
                        Columna = inicioColumna,
                        Categoria = "Palabra reservada"
                    });
                }
                else if (afdIdentificador.EvaluarCadena(lexema))
                {
                    tokens.Add(new Token
                    {
                        Indice = indice++,
                        Tipo = "identificador",
                        Lexema = lexema,
                        Linea = inicioLinea,
                        Columna = inicioColumna,
                        Categoria = "Identificador"
                    });
                }
                else
                {
                    tokens.Add(new Token
                    {
                        Indice = indice++,
                        Tipo = "Error léxico",
                        Lexema = lexema,
                        Linea = inicioLinea,
                        Columna = inicioColumna,
                        Categoria = "Error"
                    });
                }
            }
            else if (char.IsDigit(actual))
            {
                int inicio = posicion;
                while (posicion < sourceCode.Length && char.IsDigit(sourceCode[posicion]))
                {
                    posicion++;
                    columna++;
                }

                string lexema = sourceCode.Substring(inicio, posicion - inicio);

                if (afdNumero.EvaluarCadena(lexema))
                {
                    tokens.Add(new Token
                    {
                        Indice = indice++,
                        Tipo = "número",
                        Lexema = lexema,
                        Linea = inicioLinea,
                        Columna = inicioColumna,
                        Categoria = "Número"
                    });
                }
                else
                {
                    tokens.Add(new Token
                    {
                        Indice = indice++,
                        Tipo = "Error léxico",
                        Lexema = lexema,
                        Linea = inicioLinea,
                        Columna = inicioColumna,
                        Categoria = "Error"
                    });
                }
            }
            else if (actual == ':')
            {
                if (posicion + 1 < sourceCode.Length && sourceCode[posicion + 1] == '=')
                {
                    tokens.Add(new Token
                    {
                        Indice = indice++,
                        Tipo = ":=",
                        Lexema = ":=",
                        Linea = inicioLinea,
                        Columna = inicioColumna,
                        Categoria = "Operador"
                    });
                    posicion += 2;
                    columna += 2;
                }
                else
                {
                    tokens.Add(new Token
                    {
                        Indice = indice++,
                        Tipo = "Error léxico",
                        Lexema = ":",
                        Linea = inicioLinea,
                        Columna = inicioColumna,
                        Categoria = "Error"
                    });
                    posicion++;
                    columna++;
                }
            }
            else
            {
                string lexema = actual.ToString();
                (string tipoToken, string categoria) = actual switch
                {
                    '+' => ("+", "Operador"),
                    '-' => ("-", "Operador"),
                    '*' => ("*", "Operador"),
                    '/' => ("/", "Operador"),
                    '=' => ("=", "Operador"),
                    '<' => ("<", "Operador"),
                    '(' => ("(", "Delimitador"),
                    ')' => (")", "Delimitador"),
                    ';' => (";", "Delimitador"),
                    _ => ("Error léxico", "Error")
                };

                tokens.Add(new Token
                {
                    Indice = indice++,
                    Tipo = tipoToken,
                    Lexema = lexema,
                    Linea = inicioLinea,
                    Columna = inicioColumna,
                    Categoria = categoria
                });
                posicion++;
                columna++;
            }
        }

        return tokens;
    }

    private static readonly Dictionary<string, AFD> _afdCache = new(StringComparer.Ordinal);

    private static AFD ConstruirAFDDesdeRegex(string regex)
    {
        string key = regex.Trim();
        if (_afdCache.TryGetValue(key, out var cached))
            return cached;

        string postfija = RegexConverter.ConvertirRegexAPostfija(key);
        AFN.ReiniciarContador();
        var afn = AFN.ConstruirAFNdesdePosfix(postfija);
        var afd = afn.ConvertirAAFD();

        if (_afdCache.Count > 32)
            _afdCache.Clear();
        _afdCache[key] = afd;
        return afd;
    }
}
