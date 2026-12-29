using System;
using System.Collections.Generic;
using System.Linq;
using System.Resources;
using System.Text;
using System.Threading.Tasks;

namespace Proyecto_Fundamentos_de_Compiladores
{
    public class Produccion
    {
        public String NoTerminal { get; }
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
        public static List<Produccion> Producciones { get; private set; }
        public static List<string> NoTerminales { get; private set; }
        public static List<string> Terminales { get; private set; }

        // Símbolo inicial aumentado S' = D'
        public static string SimboloInicialAumentado = "programa'";

        public static Dictionary<string, HashSet<string>> Primeros { get; private set; }
        public static Dictionary<string, HashSet<string>> Siguientes { get; private set; }

        static GramaticaTINY()
        {
            // Gramática:
            // S -> a B
            // B -> b D
            // B -> b
            // D -> d
            Producciones = new List<Produccion>
             {
                new Produccion("programa", "secuencia-sent"), // 1
                new Produccion("secuencia-sent", "secuencia-sent", ";", "sentencia"), // 2
                new Produccion("secuencia-sent", "sentencia"), // 3
                new Produccion("sentencia", "sent-if"), // 4
                new Produccion("sentencia", "sent-repeat"), // 5
                new Produccion("sentencia", "sent-assign"), // 6
                new Produccion("sentencia", "sent-read"), // 7
                new Produccion("sentencia", "sent-write"), // 8
                new Produccion("sent-if", "if", "exp", "then", "secuencia-sent", "end"), // 9
                new Produccion("sent-if", "if", "exp", "then", "secuencia-sent", "else", "secuencia-sent", "end"), // 10
                new Produccion("sent-repeat", "repeat", "secuencia-sent", "until", "exp"), // 11
                new Produccion("sent-assign", "identificador", ":=", "exp"), // 12
                new Produccion("sent-read", "read", "identificador"), // 13
                new Produccion("sent-write", "write", "exp"), // 14
                new Produccion("exp", "exp-simple", "op-comp", "exp-simple"), // 15
                new Produccion("exp", "exp-simple"), // 16
                new Produccion("op-comp", "<"), // 17
                new Produccion("op-comp", ">"),
                new Produccion("op-comp", "="), // 18 
                new Produccion("exp-simple", "exp-simple", "opsuma", "term"), // 19
                new Produccion("exp-simple", "term"), // 20
                new Produccion("opsuma", "+"), // 21
                new Produccion("opsuma", "-"), // 22
                new Produccion("term", "term", "opmult", "factor"), // 23
                new Produccion("term", "factor"), // 24
                new Produccion("opmult", "*"), // 25
                new Produccion("opmult", "/"), // 26
                new Produccion("factor", "(", "exp", ")"), // 27
                new Produccion("factor", "numero"), // 28
                new Produccion("factor", "identificador") // 2
             };

            // No terminales
            NoTerminales = Producciones
                .Select(p => p.NoTerminal)
                .Distinct()
                .ToList();

            // Terminales (todos los símbolos del lado derecho que NO son no terminal)
            var todosLosSimbolos = Producciones.SelectMany(p => p.LadoDerecho).Distinct();
            Terminales = todosLosSimbolos
                .Where(s => !NoTerminales.Contains(s))
                .ToList();
            // Para esta gramática debería quedar: { "a", "b", "e" }

            // ---------- PRIMEROS ----------
            // FIRST(D) = { b }
            // FIRST(E) = { e, ε }  -> ε no es terminal de entrada, pero lo ponemos en PRIMEROS para referencia teórica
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

                // ---------------- TERMINALES ----------------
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
                { "$",               new HashSet<string>{ "$" } },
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

                // ---------------- TERMINALES (FOLLOW = ∅) ----------------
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
                { "$",               new HashSet<string>() },
            };
        }

