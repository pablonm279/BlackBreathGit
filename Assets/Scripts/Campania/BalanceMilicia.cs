using System;
using System.Collections.Generic;

namespace BlackBreath.Postbatalla
{
    // Proyección para el informe. No modifica el inventario ni cuenta milicianos en reserva.
    [Serializable]
    public sealed class BalanceMilicia
    {
        public int antes;
        public int despues;
        public string[] idsCaidos;

        public static BalanceMilicia Crear(int inicial, IEnumerable<string> bajas, int? saldoConfirmado = null)
        {
            if (inicial < 0) throw new ArgumentOutOfRangeException(nameof(inicial));
            if (saldoConfirmado < 0) throw new ArgumentOutOfRangeException(nameof(saldoConfirmado));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (bajas != null)
                foreach (var id in bajas)
                    if (!string.IsNullOrWhiteSpace(id)) ids.Add(id.Trim());

            var lista = new List<string>(ids);
            lista.Sort(StringComparer.Ordinal);
            return new BalanceMilicia {
                antes = inicial,
                despues = saldoConfirmado ?? Math.Max(0, inicial - lista.Count),
                idsCaidos = lista.ToArray()
            };
        }
    }
}

