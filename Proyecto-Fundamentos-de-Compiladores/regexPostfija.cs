using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Proyecto_Fundamentos_de_Compiladores
{
    public partial class regexPostfija : Form
    {
        private AFN afnResultante;
        public regexPostfija()
        {
            InitializeComponent();
        }

        // Botón de conversión
        public void buttonConvertir_Click_1(object sender, EventArgs e)
        {
            string regex = textBoxEntrada.Text;
            try
            {
                string postfija = ConvertirRegexAPostfija(regex);
                textBoxSalida.Text = postfija;

            }
            catch (Exception ex)
            {
                MessageBox.Show("Error en la conversión: " + ex.Message);
            }
        }
        // ==============================
        //  Algoritmo de conversión
        // ==============================
        public string ConvertirRegexAPostfija(string regex)
        {
            // Paso 0: Expandir rangos de caracteres [a-z], [1-6], etc.
            string conRangos = ExpandirRangos(regex);
            // Paso 1: Insertar concatenaciones (& en lugar de .)
            string conConcat = InsertarConcatenacion(conRangos);
            // Paso 2: Shunting-yard adaptado a regex
            return InfixToPostfix(conConcat);
        }

        public string ExpandirRangos(string regex)
        {
            var resultado = new List<char>();
            for (int i = 0; i < regex.Length; i++)
            {
                if (regex[i] == '[')
                {
                    // Encontrar el cierre del rango
                    int fin = i + 1;
                    while (fin < regex.Length && regex[fin] != ']')
                        fin++;
                    if (fin >= regex.Length)
                        throw new Exception("Rango de caracteres sin cerrar");
                    // Extraer contenido del rango
                    string contenido = regex.Substring(i + 1, fin - i - 1);
                    string expansion = ExpandirContenidoRango(contenido);
                    // Agregar la expansión
                    resultado.Add('(');
                    for (int j = 0; j < expansion.Length; j++)
                    {
                        resultado.Add(expansion[j]);
                    }
                    resultado.Add(')');
                    i = fin; // Saltar al final del rango
                }
                else
                {
                    resultado.Add(regex[i]);
                }
            }
            return new string(resultado.ToArray());
        }

        public string ExpandirContenidoRango(string contenido)
        {
            var resultado = new List<char>();
            for (int i = 0; i < contenido.Length; i++)
            {
                if (i + 2 < contenido.Length && contenido[i + 1] == '-')
                {
                    // Es un rango como a-z o 1-6
                    char inicio = contenido[i];
                    char fin = contenido[i + 2];
                    for (char c = inicio; c <= fin; c++)
                    {
                        if (resultado.Count > 0)
                            resultado.Add('|');
                        resultado.Add(c);
                    }
                    i += 2; // Saltar el guión y el carácter final
                }
                else
                {
                    // Carácter individual
                    if (resultado.Count > 0)
                        resultado.Add('|');
                    resultado.Add(contenido[i]);
                }
            }
            return new string(resultado.ToArray());
        }

        public string InsertarConcatenacion(string regex)
        {
            var resultado = new List<char>();
            for (int i = 0; i < regex.Length; i++)
            {
                char c1 = regex[i];
                resultado.Add(c1);
                if (i + 1 < regex.Length)
                {
                    char c2 = regex[i + 1];
                    // Condiciones para insertar concatenación &
                    if ((EsOperando(c1) || c1 == ')' || c1 == '*' || c1 == '+' || c1 == '?')
                        &&
                        (EsOperando(c2) || c2 == '('))
                    {
                        resultado.Add('&');
                    }
                }
            }
            return new string(resultado.ToArray());
        }

        public bool EsOperando(char c)
        {
            return !EsOperador(c) && c != '(' && c != ')';
        }


        public int Precedencia(char op)
        {
            switch (op)
            {
                case '*':
                case '+':
                case '?':
                    return 3;
                case '&': // concatenación
                    return 2;
                case '|':
                    return 1;
                default:
                    return 0;
            }
        }

        public bool EsOperador(char c)
        {
            return c == '|' || c == '&' || c == '*' || c == '+' || c == '?';
        }



        public string InfixToPostfix(string regex)
        {
            Stack<char> pila = new Stack<char>();
            List<char> salida = new List<char>();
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
                        throw new Exception("Paréntesis desbalanceados");
                    pila.Pop(); // eliminar '('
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
                    throw new Exception("Carácter inválido: " + token);
                }
            }
            while (pila.Count > 0)
            {
                if (pila.Peek() == '(')
                    throw new Exception("Paréntesis desbalanceados");
                salida.Add(pila.Pop());
            }
            return new string(salida.ToArray());
        }

        private void buttonAFN_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(textBoxSalida.Text)) // Verifica si el TextBox está vacío
            {
                MessageBox.Show("Primero convierte una expresión regular a postfija.");
                return;
            }

            try
            {
                AFN.ReiniciarContador(); // Reiniciar el contador de estados antes de construir un nuevo AFN
                this.afnResultante = AFN.ConstruirAFNdesdePosfix(textBoxSalida.Text); // Construir el AFN desde la expresión en postfija

                // --- INICIA LA NUEVA LÓGICA PARA CREAR LA TABLA DE TRANSICIONES ---

                DataTable dt = new DataTable(); 
                // 1. Crear las columnas de la tabla
                dt.Columns.Add("Estado", typeof(string));

                // Obtener el alfabeto (sin épsilon) y ordenarlo
                var alfabeto = afnResultante.Transiciones // Obtener todos los símbolos de transición
                                            .Select(t => t.simbolo)
                                            .Where(s => s != 'ε')
                                            .Distinct()
                                            .OrderBy(s => s);

                foreach (char simbolo in alfabeto) // Añadir una columna por cada símbolo del alfabeto
                {
                    dt.Columns.Add(simbolo.ToString(), typeof(string)); 
                }
                dt.Columns.Add("ε", typeof(string)); // Añadir la columna épsilon al final

                // 2. Llenar la tabla con los datos de los estados y transiciones
                var estadosOrdenados = afnResultante.Estados.Distinct().OrderBy(s => s);

                foreach (int estado in estadosOrdenados) // Iterar sobre cada estado
                {
                    DataRow fila = dt.NewRow();

                    // Marcar estados iniciales y de aceptación para mayor claridad
                    string estadoNombre = $"{estado}";
                    if (afnResultante.EstadoInicial == estado)
                    {
                        estadoNombre = "->" + estadoNombre;// Indicar estado inicial
                    }
                    if (afnResultante.EstadosAceptacion.Contains(estado))
                    {
                        estadoNombre = "*" + estadoNombre;// Indicar estado de aceptación
                    }
                    fila["Estado"] = estadoNombre;

                    // Llenar las columnas para cada símbolo del alfabeto
                    foreach (char simbolo in alfabeto)
                    {
                        var destinos = afnResultante.Transiciones
                            .Where(t => t.origen == estado && t.simbolo == simbolo)
                            .Select(t => t.destino)
                            .OrderBy(d => d);

                        fila[simbolo.ToString()] = destinos.Any()
                                                   ? "{" + string.Join(",", destinos) + "}"
                                                   : "𝜑";
                    }

                    // Llenar la columna para las transiciones épsilon
                    var destinosEpsilon = afnResultante.Transiciones
                        .Where(t => t.origen == estado && t.simbolo == 'ε')
                        .Select(t => t.destino)
                        .OrderBy(d => d);

                    fila["ε"] = destinosEpsilon.Any() // Verifica si hay destinos para épsilon
                                ? "{" + string.Join(",", destinosEpsilon) + "}" // Formatea los destinos en llaves
                                : "ε";  

                    dt.Rows.Add(fila); // Añadir la fila a la tabla
                }

                dataGridAFN.DataSource = dt; // Asignar la tabla al DataGridView para mostrarla
                dataGridAFN.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; // Ajustar el tamaño de las columnas automáticamente
                dataGridAFN.Columns["Estado"].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;// Ajustar la columna "Estado" al contenido


                // --- Lógica para actualizar los contadores (sin cambios) ---
                int totalEstados = afnResultante.Estados.Count; 
                int totalTransiciones = afnResultante.Transiciones.Count; // Contar todas las transiciones
                int transicionesEpsilon = afnResultante.Transiciones.Count(t => t.simbolo == 'ε'); // Contar solo las transiciones épsilon

                labelEstados.Text = $"Total de Estados: {totalEstados}"; // Actualizar el label con el total de estados
                labelEpsilon.Text = $"Transiciones ε: {transicionesEpsilon}"; // Actualizar el label con el total de transiciones épsilon

            }
            catch (InvalidOperationException)
            {
                MessageBox.Show("Error al construir el AFN. \nLa expresión regular ingresada probablemente no es sintácticamente correcta.", "Error de Sintaxis", MessageBoxButtons.OK, MessageBoxIcon.Error);
                labelEstados.Text = "Total de Estados: 0";
                labelEpsilon.Text = "Transiciones ε: 0";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ocurrió un error inesperado: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonConstruirAFD_Click(object sender, EventArgs e)
        {
            // Verifica que exista un AFN construido antes de intentar convertirlo
            if (this.afnResultante == null)
            {
                MessageBox.Show("Primero debes construir un AFN.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Convierte el AFN actual a su AFD equivalente mediante el algoritmo de subconjuntos
            AFD afdResultante = this.afnResultante.ConvertirAAFD();

            // Prepara la tabla que se mostrará en el DataGrid (columna para el nombre del estado + una por cada símbolo del alfabeto)
            DataTable dt = new DataTable();
            dt.Columns.Add("Estado", typeof(string));

            // Agrega una columna por cada símbolo del alfabeto (ordenado para consistencia visual)
            foreach (char simbolo in afdResultante.Alfabeto.OrderBy(s => s))
            {
                dt.Columns.Add(simbolo.ToString(), typeof(string));
            }

            // Recorre cada fila de transición del AFD para construir las filas del DataTable
            foreach (var filaTransicion in afdResultante.Transiciones)
            {
                DataRow fila = dt.NewRow();
                var estadoOrigen = filaTransicion.EstadoOrigen;

                int indiceEstado = afdResultante.Estados.FindIndex(lista => lista.SequenceEqual(estadoOrigen));
                string nombreEstado = ((char)('A' + indiceEstado)).ToString(); // Nombra los estados como A, B, C, ...

                // Marca el estado inicial con '->' si corresponde

                if (estadoOrigen.SequenceEqual(afdResultante.EstadoInicial))
                {
                    nombreEstado = "->" + nombreEstado;
                }

                // Marca los estados de aceptación con '*' si corresponde
                if (afdResultante.EstadosAceptacion.Any(estadoAceptacion => estadoAceptacion.SequenceEqual(estadoOrigen)))
                {
                    nombreEstado = "*" + nombreEstado;
                }
                fila["Estado"] = nombreEstado;

                foreach (char simbolo in afdResultante.Alfabeto.OrderBy(s => s))
                {
                    if (filaTransicion.Movimientos.ContainsKey(simbolo))
                    {
                        var destino = filaTransicion.Movimientos[simbolo];
                        int indiceDestino = afdResultante.Estados.FindIndex(lista => lista.SequenceEqual(destino));
                        fila[simbolo.ToString()] = ((char)('A' + indiceDestino)).ToString(); // Nombre del estado destino
                    }
                    else
                    {
                        fila[simbolo.ToString()] = "";// símbolo que indica ausencia de transición
                    }
                }
                dt.Rows.Add(fila);
            }


            // Asigna el DataTable al DataGridView y ajusta el tamaño de columnas
            dataGridAFD.DataSource = dt;
            dataGridAFD.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridAFD.Columns["Estado"].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;

            // Actualiza la etiqueta con el número total de estados del AFD resultante
            int totalEstadosAFD = afdResultante.Estados.Count;
            lblEstadosAFD.Text = $"Total de Estados: {totalEstadosAFD}";
        }

        private void button1_Click(object sender, EventArgs e)
        {
            //Logica para veficar que el AFD este cosntruido, tomar la cadena del textbox, instanciar el metodo AFD para tener el 
            //AFD y llamar al metodo de evaluar cadena
            if (this.afnResultante == null)
            {
                MessageBox.Show("Primero construye el AFN y luego conviértelo a AFD.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AFD afd = this.afnResultante.ConvertirAAFD();
            string cadena = textBoxCadena.Text.Trim();
            if (string.IsNullOrEmpty(cadena))
            {
                MessageBox.Show("Por favor ingresa una cadena para evaluar.", "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                bool aceptada = afd.EvaluarCadena(cadena);
                if (aceptada)
                {
                    MessageBox.Show($"✅ La cadena '{cadena}' es *ACEPTADA* por el AFD.", "Resultado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"❌ La cadena '{cadena}' es *RECHAZADA* por el AFD.", "Resultado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al evaluar la cadena: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        private void buttonClasifica_Click(object sender, EventArgs e)
        {
            // 1.- Primero se debe obtener las entradas del usuario
            string idRegex = textBoxIdRegex.Text; // Expresión regular para identificadores
            string numRegex = textBoxNumRegex.Text; // Expresión regular para números
            string sourceCode = textBoxTinyCode.Text; // Código fuente en TINY

            if (string.IsNullOrWhiteSpace(sourceCode))
            {
                MessageBox.Show("Por favor ingresa el código fuente de TINY.", "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                var scanner = new TinyScanner(); 
                List<Token> tokens = scanner.Clasificar(sourceCode, idRegex, numRegex); 

                DataTable dt = new DataTable(); 
                dt.Columns.Add("Nombre del token", typeof(string)); 
                dt.Columns.Add("Lexema", typeof(string)); 

                foreach (var token in tokens)
                {
                   dt.Rows.Add(token.Tipo, token.Lexema);
                }
                 
                dataGridViewTokens.DataSource = dt;
                dataGridViewTokens.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

                foreach (DataGridViewRow row in dataGridViewTokens.Rows)
                {
                    if (row.IsNewRow) continue;

                    string tokenTipo = row.Cells["Nombre del token"].Value.ToString();

                    if (tokenTipo == "Error léxico")
                    {
                        row.DefaultCellStyle.BackColor = Color.MistyRose;
                        row.DefaultCellStyle.ForeColor = Color.Black;
                    }
                    else
                    { 
                        row.DefaultCellStyle.BackColor = Color.LightGreen;
                        row.DefaultCellStyle.ForeColor = Color.Black;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al clasificar el código: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonConstruirLR0_Click(object sender, EventArgs e)
        {
            try
            {
                AutomataLR0 automata = new AutomataLR0();
                automata.ConstruirColeccionCanonica();

                PoblarTablaTransicionesLR0(automata);

                PoblarTablaAnalisis(automata);

                PoblarContenidoEstadosLR0(automata);

                label4.Text = $"¡Construcción LR(0) completada!\nSe generaron {automata.Estados.Count} estados (I0 a I{automata.Estados.Count - 1}).";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ocurrió un error al construir el autómata LR(0):\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PoblarTablaTransicionesLR0(AutomataLR0 automata)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("Edo", typeof(string));

            // Crear columnas para todos los símbolos gramaticales (Terminales y No Terminales)
            foreach (var simbolo in automata.SimbolosGramaticales.OrderBy(s => s))
            {
                dt.Columns.Add(simbolo, typeof(string));
            }

            // Llenar la tabla
            foreach (var estado in automata.Estados)
            {
                DataRow fila = dt.NewRow();
                fila["Edo"] = $"I{estado.Id}";

                if (automata.TablaTransiciones.ContainsKey(estado.Id))
                {
                    foreach (var transicion in automata.TablaTransiciones[estado.Id])
                    {
                        string simbolo = transicion.Key;
                        int estadoDestino = transicion.Value;
                        if (dt.Columns.Contains(simbolo))
                        {
                            fila[simbolo] = $"{estadoDestino}";
                        }
                    }
                }
                dt.Rows.Add(fila);
            }

            dataGridViewLR0.DataSource = dt;
            dataGridViewLR0.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        }
        private void PoblarTablaAnalisis(AutomataLR0 automata)
        {
            DataTable dt = new DataTable(); // Crear la tabla de análisis LR(0)
            dt.Columns.Add("Edo", typeof(string)); // Columna para el estado

            var terminales = GramaticaTINY.Terminales.OrderBy(t => t).ToList(); // Obtener y ordenar los terminales
            terminales.Add("$");// Agregar el símbolo de fin de cadena
            foreach (var t in terminales) dt.Columns.Add(t, typeof(string)); // Agregar columnas para cada terminal

            var noTerminales = GramaticaTINY.NoTerminales // Obtener y ordenar los no terminales
                                .Where(nt => nt != "programa'") // Excluir el símbolo inicial modificado
                                .OrderBy(nt => nt).ToList();// Excluir el símbolo inicial modificado
            foreach (var nt in noTerminales) dt.Columns.Add(nt, typeof(string)); // Agregar columnas para cada no terminal

            foreach (var estado in automata.Estados) // Llenar la tabla con las acciones y transiciones
            {
                DataRow fila = dt.NewRow(); // Crear una nueva fila para el estado actual
                fila["Edo"] = estado.Id.ToString(); // Asignar el ID del estado a la columna "Edo"

                if (automata.TablaAnalisis.ContainsKey(estado.Id)) // Verificar si hay entradas para el estado actual
                {
                    foreach (var kvp in automata.TablaAnalisis[estado.Id]) // Iterar sobre las entradas de la tabla de análisis
                    {
                        if (dt.Columns.Contains(kvp.Key)) // Verificar si la columna existe en la tabla
                            fila[kvp.Key] = kvp.Value; // Asignar la acción o transición a la columna correspondiente
                    }
                }
                dt.Rows.Add(fila); // Agregar la fila a la tabla
            }
            dataGridViewAnalisis.DataSource = dt; // Asignar la tabla al DataGridView
            dataGridViewAnalisis.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells; // Ajustar el tamaño de las columnas automáticamente
        }
        private void PoblarContenidoEstadosLR0(AutomataLR0 automata)
        {
            StringBuilder sb = new StringBuilder();
            foreach (var estado in automata.Estados)
            {
                sb.Append(estado.ToString());
                sb.AppendLine("-----------------------------");
            }
            richTextBoxEstadosLR0.Text = sb.ToString();
        }
    }
}
