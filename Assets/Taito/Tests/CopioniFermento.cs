using System.Collections.Generic;
using System.Linq;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Fermento, parte 5d: i copioni che usano le novita' (feste, volantini, collaboratori, edifici nuovi, attivita',
    /// covo, copertura, corruzione) e le loro varianti per controllare che nessuna scelta sia sempre la migliore.
    /// </summary>
    internal static partial class Copioni
    {
        /// <summary>
        /// Per le misure (vantaggio di chi costruisce, edificio per edificio): gli edifici che i copioni non costruiscono.
        /// Vuoto di solito; si cambia solo prima di una serie di partite.
        /// </summary>
        internal static readonly HashSet<TipoEdificio> EdificiEsclusi = new HashSet<TipoEdificio>();

        private static bool Escluso(Azione azione) =>
            EdificiEsclusi.Count > 0 && azione.Tipo != TipoAzione.ParcoConIVicini && azione.Tipo != TipoAzione.ParcoAPagamento
            && azione.Tipo != TipoAzione.CambiareQuota && azione.Tipo != TipoAzione.Promettere && EdificiEsclusi.Contains(Partita.EdificioDi(azione.Tipo));

        /// <summary>Le scelte di un copione della parte 5.</summary>
        private sealed record Stile
        {
            /// <summary>Volantini in tutti i bersagli e nei tuoi isolati, non solo nel primo bersaglio.</summary>
            public bool VolantiniOvunque { get; init; }

            /// <summary>Un collaboratore in ogni isolato tuo (fino al limite), non uno solo.</summary>
            public bool CollaboratoriOvunque { get; init; }

            /// <summary>Sempre la scuola per prima, in ogni isolato, invece di cio' che serve di piu'.</summary>
            public bool StessoEdificio { get; init; }

            /// <summary>Solo edifici piccoli (true), solo interi (false), o piccoli quando i crediti non bastano (null).</summary>
            public bool? Piccoli { get; init; }

            /// <summary>Quali attivita' apre: tutte e due a turno (null), solo commercio, solo artigianato.</summary>
            public Ramo? Ramo { get; init; }

            /// <summary>Non costruisce edifici (il parco si'): per misurare il vantaggio di chi costruisce.</summary>
            public bool NonCostruisce { get; init; }

            /// <summary>T69: parla con le stesse persone dello stesso isolato e non affida (<see cref="Copione.AttivistaInsistente"/>).</summary>
            public bool Insistente { get; init; }

            /// <summary>T69: evita chi ha sentito da poco e affida appena puo' (<see cref="Copione.AttivistaVario"/>).</summary>
            public bool Vario { get; init; }
        }

        private static Stile StileDi(Copione copione)
        {
            switch (copione)
            {
                case Copione.AttivistaVolantiniOvunque: return new Stile { VolantiniOvunque = true };
                case Copione.AttivistaCollaboratoriOvunque: return new Stile { CollaboratoriOvunque = true };
                case Copione.AttivistaStessoEdificio: return new Stile { StessoEdificio = true };
                case Copione.AttivistaInsistente: return new Stile { Insistente = true };
                case Copione.AttivistaVario: return new Stile { Vario = true };
                case Copione.AttivistaSoloPiccoli: return new Stile { Piccoli = true };
                case Copione.AttivistaSoloInteri: return new Stile { Piccoli = false };
                case Copione.AttivistaNonCostruisce:
                case Copione.BandaNonCostruisce: return new Stile { NonCostruisce = true };
                case Copione.ImprenditoreCommercio: return new Stile { Ramo = Simulazione.Ramo.Commercio };
                case Copione.ImprenditoreArtigianato: return new Stile { Ramo = Simulazione.Ramo.Artigianato };
                default: return new Stile();
            }
        }

        /// <summary>I copioni della parte 5; falso se il copione non e' uno di questi.</summary>
        private static bool GiocaFermento(Partita p, Copione copione, List<Isolato> bersagli)
        {
            Stile stile = StileDi(copione);
            switch (copione)
            {
                case Copione.AttivistaFermento:
                case Copione.AttivistaFermentoQuotaAlta:
                case Copione.AttivistaVolantiniOvunque:
                case Copione.AttivistaCollaboratoriOvunque:
                case Copione.AttivistaStessoEdificio:
                case Copione.AttivistaSoloPiccoli:
                case Copione.AttivistaSoloInteri:
                case Copione.AttivistaNonCostruisce:
                case Copione.AttivistaInsistente:
                case Copione.AttivistaVario:
                    AttivistaFermento(p, bersagli, stile, copione == Copione.AttivistaFermentoQuotaAlta, conAttivita: false);
                    return true;
                case Copione.Attende:
                    if (p.IsolatiTenuti(Io) >= p.Parametri.IsolatiPerVittoria) Difesa(p, PerCoesione(bersagli, true));
                    else AttivistaFermento(p, bersagli, stile, false, conAttivita: true);
                    return true;
                case Copione.AttivistaImprenditore:
                    AttivistaFermento(p, bersagli, stile, false, conAttivita: true);
                    return true;
                case Copione.AttivistaPolizia:
                    PostoDiPoliziaSubito(p);
                    AttivistaFermento(p, bersagli, stile, false, conAttivita: false);
                    return true;
                case Copione.BandaFermento:
                case Copione.BandaNonCostruisce:
                    BandaFermento(p, bersagli, stile);
                    return true;
                case Copione.AttivistaOpera:
                    if (OperaDaParte(p))
                    {
                        int daParte = System.Math.Min(p.Fazione(Io).Denaro, p.Parametri.CostoOpera);
                        p.Fazione(Io).Denaro -= daParte; // il copione non vede i crediti messi da parte
                        try { AttivistaFermento(p, bersagli, stile, false, conAttivita: false); }
                        finally { p.Fazione(Io).Denaro += daParte; }
                    }
                    else AttivistaFermento(p, bersagli, stile, false, conAttivita: false);
                    return true;
                case Copione.BandaCheSiSposta:
                    BandaFermento(p, SiSposta(p, PerCoesione(bersagli, false)), stile);
                    return true;
                case Copione.Imprenditore:
                case Copione.ImprenditoreCommercio:
                case Copione.ImprenditoreArtigianato:
                    Imprenditore(p, bersagli, stile);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// T58: dalla meta' della partita, finche' l'opera non e' fatta: prova a farla; vero se resta da fare (e allora i
        /// crediti si mettono da parte).
        /// </summary>
        private static bool OperaDaParte(Partita p)
        {
            if (!p.Parametri.OperaDelQuartiere || p.Fazione(Io).OperaFatta || p.SettimanaInCorso < p.SettimanaDellOpera) return false;
            foreach (TipoAzione tipo in new[] { TipoAzione.OperaPiazza, TipoAzione.OperaPoliambulatorio, TipoAzione.OperaMercatoCoperto })
                foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.TenutoDa == Io))
                {
                    Azione azione = Azione.Costruisci(Io, tipo, b.Id);
                    if (p.PuoFare(azione) == MotivoRifiuto.Nessuno && p.Esegui(azione).Fatta) return false;
                }

            return true;
        }

        // ------------------------------------------------------------------ attivista

        private static void AttivistaFermento(Partita p, List<Isolato> bersagli, Stile stile, bool quotaAlta, bool conAttivita)
        {
            List<Isolato> ordine = PerCoesione(bersagli, true);
            Denuncia(p);
            Difesa(p, ordine);
            PortaVia(p, ordine); // T71
            if (quotaAlta) Quote(p, Copione.AttivistaQuotaAlta);
            Scioperi(p);
            ParcoConIVicini(p);
            if (!stile.NonCostruisce) CostruisceFermento(p, stile, attivista: true, riserva: 40);
            if (conAttivita) ApreAttivita(p, ordine, stile, soloNeiTuoi: true);
            Festa(p, ordine);
            Volantini(p, ordine, stile.VolantiniOvunque);
            Collaboratori(p, stile.CollaboratoriOvunque);
            if (conAttivita) Assume(p);
            Attivista(p, ordine, true, insistente: stile.Insistente, vario: stile.Vario);
        }

        /// <summary>
        /// T50: se nel quartiere non c'e' ancora un posto di polizia e la banda ha uomini in un tuo isolato, lo apre (a
        /// pagamento) nel tuo isolato con piu' paura della banda, se dopo restano 40 crediti.
        /// </summary>
        private static void PostoDiPoliziaSubito(Partita p)
        {
            if (p.PostoDiPolizia(out _) != null || p.Rivale != TipoRivale.BandaDelMercato) return;
            var miei = p.Quartiere.Isolati.Where(b => b.TenutoDa == Io).ToList();
            if (!miei.Any(b => b.Uomini(Lui) > 0)) return;
            foreach (Isolato b in miei.OrderByDescending(b => p.PauraMedia(b, Lui)).ThenBy(b => b.Id))
            {
                Azione azione = Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, b.Id);
                if (p.PuoFare(azione) == MotivoRifiuto.Nessuno && p.Fazione(Io).Denaro - p.CostoDi(azione).Denaro >= 40)
                {
                    p.Esegui(azione);
                    return;
                }
            }
        }

        /// <summary>Una festa a settimana dove almeno 3 stanno con te: il primo bersaglio, poi il tuo isolato piu' in bilico.</summary>
        private static void Festa(Partita p, List<Isolato> ordine)
        {
            Fazione io = p.Fazione(Io);
            if (io.Denaro - p.Parametri.CostoFesta < 60) return;
            // T71, solo senza scadenza: contro un isolato del rivale niente feste dove stanno gia' quasi tutti con te.
            bool sfida = SfidaDelRivale(p, ordine);
            IEnumerable<Isolato> dove = ordine.Take(1).Concat(p.Quartiere.Isolati.Where(b => b.TenutoDa == Io)
                .OrderBy(b => b.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Io))).ThenBy(b => b.Id));
            foreach (Isolato b in dove)
                if (!(sfida && b.TenutoDa == Io && b.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Io)) * 100 >= 70 * b.Abitanti.Count)
                    && p.PuoFare(new Azione(Io, TipoAzione.FestaDiQuartiere, b.Id)) == MotivoRifiuto.Nessuno)
                {
                    p.Esegui(new Azione(Io, TipoAzione.FestaDiQuartiere, b.Id));
                    return;
                }
        }

        private static void Volantini(Partita p, List<Isolato> ordine, bool ovunque)
        {
            IEnumerable<Isolato> dove = ovunque
                ? ordine.Concat(p.Quartiere.Isolati.Where(b => b.TenutoDa == Io))
                : ordine.Take(1);
            foreach (Isolato b in dove)
            {
                if (p.Fazione(Io).Denaro < 50) return;
                var azione = new Azione(Io, TipoAzione.Volantini, b.Id);
                if (p.PuoFare(azione) == MotivoRifiuto.Nessuno) p.Esegui(azione);
            }
        }

        /// <summary>Un collaboratore (convincere) nel tuo isolato con meno gente con te; con "ovunque" in ognuno.</summary>
        private static void Collaboratori(Partita p, bool ovunque)
        {
            if (!p.Parametri.CollaboratoriPossibili || p.Fazione(Io).Denaro < 80) return;
            bool giaUno = p.Quartiere.Abitanti.Any(a => p.CollaboratoreDi(a.Id)?.Di == Io);
            if (giaUno && !ovunque) return;
            foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.TenutoDa == Io)
                         .OrderBy(b => b.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Io))).ThenBy(b => b.Id))
            {
                Abitante chi = b.Abitanti.Where(a => p.EMilitante(a, Io) || a.LavoraPer == Io).OrderBy(a => a.Id)
                    .FirstOrDefault(a => p.PuoFare(Nomina(a.Id)) == MotivoRifiuto.Nessuno);
                if (chi == null) continue;
                p.Esegui(Nomina(chi.Id));
                if (!ovunque) return;
            }

            Azione Nomina(int id) => new Azione(Io, TipoAzione.NominareCollaboratore, id, Quanti: (int)OrdineCollaboratore.Convincere);
        }

        // ------------------------------------------------------------------ edifici

        /// <summary>
        /// Risponde alla richiesta, poi un cantiere alla volta nei tuoi isolati: ambulatorio, scuola, centro sociale, mensa
        /// dove servono di piu' (con <see cref="Stile.StessoEdificio"/> sempre prima la scuola); la banda anche il covo.
        /// </summary>
        private static void CostruisceFermento(Partita p, Stile stile, bool attivista, int riserva)
        {
            Costruisce(p, attivista, riserva); // richieste, ambulatorio, clinica, scuola, polizia come prima
            Fazione io = p.Fazione(Io);
            int settimana = p.SettimanaInCorso;
            bool cantiere = p.Quartiere.Isolati.Any(b => b.Edifici.Any(e =>
                (e.Di == Io && !e.Pronto(settimana)) || (e.ClinicaDi == Io && e.ClinicaInCantiere(settimana))));
            if (cantiere || !p.Parametri.Costruire) return;

            bool Prova(TipoAzione tipo, int isolato)
            {
                foreach (bool piccolo in stile.Piccoli is bool solo ? new[] { solo } : new[] { false, true })
                {
                    Azione azione = Azione.Costruisci(Io, tipo, isolato, piccolo: piccolo);
                    if (Escluso(azione)) return false;
                    if (p.PuoFare(azione) == MotivoRifiuto.Nessuno && io.Denaro - p.CostoDi(azione).Denaro >= riserva)
                        return p.Esegui(azione).Fatta;
                }

                return false;
            }

            bool Edificio(TipoAzione vicini, TipoAzione pagato, int isolato) => Prova(pagato, isolato) || (attivista && Prova(vicini, isolato));

            var miei = p.Quartiere.Isolati.Where(b => b.TenutoDa == Io).OrderBy(b => b.Id).ToList();
            if (stile.StessoEdificio)
            {
                foreach (Isolato b in miei)
                    if (b.Edificio(TipoEdificio.Scuola) == null && Edificio(TipoAzione.ScuolaConIVicini, TipoAzione.ScuolaAPagamento, b.Id)) return;
            }

            if (!attivista)
            {
                // La banda: solo il covo (3 uomini in piu', paura nei confinanti), nell'isolato con piu' suoi uomini.
                if (miei.All(b => b.Edificio(TipoEdificio.Covo) == null))
                    foreach (Isolato b in miei.OrderByDescending(b => b.Uomini(Io)).ThenBy(b => b.Id))
                        if (Prova(TipoAzione.Covo, b.Id)) return;
                return;
            }

            var candidati = new List<(double Bisogno, TipoAzione Vicini, TipoAzione Pagato, int Isolato)>();
            foreach (Isolato b in miei)
            {
                if (b.Edificio(TipoEdificio.CentroSociale) == null)
                    candidati.Add((60 - b.Coesione, TipoAzione.CentroSocialeConIVicini, TipoAzione.CentroSocialeAPagamento, b.Id));
                if (b.Edificio(TipoEdificio.Mensa) == null)
                    candidati.Add((60 - b.Salute, TipoAzione.MensaConIVicini, TipoAzione.MensaAPagamento, b.Id));
            }

            foreach (var c in candidati.Where(c => c.Bisogno > 0).OrderByDescending(c => c.Bisogno).ThenBy(c => c.Isolato))
                if (Edificio(c.Vicini, c.Pagato, c.Isolato)) return;
        }

        // ------------------------------------------------------------------ banda

        /// <summary>
        /// La banda furba con i parchi che costruisce davvero: risponde alle richieste e apre ambulatorio, clinica o scuola
        /// dove servono (come BandaCostruttrice), poi il covo; corrompe il posto di polizia che le da' fastidio. La
        /// copertura no: con il pizzo ogni attivita' da' sospetto (V112), e alla banda il silenzio costa piu' dei 4 crediti.
        /// </summary>
        private static void BandaFermento(Partita p, List<Isolato> bersagli, Stile stile)
        {
            ParametriSimulazione par = p.Parametri;
            Fazione io = p.Fazione(Io);
            int riserva = par.CostoSilenzio + par.StipendioUomo * p.UominiTotali(Io);
            if (!stile.NonCostruisce) CostruisceFermento(p, stile, attivista: false, riserva: riserva);

            bool polizia = p.Quartiere.Isolati.Any(b => p.Aperto(b, TipoEdificio.Polizia)
                                                       && (b.TenutoDa == Io || bersagli.Take(1).Any(x => x.Id == b.Id)));
            if (polizia && p.PoliziaCorrottaDa != Io && io.Denaro - par.CostoCorrompere >= riserva
                && p.PuoFare(Azione.Corrompere(Io)) == MotivoRifiuto.Nessuno)
                p.Esegui(Azione.Corrompere(Io));

            Affida(p, PerCoesione(bersagli, false), riserva + 40); // T61: solo con i crediti degli uomini al sicuro
            BandaPrudente(p, PerCoesione(bersagli, false), furba: true, conParchi: true);
        }

        /// <summary>Rivale vivo 7: dove la banda del copione ha lasciato perdere, e da quando controlla il primo bersaglio.</summary>
        private sealed class Spostamenti
        {
            public int Bersaglio = -1, Da, Mancavano;
            public readonly Dictionary<int, int> VietatoFinoA = new Dictionary<int, int>();
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Partita, Spostamenti> TabellaSpostamenti =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Partita, Spostamenti>();

        /// <summary>Quanta gente manca per tenere l'isolato (la soglia di conquista meno chi sta con te).</summary>
        private static int GenteCheManca(Partita p, Isolato b)
        {
            int serve = (b.Abitanti.Count * p.Parametri.PercentualeConquista + 99) / 100;
            return System.Math.Max(0, serve - b.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Io)));
        }

        /// <summary>
        /// I bersagli senza quelli lasciati. Ogni 3 settimane sul primo: se la gente che manca non e' diminuita, ritira gli
        /// uomini e lo lascia per 6 settimane (come il piano del rivale).
        /// </summary>
        private static List<Isolato> SiSposta(Partita p, List<Isolato> ordine)
        {
            Spostamenti s = TabellaSpostamenti.GetOrCreateValue(p);
            int settimana = p.SettimanaInCorso;
            for (int giro = 0; giro < ordine.Count; giro++)
            {
                List<Isolato> liberi = ordine.Where(b => !(s.VietatoFinoA.TryGetValue(b.Id, out int fino) && settimana < fino)).ToList();
                Isolato primo = liberi.FirstOrDefault();
                if (primo == null) return liberi;
                int mancano = GenteCheManca(p, primo);
                if (primo.Id != s.Bersaglio)
                {
                    s.Bersaglio = primo.Id;
                    s.Da = settimana;
                    s.Mancavano = mancano;
                    return liberi;
                }

                if (settimana - s.Da < 3) return liberi;
                if (mancano < s.Mancavano)
                {
                    s.Da = settimana;
                    s.Mancavano = mancano;
                    return liberi;
                }

                s.VietatoFinoA[primo.Id] = settimana + 6;
                s.Bersaglio = -1;
                if (primo.Uomini(Io) > 0 && primo.TenutoDa != Io)
                    p.Esegui(Azione.Presidiare(Io, primo.Id, Azione.NonAssegnati, primo.Uomini(Io)));
            }

            return ordine;
        }

        // ------------------------------------------------------------------ imprenditore

        /// <summary>
        /// L'imprenditore: apre attivita' nei bersagli e nei suoi isolati, le ingrandisce (prima di tutto il resto), assume
        /// chi abita li', prende clienti, risolve gli scioperi pagando; parla con chi lavora per lui e sta passando
        /// all'altro; costruisce a pagamento solo quando e' ricco; con il tempo che resta parla nei bersagli.
        /// </summary>
        private static void Imprenditore(Partita p, List<Isolato> bersagli, Stile stile)
        {
            List<Isolato> ordine = PerCoesione(bersagli, true);
            Denuncia(p);
            Difesa(p, ordine);
            PortaVia(p, ordine); // T71
            Scioperi(p);
            ApreAttivita(p, ordine, stile, soloNeiTuoi: false);
            Assume(p);
            TieneIDipendenti(p);
            if (p.Fazione(Io).Denaro >= 300) CostruisceFermento(p, stile, attivista: true, riserva: 200);
            Collaboratori(p, false);
            Attivista(p, ordine, false, riservaIncarichi: 100); // T61: i crediti servono prima alle attivita'
        }

        /// <summary>Nei tuoi isolati e dove hai dipendenti: parla con chi lavora per te e non ti segue, dal sostegno all'altro piu' alto.</summary>
        private static void TieneIDipendenti(Partita p)
        {
            Fazione io = p.Fazione(Io);
            foreach (Abitante a in p.Quartiere.Abitanti.Where(a => a.Impiego != Impiego.Nessuno && a.ImpiegoDi == Io && !p.PosizioneDi(a).Segue(Io))
                         .OrderBy(a => Ripetuta(p, a) ? 1 : 0) // T69: con la regola accesa, prima chi non ha sentito da poco
                         .ThenByDescending(a => a.Sostegno(Lui)).ThenBy(a => a.Id).ToList())
            {
                if (io.Tempo == 0) return;
                p.Esegui(Azione.Parlare(Io, a.Id));
            }
        }

        /// <summary>
        /// Ingrandisce dove puo' (dal livello piu' alto); poi apre un'attivita' nuova a settimana, nei tuoi isolati e (se
        /// non solo nei tuoi) nei bersagli. Se un ingrandimento aspetta solo i crediti, non apre niente: li mette da parte.
        /// </summary>
        private static void ApreAttivita(Partita p, List<Isolato> ordine, Stile stile, bool soloNeiTuoi)
        {
            Fazione io = p.Fazione(Io);
            int settimana = p.SettimanaInCorso;
            bool aspetta = false;
            foreach (Attivita a in p.TutteLeAttivita().Where(a => a.Di == Io).OrderByDescending(a => a.Livello).ThenBy(a => a.Id).ToList())
            {
                var cresci = Azione.Ingrandisci(Io, a.Isolato, a.Id);
                MotivoRifiuto motivo = p.PuoFare(cresci);
                if (motivo == MotivoRifiuto.Nessuno && io.Denaro - p.CostoDi(cresci).Denaro >= 20) p.Esegui(cresci);
                else if (motivo == MotivoRifiuto.Nessuno || motivo == MotivoRifiuto.DenaroInsufficiente) aspetta = true;
            }

            if (aspetta && !soloNeiTuoi) return;
            var dove = p.Quartiere.Isolati.Where(b => b.TenutoDa == Io).OrderBy(b => b.Id).ToList();
            if (!soloNeiTuoi) dove = dove.Concat(ordine).ToList();
            // Un ramo per isolato: il supermercato prende tutte le caselle, quindi il commercio ci sta da solo; dove non c'e'
            // ancora niente, il ramo dello stile o, a turno, quello che manca di piu'.
            int isolatiCommercio = p.Quartiere.Isolati.Count(b => b.Attivita.Any(a => a.Di == Io && a.Ramo == Ramo.Commercio));
            int isolatiArtigianato = p.Quartiere.Isolati.Count(b => b.Attivita.Any(a => a.Di == Io && a.Ramo == Ramo.Artigianato));
            foreach (Isolato b in dove)
            {
                Attivita gia = b.Attivita.FirstOrDefault(a => a.Di == Io);
                Ramo ramo = gia?.Ramo ?? stile.Ramo ?? (isolatiCommercio <= isolatiArtigianato ? Ramo.Commercio : Ramo.Artigianato);
                if (gia != null && ramo == Ramo.Commercio) continue;
                Azione apri = ramo == Ramo.Commercio ? Azione.ApriBancarella(Io, b.Id) : Azione.ApriBottega(Io, b.Id);
                if (p.PuoFare(apri) != MotivoRifiuto.Nessuno || io.Denaro - p.CostoDi(apri).Denaro < 60) continue;
                p.Esegui(apri);
                return;
            }
        }

        /// <summary>Assume chi abita accanto alle tue attivita' (chi ti sostiene di piu' prima), poi prende clienti.</summary>
        private static void Assume(Partita p)
        {
            Fazione io = p.Fazione(Io);
            int settimana = p.SettimanaInCorso;
            foreach (Attivita a in p.TutteLeAttivita().Where(a => a.Di == Io && a.Pronta(settimana)).OrderBy(a => a.Id).ToList())
            {
                Isolato b = p.Quartiere.Isolati[a.Isolato];
                foreach (Abitante chi in b.Abitanti.OrderByDescending(x => x.Sostegno(Io) - x.Sostegno(Lui)).ThenBy(x => x.Id))
                {
                    if (io.Tempo == 0) return;
                    if (p.PuoFare(Azione.Assumi(Io, chi.Id, a.Id)) == MotivoRifiuto.Nessuno) p.Esegui(Azione.Assumi(Io, chi.Id, a.Id));
                }

                if (a.LivelloPronto(settimana) < 3 || io.Denaro < 100) continue;
                foreach (Abitante chi in p.Quartiere.Abitanti.Where(x => Rete.Confinanti(x.Isolato, a.Isolato)).OrderBy(x => x.Id))
                    if (p.PuoFare(Azione.Cliente(Io, chi.Id, a.Id)) == MotivoRifiuto.Nessuno) p.Esegui(Azione.Cliente(Io, chi.Id, a.Id));
            }
        }

        /// <summary>Uno sciopero: paga se puo' (10 a testa), altrimenti chiude una settimana e li ascolta.</summary>
        private static void Scioperi(Partita p)
        {
            foreach (Attivita a in p.TutteLeAttivita().Where(a => a.Di == Io && a.InSciopero).ToList())
            {
                if (p.PuoFare(Azione.Sciopero(Io, a.Isolato, a.Id, 0)) == MotivoRifiuto.Nessuno
                    && p.Fazione(Io).Denaro - p.Parametri.CostoScioperoATesta * a.Dipendenti.Count >= 40)
                    p.Esegui(Azione.Sciopero(Io, a.Isolato, a.Id, 0));
                else if (p.PuoFare(Azione.Sciopero(Io, a.Isolato, a.Id, 1)) == MotivoRifiuto.Nessuno)
                    p.Esegui(Azione.Sciopero(Io, a.Isolato, a.Id, 1));
            }
        }
    }
}
