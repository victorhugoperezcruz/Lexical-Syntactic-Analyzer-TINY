using System.Text;

namespace TinyAnalyzer.Core;

public class TransicionAFD
{
    public List<int> EstadoOrigen { get; set; } = new();
    public Dictionary<char, List<int>> Movimientos { get; set; } = new();
}

public record PasoEvaluacionAFD(string EstadoOrigen, char Simbolo, string? EstadoDestino, bool Valido);

public record ResultadoEvaluacionAFD(bool Aceptada, string Cadena, string EstadoFinal, List<PasoEvaluacionAFD> Pasos, string Motivo);

public record TablaTransicionDatos(List<string> Columnas, List<List<string>> Filas);

public class AFD
{
    public List<List<int>> Estados { get; set; } = new();
    public List<char> Alfabeto { get; set; } = new();
    public List<int> EstadoInicial { get; set; } = new();
    public List<List<int>> EstadosAceptacion { get; set; } = new();
    public List<TransicionAFD> Transiciones { get; set; } = new();

    // Estructuras indexadas O(1) para evaluación rápida en WASM
    internal int IndiceInicial { get; set; }
    internal HashSet<int> IndicesAceptacion { get; set; } = new();
    internal Dictionary<char, int>[] TablaRapida { get; set; } = Array.Empty<Dictionary<char, int>>();
    internal HashSet<char> AlfabetoSet { get; set; } = new();

    public static string EtiquetaEstado(int indice)
    {
        if (indice < 26)
            return ((char)('A' + indice)).ToString();

        var sb = new StringBuilder();
        int n = indice;
        while (n >= 0)
        {
            sb.Insert(0, (char)('A' + (n % 26)));
            n = (n / 26) - 1;
        }
        return sb.ToString();
    }

    public int ObtenerIndiceEstado(List<int> estado) =>
        Estados.FindIndex(e => e.SequenceEqual(estado));

    public bool EvaluarCadena(string cadena)
    {
        if (TablaRapida.Length == 0)
            return false;

        int estadoActual = IndiceInicial;
        foreach (char simbolo in cadena)
        {
            if (!AlfabetoSet.Contains(simbolo))
                return false;

            if (!TablaRapida[estadoActual].TryGetValue(simbolo, out int destino))
                return false;

            estadoActual = destino;
        }
        return IndicesAceptacion.Contains(estadoActual);
    }

    public ResultadoEvaluacionAFD EvaluarCadenaConTraza(string cadena)
    {
        var pasos = new List<PasoEvaluacionAFD>(cadena.Length);
        int estadoActual = IndiceInicial;
        string etiquetaActual = EtiquetaEstado(estadoActual);

        foreach (char simbolo in cadena)
        {
            if (!AlfabetoSet.Contains(simbolo))
            {
                pasos.Add(new PasoEvaluacionAFD(etiquetaActual, simbolo, null, false));
                return new ResultadoEvaluacionAFD(false, cadena, etiquetaActual, pasos,
                    $"El símbolo '{simbolo}' no pertenece al alfabeto del AFD.");
            }

            if (!TablaRapida[estadoActual].TryGetValue(simbolo, out int destino))
            {
                pasos.Add(new PasoEvaluacionAFD(etiquetaActual, simbolo, null, false));
                return new ResultadoEvaluacionAFD(false, cadena, etiquetaActual, pasos,
                    $"Sin transición desde el estado {etiquetaActual} con el símbolo '{simbolo}'.");
            }

            string etiquetaDestino = EtiquetaEstado(destino);
            pasos.Add(new PasoEvaluacionAFD(etiquetaActual, simbolo, etiquetaDestino, true));
            estadoActual = destino;
            etiquetaActual = etiquetaDestino;
        }

        bool aceptada = IndicesAceptacion.Contains(estadoActual);
        string motivo = aceptada
            ? $"Finalizó en el estado de aceptación {etiquetaActual}."
            : $"Finalizó en el estado {etiquetaActual}, que no es de aceptación.";

        return new ResultadoEvaluacionAFD(aceptada, cadena, etiquetaActual, pasos, motivo);
    }