        public static List<Produccion> ObtenerProducciones(string noTerminal)
        {
            return Producciones.Where(p => p.NoTerminal == noTerminal).ToList();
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
        public string SimboloDespuesDelPunto => EsReduccion ? null : Produccion.LadoDerecho[PosicionPunto];
        public ItemLR0 MoverPunto() => new ItemLR0(Produccion, PosicionPunto + 1);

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

        public override bool Equals(object obj)
        {
            return obj is ItemLR0 item &&
                   item.Produccion == Produccion &&
                   item.PosicionPunto == PosicionPunto;
        }
        public override int GetHashCode()
        {
            int hash = 17; // Usar números primos
            hash = hash * 23 + Produccion.GetHashCode();
            hash = hash * 23 + PosicionPunto.GetHashCode();
            return hash;
        }
    }

    public class EstadoLR0
    {
        public int Id { get; set; }
        public HashSet<ItemLR0> Items { get; }
        public EstadoLR0(HashSet<ItemLR0> items)
        {
            Items = items;
        }
        public override bool Equals(object obj)
        {
            return obj is EstadoLR0 estado &&
                   Items.SetEquals(estado.Items);
        }
        public override int GetHashCode()
        {
            int hash = 19;
            foreach (var item in Items.OrderBy(i => i.GetHashCode()))
            {
                hash = hash * 31 + item.GetHashCode();
            }
            return hash;
        }
        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"--- I{Id} ---");
            foreach (var item in Items)
            {
                sb.AppendLine(item.ToString());
            }
            return sb.ToString();
        }

    }


    public class AutomataLR0
    {  
        public List<EstadoLR0> Estados { get;}
        public Dictionary<int, Dictionary<string, int>> TablaTransiciones { get; }
        public List <string> SimbolosGramaticales { get; }
        private Produccion _produccionInicial;
        public Dictionary<int, Dictionary<string, string>> TablaAnalisis { get; private set; } // Para tabla de análisis LR(0)

        public AutomataLR0()
        {
            Estados = new List<EstadoLR0>();
            TablaTransiciones = new Dictionary<int, Dictionary<string, int>>();
            SimbolosGramaticales = GramaticaTINY.Terminales.Concat(GramaticaTINY.NoTerminales).Distinct(StringComparer.Ordinal).ToList();
            TablaAnalisis = new Dictionary<int, Dictionary<string, string>>();  // Inicializar la tabla de análisis LR(0)
        }

        //Logica de cerradura 
        private HashSet<ItemLR0> Cerradura (HashSet<ItemLR0> items)
        {
            var cerradura = new HashSet<ItemLR0>(items);
            var pila = new Stack<ItemLR0>(items);

            while(pila.Count > 0)
            {
                var item = pila.Pop();
                var simbolo = item.SimboloDespuesDelPunto;

                if (simbolo != null && GramaticaTINY.NoTerminales.Contains(simbolo))
                {
                    foreach (var produccion in GramaticaTINY.ObtenerProducciones(simbolo))
                    {
                        var nuevoItem = new ItemLR0(produccion, 0);
                        if (cerradura.Add(nuevoItem))
                        {
                            pila.Push(nuevoItem);
                        }
                    }
                }
            }
            return cerradura;
        }


        //Algoritmo ir_a
        private HashSet<ItemLR0> IrA(EstadoLR0 estado, string simbolo)
        {
            var itemBase = new HashSet<ItemLR0>();
            foreach (var item in estado.Items)
            {
                if (item.SimboloDespuesDelPunto == simbolo)
                {
                    itemBase.Add(item.MoverPunto());
                }
            }
            return Cerradura(itemBase);
        }

        //logica de construccion del automata LR0
        public void ConstruirColeccionCanonica()
        {
            //Gramatica aumentada
            _produccionInicial = new Produccion("programa'", "programa");
            var itemInicial = new ItemLR0(_produccionInicial, 0);
            
            //Crear estado inicial I0 = Cerradura(programa' -> • programa)
            var I0_items = Cerradura(new HashSet<ItemLR0> { itemInicial });
            var I0 = new EstadoLR0(I0_items) { Id = 0 };

            Estados.Add(I0);
            var cola = new Queue<EstadoLR0>();
            cola.Enqueue(I0);

            //bucle principal para construir los estados y transiciones
            while (cola.Count > 0)
            {
                var I = cola.Dequeue();
                TablaTransiciones[I.Id] = new Dictionary<string, int>();

                // Obtener todos los símbolos que siguen a un punto en este estado
                var simbolos = I.Items.Select(item => item.SimboloDespuesDelPunto).Where(s => s != null).Distinct();

                foreach (var X in simbolos)
                {
                    // 4. Calcular IrA(I, X)
                    var J_items = IrA(I, X);
                    if (J_items.Count == 0) continue;

                    var J_estado = new EstadoLR0(J_items);

                    // 5. Verificar si el estado J ya existe
                    var estadoExistente = Estados.FirstOrDefault(e => e.Equals(J_estado));
                    if (estadoExistente == null)
                    {
                        // 6. Si es nuevo, añadirlo
                        J_estado.Id = Estados.Count;
                        Estados.Add(J_estado);
                        cola.Enqueue(J_estado);
                        TablaTransiciones[I.Id][X] = J_estado.Id;
                    }
                    else
                    {
                        // 7. Si ya existe, solo crear la transición
                        TablaTransiciones[I.Id][X] = estadoExistente.Id;
                    }
                }
            }
            ConstruirTablaAnalisis(); // Construir la tabla de análisis LR(0) después de construir el autómata
        }

        private void ConstruirTablaAnalisis()
        {
            foreach (var estado in Estados) // Iterar sobre cada estado del autómata
            {
                // Asegurar fila
                if (!TablaAnalisis.ContainsKey(estado.Id)) // Si no existe la fila para este estado, crearla
                    TablaAnalisis[estado.Id] = new Dictionary<string, string>(); // Inicializar fila vacía

                var fila = TablaAnalisis[estado.Id]; // Referencia a la fila actual

                // 1. ACCIONES DE DESPLAZAR Y GOTO (REGLA 2a y 3)
                if (TablaTransiciones.ContainsKey(estado.Id)) 
                {
                    foreach (var transicion in TablaTransiciones[estado.Id]) // Iterar sobre las transiciones desde este estado
                    {
                        string simbolo = transicion.Key; // Símbolo de la transición
                        int destino = transicion.Value; // Estado destino de la transición

                        if (GramaticaTINY.Terminales.Contains(simbolo)) // Acción de desplazamiento (shift)
                        {
                            fila[simbolo] = "d" + destino; // shift
                        }
                        else if (GramaticaTINY.NoTerminales.Contains(simbolo)) // Acción de goto
                        {
                            fila[simbolo] = destino.ToString(); // goto
                        }
                    }
                }

                // 2. CASOS DE REDUCCIÓN Y ACEPTACIÓN (REGLA 2b, 2c)
                foreach (var item in estado.Items) // Iterar sobre los items en el estado
                {
                    if (!item.EsReduccion) continue; // Solo considerar items de reducción

                    // CASO DE ACEPTACIÓN S' → S •
                    if (item.Produccion.NoTerminal == GramaticaTINY.SimboloInicialAumentado) // Si es la producción inicial aumentada
                    {
                        fila["$"] = "acc"; // Aceptar
                        continue;
                    }

                    // CASO DE REDUCCIÓN A → α • (REGLA 2b)
                    int indice = ObtenerIndiceProduccion(item.Produccion);

                    foreach (var a in GramaticaTINY.Siguientes[item.Produccion.NoTerminal])
                    {
                        if (!fila.ContainsKey(a))
                            fila[a] = "r" + indice;
                        else
                            throw new Exception($"Conflicto en estado {estado.Id} con símbolo {a}");
                    }
                }
            }
        }


        private int ObtenerIndiceProduccion(Produccion p) // Obtener el índice de una producción en la gramática
        {
            return GramaticaTINY.Producciones.FindIndex(prod =>     // Buscar la producción que coincide
                prod.NoTerminal == p.NoTerminal && // Comparar el lado izquierdo 
                prod.LadoDerecho.SequenceEqual(p.LadoDerecho) // Comparar el lado derecho
            ) + 1; // +1 para que el índice sea 1-based
        }
    }
}
