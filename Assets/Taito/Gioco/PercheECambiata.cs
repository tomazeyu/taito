using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// "Perche' e' cambiata" nella scheda dell'abitante (C# puro, si puo' testare).
    /// Le variazioni delle ultime settimane si sommano per settimana, fazione, grandezza e causa; poi le righe uguali
    /// di settimane consecutive (stessa fazione, grandezza, causa e segno) diventano una: "Sett. 9–11 · paura della banda +6".
    /// </summary>
    public static class PercheECambiata
    {
        /// <summary>Quante settimane indietro e quante righe al massimo.</summary>
        public const int Settimane = 3;

        public const int Righe = 8;

        /// <summary>Una riga: dalla settimana alla settimana, chi, che cosa, quanto e perche'.</summary>
        public sealed record Riga(int Dalla, int Alla, IdFazione Fazione, Grandezza Grandezza, Causa Causa, double Totale);

        public static List<Riga> Calcola(Partita p, int id)
        {
            int dalla = p.SettimanaInCorso - Settimane;
            var settimanali = p.Cause.Di(id)
                .Where(v => v.Settimana >= dalla)
                .GroupBy(v => (v.Settimana, v.Fazione, v.Grandezza, v.Causa))
                .Select(g => new Riga(g.Key.Settimana, g.Key.Settimana, g.Key.Fazione, g.Key.Grandezza, g.Key.Causa, g.Sum(v => v.Quantita)))
                .Where(r => Math.Round(r.Totale) != 0); // si nascondono le variazioni sotto 0,5
            return Unisci(settimanali)
                .OrderByDescending(r => r.Alla)
                .ThenByDescending(r => Math.Abs(r.Totale))
                .Take(Righe)
                .ToList();
        }

        /// <summary>Unisce le righe con la stessa fazione, grandezza, causa e segno in settimane una dopo l'altra.</summary>
        public static List<Riga> Unisci(IEnumerable<Riga> settimanali)
        {
            var unite = new List<Riga>();
            foreach (var gruppo in settimanali.GroupBy(r => (r.Fazione, r.Grandezza, r.Causa, Positiva: r.Totale > 0)))
            {
                Riga corrente = null;
                foreach (Riga r in gruppo.OrderBy(r => r.Dalla))
                {
                    if (corrente != null && r.Dalla == corrente.Alla + 1)
                    {
                        corrente = corrente with { Alla = r.Alla, Totale = corrente.Totale + r.Totale };
                        continue;
                    }

                    if (corrente != null) unite.Add(corrente);
                    corrente = r;
                }

                if (corrente != null) unite.Add(corrente);
            }

            return unite;
        }

        public static string Testo(Riga r, TipoRivale rivale)
        {
            string settimane = r.Dalla == r.Alla ? $"Sett. {r.Dalla}" : $"Sett. {r.Dalla}–{r.Alla}";
            return $"{settimane} · {Frasi.Grandezza(r.Grandezza, r.Fazione, rivale)} {Frasi.ConSegno(Math.Round(r.Totale))} · {Frasi.Causa(r.Causa)}";
        }

        public static List<string> Testi(Partita p, int id) => Calcola(p, id).Select(r => Testo(r, p.Rivale)).ToList();
    }
}
