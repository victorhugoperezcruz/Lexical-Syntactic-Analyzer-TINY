using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Proyecto_Fundamentos_de_Compiladores
{
    public class TransicionAFD // Se define una clase para representar las transiciones en un AFD
    {
        public List<int> EstadoOrigen { get; set; } = new List<int>(); // Estado de origen de la transición
        public Dictionary<char, List<int>> Movimientos { get; set; } = new Dictionary<char, List<int>>(); // Diccionario que mapea símbolos a estados de destino
    }

    public class AFD // Se define una clase para representar un AFD
    {
        public List<List<int>> Estados { get; set; } = new List<List<int>>(); // Lista de estados del autómata
        public List<char> Alfabeto { get; set; } = new List<char>(); // Lista de símbolos del alfabeto del autómata
        public List<int> EstadoInicial { get; set; } = new List<int>(); // Estado inicial del autómata
        public List<List<int>> EstadosAceptacion { get; set; } = new List<List<int>>(); // Lista de estados de aceptación del autómata
        public List<TransicionAFD> Transiciones { get; set; } = new List<TransicionAFD>(); // Lista de transiciones del autómata

        public bool EvaluarCadena(string cadena)
        {
            List<int> estadoActual = this.EstadoInicial; // Comienza en el estado inicial
            foreach (char simbolo in cadena) //Recorre cada símbolo en la cadena de entrada
            {
                if (!this.Alfabeto.Contains(simbolo)) //Verifica sobre si el símbolo pertenece al alfabeto del AFD
                {
                    return false;
                }
                var transicion = this.Transiciones.FirstOrDefault(t => t.EstadoOrigen.SequenceEqual(estadoActual)); // Busca la transición correspondiente al estado actual
                // Si no hay transición definida para el símbolo actual, la cadena no es aceptada
                if (transicion == null || !transicion.Movimientos.ContainsKey(simbolo))
                {
                    return false;
                }
                estadoActual = transicion.Movimientos[simbolo]; // Actualiza el estado actual al estado de destino de la transición
            }
            return this.EstadosAceptacion.Any(e => e.SequenceEqual(estadoActual)); // Verifica si el estado actual es un estado de aceptación

        }

    }
    internal class AFN
    {
        public List<int> Estados = new List<int>();// Lista de estados del autómata
        public List<char> Alfabeto = new List<char>(); // Lista de símbolos del alfabeto del autómata
        public List<(int origen, char simbolo, int destino)> Transiciones = new List<(int, char, int)>(); // Lista de transiciones del autómata
        public int EstadoInicial;
        public List<int> EstadosAceptacion = new List<int>();// Lista de estados de aceptación del autómata
        private static int contadorEstados = 0; // Contador estático para asignar identificadores únicos a los estados
        public string Posfix; // Expresión regular en notación posfija asociada al AFN

        public static void ReiniciarContador()
        {
            contadorEstados = 0;
        }
        // Construye un AFN a partir de una expresión regular en notación posfija
        public static AFN ConstruirAFNdesdePosfix(string posfix)
        {   // Declaramos una pila para almacenar los AFN parciales
            Stack<AFN> pila = new Stack<AFN>();
            foreach (char c in posfix) // Recorremos cada símbolo en la expresión posfija
            {
                if (char.IsLetterOrDigit(c)) // Si el símbolo es un operando (carácter)
                                             // se crea un AFN básico y se agrega a la pila
                {
                    pila.Push(CrearAFNBasico(c));
                }
                else // Si el símbolo es un operador, se aplican las operaciones
                     // correspondientes al Algoritmo de Thompson
                {
                    if (c == '*') // Operador de cerradura de Kleene
                    {
                        var afn = pila.Pop();
                        pila.Push(CerraduraKleene(afn));
                    }
                    else if (c == '+') // Operador de cerradura positiva
                    {
                        var afn = pila.Pop();
                        pila.Push(CerraduraPositiva(afn));
                    }
                    else if (c == '?') // Operador de cero o una instancia
                    {
                        var afn = pila.Pop();
                        pila.Push(CeroOUnaInstancia(afn));
                    }
                    else if (c == '&') // Operador de concatenación
                    {
                        var afn2 = pila.Pop();
                        var afn1 = pila.Pop();
                        pila.Push(Concatenacion(afn1, afn2));
                    }
                    else if (c == '|') // Operador de selección de alternativas
                    {
                        var afn2 = pila.Pop();
                        var afn1 = pila.Pop();
                        pila.Push(SeleccionDeAlternativas(afn1, afn2));
                    }
                }
            }
            return pila.Pop();
        }

        // Convierte este AFN (con transiciones ε) en un AFD mediante el algoritmo
        // de subconjuntos: calcula cerraduras ε, mueve por símbolos y genera estados del AFD.
        public AFD ConvertirAAFD()
        {
            var afd = new AFD();
            afd.Alfabeto = this.Alfabeto.Where(s => s != 'ε').Distinct().ToList();
            var estadosSinMarcar = new Queue<List<int>>();

            var estadoInicialAFD = CerraduraEpsilon(new List<int> { this.EstadoInicial });
            afd.EstadoInicial = estadoInicialAFD;
            afd.Estados.Add(estadoInicialAFD);
            estadosSinMarcar.Enqueue(estadoInicialAFD);

            while (estadosSinMarcar.Any())
            {
                var T = estadosSinMarcar.Dequeue();
                var nuevaFilaTransicion = new TransicionAFD { EstadoOrigen = T };

                foreach (var simbolo in afd.Alfabeto)
                {
                    var U = CerraduraEpsilon(Mover(T, simbolo));
                    if (U.Any())
                    {
                        // Búsqueda manual para ver si el estado U ya existe.
                        List<int> estadoExistente = afd.Estados.FirstOrDefault(e => e.SequenceEqual(U));
                        if (estadoExistente == null)
                        {
                            afd.Estados.Add(U);
                            estadosSinMarcar.Enqueue(U);
                            estadoExistente = U;
                        }
                        nuevaFilaTransicion.Movimientos[simbolo] = estadoExistente;
                    }
                }
                afd.Transiciones.Add(nuevaFilaTransicion);
            }

            foreach (var estado in afd.Estados)
            {
                if (estado.Intersect(this.EstadosAceptacion).Any())
                {
                    afd.EstadosAceptacion.Add(estado);
                }
            }
            return afd;
        }

        // Calcula la cerradura-ε de un conjunto de estados:
        // devuelve todos los estados alcanzables desde 'estados' usando únicamente transiciones ε.
        private List<int> CerraduraEpsilon(List<int> estados)
        {
            var resultado = new List<int>(estados);
            var pila = new Stack<int>(estados);
            while (pila.Any())
            {
                var t = pila.Pop();
                foreach (var transicion in Transiciones.Where(tr => tr.origen == t && tr.simbolo == 'ε'))
                {
                    if (!resultado.Contains(transicion.destino))
                    {
                        resultado.Add(transicion.destino);
                        pila.Push(transicion.destino);
                    }
                }
            }
            resultado.Sort();
            return resultado;
        }

        // Realiza la operación "mover" para un conjunto de estados y un símbolo:
        // devuelve la lista de destinos alcanzables desde cualquiera de los estados usando 'simbolo'.
        private List<int> Mover(List<int> estados, char simbolo)
        {
            var resultado = new List<int>();
            foreach (var estado in estados)
            {
                foreach (var transicion in Transiciones.Where(tr => tr.origen == estado && tr.simbolo == simbolo))
                {
                    if (!resultado.Contains(transicion.destino))
                    {
                        resultado.Add(transicion.destino);
                    }
                }
            }
            resultado.Sort();
            return resultado;
        }


        public static AFN CrearAFNBasico(char simbolo) // Crea un AFN básico para un solo símbolo
        {
            AFN afn = new AFN();
            int q0 = contadorEstados++; // Estado inicial
            int q1 = contadorEstados++; // Estado de aceptación
            afn.Estados.Add(q0); //Agrega q0 que es el estado inicial, al afn   
            afn.Estados.Add(q1); //Agrega q1 que es el estado de aceptación, al afn
            if (!afn.Alfabeto.Contains(simbolo)) // Agrega el símbolo al alfabeto si no está ya presente
            {
                afn.Alfabeto.Add(simbolo);
            }
            afn.Transiciones.Add((q0, simbolo, q1)); // Agrega la transición del estado inicial al
                                                     // estado de aceptación con el símbolo dado
            afn.EstadoInicial = q0; // Establece el estado inicial
            afn.EstadosAceptacion.Add(q1);// Agrega el estado de aceptación
            return afn;
        }

        public static AFN CerraduraKleene(AFN afn)
        {
            AFN resultado = new AFN(); // Crea un nuevo AFN para el resultado
            int nuevoInicio = contadorEstados++; // Nuevo estado inicial
            int nuevoFin = contadorEstados++; // Nuevo estado de aceptación
            resultado.Estados.AddRange(afn.Estados); 
            resultado.Transiciones.AddRange(afn.Transiciones);
            resultado.Alfabeto.AddRange(afn.Alfabeto);      // Copia los estados, transiciones y alfabeto del AFN original y
                                                            // los agrega al nuevo AFN

            resultado.Estados.Add(nuevoInicio);
            resultado.Estados.Add(nuevoFin);
            resultado.Transiciones.Add((nuevoInicio, 'ε', afn.EstadoInicial));
            resultado.Transiciones.Add((nuevoInicio, 'ε', nuevoFin));
            foreach (int estadoAceptacion in afn.EstadosAceptacion) // Para cada estado de aceptación en el AFN original
            {
                resultado.Transiciones.Add((estadoAceptacion, 'ε', nuevoFin)); // Agrega una transición ε al nuevo estado de aceptación
                resultado.Transiciones.Add((estadoAceptacion, 'ε', afn.EstadoInicial));// Agrega una transición ε de vuelta al estado inicial del AFN original
            }
            resultado.EstadoInicial = nuevoInicio; // Establece el nuevo estado inicial
            resultado.EstadosAceptacion.Clear();   // Limpia los estados de aceptación actuales
            resultado.EstadosAceptacion.Add(nuevoFin); // Agrega el nuevo estado de aceptación
            return resultado;
        }

        public static AFN CerraduraPositiva(AFN afn) // Similar a la cerradura de Kleene, pero sin la
                                                     // transición ε directa al estado de aceptación
        {
            AFN resultado = new AFN();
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
            resultado.EstadosAceptacion.Clear();
            resultado.EstadosAceptacion.Add(nuevoFin);
            return resultado;
        }

        public static AFN CeroOUnaInstancia(AFN afn) // Similar a la cerradura positiva, pero con una transición ε
                                                     // directa del nuevo estado inicial al nuevo estado de aceptación
        {
            AFN resultado = new AFN();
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
            resultado.EstadosAceptacion.Clear();
            resultado.EstadosAceptacion.Add(nuevoFin);
            return resultado;
        }

        public static AFN Concatenacion(AFN afn1, AFN afn2) // Concatena dos AFN conectando el estado de aceptación
                                                            // del primer AFN con el estado inicial del segundo AFN
        {
            int estadoDeFusion = afn1.EstadosAceptacion.Single(); // Asume que hay un solo estado de aceptación en afn1

            foreach (var transicion in afn2.Transiciones) // Recorre las transiciones del segundo AFN
            {
                int origen = (transicion.origen == afn2.EstadoInicial) ? estadoDeFusion : transicion.origen; // Si la transición
                                                                                                             // proviene del estado inicial de afn2,
                                                                                                             // cambia el origen al estado de fusión
                afn1.Transiciones.Add((origen, transicion.simbolo, transicion.destino)); // Agrega la transición al primer AFN
            }

            afn1.Estados.AddRange(afn2.Estados.Where(s => s != afn2.EstadoInicial));// Agrega los estados de afn2 al primer AFN, excluyendo el estado inicial de afn2

            afn1.EstadosAceptacion = afn2.EstadosAceptacion;// Actualiza los estados de aceptación al de afn2

            afn1.Alfabeto.AddRange(afn2.Alfabeto); // Agrega los símbolos del alfabeto de afn2 al primer AFN
            afn1.Alfabeto = afn1.Alfabeto.Distinct().ToList(); // Elimina duplicados en el alfabeto

            return afn1; 
        }

        public static AFN SeleccionDeAlternativas(AFN afn1, AFN afn2) // Crea un nuevo AFN que representa la selección
                                                                      // entre dos AFN que es 
        {
            AFN resultado = new AFN();
            int nuevoInicio = contadorEstados++;
            int nuevoFin = contadorEstados++;
            resultado.Estados.AddRange(afn1.Estados); // Agrega los estados de ambos AFN al nuevo AFN
            resultado.Estados.AddRange(afn2.Estados); 
            resultado.Transiciones.AddRange(afn1.Transiciones);// Agrega las transiciones de ambos AFN al nuevo AFN
            resultado.Transiciones.AddRange(afn2.Transiciones);
            resultado.Alfabeto.AddRange(afn1.Alfabeto.Union(afn2.Alfabeto)); // Combina los alfabetos de ambos AFN y elimina duplicados
            resultado.Estados.Add(nuevoInicio); // Agrega el nuevo estado inicial y el nuevo estado de aceptación
            resultado.Estados.Add(nuevoFin); 
            resultado.Transiciones.Add((nuevoInicio, 'ε', afn1.EstadoInicial)); // Agrega transiciones ε desde el nuevo estado inicial
                                                                                // a los estados iniciales de ambos AFN
            resultado.Transiciones.Add((nuevoInicio, 'ε', afn2.EstadoInicial)); 
            foreach (int estadoAceptacion in afn1.EstadosAceptacion) // Para cada estado de aceptación en el primer AFN
            {
                resultado.Transiciones.Add((estadoAceptacion, 'ε', nuevoFin)); // Agrega una transición ε al nuevo estado de aceptación
            }
            foreach (int estadoAceptacion in afn2.EstadosAceptacion) // Para cada estado de aceptación en el segundo AFN
            {
                resultado.Transiciones.Add((estadoAceptacion, 'ε', nuevoFin)); // Agrega una transición ε al nuevo estado de aceptación
            }
            resultado.EstadoInicial = nuevoInicio; // Establece el nuevo estado inicial
            resultado.EstadosAceptacion.Add(nuevoFin); // Agrega el nuevo estado de aceptación
            return resultado;
        }


    }
}