using System;
using System.Globalization;

namespace Cardstorm.Telemetry
{
    // Filas de meta.csv: compras del árbol, reviviscencias y borrados del guardado.
    public static class MetaLog
    {
        public const string Purchase = "compra";
        public const string Revive = "revivir";
        public const string Reset = "borrado";

        public static readonly string Header = Csv.Line("codigo", "fecha", "evento", "nodo", "nivel", "coste", "piedras");

        public static string Line(string code, DateTime when, string evt, string nodeId, int level, int cost, int currencyLeft) =>
            Csv.Line(
                code,
                when.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                evt,
                nodeId,
                level.ToString(CultureInfo.InvariantCulture),
                cost.ToString(CultureInfo.InvariantCulture),
                currencyLeft.ToString(CultureInfo.InvariantCulture));
    }
}
