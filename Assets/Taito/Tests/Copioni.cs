using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Taito.Simulazione.Tests
{
    /// <summary>Modi semplici di giocare, per misurare le strade (non per verificarle).</summary>
    public enum Copione
    {
        SoloA1,
        A1A2A4,
        SoloBanda,
        Misto
    }

    internal sealed record RisultatoCopione(int? PrimoIsolato, int? QuintoIsolato, int Denaro, int Uomini, EsitoPartita Esito, int Fine);

    /// <summary>
    /// Il giocatore segue un copione; il rivale resta fermo (il suo comportamento arriva al passo 3).
    /// Agli eventi si risponde con la scelta gratuita.
    /// </summary>
    internal static class Copioni
    {
        private const IdFazione Io = IdFazione.Giocatore;

        internal static Partita Gioca(int seme, TipoRivale rivale, Copione copione, out RisultatoCopione risultato)
        {
            var p = new Partita(new ImpostazioniPartita(seme, rivale));
            int? primo = null, quinto = null;
            while (p.Esito == EsitoPartita.InCorso)
            {
                if (p.EventoInAttesa != null)
                {
                    p.Scegli(Prova.Gratuita(p.EventoInAttesa));
                    continue;
                }

                GiocaLaSettimana(p, copione);
                if (p.Esito != EsitoPartita.InCorso) break;

                p.AvanzaScatto();
                int tenuti = p.IsolatiTenuti(Io);
                if (tenuti >= 1) primo ??= p.Settimana;
                if (tenuti >= 5) quinto ??= p.Settimana;
            }

            risultato = new RisultatoCopione(primo, quinto, p.Fazione(Io).Denaro, p.UominiTotali(Io), p.Esito, p.SettimanaInCorso);
            return p;
        }

        /// <summary>La tabella della misura (§4 del prompt del passo 2), in Markdown.</summary>
        internal static string Tabella(int semi)
        {
            var testo = new StringBuilder();
            testo.AppendLine("| Copione | Rivale (fermo) | 1° isolato, sett. | 5° isolato, sett. | mai 5 | Denaro a fine | Uomini a fine | Fine, sett. | Esiti |");
            testo.AppendLine("|---|---|---|---|---|---|---|---|---|");

            foreach (Copione copione in new[] { Copione.SoloA1, Copione.A1A2A4, Copione.SoloBanda, Copione.Misto })
            {
                foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                {
                    var risultati = new List<RisultatoCopione>();
                    for (int seme = 0; seme < semi; seme++)
                    {
                        Gioca(seme, rivale, copione, out RisultatoCopione r);
                        risultati.Add(r);
                    }

                    string esiti = string.Join(", ", risultati.GroupBy(r => r.Esito).OrderByDescending(g => g.Count())
                        .Select(g => $"{g.Key} {g.Count()}"));
                    testo.AppendLine($"| {copione} | {rivale} | {Mediana(risultati.Select(r => r.PrimoIsolato))} | " +
                                     $"{Mediana(risultati.Select(r => r.QuintoIsolato))} | {risultati.Count(r => r.QuintoIsolato == null)}/{semi} | " +
                                     $"{Mediana(risultati.Select(r => (int?)r.Denaro))} | {Mediana(risultati.Select(r => (int?)r.Uomini))} | " +
                                     $"{Mediana(risultati.Select(r => (int?)r.Fine))} | {esiti} |");
                }
            }

            return testo.ToString();
        }

        /// <summary>Mediana dei valori presenti; "mai" se mancano tutti.</summary>
        private static string Mediana(IEnumerable<int?> valori)
        {
            List<int> presenti = valori.Where(v => v.HasValue).Select(v => v.Value).OrderBy(v => v).ToList();
            return presenti.Count == 0 ? "mai" : presenti[presenti.Count / 2].ToString();
        }

        private static void GiocaLaSettimana(Partita p, Copione copione)
        {
            List<Isolato> bersagli = Bersagli(p);
            switch (copione)
            {
                case Copione.SoloA1:
                    Attivista(p, PerCoesione(bersagli, true), false);
                    break;
                case Copione.A1A2A4:
                    Attivista(p, PerCoesione(bersagli, true), true);
                    break;
                case Copione.SoloBanda:
                    Banda(p, PerCoesione(bersagli, false));
                    break;
                case Copione.Misto:
                    // Banda dove la coesione e' bassa, attivista dove e' alta.
                    List<Isolato> ordine = PerCoesione(bersagli, !bersagli.Any(b => b.Id != 0 && b.Coesione < 50));
                    if (ordine.Count > 0 && ordine[0].Coesione < 50) Banda(p, ordine);
                    else Attivista(p, ordine, true);
                    Mantieni(p, soloDovePiegati: true);
                    break;
            }
        }

        /// <summary>L'isolato di casa finche' non e' tuo, poi quelli che confinano con i tuoi.</summary>
        private static List<Isolato> Bersagli(Partita p)
        {
            var miei = p.Quartiere.Isolati.Where(b => b.TenutoDa == Io).ToList();
            return p.Quartiere.Isolati
                .Where(b => b.TenutoDa != Io && !b.ChiusoA(Io, p.SettimanaInCorso)
                            && (b.Id == 0 || miei.Any(m => Rete.Confinanti(m.Id, b.Id))))
                .ToList();
        }

        private static List<Isolato> PerCoesione(List<Isolato> bersagli, bool piuCoesiPrima) =>
            bersagli.OrderBy(b => b.Id == 0 ? 0 : 1)
                .ThenBy(b => piuCoesiPrima ? -b.Coesione : b.Coesione)
                .ThenBy(b => b.Id)
                .ToList();

        private static void Attivista(Partita p, List<Isolato> bersagli, bool conAssemblee)
        {
            Fazione io = p.Fazione(Io);
            if (conAssemblee)
            {
                foreach (Isolato b in bersagli.Take(1))
                {
                    int partecipanti = b.Abitanti.Count(a => a.Conosce(Io)
                        && (a.Sostegno(Io) >= p.Parametri.SogliaSostegnoAssemblea || a.Socievolezza >= p.Parametri.SocievolezzaAlta));
                    if (partecipanti >= 3) p.Esegui(Azione.Assemblea(Io, b.Id));
                }

                foreach (Abitante militante in p.Quartiere.Abitanti.Where(a => p.EMilitante(a, Io)).ToList())
                    if (io.Tempo > 0) p.Esegui(Azione.ChiedereAUnMilitante(Io, militante.Id));
            }

            foreach (Isolato b in bersagli)
            {
                var indecisi = b.Abitanti.Where(a => !p.PosizioneDi(a).Segue(Io))
                    .OrderByDescending(a => a.Sostegno(Io)).ThenBy(a => a.Id).ToList();
                foreach (Abitante a in indecisi)
                {
                    if (io.Tempo == 0) return;
                    p.Esegui(Azione.Parlare(Io, a.Id));
                }
            }
        }

        private static void Banda(Partita p, List<Isolato> bersagli)
        {
            Fazione io = p.Fazione(Io);
            if (io.Sospetto >= 50) p.Esegui(Azione.ComprareIlSilenzio(Io));
            while (io.Tempo > 0 && io.Denaro >= p.Parametri.CostoUomo + 2 * p.Parametri.StipendioUomo * (p.UominiTotali(Io) + 1))
                p.Esegui(Azione.Reclutare(Io));

            Mantieni(p, soloDovePiegati: false);

            Isolato bersaglio = bersagli.FirstOrDefault(b =>
                io.UominiNonAssegnati == 0
                || p.PuoFare(Azione.Presidiare(Io, Azione.NonAssegnati, b.Id, io.UominiNonAssegnati)) == MotivoRifiuto.Nessuno);
            if (bersaglio == null) return;
            if (io.UominiNonAssegnati > 0)
                p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, bersaglio.Id, io.UominiNonAssegnati));

            var daPiegare = bersaglio.Abitanti.Where(a => !p.PosizioneDi(a).StaCon(Io))
                .OrderByDescending(a => a.Prudenza).ThenBy(a => a.Id).ToList();
            foreach (Abitante a in daPiegare)
            {
                if (io.Tempo == 0) return;
                if (!p.Esegui(Azione.Intimidire(Io, a.Id)).Fatta) return;
            }
        }

        /// <summary>Negli isolati tenuti: un uomo per non far calare la paura, gli altri liberi; pizzo dove manca.</summary>
        private static void Mantieni(Partita p, bool soloDovePiegati)
        {
            Fazione io = p.Fazione(Io);
            foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.TenutoDa == Io))
            {
                int seguaci = b.Abitanti.Count(a => p.PosizioneDi(a).Segue(Io));
                int piegati = b.Abitanti.Count(a => p.PosizioneDi(a).SiPiega(Io));
                if (soloDovePiegati && piegati <= seguaci) continue;

                if (b.Uomini(Io) == 0 && io.UominiNonAssegnati > 0)
                    p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, b.Id, 1));
                else if (b.Uomini(Io) > 1)
                    p.Esegui(Azione.Presidiare(Io, b.Id, Azione.NonAssegnati, b.Uomini(Io) - 1));

                if (!b.PizzoAttivo) p.Esegui(Azione.ChiedereIlPizzo(Io, b.Id));
            }
        }
    }
}
