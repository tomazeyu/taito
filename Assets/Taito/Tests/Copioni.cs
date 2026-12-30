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
        BandaPrudente,

        /// <summary>Passo 3b: A1+A2+A4 con A6 quando c'e' un testimone e A5 dove la banda minaccia.</summary>
        AttivistaFurbo,

        /// <summary>Passo 3b: la banda prudente che entra negli scontri solo con piu' uomini e contro l'attivista sta sotto 40.</summary>
        BandaFurba,

        /// <summary>
        /// T21: AttivistaFurbo che fa la Difesa anche dove nessuno lo segue ancora ma ci sono divisi con sostegno
        /// verso di lui almeno <see cref="ParametriSimulazione.SogliaSegue"/>.
        /// </summary>
        AttivistaFurboDivisi,

        /// <summary>
        /// Quartiere vivo: AttivistaFurbo con i parchi. Dopo denuncia e difesa, un parco con i vicini alla volta, nel suo
        /// isolato senza parco dalla qualita' piu' bassa (dove ci sono i 3 seguaci); poi il resto.
        /// </summary>
        AttivistaFurboConParchi,

        /// <summary>
        /// Quartiere vivo: BandaFurba con i parchi. Dopo aver spento le rivolte e prima di reclutare, un parco a pagamento
        /// alla volta, solo con i crediti oltre la riserva che tiene gia' (una B6 e una settimana di stipendi).
        /// </summary>
        BandaFurbaConParchi,

        /// <summary>
        /// Quartiere vivo, variante A: AttivistaFurboConParchi che costruisce solo nei suoi isolati che confinano con
        /// almeno uno non suo.
        /// </summary>
        AttivistaParchiAlConfine,

        /// <summary>
        /// Parte 3: AttivistaFurboConParchi che costruisce. Dopo il parco risponde alla richiesta dei suoi abitanti (a
        /// pagamento se i crediti bastano, se no con i vicini; promette se non ce la fa) e apre un edificio alla volta dove serve di piu'
        /// (salute o coesione sotto 60, paura della banda da 30 in su: la piu' lontana), tenendo da parte 40 crediti.
        /// </summary>
        AttivistaCostruttore,

        /// <summary>
        /// Parte 3: BandaFurbaConParchi che costruisce a pagamento, con i crediti oltre la sua riserva: risponde alle
        /// richieste e apre ambulatorio, clinica o scuola dove servono di piu' (la polizia no: le toglie paura).
        /// </summary>
        BandaCostruttrice,

        /// <summary>Parte 3: AttivistaCostruttore con la quota sempre alta nei suoi isolati.</summary>
        AttivistaQuotaAlta,

        /// <summary>Parte 3: AttivistaCostruttore con la quota sempre nessuna.</summary>
        AttivistaQuotaNessuna,

        /// <summary>
        /// Parte 3: AttivistaCostruttore che cambia la quota: nessuna dove l'isolato e' in bilico, alta dove e' saldo e i
        /// crediti sono pochi, se no normale.
        /// </summary>
        AttivistaQuotaVariabile,

        /// <summary>Parte 3: BandaCostruttrice con la quota sempre alta.</summary>
        BandaQuotaAlta,

        /// <summary>Parte 3: BandaCostruttrice con la quota sempre nessuna.</summary>
        BandaQuotaNessuna,

        /// <summary>Parte 3: BandaCostruttrice che cambia la quota come AttivistaQuotaVariabile.</summary>
        BandaQuotaVariabile,

        /// <summary>
        /// Fermento 5d: AttivistaCostruttore con le novita': centro sociale e mensa, una festa, volantini nel primo
        /// bersaglio, un collaboratore, gli scioperi.
        /// </summary>
        AttivistaFermento,

        /// <summary>Fermento 5d: la banda che costruisce davvero, con covo, copertura e corruzione.</summary>
        BandaFermento,

        /// <summary>Fermento 5d: l'imprenditore (attivita' di tutti e due i rami, assunzioni, clienti, aiuti).</summary>
        Imprenditore,

        /// <summary>Fermento 5d, il misto: AttivistaFermento che apre attivita' nei suoi isolati e assume.</summary>
        AttivistaImprenditore,

        /// <summary>Fermento 5d, varianti: nessuna deve essere sempre la migliore.</summary>
        AttivistaFermentoQuotaAlta,
        AttivistaVolantiniOvunque,
        AttivistaCollaboratoriOvunque,
        AttivistaStessoEdificio,
        AttivistaSoloPiccoli,
        AttivistaSoloInteri,
        ImprenditoreCommercio,
        ImprenditoreArtigianato,

        /// <summary>Fermento 5d: AttivistaFermento e BandaFermento che non costruiscono edifici (per il vantaggio di chi costruisce).</summary>
        AttivistaNonCostruisce,
        BandaNonCostruisce,

        /// <summary>
        /// T50: AttivistaFermento che apre subito il posto di polizia nel suo isolato con piu' paura della banda e al
        /// poliziotto che chiude un occhio risponde sempre «Denunciare» (se c'e' un testimone).
        /// </summary>
        AttivistaPolizia,

        /// <summary>
        /// Rivale vivo 7: BandaFermento che si accorge se non funziona, come il rivale (1a): ogni 3 settimane controlla se
        /// nel primo bersaglio la gente che le manca e' diminuita; se no, ritira gli uomini e per 6 settimane va altrove.
        /// </summary>
        BandaCheSiSposta,

        /// <summary>
        /// T58: AttivistaFermento che dalla meta' della partita mette da parte i crediti dell'opera del quartiere: prova
        /// prima l'opera (piazza, poliambulatorio, mercato coperto, nel suo isolato con l'id piu' basso), poi gioca la
        /// settimana vedendo solo i crediti oltre il costo dell'opera. Fatta l'opera, torna AttivistaFermento.
        /// </summary>
        AttivistaOpera,

        /// <summary>
        /// T69: AttivistaFermento che sceglie un isolato e ci parla ogni settimana con le stesse persone (prima chi ha sentito
        /// la settimana prima) finche' non lo tiene, poi passa al successivo; non affida mai.
        /// </summary>
        AttivistaInsistente,

        /// <summary>
        /// T69: AttivistaFermento che non parla con chi ha sentito nelle ultime 2 settimane e affida appena puo' (senza riserva
        /// di crediti oltre a 4 settimane di incarichi).
        /// </summary>
        AttivistaVario,

        /// <summary>T71: AttivistaImprenditore (il misto) finche' non tiene 5 isolati; con 5 o piu' fa solo la Difesa.</summary>
        Attende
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
    internal static partial class Copioni
    {
        private const IdFazione Io = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;

        /// <param name="osserva">Chiamata dopo le azioni della settimana, prima dello scatto (per le misure).</param>
        internal static Partita Gioca(int seme, TipoRivale rivale, Copione copione, out RisultatoCopione risultato,
                                      ParametriSimulazione parametri = null, Action<Partita> osserva = null,
                                      int tempoRivale = 10, bool rivaleFermo = false, int durata = 52)
        {
            // Senza parametri: le regole di prima, per esteso (i test dei copioni restano quelli di prima).
            var p = new Partita(new ImpostazioniPartita(seme, rivale, durata, tempoRivale), parametri ?? Prova.RegoleDiPrima());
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
            if (copione == Copione.AttivistaPolizia && evento.Tipo == TipoEvento.PoliziottoChiudeUnOcchio
                && evento.Scelte.Contains(SceltaEvento.DenunciareIlPoliziotto))
                return SceltaEvento.DenunciareIlPoliziotto; // T50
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

            foreach (Copione copione in Tutti)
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
                foreach (Copione copione in Tutti)
                    if (vittorie[(copione, rivale)] == 0) testo.AppendLine($"  - {copione} non vince mai contro {rivale}.");

                // Passo 3b: il copione migliore di ogni strada deve vincere da 5 a 15 partite su 20 (in proporzione).
                foreach ((string strada, Copione[] copioni) in new[] { ("attivista", StradaAttivista), ("banda", StradaBanda) })
                {
                    Copione migliore = copioni.OrderByDescending(c => vittorie[(c, rivale)]).First();
                    int v = vittorie[(migliore, rivale)];
                    bool dentro = v * 20 >= 5 * semi && v * 20 <= 15 * semi;
                    testo.AppendLine($"  - Strada {strada}: migliore {migliore} con {v}/{semi}" + (dentro ? "." : " (fuori da 5-15 su 20)."));
                }
            }

            return testo.ToString();
        }

        private static readonly Copione[] StradaAttivista = { Copione.SoloA1, Copione.A1A2A4, Copione.AttivistaFurbo };
        private static readonly Copione[] StradaBanda = { Copione.SoloBanda, Copione.BandaPrudente, Copione.BandaFurba };

        private static readonly Copione[] Tutti =
        {
            Copione.SoloA1, Copione.A1A2A4, Copione.AttivistaFurbo, Copione.SoloBanda, Copione.Misto, Copione.BandaPrudente, Copione.BandaFurba,
            Copione.AttivistaFurboDivisi
        };

        // AttivistaFurboDivisi sta nella tabella ma non tra i migliori delle strade: il confronto con il passo 3b resta lo stesso.

        /// <summary>Mediana dei valori presenti; "mai" se mancano tutti.</summary>
        private static string Mediana(IEnumerable<int?> valori)
        {
            List<int> presenti = valori.Where(v => v.HasValue).Select(v => v.Value).OrderBy(v => v).ToList();
            return presenti.Count == 0 ? "mai" : presenti[presenti.Count / 2].ToString();
        }

        internal static void GiocaLaSettimana(Partita p, Copione copione)
        {
            List<Isolato> bersagli = Bersagli(p);
            if (GiocaFermento(p, copione, bersagli)) return;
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
                case Copione.AttivistaFurbo:
                case Copione.AttivistaFurboDivisi:
                    Denuncia(p);
                    Difesa(p, bersagli, copione == Copione.AttivistaFurboDivisi);
                    Attivista(p, PerCoesione(bersagli, true), true);
                    break;
                case Copione.BandaFurba:
                    BandaPrudente(p, PerCoesione(bersagli, false), furba: true);
                    break;
                case Copione.AttivistaFurboConParchi:
                    Denuncia(p);
                    Difesa(p, bersagli);
                    ParcoConIVicini(p);
                    Attivista(p, PerCoesione(bersagli, true), true);
                    break;
                case Copione.AttivistaParchiAlConfine:
                    Denuncia(p);
                    Difesa(p, bersagli);
                    UnParco(p, TipoAzione.ParcoConIVicini, soloAlConfine: true);
                    Attivista(p, PerCoesione(bersagli, true), true);
                    break;
                case Copione.BandaFurbaConParchi:
                    BandaPrudente(p, PerCoesione(bersagli, false), furba: true, conParchi: true);
                    break;
                case Copione.AttivistaCostruttore:
                case Copione.AttivistaQuotaAlta:
                case Copione.AttivistaQuotaNessuna:
                case Copione.AttivistaQuotaVariabile:
                    Denuncia(p);
                    Difesa(p, bersagli);
                    ParcoConIVicini(p);
                    Quote(p, copione);
                    Costruisce(p, attivista: true);
                    Attivista(p, PerCoesione(bersagli, true), true);
                    break;
                case Copione.BandaCostruttrice:
                case Copione.BandaQuotaAlta:
                case Copione.BandaQuotaNessuna:
                case Copione.BandaQuotaVariabile:
                    Quote(p, copione);
                    BandaPrudente(p, PerCoesione(bersagli, false), furba: true, conParchi: true, costruisce: true);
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
                            && (b.Id == p.Fazione(Io).IsolatoDiPartenza || miei.Any(m => Rete.Confinanti(m.Id, b.Id))))
                .ToList();
        }

        private static List<Isolato> PerCoesione(List<Isolato> bersagli, bool piuCoesiPrima) =>
            bersagli.OrderBy(b => b.Id == GeneratoreQuartiere.IsolatoDiCasa ? 0 : 1)
                .ThenBy(b => piuCoesiPrima ? -b.Coesione : b.Coesione)
                .ThenBy(b => b.Id)
                .ToList();

        /// <summary>
        /// T61: affida un isolato quando conviene: un militante libero arriva a un bersaglio (il suo isolato o uno confinante)
        /// dove almeno 3 persone non ti seguono, e restano almeno <paramref name="riserva"/> crediti (20 se non detta) oltre a 4
        /// settimane di incarichi. I bersagli nell'ordine dato.
        /// </summary>
        internal static void Affida(Partita p, List<Isolato> bersagli, int riserva = 20)
        {
            if (!p.Parametri.Affidare) return;
            Fazione io = p.Fazione(Io);
            while (p.IncarichiDi(Io) < p.IncarichiPossibili(Io)
                   && io.Denaro >= riserva + 4 * p.Parametri.CostoIncarico * (p.IncarichiDi(Io) + 1))
            {
                bool dato = false;
                foreach (Isolato b in bersagli)
                {
                    if (p.Incarichi.Any(i => i.Isolato == b.Id)) continue;
                    if (b.Abitanti.Count(a => !p.PosizioneDi(a).Segue(Io)) < 3) continue;
                    Abitante militante = p.Quartiere.Abitanti.FirstOrDefault(a => p.EMilitante(a, Io) && p.IncaricoDi(a.Id) == null
                                                                                && p.IsolatiDaAffidare(a.Id).Contains(b.Id));
                    if (militante == null) continue;
                    if (p.Esegui(new Azione(Io, TipoAzione.Affidare, militante.Id, b.Id)).Fatta)
                    {
                        dato = true;
                        break;
                    }
                }

                if (!dato) return;
            }
        }

        private static void Attivista(Partita p, List<Isolato> bersagli, bool conAssemblee, int riservaIncarichi = 20,
                                      bool insistente = false, bool vario = false)
        {
            Fazione io = p.Fazione(Io);
            if (insistente) bersagli = ConIlFuoco(p, bersagli); // T69
            if (!insistente) Affida(p, bersagli, vario ? 0 : riservaIncarichi); // T61, T69
            if (conAssemblee)
            {
                foreach (Isolato b in bersagli.Take(1))
                {
                    int partecipanti = b.Abitanti.Count(a => a.Conosce(Io) && !(SfidaDelRivale(p, bersagli) && a.Sostegno(Io) >= 99) // T71: solo chi puo' ancora cambiare
                        && (a.Sostegno(Io) >= p.Parametri.SogliaSostegnoAssemblea || a.Socievolezza >= p.Parametri.SocievolezzaAlta));
                    if (partecipanti >= 3) p.Esegui(Azione.Assemblea(Io, b.Id));
                }

                // A4 solo se tra i vicini che il militante sceglierebbe (V29) c'e' qualcuno di un isolato bersaglio.
                var dove = new HashSet<int>(bersagli.Select(b => b.Id));
                foreach (Abitante militante in p.Quartiere.Abitanti.Where(a => p.EMilitante(a, Io)).ToList())
                    if (io.Tempo > 0 && !SfidaDelRivale(p, bersagli) && Ascoltatori(p, militante).Any(a => dove.Contains(a.Isolato)))
                        p.Esegui(Azione.ChiedereAUnMilitante(Io, militante.Id));
            }

            int settimana = p.SettimanaInCorso;
            foreach (Isolato b in bersagli)
            {
                var indecisi = b.Abitanti.Where(a => !p.PosizioneDi(a).Segue(Io) && !Convinta(p, a))
                    .Where(a => !vario || !SentitaDaPoco(p, a)) // T69
                    .OrderBy(a => !insistente && Ripetuta(p, a) ? 1 : 0) // T69: con la regola accesa, prima chi non ha sentito da poco
                    .ThenBy(a => insistente && a.SettimanaParlato(Io) == settimana - 1 ? 0 : 1) // T69: prima le stesse di prima
                    .ThenBy(a => QuantoManca(p, a))
                    .ThenByDescending(a => a.Sostegno(Io)).ThenBy(a => a.Id).ToList();
                foreach (Abitante a in indecisi)
                {
                    do
                    {
                        if (io.Tempo == 0) return;
                        if (!p.Esegui(Azione.Parlare(Io, a.Id)).Fatta) break;
                    } while (p.Impostazioni.SenzaScadenza && !p.PosizioneDi(a).Segue(Io) && !Convinta(p, a)); // T71: finche' non passa
                }
            }
        }

        /// <summary>T69: con Parlare ripetuto acceso, una Parlare a lei renderebbe meno.</summary>
        private static bool Ripetuta(Partita p, Abitante a) => p.Parametri.ParlareRipetuto && SentitaDaPoco(p, a);

        /// <summary>T69: sentita nelle ultime 2 settimane (quelle di Parlare ripetuto, accesa o no).</summary>
        private static bool SentitaDaPoco(Partita p, Abitante a)
        {
            int ultima = a.SettimanaParlato(Io);
            return ultima > 0 && p.SettimanaInCorso - ultima <= p.Parametri.SettimaneParlareRipetuto;
        }

        /// <summary>T69, insistente: l'isolato scelto, finche' resta un bersaglio, poi il primo dell'ordine.</summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Partita, int[]> Fuoco =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Partita, int[]>();

        private static List<Isolato> ConIlFuoco(Partita p, List<Isolato> bersagli)
        {
            if (bersagli.Count == 0) return bersagli;
            int[] fuoco = Fuoco.GetValue(p, _ => new[] { -1 });
            if (!bersagli.Any(b => b.Id == fuoco[0])) fuoco[0] = bersagli[0].Id;
            return bersagli.OrderBy(b => b.Id == fuoco[0] ? 0 : 1).ToList(); // OrderBy e' stabile: gli altri restano in ordine
        }

        /// <summary>V29 visto da fuori: i conoscenti che non ti seguono, dal sostegno piu' alto, al massimo 3.</summary>
        private static IEnumerable<Abitante> Ascoltatori(Partita p, Abitante militante) =>
            p.Quartiere.Rete.Conoscenti(militante.Id).Select(id => p.Quartiere.Abitanti[id])
                .Where(a => !p.PosizioneDi(a).Segue(Io))
                .OrderByDescending(a => a.Sostegno(Io)).ThenBy(a => a.Id)
                .Take(p.Parametri.VicinDelMilitante) // V29: chi ascolta lo decide il militante
                .Where(a => !Convinta(p, a));

        /// <summary>
        /// T71, solo senza scadenza (dove servono tutti gli isolati): e' gia' a 100 con te ed e' divisa per l'altro; parlarle
        /// ancora non cambia niente, quindi il copione passa alle altre. Tra due attivisti la spinta conta anche a 100 (T36).
        /// </summary>
        private static bool Convinta(Partita p, Abitante a) =>
            p.Impostazioni.SenzaScadenza && !p.SpintaPiena && a.Sostegno(Io) >= 99;

        /// <summary>
        /// T71, solo senza scadenza: il primo bersaglio e' del rivale. Li' il tempo va tutto nel parlare con chi manca meno: i
        /// militanti scelgono da soli chi ascolta e si sprecherebbero.
        /// </summary>
        private static bool SfidaDelRivale(Partita p, List<Isolato> bersagli) =>
            p.Impostazioni.SenzaScadenza && bersagli.Count > 0 && bersagli[0].TenutoDa == Lui;

        /// <summary>
        /// T71: quanta spinta manca perche' segua te, contando la distanza dall'altro (T36): il copione comincia da chi manca
        /// meno. Con una durata sempre 0: l'ordine resta quello di prima.
        /// </summary>
        private static double QuantoManca(Partita p, Abitante a)
        {
            if (!p.Impostazioni.SenzaScadenza) return 0;
            double io = a.Sostegno(Io), lui = a.Sostegno(Lui), par = p.Parametri.SogliaSegue;
            double manca = System.Math.Max(0, par - io);
            if (!p.SpintaPiena || lui < par) return manca;
            double distanza = p.Parametri.DistanzaPerSeguire - (io - lui); // una spinta di 1 la chiude di 1,5; a 100 solo di mezzo
            double conTutti = System.Math.Min(100 - io, distanza / 1.5);
            return System.Math.Max(manca, conTutti + (distanza - 1.5 * conTutti) * 2);
        }

        /// <summary>
        /// T71, solo senza scadenza: dove il rivale tiene la gente con i suoi uomini, l'attivista prova a portargliene via uno
        /// nel primo bersaglio (la paura cala solo senza uomini).
        /// </summary>
        private static void PortaVia(Partita p, List<Isolato> ordine)
        {
            if (!p.Impostazioni.SenzaScadenza) return;
            foreach (Isolato b in ordine.Where(b => b.TenutoDa == Lui && b.Uomini(Lui) > 0).Take(1))
                p.Esegui(new Azione(Io, TipoAzione.PortareViaUnUomo, b.Id));
        }

        private static void Banda(Partita p, List<Isolato> bersagli)
        {
            Fazione io = p.Fazione(Io);
            if (io.Sospetto >= 50) p.Esegui(Azione.ComprareIlSilenzio(Io));
            while (io.Tempo > 0 && io.Denaro >= p.Parametri.CostoUomo + 2 * p.Parametri.StipendioUomo * (p.UominiTotali(Io) + 1)
                   && p.Esegui(Azione.Reclutare(Io)).Fatta) { } // fermento 5a: si ferma al limite degli uomini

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
        private static void BandaPrudente(Partita p, List<Isolato> bersagli, bool furba = false, bool conParchi = false, bool costruisce = false)
        {
            Fazione io = p.Fazione(Io);
            ParametriSimulazione par = p.Parametri;
            bool controAttivista = furba && p.Rivale == TipoRivale.AttivistaRivale && p.Fazione(Lui).InScena;

            // La furba contro l'attivista: sotto 40 quando lui agisce (dopo lo scatto: +1 per isolato presidiato, -2 di calo).
            double Sale() => p.Quartiere.Isolati.Count(b => b.Uomini(Io) > 0) * par.SospettoPresidio - par.CaloSospetto;
            double Molt() => 1 + (double)p.PalliniNotorieta(Io) / par.PalliniNotorieta;
            bool TroppoPerB6() => controAttivista ? io.Sospetto + Sale() >= 40 : io.Sospetto >= 50;
            bool TroppoPerB3() => controAttivista ? io.Sospetto + par.SospettoIntimidazione * Molt() + Sale() >= 40 : io.Sospetto >= 40;

            while (TroppoPerB6() && p.Esegui(Azione.ComprareIlSilenzio(Io)).Fatta) { }

            if (furba) MantieniSenzaScontri(p);
            else Mantieni(p, soloDovePiegati: false);
            foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.TenutoDa == Io))
                SpegneLaRivolta(p, b);

            if (conParchi && io.Denaro >= par.CostoParcoPagato + par.CostoSilenzio + par.StipendioUomo * p.UominiTotali(Io))
                UnParco(p, TipoAzione.ParcoAPagamento);
            if (costruisce) Costruisce(p, attivista: false, riserva: par.CostoSilenzio + par.StipendioUomo * p.UominiTotali(Io));

            // La prudente tiene da parte una B6 e due settimane di stipendi, la furba una settimana sola.
            int settimaneStipendi = furba ? 1 : 2;
            while (io.Tempo > 0 && io.Denaro >= par.CostoUomo + par.CostoSilenzio + settimaneStipendi * par.StipendioUomo * (p.UominiTotali(Io) + 1)
                   && p.Esegui(Azione.Reclutare(Io)).Fatta) { } // fermento 5a

            // La furba entra dove c'e' l'altro solo con piu' uomini di lui.
            bool Entra(Isolato b) => !furba || b.Uomini(Lui) == 0 || b.Uomini(Io) + io.UominiNonAssegnati > b.Uomini(Lui);
            Isolato bersaglio = bersagli.FirstOrDefault(b => Entra(b) && (b.Uomini(Io) > 0
                || io.UominiNonAssegnati > 0
                   && p.PuoFare(Azione.Presidiare(Io, Azione.NonAssegnati, b.Id, io.UominiNonAssegnati)) == MotivoRifiuto.Nessuno));
            if (bersaglio == null) return;
            if (io.UominiNonAssegnati > 0)
                p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, bersaglio.Id, io.UominiNonAssegnati));

            // Nell'isolato col pizzo dell'altro la B3 comincia con uno scontro (V38).
            bool pizzoAltrui = bersaglio.PizzoAttivo && bersaglio.TenutoDa == Lui && bersaglio.Uomini(Lui) > 0;
            if (furba && pizzoAltrui && bersaglio.Uomini(Io) <= bersaglio.Uomini(Lui)) return;

            var daPiegare = bersaglio.Abitanti.Where(a => !p.PosizioneDi(a).StaCon(Io))
                .OrderByDescending(a => a.Prudenza).ThenBy(a => a.Id).ToList();
            foreach (Abitante a in daPiegare)
            {
                if (io.Tempo == 0 || TroppoPerB3()) return;
                if (!p.Esegui(Azione.Intimidire(Io, a.Id)).Fatta) return;
            }
        }

        /// <summary>Come Mantieni, ma un uomo solo non va dove l'altro ne ha: ne manda uno in piu' di lui, se li ha.</summary>
        private static void MantieniSenzaScontri(Partita p)
        {
            Fazione io = p.Fazione(Io);
            foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.TenutoDa == Io))
            {
                int suoi = b.Uomini(Lui);
                if (b.Uomini(Io) == 0 && io.UominiNonAssegnati > suoi)
                    p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, b.Id, suoi + 1));
                else if (b.Uomini(Io) > suoi + 1)
                    p.Esegui(Azione.Presidiare(Io, b.Id, Azione.NonAssegnati, b.Uomini(Io) - (suoi + 1)));

                if (!b.PizzoAttivo) p.Esegui(Azione.ChiedereIlPizzo(Io, b.Id));
            }
        }

        private static void ParcoConIVicini(Partita p) => UnParco(p, TipoAzione.ParcoConIVicini);

        /// <summary>Parte 3: la quota nei tuoi isolati secondo il copione (normale per gli altri copioni).</summary>
        private static void Quote(Partita p, Copione copione)
        {
            foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.TenutoDa == Io))
            {
                Quota quota;
                switch (copione)
                {
                    case Copione.AttivistaQuotaAlta:
                    case Copione.BandaQuotaAlta: quota = Quota.Alta; break;
                    case Copione.AttivistaQuotaNessuna:
                    case Copione.BandaQuotaNessuna: quota = Quota.Nessuna; break;
                    case Copione.AttivistaQuotaVariabile:
                    case Copione.BandaQuotaVariabile:
                        int con = b.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Io));
                        bool inBilico = con * 100 < 70 * b.Abitanti.Count || b.Uomini(Lui) > 0;
                        quota = inBilico ? Quota.Nessuna : p.Fazione(Io).Denaro < 60 ? Quota.Alta : Quota.Normale;
                        break;
                    default: return;
                }

                var azione = Azione.CambiaQuota(Io, b.Id, quota);
                if (p.PuoFare(azione) == MotivoRifiuto.Nessuno) p.Esegui(azione);
            }
        }

        /// <summary>
        /// Parte 3: risponde alla richiesta, poi un edificio alla volta dove serve di piu'. L'attivista con i vicini se
        /// puo', la banda a pagamento; dopo aver pagato restano almeno <paramref name="riserva"/> crediti (40 se non detto).
        /// </summary>
        private static void Costruisce(Partita p, bool attivista, int? riserva = null)
        {
            if (!p.Parametri.Costruire && !p.Parametri.RichiestePossibili) return;
            int tiene = riserva ?? 40;
            Fazione io = p.Fazione(Io);
            int settimana = p.SettimanaInCorso;

            bool Prova(Azione azione)
            {
                if (Escluso(azione)) return false; // fermento 5d: per le misure
                if (p.PuoFare(azione) != MotivoRifiuto.Nessuno || io.Denaro - p.CostoDi(azione.Tipo).Denaro < tiene) return false;
                return p.Esegui(azione).Fatta;
            }

            // L'attivista paga se i crediti bastano (una mezza giornata invece di sei), se no con i vicini; la banda paga.
            bool Edificio(TipoAzione vicini, TipoAzione pagato, int isolato) =>
                Prova(Azione.Costruisci(Io, pagato, isolato)) || (attivista && Prova(Azione.Costruisci(Io, vicini, isolato)));

            Richiesta richiesta = p.RichiestaAperta(Io);
            if (richiesta != null)
            {
                int dove = richiesta.Isolato;
                bool fatta;
                switch (richiesta.Voce)
                {
                    case VoceRichiesta.Ambulatorio: fatta = Edificio(TipoAzione.AmbulatorioConIVicini, TipoAzione.AmbulatorioAPagamento, dove); break;
                    case VoceRichiesta.Clinica: fatta = Edificio(TipoAzione.ClinicaConIVicini, TipoAzione.ClinicaAPagamento, dove); break;
                    case VoceRichiesta.Scuola: fatta = Edificio(TipoAzione.ScuolaConIVicini, TipoAzione.ScuolaAPagamento, dove); break;
                    case VoceRichiesta.Parco:
                        fatta = Prova(Azione.ParcoAPagamento(Io, dove)) || (attivista && Prova(Azione.ParcoConIVicini(Io, dove))); break;
                    case VoceRichiesta.Polizia: fatta = Prova(Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, dove)); break;
                    default: fatta = Prova(Azione.CambiaQuota(Io, dove, Quota.Normale)); break;
                }

                if (!fatta && richiesta.Scadenza - settimana <= 1) Prova(Azione.Prometti(Io, dove));
            }

            bool cantiere = p.Quartiere.Isolati.Any(b => b.Edifici.Any(e =>
                (e.Di == Io && !e.Pronto(settimana)) || (e.ClinicaDi == Io && e.ClinicaInCantiere(settimana))));
            if (cantiere || !p.Parametri.Costruire) return;

            // Dove serve di piu': la voce piu' lontana dalla soglia (60 per l'attivista, che ha piu' crediti; per la banda
            // quella delle richieste).
            double soglia = attivista ? 60 : p.Parametri.SogliaRichiesta;
            var candidati = new List<(double Bisogno, TipoAzione Vicini, TipoAzione Pagato, int Isolato)>();
            foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.TenutoDa == Io).OrderBy(b => b.Id))
            {
                Edificio ambulatorio = b.Edificio(TipoEdificio.Ambulatorio);
                if (ambulatorio == null)
                    candidati.Add((soglia - b.Salute, TipoAzione.AmbulatorioConIVicini, TipoAzione.AmbulatorioAPagamento, b.Id));
                else if (ambulatorio.ClinicaProntaDa == 0)
                    candidati.Add((soglia - b.Salute, TipoAzione.ClinicaConIVicini, TipoAzione.ClinicaAPagamento, b.Id));
                if (b.Edificio(TipoEdificio.Scuola) == null)
                    candidati.Add((soglia - b.Coesione, TipoAzione.ScuolaConIVicini, TipoAzione.ScuolaAPagamento, b.Id));
                if (attivista && p.Rivale == TipoRivale.BandaDelMercato)
                    candidati.Add((p.PauraMedia(b, Lui) - p.Parametri.PauraRichiestaPolizia, TipoAzione.PostoDiPolizia, TipoAzione.PostoDiPolizia, b.Id));
            }

            foreach (var c in candidati.Where(c => c.Bisogno > 0).OrderByDescending(c => c.Bisogno))
                if (Edificio(c.Vicini, c.Pagato, c.Isolato)) return;
        }

        /// <summary>Un cantiere alla volta: il primo isolato tuo senza parco, dalla qualita' piu' bassa, dove si puo' fare.</summary>
        private static void UnParco(Partita p, TipoAzione tipo, bool soloAlConfine = false)
        {
            int settimana = p.SettimanaInCorso;
            if (p.Quartiere.Isolati.Any(b => b.ParcoDi == Io && b.Parco(settimana) == StatoParco.Cantiere)) return;
            bool AlConfine(Isolato b) => p.Quartiere.Isolati.Any(v => Rete.Confinanti(b.Id, v.Id) && v.TenutoDa != Io);
            Isolato dove = p.Quartiere.Isolati
                .Where(b => b.TenutoDa == Io && b.Parco(settimana) == StatoParco.Nessuno && (!soloAlConfine || AlConfine(b)))
                .OrderBy(b => b.Qualita).ThenBy(b => b.Id)
                .FirstOrDefault(b => p.PuoFare(new Azione(Io, tipo, b.Id)) == MotivoRifiuto.Nessuno);
            if (dove != null) p.Esegui(new Azione(Io, tipo, dove.Id));
        }

        /// <summary>A6 quando c'e' un testimone: il seguace nell'isolato piu' coeso (li' la B5 fa contraccolpo).</summary>
        private static void Denuncia(Partita p)
        {
            Abitante testimone = p.Quartiere.Abitanti
                .Where(a => p.PuoFare(Azione.Denunciare(Io, a.Id)) == MotivoRifiuto.Nessuno)
                .OrderByDescending(a => p.Quartiere.Isolati[a.Isolato].Coesione).ThenBy(a => a.Id).FirstOrDefault();
            if (testimone != null) p.Esegui(Azione.Denunciare(Io, testimone.Id));
        }

        /// <summary>
        /// A5 dove la banda minaccia: un tuo isolato (o il primo bersaglio) dove ha uomini o che la sua voce annuncia,
        /// se non sarebbe respinta (suoi uomini non piu' dei tuoi militanti). Al massimo una a settimana.
        /// Con <paramref name="anchePerIDivisi"/> contano anche i divisi con sostegno verso di te almeno SogliaSegue.
        /// </summary>
        private static void Difesa(Partita p, List<Isolato> bersagli, bool anchePerIDivisi = false)
        {
            bool Sostiene(Abitante a) => p.PosizioneDi(a).Segue(Io)
                || anchePerIDivisi && p.PosizioneDi(a).Tipo == TipoPosizione.Diviso && a.Sostegno(Io) >= p.Parametri.SogliaSegue;

            if (p.Rivale != TipoRivale.BandaDelMercato || !p.Fazione(Lui).InScena) return;
            int settimana = p.SettimanaInCorso;
            Voce voce = p.Voci.LastOrDefault();
            int? annunciato = voce != null && voce.Settimana >= settimana - 2 ? Probabile(p, voce) : (int?)null;

            Isolato scelto = p.Quartiere.Isolati.Where(b => b.TenutoDa == Io).Concat(bersagli.Take(1))
                .Where(b => (b.Uomini(Lui) > 0 || annunciato == b.Id) && !b.DifesoDa(Io, settimana)
                            && b.Abitanti.Any(Sostiene)
                            && b.Uomini(Lui) <= b.Abitanti.Count(a => p.EMilitante(a, Io)))
                .OrderByDescending(b => b.Abitanti.Count(Sostiene)).ThenBy(b => b.Id)
                .FirstOrDefault();
            if (scelto != null) p.Esegui(Azione.OrganizzareLaDifesa(Io, scelto.Id));
        }

        /// <summary>
        /// Rivale vivo 1d: tra gli isolati che la voce nomina (in ordine di id), come farebbe il giocatore senza sapere
        /// quello vero: il suo con la quota piu' bassa di chi lo segue; se nessuno e' suo, il primo.
        /// </summary>
        internal static int Probabile(Partita p, Voce voce)
        {
            IReadOnlyList<int> possibili = voce.Possibili;
            int? scelto = null;
            double quotaMinima = double.MaxValue;
            foreach (int id in possibili)
            {
                Isolato b = p.Quartiere.Isolati[id];
                if (b.TenutoDa != Io) continue;
                double quota = (double)b.Abitanti.Count(a => p.PosizioneDi(a).Segue(Io)) / b.Abitanti.Count;
                if (quota < quotaMinima)
                {
                    quotaMinima = quota;
                    scelto = id;
                }
            }

            return scelto ?? possibili[0];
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
