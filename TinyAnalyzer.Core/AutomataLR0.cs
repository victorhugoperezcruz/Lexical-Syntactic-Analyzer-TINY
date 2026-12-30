using System.Text;

namespace TinyAnalyzer.Core;

public class Produccion
{
    public string NoTerminal { get; }
    public List<string> LadoDerecho { get; }

    public Produccion(string noTerminal, params string[] ladoDerecho)
    {
        NoTerminal = noTerminal;
        LadoDerecho = new List<string>(ladoDerecho);
    }

    public override string ToString()
    {
        return $"{NoTerminal} -> {(LadoDerecho.Count > 0 ? string.Join(" ", LadoDerecho) : "ε")}";
    }
}

public static class GramaticaTINY
{
    public static List<Produccion> Producciones { get; }
    public static List<string> NoTerminales { get; }
    public static List<string> Terminales { get; }
    public static HashSet<string> NoTerminalesSet { get; }
    public static HashSet<string> TerminalesSet { get; }
    private static readonly Dictionary<string, List<Produccion>> _produccionesPorNoTerminal;

    public static string SimboloInicialAumentado => "programa'";

    public static Dictionary<string, HashSet<string>> Primeros { get; }
    public static Dictionary<string, HashSet<string>> Siguientes { get; }

    static GramaticaTINY()
    {
        Producciones = new List<Produccion>
        {
            new("programa", "secuencia-sent"),
            new("secuencia-sent", "secuencia-sent", ";", "sentencia"),
            new("secuencia-sent", "sentencia"),
            new("sentencia", "sent-if"),
            new("sentencia", "sent-repeat"),
            new("sentencia", "sent-assign"),
            new("sentencia", "sent-read"),
            new("sentencia", "sent-write"),
            new("sent-if", "if", "exp", "then", "secuencia-sent", "end"),
            new("sent-if", "if", "exp", "then", "secuencia-sent", "else", "secuencia-sent", "end"),
            new("sent-repeat", "repeat", "secuencia-sent", "until", "exp"),
            new("sent-assign", "identificador", ":=", "exp"),
            new("sent-read", "read", "identificador"),
            new("sent-write", "write", "exp"),
            new("exp", "exp-simple", "op-comp", "exp-simple"),
            new("exp", "exp-simple"),
            new("op-comp", "<"),
            new("op-comp", ">"),
            new("op-comp", "="),
            new("exp-simple", "exp-simple", "opsuma", "term"),
            new("exp-simple", "term"),
            new("opsuma", "+"),
            new("opsuma", "-"),
            new("term", "term", "opmult", "factor"),
            new("term", "factor"),
            new("opmult", "*"),
            new("opmult", "/"),
            new("factor", "(", "exp", ")"),
            new("factor", "numero"),
            new("factor", "identificador")
        };

        NoTerminales = Producciones
            .Select(p => p.NoTerminal)
            .Distinct()
            .ToList();
        NoTerminalesSet = new HashSet<string>(NoTerminales, StringComparer.Ordinal);

        var todosLosSimbolos = Producciones.SelectMany(p => p.LadoDerecho).Distinct();
        Terminales = todosLosSimbolos
            .Where(s => !NoTerminalesSet.Contains(s))
            .ToList();
        TerminalesSet = new HashSet<string>(Terminales, StringComparer.Ordinal);

        _produccionesPorNoTerminal = Producciones
            .GroupBy(p => p.NoTerminal)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

        Primeros = new Dictionary<string, HashSet<string>>
        {
            { "programa",        new HashSet<string>{ "if", "repeat", "identificador", "read", "write" } },
            { "secuencia-sent",  new HashSet<string>{ "if", "repeat", "identificador", "read", "write" } },
            { "sentencia",       new HashSet<string>{ "if", "repeat", "identificador", "read", "write" } },
            { "sent-if",         new HashSet<string>{ "if" } },
            { "sent-repeat",     new HashSet<string>{ "repeat" } },
            { "sent-assign",     new HashSet<string>{ "identificador" } },
            { "sent-read",       new HashSet<string>{ "read" } },
            { "sent-write",      new HashSet<string>{ "write" } },
            { "exp",             new HashSet<string>{ "(", "numero", "identificador" } },
            { "op-comp",         new HashSet<string>{ "<", ">", "=" } },
            { "exp-simple",      new HashSet<string>{ "(", "numero", "identificador" } },
            { "opsuma",          new HashSet<string>{ "+", "-" } },
            { "term",            new HashSet<string>{ "(", "numero", "identificador" } },
            { "opmult",          new HashSet<string>{ "*", "/" } },
            { "factor",          new HashSet<string>{ "(", "numero", "identificador" } },

            { "if",              new HashSet<string>{ "if" } },
            { "then",            new HashSet<string>{ "then" } },
            { "else",            new HashSet<string>{ "else" } },
            { "end",             new HashSet<string>{ "end" } },
            { "repeat",          new HashSet<string>{ "repeat" } },
            { "until",           new HashSet<string>{ "until" } },
            { "read",            new HashSet<string>{ "read" } },
            { "write",           new HashSet<string>{ "write" } },
            { "identificador",   new HashSet<string>{ "identificador" } },
            { "numero",          new HashSet<string>{ "numero" } },
            { "+",               new HashSet<string>{ "+" } },
            { "-",               new HashSet<string>{ "-" } },
            { "*",               new HashSet<string>{ "*" } },
            { "/",               new HashSet<string>{ "/" } },
            { "<",               new HashSet<string>{ "<" } },
            { ">",               new HashSet<string>{ ">" } },
            { "=",               new HashSet<string>{ "=" } },
            { "(",               new HashSet<string>{ "(" } },
            { ")",               new HashSet<string>{ ")" } },
            { ";",               new HashSet<string>{ ";" } },
            { ":=",              new HashSet<string>{ ":=" } },
            { "$",               new HashSet<string>{ "$" } }
        };

        Siguientes = new Dictionary<string, HashSet<string>>
        {
            { "programa",        new HashSet<string>{ "$" } },
            { "secuencia-sent",  new HashSet<string>{ ";", "end", "else", "until", "$" } },
            { "sentencia",       new HashSet<string>{ ";", "end", "else", "until", "$" } },
            { "sent-if",         new HashSet<string>{ ";", "end", "else", "until", "$" } },
            { "sent-repeat",     new HashSet<string>{ ";", "end", "else", "until", "$" } },
            { "sent-assign",     new HashSet<string>{ ";", "end", "else", "until", "$" } },
            { "sent-read",       new HashSet<string>{ ";", "end", "else", "until", "$" } },
            { "sent-write",      new HashSet<string>{ ";", "end", "else", "until", "$" } },
            { "exp",             new HashSet<string>{ "then", ")", ";", "end", "else", "until", "$" } },
            { "op-comp",         new HashSet<string>{ "(", "numero", "identificador" } },
            { "exp-simple",      new HashSet<string>{ "<", ">", "=", "+", "-", "then", ")", ";", "end", "else", "until", "$" } },
            { "opsuma",          new HashSet<string>{ "(", "numero", "identificador" } },
            { "term",            new HashSet<string>{ "<", ">", "=", "+", "-", "*", "/", "then", ")", ";", "end", "else", "until", "$" } },
            { "opmult",          new HashSet<string>{ "(", "numero", "identificador" } },
            { "factor",          new HashSet<string>{ "<", ">", "=", "+", "-", "*", "/", "then", ")", ";", "end", "else", "until", "$" } },

            { "if",              new HashSet<string>() },
            { "then",            new HashSet<string>() },
            { "else",            new HashSet<string>() },
            { "end",             new HashSet<string>() },
            { "repeat",          new HashSet<string>() },
            { "until",           new HashSet<string>() },
            { "read",            new HashSet<string>() },
            { "write",           new HashSet<string>() },
            { "identificador",   new HashSet<string>() },
            { "numero",          new HashSet<string>() },
            { "+",               new HashSet<string>() },
            { "-",               new HashSet<string>() },
            { "*",               new HashSet<string>() },
            { "/",               new HashSet<string>() },
            { "<",               new HashSet<string>() },
            { ">",               new HashSet<string>() },
            { "=",               new HashSet<string>() },
            { "(",               new HashSet<string>() },
            { ")",               new HashSet<string>() },
            { ";",               new HashSet<string>() },
            { ":=",              new HashSet<string>() },
            { "$",               new HashSet<string>() }
        };
    }