    public TablaTransicionDatos ConstruirTabla()
    {
        var alfabetoOrdenado = Alfabeto.OrderBy(s => s).ToList();
        var columnas = new List<string>(alfabetoOrdenado.Count + 2) { "Estado", "Subconjunto AFN" };
        foreach (char s in alfabetoOrdenado)
            columnas.Add(s.ToString());

        var filas = new List<List<string>>(Estados.Count);
        for (int i = 0; i < Estados.Count; i++)
        {
            var estadoOrigen = Estados[i];
            string nombreEstado = EtiquetaEstado(i);

            if (i == IndiceInicial)
                nombreEstado = "->" + nombreEstado;
            if (IndicesAceptacion.Contains(i))
                nombreEstado = "*" + nombreEstado;

            var fila = new List<string>(columnas.Count)
            {
                nombreEstado,
                "{" + string.Join(",", estadoOrigen) + "}"
            };

            var movs = TablaRapida[i];
            foreach (char simbolo in alfabetoOrdenado)
            {
                fila.Add(movs.TryGetValue(simbolo, out int destino) ? EtiquetaEstado(destino) : "—");
            }
            filas.Add(fila);
        }

        return new TablaTransicionDatos(columnas, filas);
    }
}

public class AFN
{
    public List<int> Estados { get; set; } = new();
    public List<char> Alfabeto { get; set; } = new();
    public List<(int origen, char simbolo, int destino)> Transiciones { get; set; } = new();
    public int EstadoInicial { get; set; }
    public List<int> EstadosAceptacion { get; set; } = new();
    public string Posfix { get; set; } = string.Empty;

    private static int contadorEstados = 0;

    public int TotalTransicionesEpsilon => Transiciones.Count(t => t.simbolo == 'ε');

    public static void ReiniciarContador()
    {
        contadorEstados = 0;
    }

    public static AFN ConstruirAFNdesdePosfix(string posfix)
    {
        if (string.IsNullOrEmpty(posfix))
            throw new ArgumentException("La expresión postfija no puede estar vacía.");

        var pila = new Stack<AFN>();
        foreach (char c in posfix)
        {
            if (char.IsLetterOrDigit(c))
            {
                pila.Push(CrearAFNBasico(c));
            }
            else if (c == '*')
            {
                var afn = pila.Pop();
                pila.Push(CerraduraKleene(afn));
            }
            else if (c == '+')
            {
                var afn = pila.Pop();
                pila.Push(CerraduraPositiva(afn));
            }
            else if (c == '?')
            {
                var afn = pila.Pop();
                pila.Push(CeroOUnaInstancia(afn));
            }
            else if (c == '&')
            {
                var afn2 = pila.Pop();
                var afn1 = pila.Pop();
                pila.Push(Concatenacion(afn1, afn2));
            }
            else if (c == '|')
            {
                var afn2 = pila.Pop();
                var afn1 = pila.Pop();
                pila.Push(SeleccionDeAlternativas(afn1, afn2));
            }
            else
            {
                throw new FormatException($"Símbolo no soportado en la construcción de AFN: '{c}'.");
            }
        }

        if (pila.Count != 1)
            throw new InvalidOperationException("La expresión regular no es sintácticamente válida.");

        var resultado = pila.Pop();
        resultado.Posfix = posfix;
        return resultado;
    }

