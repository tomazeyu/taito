using System;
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
        Misto,

        /// <summary>Punto 1 del prompt del passo 3: la banda che guarda il sospetto.</summary>
        BandaPrudente
    }

    internal sealed record RisultatoCopione(int? PrimoIsolato, int? QuintoIsolato, int Denaro, int Uomini, EsitoPartita Esito, int Fine,
                                            int UominiRivale, int ArrestiRivale)
    {
        internal bool Vinco => Esito == EsitoPartita.VittoriaPerControllo || Esito == EsitoPartita.VittoriaAllaFine;
    }

    /// <summary>
    /// Il giocatore segue un copione; il rivale agisce con le sue priorita' (§4), o resta fermo se richiesto.
    /// Agli eventi si risponde con la scelta gratuita.
    /// </summary>
    internal static class Copioni
    {
        private const IdFazione Io = IdFazione.Giocatore;

        /// <param name="osserva">Chiamata dopo le azioni della settimana, prima dello scatto (per le misure).</param>
        internal static Partita Gioca(int seme, TipoRivale rivale, Copione copione, out RisultatoCopione risultato,
                                      ParametriSimulazione parametri = null, Action<Partita> osserva = null,
                                      int tempoRivale = 10, bool rivaleFermo = false)
        {
            var p = new Partita(new ImpostazioniPartita(seme, rivale, tempoRivale: tempoRivale), parametri);
            if (rivaleFermo) p.Comportamento = null;
            int? primo = null, quinto = null;
            while (p.Esito == EsitoPartita.InCorso)
            {
                if (p.EventoInAttesa != null)
                {
                    p.Scegli(Risposta(p.EventoInAttesa, copione));
                    continue;
                }

                GiocaLaSettimana(p, copione);
                if (p.Esito != EsitoPartita.InCorso) break;
                osserva?.Invoke(p);

                p.AvanzaScatto();
                int tenuti = p.IsolatiTenuti(Io);
                if (tenuti >= 1) primo ??= p.Settimana;
                if (tenuti >= 5) quinto ??= p.Settimana;
            }

            risultato = new RisultatoCopione(primo, quinto, p.Fazione(Io).Denaro, p.UominiTotali(Io), p.Esito, p.SettimanaInCorso,
                p.UominiTotali(IdFazione.Rivale), p.Fazione(IdFazione.Rivale).Arresti);
            return p;
        }

        /// <summary>Agli eventi la scelta gratuita; la banda prudente alla retata paga se puo', altrimenti fa sparire gli uomini.</summary>
        internal static SceltaEvento Risposta(Evento evento, Copione copione)
        {
            if (copione != Copione.BandaPrudente || evento.Tipo != TipoEvento.Retata) return Prova.Gratuita(evento);
            return evento.Scelte.Contains(SceltaEvento.ComprareIlSilenzio)
                ? SceltaEvento.ComprareIlSilenzio
                : SceltaEvento.FarSparireGliUomini;
        }

        /// <summary>La tabella della misura (§4 del prompt del passo 2), in Markdown.</summary>
        internal static string Tabella(int semi, ParametriSimulazione parametri = null, bool rivaleFermo = false, int tempoRivale = 10)
        {
            var testo = new StringBuilder();
            var vittorie = new Dictionary<(Copione, TipoRivale), int>();
            testo.AppendLine($"| Copione | Rivale{(rivaleFermo ? " (fermo)" : "")} | 1° isolato, sett. | 5° isolato, sett. | mai 5 | Denaro a fine | Uomini a fine | Fine, sett. | " +
                             "Vinci / vince lui / nessuno | Uomini del rivale a fine (mediana, max) | Arresti del rivale | Esiti |");
            testo.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");

            foreach (Copione copione in new[] { Copione.SoloA1, Copione.A1A2A4, Copione.SoloBanda, Copione.Misto, Copione.BandaPrudente })
            {
                foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                {
                    var risultati = new List<RisultatoCopione>();
                    for (int seme = 0; seme < semi; seme++)
                    {
                        Gioca(seme, rivale, copione, out RisultatoCopione r, parametri, null, tempoRivale, rivaleFermo);
                        risultati.Add(r);
                    }

                    string esiti = string.Join(", ", risultati.GroupBy(r => r.Esito).OrderByDescending(g => g.Count())
                        .Select(g => $"{g.Key} {g.Count()}"));
                    testo.AppendLine($"| {copione} | {rivale} | {Mediana(risultati.Select(r => r.PrimoIsolato))} | " +
                                     $"{Mediana(risultati.Select(r => r.QuintoIsolato))} | {risultati.Count(r => r.QuintoIsolato == null)}/{semi} | " +
                                     $"{Mediana(risultati.Select(r => (int?)r.Denaro))} | {Mediana(risultati.Select(r => (int?)r.Uomini))} | " +
                                     $"{Mediana(risultati.Select(r => (int?)r.Fine))} | " +
                                     $"{risultati.Count(r => r.Vinco)} / {risultati.Count(r => r.Esito == EsitoPartita.BattutoDalRivale)} / " +
                                     $"{risultati.Count(r => !r.Vinco && r.Esito != EsitoPartita.BattutoDalRivale)} | " +
                                     $"{Mediana(risultati.Select(r => (int?)r.UominiRivale))}, {risultati.Max(r => r.UominiRivale)} | " +
                                     $"{risultati.Sum(r => r.ArrestiRivale)} | {esiti} |");
                    vittorie[(copione, rivale)] = risultati.Count(r => r.Vinco);
                }
            }

            testo.AppendLine();
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            {
                int soloA1 = vittorie[(Copione.SoloA1, rivale)], conAssemblee = vittorie[(Copione.A1A2A4, rivale)];
                testo.AppendLine($"- Contro {rivale}: Solo A1 vince {soloA1}/{semi}, A1+A2+A4 {conAssemblee}/{semi}: " +
                                 (soloA1 > conAssemblee ? "Solo A1 vince piu' spesso." : soloA1 == conAssemblee ? "pari." : "A1+A2+A4 vince piu' spesso."));
                foreach (Copione copione in new[] { Copione.SoloA1, Copione.A1A2A4, Copione.SoloBanda, Copione.Misto, Copione.BandaPrudente })
                    if (vittorie[(copione, rivale)] == 0) testo.AppendLine($"  - {copione} non vince mai contro {rivale}.");
            }

            return testo.ToString();
        }

        /// <summary>Mediana dei valori presenti; "mai" se mancano tutti.</summary>
        private static string Mediana(IEnumerable<int?> valori)
        {
            List<int> presenti = valori.Where(v => v.HasValue).Select(v => v.Value).OrderBy(v => v).ToList();
            return presenti.Count == 0 ? "mai" : presenti[presenti.Count / 2].ToString();
        }

        internal static void GiocaLaSettimana(Partita p, Copione copione)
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
                case Copione.BandaPrudente:
                    BandaPrudente(p, PerCoesione(bersagli, false));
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

                // A4 solo se tra i vicini che il militante sceglierebbe (V29) c'e' qualcuno di un isolato bersaglio.
                var dove = new HashSet<int>(bersagli.Select(b => b.Id));
                foreach (Abitante militante in p.Quartiere.Abitanti.Where(a => p.EMilitante(a, Io)).ToList())
                    if (io.Tempo > 0 && Ascoltatori(p, militante).Any(a => dove.Contains(a.Isolato)))
                        p.Esegui(Azione.ChiedereAUnMilitante(Io, militante.Id));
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

        /// <summary>V29 visto da fuori: i conoscenti che non ti seguono, dal sostegno piu' alto, al massimo 3.</summary>
        private static IEnumerable<Abitante> Ascoltatori(Partita p, Abitante militante) =>
            p.Quartiere.Rete.Conoscenti(militante.Id).Select(id => p.Quartiere.Abitanti[id])
                .Where(a => !p.PosizioneDi(a).Segue(Io))
                .OrderByDescending(a => a.Sostegno(Io)).ThenBy(a => a.Id)
                .Take(p.Parametri.VicinDelMilitante);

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

        /// <summary>
        /// B6 a sospetto 50; pizzo e un uomo dove tiene; favori dove il rancore si avvicina alla soglia (§4.2, priorita' 2);
        /// recluta tenendo da parte B6 e due settimane di stipendi; gli altri uomini sul bersaglio; B3 solo con sospetto sotto 40.
        /// </summary>
        private static void BandaPrudente(Partita p, List<Isolato> bersagli)
        {
            Fazione io = p.Fazione(Io);
            ParametriSimulazione par = p.Parametri;
            while (io.Sospetto >= 50 && p.Esegui(Azione.ComprareIlSilenzio(Io)).Fatta) { }

            Mantieni(p, soloDovePiegati: false);
            foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.TenutoDa == Io))
                SpegneLaRivolta(p, b);

            while (io.Tempo > 0 && io.Denaro >= par.CostoUomo + par.CostoSilenzio + 2 * par.StipendioUomo * (p.UominiTotali(Io) + 1))
                p.Esegui(Azione.Reclutare(Io));

            Isolato bersaglio = bersagli.FirstOrDefault(b =>
                b.Uomini(Io) > 0
                || io.UominiNonAssegnati > 0
                   && p.PuoFare(Azione.Presidiare(Io, Azione.NonAssegnati, b.Id, io.UominiNonAssegnati)) == MotivoRifiuto.Nessuno);
            if (bersaglio == null) return;
            if (io.UominiNonAssegnati > 0)
                p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, bersaglio.Id, io.UominiNonAssegnati));

            var daPiegare = bersaglio.Abitanti.Where(a => !p.PosizioneDi(a).StaCon(Io))
                .OrderByDescending(a => a.Prudenza).ThenBy(a => a.Id).ToList();
            foreach (Abitante a in daPiegare)
            {
                if (io.Tempo == 0 || io.Sospetto >= 40) return;
                if (!p.Esegui(Azione.Intimidire(Io, a.Id)).Fatta) return;
            }
        }

        /// <summary>§4.2, priorita' 2: se almeno il 35% e' a 10 punti dalla soglia, favori ai piu' vicini finche' si scende sotto.</summary>
        internal static void SpegneLaRivolta(Partita p, Isolato b)
        {
            bool Vicino(Abitante a) => a.Rancore(Io) > 0 && a.Rancore(Io) >= a.Prudenza - 10;
            Fazione io = p.Fazione(Io);
            while (b.Abitanti.Count(Vicino) * 100 >= 35 * b.Abitanti.Count)
            {
                Abitante a = b.Abitanti.Where(Vicino).OrderBy(x => x.Prudenza - x.Rancore(Io)).ThenBy(x => x.Id).First();
                if (!p.Esegui(Azione.FareUnFavore(Io, a.Id)).Fatta) return;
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