    public static List<Produccion> ObtenerProducciones(string noTerminal)
    {
        return _produccionesPorNoTerminal.TryGetValue(noTerminal, out var list) ? list : new List<Produccion>();
    }
}

public class ItemLR0
{
    public Produccion Produccion { get; }
    public int PosicionPunto { get; }

    public ItemLR0(Produccion produccion, int posicionPunto)
    {
        Produccion = produccion;
        PosicionPunto = posicionPunto;
    }

    public bool EsReduccion => PosicionPunto == Produccion.LadoDerecho.Count;
    public string? SimboloDespuesDelPunto => EsReduccion ? null : Produccion.LadoDerecho[PosicionPunto];
    public ItemLR0 MoverPunto() => new(Produccion, PosicionPunto + 1);

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.Append($"{Produccion.NoTerminal} -> ");
        for (int i = 0; i < Produccion.LadoDerecho.Count; i++)
        {
            if (i == PosicionPunto) sb.Append("• ");
            sb.Append(Produccion.LadoDerecho[i] + " ");
        }
        if (EsReduccion) sb.Append("•");
        return sb.ToString().Trim();
    }

    public override bool Equals(object? obj)
    {
        return obj is ItemLR0 item &&
               item.Produccion == Produccion &&
               item.PosicionPunto == PosicionPunto;
    }

    public override int GetHashCode()
    {
        int hash = 17;
        hash = hash * 23 + Produccion.GetHashCode();
        hash = hash * 23 + PosicionPunto.GetHashCode();
        return hash;
    }
}

