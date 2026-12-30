using System.Text;

namespace TinyAnalyzer.Core;

public static class CsvExporter
{
    public static string ToCsv(TablaTransicionDatos tabla)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", tabla.Columnas.Select(Escape)));
        foreach (var fila in tabla.Filas)
            sb.AppendLine(string.Join(",", fila.Select(Escape)));
        return sb.ToString();
    }

    public static string TokensToCsv(IEnumerable<Token> tokens)
    {
        var sb = new StringBuilder();
        sb.AppendLine("#,Token,Lexema,Categoria,Linea,Columna");
        foreach (var t in tokens)
        {
            sb.AppendLine(string.Join(",",
                t.Indice,
                Escape(t.Tipo),
                Escape(t.Lexema),
                Escape(t.Categoria),
                t.Linea,
                t.Columna));
        }
        return sb.ToString();
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
