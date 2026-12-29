using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Parte 4: una riga del bilancio. <see cref="Isolato"/>: il clic sulla riga lo seleziona (null: nessuno).</summary>
    public sealed record RigaBilancio(string Voce, int Quanto, int? Isolato = null, string Nota = null, bool Spenta = false);

    /// <summary>
    /// Fermento 0.4: un gruppo del bilancio, una riga che si apre. <see cref="Isolato"/> null: il gruppo generale (lavoro,
    /// stipendi). <see cref="Totale"/> e' la somma delle righe, entrate meno uscite a settimana.
    /// </summary>
    public sealed record GruppoBilancio(int? Isolato, string Titolo, int Totale, IReadOnlyList<RigaBilancio> Righe);

    public sealed record ContenutoBilancio(
        IReadOnlyList<RigaBilancio> Entrate, IReadOnlyList<RigaBilancio> Uscite, int Saldo, int SaldoMese, int TraQuattro,
        IReadOnlyList<RigaBilancio> UnaTantum, IReadOnlyList<string> Avvisi)
    {
        /// <summary>
        /// Fermento 0.4: le stesse righe a gruppi, prima il generale poi un gruppo per isolato in ordine di id. La riga di
        /// un isolato dentro il suo gruppo si chiama per che cosa e' ("Entrate", "Ambulatorio").
        /// </summary>
        public IReadOnlyList<GruppoBilancio> Gruppi
        {
            get
            {
                var generale = new List<RigaBilancio>();
                var perIsolato = new SortedDictionary<int, List<RigaBilancio>>();
                foreach (RigaBilancio r in Entrate.Concat(Uscite))
                {
                    if (!r.Isolato.HasValue)
                    {
                        generale.Add(r);
                        continue;
                    }

                    if (!perIsolato.TryGetValue(r.Isolato.Value, out List<RigaBilancio> righe))
                        perIsolato[r.Isolato.Value] = righe = new List<RigaBilancio>();
                    righe.Add(r with { Voce = Frasi.VoceNelGruppo(r.Voce, r.Isolato.Value) });
                }

                var gruppi = new List<GruppoBilancio>();
                if (generale.Count > 0) gruppi.Add(new GruppoBilancio(null, Frasi.GruppoGenerale, generale.Sum(r => r.Quanto), generale));
                foreach (KeyValuePair<int, List<RigaBilancio>> g in perIsolato)
                    gruppi.Add(new GruppoBilancio(g.Key, $"Isolato {g.Key}", g.Value.Sum(r => r.Quanto), g.Value));
                return gruppi;
            }
        }
    }

    /// <summary>
    /// Parte 4 (T40): il pannello Bilancio, solo C#. Tutti i numeri della settimana vengono da <see cref="PrevisioneCrediti"/>
    /// (le stesse formule dello scatto); le spese una tantum dai movimenti dei crediti. "Al mese" sono 4 settimane; i
    /// crediti tra 4 settimane sono quelli di adesso piu' 4 saldi, se non cambia niente (mai sotto zero).
    /// </summary>
    public static class Bilancio
    {
        public const int SettimaneDelMese = 4;

        public static ContenutoBilancio Di(PrevisioneCrediti prev, IReadOnlyList<Movimento> unaTantum, Partita p)
        {
            var entrate = new List<RigaBilancio>();
            var uscite = new List<RigaBilancio>();
            var avvisi = new List<string>();
            int settimana = p.SettimanaInCorso;

            if (prev.Lavoro != 0) entrate.Add(new RigaBilancio("Lavoro", prev.Lavoro, Nota: "fisso"));
            if (prev.PerIsolato != null)
                foreach (EntrataIsolato e in prev.PerIsolato)
                {
                    if (e.Contributo == 0 && e.Pizzo == 0 && p.Quartiere.Isolati[e.Isolato].TenutoDa != IdFazione.Giocatore) continue;
                    entrate.Add(new RigaBilancio($"Isolato {e.Isolato}", e.Contributo + e.Pizzo, e.Isolato,
                        Frasi.NotaEntrataIsolato(p, e)));
                }

            if (prev.Uomini > 0)
                uscite.Add(new RigaBilancio(Frasi.StipendiDi(prev.Pagati), -prev.Stipendi,
                    Nota: prev.NonPagati > 0 ? $"ne paghi {prev.Pagati} su {prev.Uomini}" : $"{prev.StipendioUomo} a uomo"));
            if (prev.Edifici != null)
                foreach (PagamentoEdificio e in prev.Edifici)
                    uscite.Add(new RigaBilancio($"{Frasi.Maiuscola(Frasi.NomeEdificio(e.Tipo))}, isolato {e.Isolato}",
                        e.Pagato ? -e.Costo : 0, e.Isolato,
                        e.Pagato ? "mantenimento" : $"chiuso: {Frasi.MotivoChiusoBreve(e.Motivo)} ({e.Costo} cr)", Spenta: !e.Pagato));

            // Fermento 1: attivita', negozi, clienti, perdite e rata.
            if (prev.Affari != null)
            {
                int u = 0;
                foreach (VoceAffari v in prev.Affari)
                {
                    int? isolato = v.Isolato >= 0 ? v.Isolato : (int?)null;
                    string voce = Frasi.VoceAffari(p, v);
                    if (!v.Uscita)
                    {
                        (v.Crediti >= 0 ? entrate : uscite).Add(new RigaBilancio(voce, v.Crediti, isolato, Frasi.NotaAffari(p, v)));
                        continue;
                    }

                    int pagato = prev.PagatiAffari != null && u < prev.PagatiAffari.Count ? prev.PagatiAffari[u] : -v.Crediti;
                    u++;
                    bool tutto = pagato == -v.Crediti;
                    uscite.Add(new RigaBilancio(voce, -pagato, isolato,
                        tutto ? Frasi.NotaAffari(p, v) : $"non pagato tutto: dovuti {-v.Crediti} cr", Spenta: !tutto));
                }
            }

            var spese = new List<RigaBilancio>();
            foreach (Movimento m in unaTantum)
                spese.Add(new RigaBilancio($"Settimana {m.Settimana} · {m.Motivo}", m.Quanto));

            int saldo = prev.Saldo;
            int traQuattro = Math.Max(0, prev.DenaroOra + SettimaneDelMese * saldo);

            if (prev.NonPagati > 0) avvisi.Add(Frasi.StipendiNonPagabili(prev));
            if (Frasi.AvvisoBancarottaPrevista(p, prev) is string bancarotta) avvisi.Add(bancarotta);
            avvisi.AddRange(Frasi.AvvisiDelFornitore(p)); // T64
            List<string> chePerdi = new List<string>();
            if (prev.Edifici != null)
                foreach (PagamentoEdificio e in prev.Edifici)
                    if (e.Motivo == MotivoChiuso.CreditiInsufficienti) chePerdi.Add($"{Frasi.NomeEdificio(e.Tipo)} (isolato {e.Isolato})");
            if (chePerdi.Count > 0)
                avvisi.Add($"Alla fine della settimana i crediti non bastano: chiude {string.Join(", ", chePerdi)}.");
            else if (saldo < 0)
            {
                int settimane = prev.DenaroDopo / -saldo + 1;
                string primo = UltimoAperto(prev);
                avvisi.Add(primo == null
                    ? $"Con questo saldo i crediti finiscono {Frasi.TraSettimane(settimane)}."
                    : $"Con questo saldo i crediti finiscono {Frasi.TraSettimane(settimane)}: poi chiude per primo {primo}.");
            }

            return new ContenutoBilancio(entrate, uscite, saldo, SettimaneDelMese * saldo, traQuattro, spese, avvisi);
        }

        /// <summary>L'ultimo edificio pagato: quando i crediti non bastano chiude per primo (si paga in ordine di costruzione).</summary>
        private static string UltimoAperto(PrevisioneCrediti prev)
        {
            if (prev.Edifici == null) return null;
            for (int i = prev.Edifici.Count - 1; i >= 0; i--)
                if (prev.Edifici[i].Pagato) return $"{Frasi.NomeEdificio(prev.Edifici[i].Tipo)} (isolato {prev.Edifici[i].Isolato})";
            return null;
        }
    }
}