public class EstadoLR0
{
    public int Id { get; set; }
    public HashSet<ItemLR0> Items { get; }
    private readonly int _hashCode;

    public EstadoLR0(HashSet<ItemLR0> items)
    {
        Items = items;
        int hash = 19;
        foreach (var item in items)
            hash ^= item.GetHashCode() * 31;
        _hashCode = hash;
    }

    public override bool Equals(object? obj)
    {
        return obj is EstadoLR0 estado &&
               _hashCode == estado._hashCode &&
               Items.Count == estado.Items.Count &&
               Items.SetEquals(estado.Items);
    }

    public override int GetHashCode() => _hashCode;

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"--- I{Id} ---");
        foreach (var item in Items)
            sb.AppendLine(item.ToString());
        return sb.ToString();
    }
}

public class AutomataLR0
{
    private static readonly Lazy<AutomataLR0> _instanciaCompartida = new(() =>
    {
        var a = new AutomataLR0();
        a.ConstruirColeccionCanonica();
        return a;
    });

    public static AutomataLR0 InstanciaCompartida => _instanciaCompartida.Value;

    public List<EstadoLR0> Estados { get; } = new();
    public Dictionary<int, Dictionary<string, int>> TablaTransiciones { get; } = new();
    public List<string> SimbolosGramaticales { get; }
    public Dictionary<int, Dictionary<string, string>> TablaAnalisis { get; } = new();

    private Produccion? _produccionInicial;

