using Proyecto_Fundamentos_de_Compiladores;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Proyecto_Fundamentos_de_Compiladores
{
    public class Token
    {
        public string Tipo { get; set; }
        public string Lexema { get; set; }
    }

    public class TinyScanner
    {
        private readonly Dictionary<string, string> palabrasReservadas = new Dictionary<string, string>
        {
            {"if", "if"}, {"then", "then"}, {"else", "else"}, {"end", "end"},
            {"repeat", "repeat"}, {"until", "until"}, {"read", "read"}, {"write", "write"}
        };

        public List<Token> Clasificar(string sourceCode, string idRegex, string numRegex)
        {
            var tokens = new List<Token>();
            int posicion = 0;

            var afdIdentificador = ConstruirAFDDesdeRegex(idRegex);
            var afdNumero = ConstruirAFDDesdeRegex(numRegex);

            while (posicion < sourceCode.Length)
            {
                if (char.IsWhiteSpace(sourceCode[posicion]))
                {
                    posicion++;
                    continue;
                }

                char actual = sourceCode[posicion];
                string lexema = "";

                if (char.IsLetter(actual))
                {
                    while (posicion < sourceCode.Length && (char.IsLetterOrDigit(sourceCode[posicion]) || sourceCode[posicion] == '_'))
                    {
                        lexema += sourceCode[posicion];
                        posicion++;
                    }

                    if (palabrasReservadas.ContainsKey(lexema))
                    {
                        tokens.Add(new Token { Tipo = palabrasReservadas[lexema], Lexema = lexema });
                    }
                    else if (afdIdentificador.EvaluarCadena(lexema))
                    {
                        tokens.Add(new Token { Tipo = "identificador", Lexema = lexema });
                    }
                    else
                    {
                        tokens.Add(new Token { Tipo = "Error léxico", Lexema = lexema });
                    }
                }
                else if (char.IsDigit(actual))
                {
                    while (posicion < sourceCode.Length && char.IsDigit(sourceCode[posicion]))
                    {
                        lexema += sourceCode[posicion];
                        posicion++;
                    }

                    if (afdNumero.EvaluarCadena(lexema))
                    {
                        tokens.Add(new Token { Tipo = "número", Lexema = lexema });
                    }
                    else
                    {
                        tokens.Add(new Token { Tipo = "Error léxico", Lexema = lexema });
                    }
                }
                else if (actual == ':')
                {
                    if (posicion + 1 < sourceCode.Length && sourceCode[posicion + 1] == '=')
                    {
                        lexema = ":=";
                        tokens.Add(new Token { Tipo = ":=", Lexema = lexema });
                        posicion += 2;
                    }
                    else
                    {
                        tokens.Add(new Token { Tipo = "Error léxico", Lexema = actual.ToString() });
                        posicion++;
                    }
                }
                else
                {
                    lexema = actual.ToString();
                    string tipoToken;
                    switch (actual)
                    {
                        case '+': tipoToken = "+"; break;
                        case '-': tipoToken = "-"; break;
                        case '*': tipoToken = "*"; break;
                        case '/': tipoToken = "/"; break;
                        case '=': tipoToken = "="; break;
                        case '<': tipoToken = "<"; break;
                        case '(': tipoToken = "("; break;
                        case ')': tipoToken = ")"; break;
                        case ';': tipoToken = ";"; break;
                        default: tipoToken = "Error léxico"; break;
                    }
                    tokens.Add(new Token { Tipo = tipoToken, Lexema = lexema });
                    posicion++;
                }
            }

            return tokens;
        }

        private AFD ConstruirAFDDesdeRegex(string regex)
        {
            var form = new regexPostfija();
            string postfija = form.ConvertirRegexAPostfija(regex);

            AFN.ReiniciarContador();
            var afn = AFN.ConstruirAFNdesdePosfix(postfija);
            return afn.ConvertirAAFD();
        }
    }
}