    /// <summary>
    /// Convierte el AFN a AFD usando tablas de adyacencia preindexadas O(1) para máximo rendimiento en WebAssembly.
    /// </summary>
    public AFD ConvertirAAFD()
    {
        var alfabeto = Alfabeto.Where(s => s != 'ε').Distinct().OrderBy(s => s).ToList();
        var aceptacionSet = new HashSet<int>(EstadosAceptacion);

        // Pre-indexar transiciones por estado origen
        var epsilonAdj = new Dictionary<int, List<int>>();
        var symbolAdj = new Dictionary<int, Dictionary<char, List<int>>>();

        foreach (var (origen, simbolo, destino) in Transiciones)
        {
            if (simbolo == 'ε')
            {
                if (!epsilonAdj.TryGetValue(origen, out var list))
                {
                    list = new List<int>();
                    epsilonAdj[origen] = list;
                }
                list.Add(destino);
            }
            else
            {
                if (!symbolAdj.TryGetValue(origen, out var map))
                {
                    map = new Dictionary<char, List<int>>();
                    symbolAdj[origen] = map;
                }
                if (!map.TryGetValue(simbolo, out var dests))
                {
                    dests = new List<int>();
                    map[simbolo] = dests;
                }
                dests.Add(destino);
            }
        }

        // Precomputar cerradura-ε de cada estado individual una sola vez
        var cerraduraPorEstado = new Dictionary<int, List<int>>(Estados.Count);
        foreach (int estado in Estados)
        {
            cerraduraPorEstado[estado] = CalcularCerraduraIndividual(estado, epsilonAdj);
        }

        var afd = new AFD
        {
            Alfabeto = alfabeto,
            AlfabetoSet = new HashSet<char>(alfabeto)
        };

        var estadoAIndice = new Dictionary<string, int>(StringComparer.Ordinal);
        var tablaRapida = new List<Dictionary<char, int>>();
        var cola = new Queue<int>();

        var estadoInicialAFD = cerraduraPorEstado[EstadoInicial];
        string claveInicial = CrearClave(estadoInicialAFD);
        estadoAIndice[claveInicial] = 0;
        afd.EstadoInicial = estadoInicialAFD;
        afd.Estados.Add(estadoInicialAFD);
        afd.IndiceInicial = 0;
        cola.Enqueue(0);

        var tempSet = new HashSet<int>();

        while (cola.Count > 0)
        {
            int idxOrigen = cola.Dequeue();
            var T = afd.Estados[idxOrigen];

            var filaTransicion = new TransicionAFD { EstadoOrigen = T };
            var filaRapida = new Dictionary<char, int>();

            // Recolectar únicamente los símbolos que realmente tienen transición desde T
            var simbolosActivos = new HashSet<char>();
            foreach (int est in T)
            {
                if (symbolAdj.TryGetValue(est, out var map))
                {
                    foreach (char s in map.Keys)
                        simbolosActivos.Add(s);
                }
            }

            foreach (char simbolo in simbolosActivos)
            {
                tempSet.Clear();
                foreach (int est in T)
                {
                    if (symbolAdj.TryGetValue(est, out var map) && map.TryGetValue(simbolo, out var dests))
                    {
                        foreach (int d in dests)
                        {
                            foreach (int c in cerraduraPorEstado[d])
                                tempSet.Add(c);
                        }
                    }
                }

                if (tempSet.Count == 0) continue;

                var U = new List<int>(tempSet);
                U.Sort();
                string claveU = CrearClave(U);

                if (!estadoAIndice.TryGetValue(claveU, out int idxDestino))
                {
                    idxDestino = afd.Estados.Count;
                    estadoAIndice[claveU] = idxDestino;
                    afd.Estados.Add(U);
                    cola.Enqueue(idxDestino);
                }

                filaTransicion.Movimientos[simbolo] = afd.Estados[idxDestino];
                filaRapida[simbolo] = idxDestino;
            }

            afd.Transiciones.Add(filaTransicion);
            tablaRapida.Add(filaRapida);
        }

        afd.TablaRapida = tablaRapida.ToArray();

        for (int i = 0; i < afd.Estados.Count; i++)
        {
            foreach (int est in afd.Estados[i])
            {
                if (aceptacionSet.Contains(est))
                {
                    afd.EstadosAceptacion.Add(afd.Estados[i]);
                    afd.IndicesAceptacion.Add(i);
                    break;
                }
            }
        }

        return afd;
    }

    private static List<int> CalcularCerraduraIndividual(int inicio, Dictionary<int, List<int>> epsilonAdj)
    {
        var visitados = new HashSet<int> { inicio };
        var pila = new Stack<int>();
        pila.Push(inicio);

        while (pila.Count > 0)
        {
            int actual = pila.Pop();
            if (epsilonAdj.TryGetValue(actual, out var vecinos))
            {
                foreach (int v in vecinos)
                {
                    if (visitados.Add(v))
                        pila.Push(v);
                }
            }
        }

        var resultado = new List<int>(visitados);
        resultado.Sort();
        return resultado;
    }