    public AutomataLR0()
    {
        SimbolosGramaticales = GramaticaTINY.Terminales
            .Concat(GramaticaTINY.NoTerminales)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private HashSet<ItemLR0> Cerradura(HashSet<ItemLR0> items)
    {
        var cerradura = new HashSet<ItemLR0>(items);
        var pila = new Stack<ItemLR0>(items);

        while (pila.Count > 0)
        {
            var item = pila.Pop();
            var simbolo = item.SimboloDespuesDelPunto;

            if (simbolo != null && GramaticaTINY.NoTerminalesSet.Contains(simbolo))
            {
                foreach (var produccion in GramaticaTINY.ObtenerProducciones(simbolo))
                {
                    var nuevoItem = new ItemLR0(produccion, 0);
                    if (cerradura.Add(nuevoItem))
                        pila.Push(nuevoItem);
                }
            }
        }
        return cerradura;
    }

    private HashSet<ItemLR0> IrA(EstadoLR0 estado, string simbolo)
    {
        var itemBase = new HashSet<ItemLR0>();
        foreach (var item in estado.Items)
        {
            if (item.SimboloDespuesDelPunto == simbolo)
                itemBase.Add(item.MoverPunto());
        }
        return Cerradura(itemBase);
    }

    public void ConstruirColeccionCanonica()
    {
        Estados.Clear();
        TablaTransiciones.Clear();
        TablaAnalisis.Clear();

        _produccionInicial = new Produccion("programa'", "programa");
        var itemInicial = new ItemLR0(_produccionInicial, 0);

        var i0Items = Cerradura(new HashSet<ItemLR0> { itemInicial });
        var i0 = new EstadoLR0(i0Items) { Id = 0 };

        Estados.Add(i0);
        var estadoMap = new Dictionary<EstadoLR0, int> { [i0] = 0 };
        var cola = new Queue<EstadoLR0>();
        cola.Enqueue(i0);

        while (cola.Count > 0)
        {
            var estado = cola.Dequeue();
            TablaTransiciones[estado.Id] = new Dictionary<string, int>();

            var simbolos = estado.Items
                .Select(item => item.SimboloDespuesDelPunto)
                .Where(s => s != null)
                .Cast<string>()
                .Distinct();

            foreach (var simbolo in simbolos)
            {
                var jItems = IrA(estado, simbolo);
                if (jItems.Count == 0) continue;

                var jEstado = new EstadoLR0(jItems);
                if (!estadoMap.TryGetValue(jEstado, out int destinoId))
                {
                    destinoId = Estados.Count;
                    jEstado.Id = destinoId;
                    Estados.Add(jEstado);
                    estadoMap[jEstado] = destinoId;
                    cola.Enqueue(jEstado);
                }
                TablaTransiciones[estado.Id][simbolo] = destinoId;
            }
        }

        ConstruirTablaAnalisis();
    }

    private void ConstruirTablaAnalisis()
    {
        var indiceProducciones = new Dictionary<Produccion, int>();
        for (int i = 0; i < GramaticaTINY.Producciones.Count; i++)
            indiceProducciones[GramaticaTINY.Producciones[i]] = i + 1;

        foreach (var estado in Estados)
        {
            if (!TablaAnalisis.ContainsKey(estado.Id))
                TablaAnalisis[estado.Id] = new Dictionary<string, string>();

            var fila = TablaAnalisis[estado.Id];

            if (TablaTransiciones.TryGetValue(estado.Id, out var transiciones))
            {
                foreach (var transicion in transiciones)
                {
                    string simbolo = transicion.Key;
                    int destino = transicion.Value;

                    if (GramaticaTINY.TerminalesSet.Contains(simbolo))
                        fila[simbolo] = "d" + destino;
                    else if (GramaticaTINY.NoTerminalesSet.Contains(simbolo))
                        fila[simbolo] = destino.ToString();
                }
            }

            foreach (var item in estado.Items)
            {
                if (!item.EsReduccion) continue;

                if (item.Produccion.NoTerminal == GramaticaTINY.SimboloInicialAumentado)
                {
                    fila["$"] = "acc";
                    continue;
                }

                int indice = indiceProducciones[item.Produccion];
                foreach (var a in GramaticaTINY.Siguientes[item.Produccion.NoTerminal])
                {
                    if (!fila.ContainsKey(a))
                        fila[a] = "r" + indice;
                    else
                        throw new InvalidOperationException($"Conflicto en estado {estado.Id} con símbolo {a}");
                }
            }
        }
    }

    private static int ObtenerIndiceProduccion(Produccion p)
    {
        return GramaticaTINY.Producciones.FindIndex(prod =>
            prod.NoTerminal == p.NoTerminal &&
            prod.LadoDerecho.SequenceEqual(p.LadoDerecho)
        ) + 1;
    }

    public TablaTransicionDatos ConstruirTablaTransiciones()
    {
        var simbolos = SimbolosGramaticales.OrderBy(s => s).ToList();
        var columnas = new List<string> { "Edo" };
        columnas.AddRange(simbolos);

        var filas = new List<List<string>>();
        foreach (var estado in Estados)
        {
            var fila = new List<string> { $"I{estado.Id}" };
            TablaTransiciones.TryGetValue(estado.Id, out var trans);
            foreach (var simbolo in simbolos)
            {
                if (trans != null && trans.TryGetValue(simbolo, out int destino))
                    fila.Add($"I{destino}");
                else
                    fila.Add(string.Empty);
            }
            filas.Add(fila);
        }

        return new TablaTransicionDatos(columnas, filas);
    }

    public TablaTransicionDatos ConstruirTablaAnalisisDatos(out int cantidadTerminales)
    {
        var terminales = GramaticaTINY.Terminales.OrderBy(t => t).ToList();
        terminales.Add("$");
        cantidadTerminales = terminales.Count;

        var noTerminales = GramaticaTINY.NoTerminales
            .Where(nt => nt != GramaticaTINY.SimboloInicialAumentado)
            .OrderBy(nt => nt)
            .ToList();

        var columnas = new List<string> { "Edo" };
        columnas.AddRange(terminales);
        columnas.AddRange(noTerminales);

        var filas = new List<List<string>>();
        foreach (var estado in Estados)
        {
            var fila = new List<string> { estado.Id.ToString() };
            TablaAnalisis.TryGetValue(estado.Id, out var acciones);

            foreach (var t in terminales)
                fila.Add(acciones != null && acciones.TryGetValue(t, out var val) ? val : string.Empty);

            foreach (var nt in noTerminales)
                fila.Add(acciones != null && acciones.TryGetValue(nt, out var val) ? val : string.Empty);

            filas.Add(fila);
        }

        return new TablaTransicionDatos(columnas, filas);
    }

    public string ExportarEstadosTexto()
    {
        var sb = new StringBuilder();
        foreach (var estado in Estados)
        {
            sb.Append(estado.ToString());
            sb.AppendLine("-----------------------------");
        }
        return sb.ToString();
    }
}
