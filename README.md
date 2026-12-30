# Analizador Léxico-Sintáctico para el Lenguaje TINY

> **Demo en vivo (Cloudflare Workers + Blazor WebAssembly):** https://lexical-syntactic-analyzer-tiny.victor-perez.workers.dev/

Aplicación desarrollada en **C#** para la materia **Fundamentos de Compiladores** (Equipo **"BitMasters"**), disponible tanto en su **versión original de escritorio (.NET Framework 4.7.2 / Windows Forms)** como en una **demo web interactiva construida con Blazor WebAssembly Standalone (.NET 10)** y desplegada en **Cloudflare (Cloudflare Pages / Workers Static Assets)**.

Implementa de forma interactiva y visual las etapas fundamentales del *front-end* de un compilador: conversión de expresiones regulares a notación postfija, construcción de autómatas finitos (AFN por Thompson y AFD por subconjuntos), evaluación de cadenas, análisis léxico (escáner) para el lenguaje **TINY** y generación de la colección canónica **LR(0)** junto con la **tabla de análisis sintáctico SLR(1)** para la gramática formal de TINY.

---

## Tabla de Contenidos

1. [Características Principales](#características-principales)
2. [Arquitectura y Flujo del Sistema](#arquitectura-y-flujo-del-sistema)
3. [Estructura del Proyecto](#estructura-del-proyecto)
4. [Módulo 1: Análisis Léxico](#módulo-1-análisis-léxico)
   - [Conversión de Expresión Regular a Notación Postfija](#11-conversión-de-expresión-regular-a-notación-postfija)
   - [Construcción de AFN (Algoritmo de Thompson)](#12-construcción-de-afn-algoritmo-de-thompson)
   - [Conversión de AFN a AFD (Algoritmo de Subconjuntos)](#13-conversión-de-afn-a-afd-algoritmo-de-subconjuntos)
   - [Evaluación de Cadenas (Lexemas)](#14-evaluación-de-cadenas-lexemas)
   - [Escáner Léxico para TINY](#15-escáner-léxico-para-tiny)
5. [Módulo 2: Análisis Sintáctico LR(0) / SLR(1)](#módulo-2-análisis-sintáctico-lr0--slr1)
   - [Gramática Formal del Lenguaje TINY](#21-gramática-formal-del-lenguaje-tiny)
   - [Conjuntos PRIMEROS (FIRST) y SIGUIENTES (FOLLOW)](#22-conjuntos-primeros-first-y-siguientes-follow)
   - [Colección Canónica LR(0)](#23-colección-canónica-lr0)
   - [Tabla de Análisis Sintáctico (ACTION / GOTO)](#24-tabla-de-análisis-sintáctico-action--goto)
6. [Demo Web Interactiva (Blazor WebAssembly + Cloudflare)](#demo-web-interactiva-blazor-webassembly--cloudflare)
7. [Requisitos e Instalación](#requisitos-e-instalación)
8. [Guía de Uso](#guía-de-uso)
9. [Notas Técnicas y Consideraciones](#notas-técnicas-y-consideraciones)
10. [Autores](#autores)

---

## Características Principales

- **Conversión Regex → Postfija**: Expansión de rangos de caracteres (`[a-z]`, `[0-9]`, etc.), inserción explícita de concatenación (`&`) y algoritmo *Shunting-Yard* con validación de paréntesis y rangos.
- **Generador de AFN (Thompson)**: Construcción paso a paso de Autómatas Finitos No Deterministas con transiciones $\varepsilon$, visualización en tabla de transiciones (`DataGridView`) y conteo de estados y transiciones $\varepsilon$.
- **Conversión AFN → AFD (Subconjuntos)**: Cálculo de cerraduras $\varepsilon$ y función `Mover`, generación de estados deterministas etiquetados alfabéticamente (`A`, `B`, `C`, ...) e identificación visual de estado inicial (`->`) y estados de aceptación (`*`).
- **Simulador de AFD**: Evaluación directa de lexemas/cadenas sobre el AFD generado indicando aceptación o rechazo.
- **Analizador Léxico (Scanner) de TINY**: Tokenización de código fuente TINY utilizando AFDs generados dinámicamente a partir de las expresiones regulares ingresadas por el usuario para identificadores y números, con resaltado visual por color (verde para tokens válidos, rosa para errores léxicos).
- **Analizador Sintáctico LR(0) / SLR(1) de TINY**:
  - Definición completa de las **30 producciones** de la gramática de TINY y su gramática aumentada (`programa' -> programa`).
  - Conjuntos `PRIMEROS` (*FIRST*) y `SIGUIENTES` (*FOLLOW*) precargados.
  - Construcción automática de la colección canónica de ítems LR(0) (`Cerradura` e `IrA`).
  - Visualización simultánea de los estados $I_0 \dots I_n$ con sus ítems, la tabla de transiciones del autómata LR(0) y la tabla de análisis sintáctico (`d` desplazar, `r` reducir, `acc` aceptar y `GOTO`).

---

## Arquitectura y Flujo del Sistema

```mermaid
flowchart TD
    subgraph Frontends [Interfaces de Usuario]
        WebUI["TinyAnalyzer.Web: Blazor WebAssembly (.NET 10)<br/>Desplegado en Cloudflare"]
        Start["Form1: Ventana de Inicio (WinForms)"] --> MainForm["regexPostfija: Panel Principal (.NET 4.7.2)"]
    end

    subgraph Lexico [Módulo 1: Análisis Léxico]
        RE[Expresión Regular Infija] --> R1[ExpandirRangos]
        R1 --> R2[InsertarConcatenacion &]
        R2 --> R3[InfixToPostfix / Shunting-Yard]
        R3 --> AFNNode[AFN: Algoritmo de Thompson]
        AFNNode --> AFDNode[AFD: Algoritmo de Subconjuntos]
        AFDNode --> Eval[EvaluarCadena]
        AFDNode --> Scanner[TinyScanner: Clasificar Código TINY]
    end

    subgraph Sintactico [Módulo 2: Análisis Sintáctico LR0 / SLR1]
        Gram[GramaticaTINY: 30 Producciones + FIRST/FOLLOW] --> CC[AutomataLR0: Cerradura + IrA]
        CC --> Estados[Colección Canónica I0..In]
        CC --> TTrans[Tabla de Transiciones LR0]
        CC --> TAnalisis[Tabla de Análisis Sintáctico ACTION/GOTO]
    end

    WebUI -->|"TinyAnalyzer.Core (.NET 10)"| Lexico
    WebUI -->|"TinyAnalyzer.Core (.NET 10)"| Sintactico
    MainForm --> Lexico
    MainForm --> Sintactico
```

---

## Estructura del Proyecto

```text
Analizador Lexico-Sintactico TINY/
├── .gitignore
├── Proyecto-Fundamentos-de-Compiladores.sln
├── cloudflare-build.sh                              # Script de build para Cloudflare (.NET 10)
├── wrangler.jsonc                                   # Configuración de Cloudflare Workers Static Assets / Pages
├── TinyAnalyzer.Core/                               # Biblioteca de lógica pura (.NET 10) compartida para Web
│   ├── TinyAnalyzer.Core.csproj
│   ├── RegexConverter.cs                            # Expansión de rangos, concatenación y Shunting-Yard
│   ├── AFN.cs                                       # AFN (Thompson), AFD (Subconjuntos) y evaluación con traza
│   ├── TinyScanner.cs                               # Escáner léxico de TINY con línea, columna y caché de AFDs
│   ├── AutomataLR0.cs                               # Gramática TINY, FIRST/FOLLOW, LR(0) y tabla SLR(1)
│   └── CsvExporter.cs                               # Exportación de tokens y tablas a CSV
├── TinyAnalyzer.Web/                                # Demo web interactiva en Blazor WebAssembly (.NET 10)
│   ├── TinyAnalyzer.Web.csproj
│   ├── Program.cs
│   ├── App.razor
│   ├── Pages/Home.razor                             # Shell principal con módulos persistentes y temas Claro/Oscuro
│   ├── Components/                                  # TopBar, ScannerModule, AutomataModule, SyntaxModule, TutorialModal
│   └── wwwroot/
│       ├── index.html
│       ├── css/app.css                              # Sistema de diseño estilo IDE (tema oscuro y claro)
│       └── ejemplos/                                # Programas TINY precargados (factorial, promedio, errores-lexicos)
└── Proyecto-Fundamentos-de-Compiladores/            # Proyecto original de escritorio (.NET Framework 4.7.2 / WinForms)
    ├── App.config                                   # Configuración del runtime (.NET Framework 4.7.2)
    ├── Proyecto-Fundamentos-de-Compiladores.csproj  # Definición del proyecto WinExe C#
    ├── Program.cs                                   # Punto de entrada principal ([STAThread] Main)
    ├── Form1.cs                                     # Ventana inicial de lanzamiento
    ├── Form1.Designer.cs                            # Diseño de controles de Form1
    ├── Form1.resx                                   # Recursos de Form1
    ├── regexPostfija.cs                             # Lógica de UI, conversión Regex->Postfija y controladores
    ├── regexPostfija.Designer.cs                    # Diseño completo de los paneles Léxico y Sintáctico
    ├── regexPostfija.resx                           # Recursos de regexPostfija
    ├── AFN.cs                                       # Clases AFN, AFD y TransicionAFD (Thompson y Subconjuntos)
    ├── TinyScanner.cs                               # Clases Token y TinyScanner (escáner léxico de TINY)
    ├── AutomataLR0.cs                               # Produccion, GramaticaTINY, ItemLR0, EstadoLR0 y AutomataLR0
    └── Properties/
        ├── AssemblyInfo.cs                          # Metadatos del ensamblado (v1.0.0.0, Copyright 2025)
        ├── Resources.Designer.cs
        ├── Resources.resx
        ├── Settings.Designer.cs
        └── Settings.settings
```

### Resumen de Clases y Componentes Principales

#### Versión Web (`TinyAnalyzer.Core` + `TinyAnalyzer.Web` — Blazor WebAssembly / .NET 10)

| Archivo | Clases / Componentes | Responsabilidad |
| :--- | :--- | :--- |
| `TinyAnalyzer.Core/RegexConverter.cs` | `RegexConverter` | Expansión de rangos, concatenación explícita y conversión a notación postfija (*Shunting-Yard*). |
| `TinyAnalyzer.Core/AFN.cs` | `AFN`, `AFD`, `TransicionAFD` | Construcción de Thompson, conversión AFN → AFD por subconjuntos y evaluación de cadenas con traza de estados. |
| `TinyAnalyzer.Core/TinyScanner.cs` | `TinyScanner`, `Token` | Escáner léxico de TINY con registro de línea/columna y caché de AFDs compilados. |
| `TinyAnalyzer.Core/AutomataLR0.cs` | `GramaticaTINY`, `AutomataLR0`, `EstadoLR0`, `ItemLR0` | Gramática TINY, conjuntos `FIRST`/`FOLLOW`, colección canónica LR(0) y tabla SLR(1). |
| `TinyAnalyzer.Core/CsvExporter.cs` | `CsvExporter` | Exportación de tablas de tokens, transiciones y análisis sintáctico a CSV. |
| `TinyAnalyzer.Web/Pages/Home.razor` | `Home` | Contenedor principal SPA con navegación entre módulos y gestión de tema Claro/Oscuro. |
| `TinyAnalyzer.Web/Components/*.razor` | `TopBar`, `ScannerModule`, `AutomataModule`, `SyntaxModule`, `TutorialModal` | Componentes interactivos en Blazor WebAssembly para cada etapa del analizador y tutorial integrado. |

#### Versión de Escritorio (`Proyecto-Fundamentos-de-Compiladores` — Windows Forms / .NET Framework 4.7.2)

| Archivo | Clases / Estructuras | Responsabilidad |
| :--- | :--- | :--- |
| `Program.cs` | `Program` | Inicializa estilos visuales de WinForms y ejecuta `Form1`. |
| `Form1.cs` | `Form1` | Ventana de inicio con acceso modal al formulario `regexPostfija`. |
| `regexPostfija.cs` | `regexPostfija` | Interfaz gráfica principal, algoritmo Regex → Postfija y vinculación de todas las tablas (`DataGridView`) y vistas de texto. |
| `AFN.cs` | `AFN`, `AFD`, `TransicionAFD` | Construcción de Thompson, conversión AFN → AFD por subconjuntos (`CerraduraEpsilon`, `Mover`) y simulación `EvaluarCadena`. |
| `TinyScanner.cs` | `TinyScanner`, `Token` | Tokenización de código fuente TINY usando palabras reservadas, operadores y AFDs generados desde expresiones regulares. |
| `AutomataLR0.cs` | `Produccion`, `GramaticaTINY`, `ItemLR0`, `EstadoLR0`, `AutomataLR0` | Definición de la gramática TINY, conjuntos `Primeros`/`Siguientes`, colección canónica LR(0) y tabla de análisis sintáctico. |

---

## Módulo 1: Análisis Léxico

### 1.1 Conversión de Expresión Regular a Notación Postfija

Implementada en `regexPostfija.cs` mediante el método `ConvertirRegexAPostfija(string regex)`, dividido en tres fases:

1. **Expansión de rangos (`ExpandirRangos` y `ExpandirContenidoRango`)**:
   - Convierte clases de caracteres entre corchetes `[...]` en alternancias agrupadas entre paréntesis.
   - Soporta rangos ASCII (por ejemplo, `[a-z]` $\rightarrow$ `(a|b|c|...|z)`, `[0-9]` $\rightarrow$ `(0|1|...|9)`) y caracteres individuales combinados (por ejemplo, `[ab0-2]` $\rightarrow$ `(a|b|0|1|2)`).
   - Valida que todo `[` tenga su cierre `]` correspondiente.

2. **Inserción explícita de concatenación (`InsertarConcatenacion`)**:
   - Inserta el operador `&` entre dos caracteres adyacentes $(c_1, c_2)$ cuando:
     - $c_1$ es un operando, `)`, `*`, `+` o `?`, **y**
     - $c_2$ es un operando o `(`.

3. **Algoritmo Shunting-Yard (`InfixToPostfix`)**:
   - Convierte la expresión infija con concatenación explícita a notación postfija respetando paréntesis y la siguiente tabla de precedencia:

| Operador | Significado | Precedencia |
| :---: | :--- | :---: |
| `*` | Cerradura de Kleene (0 o más repeticiones) | `3` |
| `+` | Cerradura positiva (1 o más repeticiones) | `3` |
| `?` | Cero o una instancia (opcional) | `3` |
| `&` | Concatenación explícita | `2` |
| `\|` | Selección de alternativas (unión) | `1` |
| `(`, `)` | Agrupación (valida balanceo) | — |

---

### 1.2 Construcción de AFN (Algoritmo de Thompson)

Implementada en `AFN.cs` mediante `AFN.ConstruirAFNdesdePosfix(string posfix)`:

- Recorre la expresión postfija utilizando una pila (`Stack<AFN>`) y un contador estático de estados reiniciable (`AFN.ReiniciarContador()`).
- **Operando (`char.IsLetterOrDigit`)** → `CrearAFNBasico(char)`: crea dos estados $q_0 \xrightarrow{c} q_1$.
- **Cerradura de Kleene (`*`)** → `CerraduraKleene(AFN)`: añade nuevo estado inicial y nuevo estado de aceptación con transiciones $\varepsilon$ desde el nuevo inicio al inicio original y al nuevo fin, y desde los estados de aceptación originales al nuevo fin y de regreso al inicio original.
- **Cerradura positiva (`+`)** → `CerraduraPositiva(AFN)`: igual que Kleene, pero sin la transición $\varepsilon$ directa del nuevo inicio al nuevo fin.
- **Cero o una instancia (`?`)** → `CeroOUnaInstancia(AFN)`: añade nuevo inicio y fin con transiciones $\varepsilon$ para omitir o recorrer el subautómata una sola vez.
- **Concatenación (`&`)** → `Concatenacion(AFN, AFN)`: fusiona el estado de aceptación del primer AFN con el estado inicial del segundo, redirigiendo las transiciones salientes del estado inicial del segundo AFN.
- **Unión / Alternativas (`|`)** → `SeleccionDeAlternativas(AFN, AFN)`: añade un nuevo estado inicial con transiciones $\varepsilon$ hacia ambos inicios y conecta los estados de aceptación de ambos AFN mediante $\varepsilon$ hacia un nuevo estado final.

**Visualización en la interfaz (`dataGridAFN`)**:
- Muestra los estados ordenados numéricamente con `->` para el estado inicial y `*` para los estados de aceptación.
- Las columnas incluyen cada símbolo del alfabeto (ordenado) más la columna final `ε`.
- Los destinos se muestran como conjuntos `{d1,d2,...}`; la ausencia de transición por símbolo se indica con `𝜑` y la ausencia de transición épsilon con `ε`.
- Actualiza las etiquetas con el **Total de Estados** y el total de **Transiciones ε**.

---

### 1.3 Conversión de AFN a AFD (Algoritmo de Subconjuntos)

Implementada en `AFN.ConvertirAAFD()`:

1. Calcula el alfabeto determinista excluyendo `ε`.
2. Obtiene el estado inicial del AFD mediante `CerraduraEpsilon({ EstadoInicial })`.
3. Explora por anchura (cola `estadosSinMarcar`) cada subconjunto $T$ y cada símbolo $a \in \Sigma$:
   $$U = \text{CerraduraEpsilon}(\text{Mover}(T, a))$$
4. Si $U$ no está vacío y no existe aún en la lista de estados del AFD (comparación por `SequenceEqual` sobre listas ordenadas), se agrega como nuevo estado y se encola.
5. Marca como estados de aceptación del AFD todos aquellos subconjuntos que contengan al menos un estado de aceptación del AFN original.

**Visualización en la interfaz (`dataGridAFD`)**:
- Los estados del AFD se etiquetan alfabéticamente (`A`, `B`, `C`, ...), con los prefijos `->` (inicial) y `*` (aceptación).
- Muestra el total de estados generados en `lblEstadosAFD`.

---

### 1.4 Evaluación de Cadenas (Lexemas)

Implementada en `AFD.EvaluarCadena(string cadena)`:

- Inicia en `EstadoInicial` y recorre cada carácter de la cadena de entrada.
- Rechaza inmediatamente si el símbolo no pertenece al alfabeto del AFD o si no existe una transición definida desde el estado actual.
- Al finalizar la cadena, acepta si y solo si el estado actual pertenece a `EstadosAceptacion`.
- La interfaz muestra el resultado mediante un cuadro de diálogo (`✅ ACEPTADA` / `❌ RECHAZADA`).

---

### 1.5 Escáner Léxico para TINY

Implementado en `TinyScanner.cs` (`TinyScanner.Clasificar(sourceCode, idRegex, numRegex)`):

- Compila dinámicamente dos AFDs a partir de las expresiones regulares ingresadas por el usuario en la interfaz:
  - `afdIdentificador` (desde `textBoxIdRegex`)
  - `afdNumero` (desde `textBoxNumRegex`)
- **Categorías léxicas reconocidas**:
  - **Palabras reservadas (8)**: `if`, `then`, `else`, `end`, `repeat`, `until`, `read`, `write`.
  - **Identificadores**: lexemas que inician con letra (consumiendo letras, dígitos o `_`) que no son palabras reservadas y son aceptados por `afdIdentificador` → token `"identificador"`.
  - **Números**: secuencias de dígitos aceptadas por `afdNumero` → token `"número"`.
  - **Operador de asignación**: `:=`.
  - **Operadores y delimitadores**: `+`, `-`, `*`, `/`, `=`, `<`, `(`, `)`, `;`.
  - **Espacios en blanco**: ignorados automáticamente (`char.IsWhiteSpace`).
  - **Errores léxicos**: cualquier lexema no reconocido o rechazado por el AFD correspondiente se clasifica como `"Error léxico"`.
- **Visualización en `dataGridViewTokens`**:
  - Columnas: `Nombre del token` y `Lexema`.
  - Filas resaltadas en **verde claro (`LightGreen`)** para tokens válidos y **rosa (`MistyRose`)** para errores léxicos.

---

## Módulo 2: Análisis Sintáctico LR(0) / SLR(1)

Implementado en `AutomataLR0.cs` y visualizado en el panel **`Análisis Sintáctico LR(0)`**.

### 2.1 Gramática Formal del Lenguaje TINY

La clase estática `GramaticaTINY` define la gramática aumentada con símbolo inicial `programa'` (`programa' -> programa`) y las **30 producciones** de TINY (indexadas del 1 al 30 para las acciones de reducción `r1`–`r30`):

| # | Producción |
| :-: | :--- |
| 1 | `programa -> secuencia-sent` |
| 2 | `secuencia-sent -> secuencia-sent ; sentencia` |
| 3 | `secuencia-sent -> sentencia` |
| 4 | `sentencia -> sent-if` |
| 5 | `sentencia -> sent-repeat` |
| 6 | `sentencia -> sent-assign` |
| 7 | `sentencia -> sent-read` |
| 8 | `sentencia -> sent-write` |
| 9 | `sent-if -> if exp then secuencia-sent end` |
| 10 | `sent-if -> if exp then secuencia-sent else secuencia-sent end` |
| 11 | `sent-repeat -> repeat secuencia-sent until exp` |
| 12 | `sent-assign -> identificador := exp` |
| 13 | `sent-read -> read identificador` |
| 14 | `sent-write -> write exp` |
| 15 | `exp -> exp-simple op-comp exp-simple` |
| 16 | `exp -> exp-simple` |
| 17 | `op-comp -> <` |
| 18 | `op-comp -> >` |
| 19 | `op-comp -> =` |
| 20 | `exp-simple -> exp-simple opsuma term` |
| 21 | `exp-simple -> term` |
| 22 | `opsuma -> +` |
| 23 | `opsuma -> -` |
| 24 | `term -> term opmult factor` |
| 25 | `term -> factor` |
| 26 | `opmult -> *` |
| 27 | `opmult -> /` |
| 28 | `factor -> ( exp )` |
| 29 | `factor -> numero` |
| 30 | `factor -> identificador` |

- **No terminales (15)**: `programa`, `secuencia-sent`, `sentencia`, `sent-if`, `sent-repeat`, `sent-assign`, `sent-read`, `sent-write`, `exp`, `op-comp`, `exp-simple`, `opsuma`, `term`, `opmult`, `factor` (más el símbolo aumentado `programa'`).
- **Terminales (21 + fin de cadena)**: `if`, `then`, `else`, `end`, `repeat`, `until`, `read`, `write`, `identificador`, `numero`, `+`, `-`, `*`, `/`, `<`, `>`, `=`, `(`, `)`, `;`, `:=` y `$`.

---

### 2.2 Conjuntos PRIMEROS (FIRST) y SIGUIENTES (FOLLOW)

Definidos explícitamente en `GramaticaTINY.Primeros` y `GramaticaTINY.Siguientes` para los 15 no terminales:

| No Terminal | `PRIMEROS` (*FIRST*) | `SIGUIENTES` (*FOLLOW*) |
| :--- | :--- | :--- |
| `programa` | `{ if, repeat, identificador, read, write }` | `{ $ }` |
| `secuencia-sent` | `{ if, repeat, identificador, read, write }` | `{ ;, end, else, until, $ }` |
| `sentencia` | `{ if, repeat, identificador, read, write }` | `{ ;, end, else, until, $ }` |
| `sent-if` | `{ if }` | `{ ;, end, else, until, $ }` |
| `sent-repeat` | `{ repeat }` | `{ ;, end, else, until, $ }` |
| `sent-assign` | `{ identificador }` | `{ ;, end, else, until, $ }` |
| `sent-read` | `{ read }` | `{ ;, end, else, until, $ }` |
| `sent-write` | `{ write }` | `{ ;, end, else, until, $ }` |
| `exp` | `{ (, numero, identificador }` | `{ then, ), ;, end, else, until, $ }` |
| `op-comp` | `{ <, >, = }` | `{ (, numero, identificador }` |
| `exp-simple` | `{ (, numero, identificador }` | `{ <, >, =, +, -, then, ), ;, end, else, until, $ }` |
| `opsuma` | `{ +, - }` | `{ (, numero, identificador }` |
| `term` | `{ (, numero, identificador }` | `{ <, >, =, +, -, *, /, then, ), ;, end, else, until, $ }` |
| `opmult` | `{ *, / }` | `{ (, numero, identificador }` |
| `factor` | `{ (, numero, identificador }` | `{ <, >, =, +, -, *, /, then, ), ;, end, else, until, $ }` |

---

### 2.3 Colección Canónica LR(0)

Implementada en `AutomataLR0.ConstruirColeccionCanonica()`:

- **`ItemLR0`**: modela un ítem $A \rightarrow \alpha \bullet \beta$ con verificación de reducción (`EsReduccion`), consulta del símbolo posterior al punto (`SimboloDespuesDelPunto`) y desplazamiento del punto (`MoverPunto()`).
- **`Cerradura(HashSet<ItemLR0>)`**: si el símbolo después del punto es un no terminal $B$, agrega todos los ítems $B \rightarrow \bullet \gamma$ de forma iterativa usando una pila hasta alcanzar punto fijo.
- **`IrA(EstadoLR0, string)`**: desplaza el punto en todos los ítems del estado cuyo símbolo siguiente coincida con $X$ y calcula la cerradura del conjunto resultante.
- **Generación de estados**: parte de $I_0 = \text{Cerradura}(\{\text{programa}' \rightarrow \bullet \text{programa}\})$ y realiza un recorrido BFS con cola, asignando identificadores secuenciales $I_0, I_1, \dots, I_n$ y poblando `TablaTransiciones`.

---

### 2.4 Tabla de Análisis Sintáctico (ACTION / GOTO)

Implementada en `AutomataLR0.ConstruirTablaAnalisis()` aplicando reglas **SLR(1)** sobre los estados LR(0):

1. **Desplazamiento (*Shift*)**: si existe transición $(I_i, a) \rightarrow I_j$ con $a$ terminal, se registra `d<j>`.
2. **Ir a (*GOTO*)**: si existe transición $(I_i, A) \rightarrow I_j$ con $A$ no terminal, se registra `<j>`.
3. **Aceptación**: si el estado contiene el ítem `programa' -> programa •`, se registra `acc` en la columna `$`.
4. **Reducción**: si el estado contiene un ítem de reducción $A \rightarrow \alpha \bullet$ correspondiente a la producción $k$ (1-based), se registra `r<k>` en cada columna $a \in \text{SIGUIENTES}(A)$.
5. **Detección de conflictos**: si una celda `(estado, símbolo)` ya tenía una acción asignada, se lanza una excepción indicando el estado y el símbolo en conflicto.

**Visualización en la interfaz**:
- `dataGridViewLR0`: tabla de transiciones del autómata LR(0) (`Edo` vs. terminales y no terminales).
- `richTextBoxEstadosLR0`: detalle textual de cada estado (`--- I0 ---`, `--- I1 ---`, ...) con todos sus ítems LR(0).
- `dataGridViewAnalisis`: tabla completa de análisis sintáctico (`Edo`, terminales + `$`, y no terminales).
- `label4`: resumen con la cantidad total de estados generados.

---

## Demo Web Interactiva (Blazor WebAssembly + Cloudflare)

**URL pública:** [https://lexical-syntactic-analyzer-tiny.victor-perez.workers.dev/](https://lexical-syntactic-analyzer-tiny.victor-perez.workers.dev/)

Para permitir probar el analizador directamente desde el navegador sin instalar dependencias de Windows, se extrajo toda la lógica de negocio a una biblioteca pura en **.NET 10** (`TinyAnalyzer.Core`) y se creó una aplicación SPA con **Blazor WebAssembly Standalone (.NET 10)** (`TinyAnalyzer.Web`), manteniendo intacto el proyecto original de Windows Forms.

### Características de la Versión Web
- **100 % del lado del cliente (WASM)**: toda la conversión Regex → Postfija, construcción de AFN/AFD, escaneo léxico de TINY y generación LR(0)/SLR(1) corre localmente en el navegador en C# compilado a WebAssembly.
- **Interfaz técnica estilo IDE**: soporte nativo de **Tema Oscuro / Claro** (persistido en `localStorage` y sincronizado con `prefers-color-scheme`), editor de código con números de línea, ejemplos TINY precargados (`wwwroot/ejemplos/`), evaluación de lexemas con traza visual de estados, paginación para tablas grandes, modal interactivo **`? Tutorial`** y descarga de tablas/tokens en formato **CSV / TXT**.
- **Despliegue en Cloudflare**: preparada para **Cloudflare Pages** y **Cloudflare Workers Static Assets** mediante:
  - `cloudflare-build.sh`: instala el SDK de `.NET 10` con `dotnet-install.sh --channel 10.0` y ejecuta `dotnet publish TinyAnalyzer.Web/TinyAnalyzer.Web.csproj -c Release -o output`.
  - `wrangler.jsonc`: sirve los archivos estáticos desde `./output/wwwroot` con `"not_found_handling": "single-page-application"`.

### Despliegue en Cloudflare
El proyecto está configurado para desplegarse directamente en **Cloudflare** (**Cloudflare Pages** o **Cloudflare Workers Static Assets**) como sitio estático SPA:
- **Comando de build**: `bash cloudflare-build.sh` (descarga e instala el SDK de `.NET 10` y publica la aplicación Blazor WebAssembly en modo `Release`).
- **Directorio de salida (assets estáticos)**: `output/wwwroot`.
- **Configuración de enrutamiento SPA**: definida en `wrangler.jsonc` (`"not_found_handling": "single-page-application"`), lo que permite desplegar también mediante `npx wrangler deploy`.

### Ejecución Local de la Versión Web
Requiere **.NET 10 SDK**:
```powershell
dotnet run --project TinyAnalyzer.Web/TinyAnalyzer.Web.csproj
```

Para generar el paquete estático de producción (idéntico al publicado en Cloudflare):
```powershell
dotnet publish TinyAnalyzer.Web/TinyAnalyzer.Web.csproj -c Release -o output
```

---

## Requisitos e Instalación

### Versión Web (Blazor WebAssembly — Multiplataforma)
- **Sistema Operativo**: Windows, macOS o Linux.
- **SDK**: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
- **Navegador**: Cualquier navegador moderno con soporte para WebAssembly.
- **Despliegue**: Cloudflare Pages / Workers Static Assets (`cloudflare-build.sh` y `wrangler.jsonc`).

### Versión de Escritorio (Windows Forms — Windows)
- **Sistema Operativo**: Windows.
- **SDK / Runtime**: .NET Framework 4.7.2.
- **IDE**: Visual Studio 2022 (recomendado, solución formato `12.00` / VS `17.14`) con la carga de trabajo *Desarrollo de escritorio de .NET*.
- **Dependencias externas**: Ninguna (solo bibliotecas estándar de .NET Framework).

### Compilación y Ejecución

#### Opción 1: Desde Visual Studio
1. Clona el repositorio:
   ```bash
   git clone https://github.com/victorhugoperezcruz/Lexical-Syntactic-Analyzer-TINY.git
   ```
2. Abre `Proyecto-Fundamentos-de-Compiladores.sln` en Visual Studio.
3. Compila y ejecuta el proyecto presionando **`F5`** (o **Compilar → Compilar solución**).

#### Opción 2: Desde línea de comandos (MSBuild)
```powershell
msbuild Proyecto-Fundamentos-de-Compiladores.sln /p:Configuration=Debug
.\Proyecto-Fundamentos-de-Compiladores\bin\Debug\Proyecto-Fundamentos-de-Compiladores.exe
```

---

## Guía de Uso

1. **Inicio**: Al ejecutar la aplicación se abre `Form1`. Haz clic en el botón **`Regex->Postfija`** para abrir la ventana principal de análisis léxico y sintáctico.
2. **Expresión Regular → AFN → AFD → Evaluación**:
   - Ingresa una expresión regular en **Expresión regular** (por ejemplo: `[a-z]([a-z]|[0-9])*` o `(a|b)*abb`).
   - Haz clic en **`Convertir a postfija`** para obtener la expresión postfija.
   - Haz clic en **`Construir AFN`** para generar la tabla de transiciones del AFN y ver el número de estados y transiciones $\varepsilon$.
   - Haz clic en **`Construir AFD`** para aplicar el algoritmo de subconjuntos y visualizar el AFD resultante.
   - Escribe un lexema en **Lexema** y haz clic en **`Evaluar cadena`** para verificar si el AFD lo acepta o rechaza.
3. **Clasificador Léxico de TINY**:
   - Ingresa la expresión regular para **Identificador** (por ejemplo: `[a-z][a-z0-9]*`) y para **Número** (por ejemplo: `[0-9]+`).
   - Escribe un programa en el cuadro **Programa en lenguaje TINY**, por ejemplo:
     ```tiny
     read x;
     if 0 < x then
       fact := 1;
       repeat
         fact := fact * x;
         x := x - 1
       until x = 0;
       write fact
     end
     ```
   - Haz clic en **`Clasifica Tokens`** para ver la tabla de tokens generada y el resaltado de aciertos/errores léxicos.
4. **Análisis Sintáctico LR(0) / SLR(1)**:
   - En el panel derecho (**Análisis Sintáctico LR(0)**), haz clic en **`Construir Colección LR(0) y Tabla de Análisis Sintáctico LR`**.
   - Inspecciona los estados $I_0 \dots I_n$, la tabla de transiciones LR(0) y la tabla de análisis sintáctico generadas automáticamente.

---

## Notas Técnicas y Consideraciones

- **Operandos en AFN**: `AFN.ConstruirAFNdesdePosfix` trata como operandos básicos los caracteres que cumplen `char.IsLetterOrDigit(c)`. Caracteres como `_` no se construyen como transiciones básicas en el AFN, aunque `TinyScanner` los acumula dentro de lexemas que comienzan con letra.
- **Operador `>` en TINY**: La gramática `GramaticaTINY` incluye la producción `op-comp -> >`, mientras que el `switch` de `TinyScanner` actualmente clasifica `+`, `-`, `*`, `/`, `=`, `<`, `(`, `)`, `;` y `:=` (por lo que `>` se reporta como `"Error léxico"` en el escáner).
- **Nombre del token numérico**: `TinyScanner` emite el tipo de token `"número"` (con tilde), mientras que el terminal en `GramaticaTINY` está definido como `"numero"` (sin tilde).
- **Etiquetado de estados del AFD**: Los estados del AFD se muestran como letras consecutivas mediante `(char)('A' + indiceEstado)`, adecuado para autómatas de hasta 26 estados (`A`–`Z`).
- **Alcance del analizador sintáctico**: El módulo sintáctico genera y despliega la colección canónica LR(0), la tabla de transiciones y la tabla de análisis SLR(1), sin incluir aún un ejecutor interactivo de pila para parsear una secuencia de tokens paso a paso.

---

## Autores

**Equipo "BitMasters" — Fundamentos de Compiladores (2025)**
- **Pérez Cruz Víctor Hugo**
- **Tejeda Zúñiga Andrés Antoine**