    private static string CrearClave(List<int> estadosOrdenados)
    {
        var sb = new StringBuilder(estadosOrdenados.Count * 3);
        for (int i = 0; i < estadosOrdenados.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(estadosOrdenados[i]);
        }
        return sb.ToString();
    }

    public TablaTransicionDatos ConstruirTabla()
    {
        var alfabeto = Transiciones
            .Select(t => t.simbolo)
            .Where(s => s != 'ε')
            .Distinct()
            .OrderBy(s => s)
            .ToList();

        var columnas = new List<string>(alfabeto.Count + 2) { "Estado" };
        foreach (char s in alfabeto)
            columnas.Add(s.ToString());
        columnas.Add("ε");

        // Pre-indexar transiciones para evitar O(E * A * T)
        var porOrigen = new Dictionary<int, Dictionary<char, SortedSet<int>>>();
        foreach (var (origen, simbolo, destino) in Transiciones)
        {
            if (!porOrigen.TryGetValue(origen, out var map))
            {
                map = new Dictionary<char, SortedSet<int>>();
                porOrigen[origen] = map;
            }
            if (!map.TryGetValue(simbolo, out var set))
            {
                set = new SortedSet<int>();
                map[simbolo] = set;
            }
            set.Add(destino);
        }

        var aceptacionSet = new HashSet<int>(EstadosAceptacion);
        var estadosOrdenados = Estados.Distinct().OrderBy(s => s).ToList();
        var filas = new List<List<string>>(estadosOrdenados.Count);

        foreach (int estado in estadosOrdenados)
        {
            string estadoNombre = estado.ToString();
            if (EstadoInicial == estado)
                estadoNombre = "->" + estadoNombre;
            if (aceptacionSet.Contains(estado))
                estadoNombre = "*" + estadoNombre;

            var fila = new List<string>(columnas.Count) { estadoNombre };
            porOrigen.TryGetValue(estado, out var map);

            foreach (char simbolo in alfabeto)
            {
                if (map != null && map.TryGetValue(simbolo, out var destinos))
                    fila.Add("{" + string.Join(",", destinos) + "}");
                else
                    fila.Add("∅");
            }

            if (map != null && map.TryGetValue('ε', out var destinosEpsilon))
                fila.Add("{" + string.Join(",", destinosEpsilon) + "}");
            else
                fila.Add("—");

            filas.Add(fila);
        }

        return new TablaTransicionDatos(columnas, filas);
    }

    public static AFN CrearAFNBasico(char simbolo)
    {
        var afn = new AFN();
        int q0 = contadorEstados++;
        int q1 = contadorEstados++;
        afn.Estados.Add(q0);
        afn.Estados.Add(q1);
        afn.Alfabeto.Add(simbolo);
        afn.Transiciones.Add((q0, simbolo, q1));
        afn.EstadoInicial = q0;
        afn.EstadosAceptacion.Add(q1);
        return afn;
    }

    public static AFN CerraduraKleene(AFN afn)
    {
        var resultado = new AFN();
        int nuevoInicio = contadorEstados++;
        int nuevoFin = contadorEstados++;
        resultado.Estados.AddRange(afn.Estados);
        resultado.Transiciones.AddRange(afn.Transiciones);
        resultado.Alfabeto.AddRange(afn.Alfabeto);

        resultado.Estados.Add(nuevoInicio);
        resultado.Estados.Add(nuevoFin);
        resultado.Transiciones.Add((nuevoInicio, 'ε', afn.EstadoInicial));
        resultado.Transiciones.Add((nuevoInicio, 'ε', nuevoFin));
        foreach (int estadoAceptacion in afn.EstadosAceptacion)
        {
            resultado.Transiciones.Add((estadoAceptacion, 'ε', nuevoFin));
            resultado.Transiciones.Add((estadoAceptacion, 'ε', afn.EstadoInicial));
        }
        resultado.EstadoInicial = nuevoInicio;
        resultado.EstadosAceptacion.Add(nuevoFin);
        return resultado;
    }

    public static AFN CerraduraPositiva(AFN afn)
    {
        var resultado = new AFN();
        int nuevoInicio = contadorEstados++;
        int nuevoFin = contadorEstados++;
        resultado.Estados.AddRange(afn.Estados);
        resultado.Transiciones.AddRange(afn.Transiciones);
        resultado.Alfabeto.AddRange(afn.Alfabeto);

        resultado.Estados.Add(nuevoInicio);
        resultado.Estados.Add(nuevoFin);
        resultado.Transiciones.Add((nuevoInicio, 'ε', afn.EstadoInicial));
        foreach (int estadoAceptacion in afn.EstadosAceptacion)
        {
            resultado.Transiciones.Add((estadoAceptacion, 'ε', nuevoFin));
            resultado.Transiciones.Add((estadoAceptacion, 'ε', afn.EstadoInicial));
        }
        resultado.EstadoInicial = nuevoInicio;
        resultado.EstadosAceptacion.Add(nuevoFin);
        return resultado;
    }

    public static AFN CeroOUnaInstancia(AFN afn)
    {
        var resultado = new AFN();
        int nuevoInicio = contadorEstados++;
        int nuevoFin = contadorEstados++;
        resultado.Estados.AddRange(afn.Estados);
        resultado.Transiciones.AddRange(afn.Transiciones);
        resultado.Alfabeto.AddRange(afn.Alfabeto);

        resultado.Estados.Add(nuevoInicio);
        resultado.Estados.Add(nuevoFin);
        resultado.Transiciones.Add((nuevoInicio, 'ε', afn.EstadoInicial));
        resultado.Transiciones.Add((nuevoInicio, 'ε', nuevoFin));
        foreach (int estadoAceptacion in afn.EstadosAceptacion)
        {
            resultado.Transiciones.Add((estadoAceptacion, 'ε', nuevoFin));
        }
        resultado.EstadoInicial = nuevoInicio;
        resultado.EstadosAceptacion.Add(nuevoFin);
        return resultado;
    }

    public static AFN Concatenacion(AFN afn1, AFN afn2)
    {
        int estadoDeFusion = afn1.EstadosAceptacion.Single();

        foreach (var transicion in afn2.Transiciones)
        {
            int origen = transicion.origen == afn2.EstadoInicial ? estadoDeFusion : transicion.origen;
            afn1.Transiciones.Add((origen, transicion.simbolo, transicion.destino));
        }

        afn1.Estados.AddRange(afn2.Estados.Where(s => s != afn2.EstadoInicial));
        afn1.EstadosAceptacion = afn2.EstadosAceptacion;
        afn1.Alfabeto.AddRange(afn2.Alfabeto);
        afn1.Alfabeto = afn1.Alfabeto.Distinct().ToList();
        return afn1;
    }

    public static AFN SeleccionDeAlternativas(AFN afn1, AFN afn2)
    {
        var resultado = new AFN();
        int nuevoInicio = contadorEstados++;
        int nuevoFin = contadorEstados++;
        resultado.Estados.AddRange(afn1.Estados);
        resultado.Estados.AddRange(afn2.Estados);
        resultado.Transiciones.AddRange(afn1.Transiciones);
        resultado.Transiciones.AddRange(afn2.Transiciones);
        resultado.Alfabeto.AddRange(afn1.Alfabeto.Union(afn2.Alfabeto));

        resultado.Estados.Add(nuevoInicio);
        resultado.Estados.Add(nuevoFin);
        resultado.Transiciones.Add((nuevoInicio, 'ε', afn1.EstadoInicial));
        resultado.Transiciones.Add((nuevoInicio, 'ε', afn2.EstadoInicial));
        foreach (int estadoAceptacion in afn1.EstadosAceptacion)
            resultado.Transiciones.Add((estadoAceptacion, 'ε', nuevoFin));
        foreach (int estadoAceptacion in afn2.EstadosAceptacion)
            resultado.Transiciones.Add((estadoAceptacion, 'ε', nuevoFin));

        resultado.EstadoInicial = nuevoInicio;
        resultado.EstadosAceptacion.Add(nuevoFin);
        return resultado;
    }
}
