using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Quartieri diversi, parte 4 (T64): otto situazioni nuove, legate al quartiere o alla partenza; la stessa situazione
    // non torna subito; il poliziotto che chiude un occhio apre la finestra al massimo ogni 10 settimane, e le altre volte
    // si denuncia con un'azione. Tutte le regole [inventata per il gioco], ognuna con il suo interruttore.
    public sealed partial class Partita
    {
        /// <summary>T64: l'ultima settimana in cui ogni evento si e' aperto.</summary>
        private readonly Dictionary<TipoEvento, int> _vistaLUltimaVolta = new Dictionary<TipoEvento, int>();

        /// <summary>T64: la settimana dell'ultima finestra del poliziotto (0: mai); il poliziotto da denunciare senza finestra.</summary>
        private int _finestraPoliziotto;
        private bool _poliziottoDaDenunciare;

        /// <summary>T64: il fornitore. Il debito e la sua settimana (0: nessuno); le attivita' ferme; la resa in piu' o in meno.</summary>
        private int _debitoFornitore, _debitoFornitoreIn, _attivitaFermeFinoA, _resaFornitore, _resaFornitoreFinoA;

        private void CopiaLeSituazioniNuove(Partita o)
        {
            foreach (KeyValuePair<TipoEvento, int> v in o._vistaLUltimaVolta) _vistaLUltimaVolta[v.Key] = v.Value;
            _finestraPoliziotto = o._finestraPoliziotto;
            _poliziottoDaDenunciare = o._poliziottoDaDenunciare;
            _debitoFornitore = o._debitoFornitore;
            _debitoFornitoreIn = o._debitoFornitoreIn;
            _attivitaFermeFinoA = o._attivitaFermeFinoA;
            _resaFornitore = o._resaFornitore;
            _resaFornitoreFinoA = o._resaFornitoreFinoA;
        }

        // ------------------------------------------------------------------ in lettura

        public static bool SituazioneNuova(TipoEvento tipo) => tipo >= TipoEvento.Sfratto && tipo <= TipoEvento.Fornitore;

        public static bool SceltaNuova(SceltaEvento s) => s >= SceltaEvento.PagareLAffitto && s <= SceltaEvento.CambiareFornitore;

        /// <summary>T64: le situazioni (quelle di oggi e le nuove), senza storie, trattative e offerte.</summary>
        public static bool ESituazione(TipoEvento tipo) =>
            SituazioneNuova(tipo) || (tipo >= TipoEvento.Influenza && tipo <= TipoEvento.PoliziottoChiudeUnOcchio);

        /// <summary>T64: il poliziotto ha chiuso un occhio senza finestra e il posto e' ancora comprato: si puo' denunciare.</summary>
        public bool PoliziottoDaDenunciare =>
            _poliziottoDaDenunciare && PoliziaCorrottaDa == IdFazione.Rivale && Rivale == TipoRivale.BandaDelMercato;

        /// <summary>T64: il debito con il fornitore e la settimana in cui si paga (0, 0: nessun debito).</summary>
        public (int Crediti, int Settimana) DebitoConIlFornitore => _debitoFornitoreIn > 0 ? (_debitoFornitore, _debitoFornitoreIn) : (0, 0);

        /// <summary>T64: l'ultima settimana in cui le tue attivita' non rendono (debito non pagato); 0 se rendono.</summary>
        public int AttivitaFermeFinoA => SettimanaInCorso <= _attivitaFermeFinoA ? _attivitaFermeFinoA : 0;

        /// <summary>T64: i crediti in piu' (o in meno) a settimana per ogni tua attivita', e fino a quando (0, 0: niente).</summary>
        public (int PerAttivita, int FinoA) ResaDelFornitore =>
            SettimanaInCorso <= _resaFornitoreFinoA ? (_resaFornitore, _resaFornitoreFinoA) : (0, 0);

        /// <summary>T64: l'ultima settimana in cui si e' aperto ogni evento. Solo lettura.</summary>
        public IReadOnlyDictionary<TipoEvento, int> UltimaVoltaDegliEventi => _vistaLUltimaVolta;

        // ------------------------------------------------------------------ quando escono

        private void SegnaLEvento(TipoEvento tipo) => _vistaLUltimaVolta[tipo] = SettimanaInCorso;

        /// <summary>Le situazioni nuove possibili adesso, nel quartiere e con la partenza di questa partita.</summary>
        private IEnumerable<TipoEvento> SituazioniDeiQuartieriPossibili()
        {
            if (!Parametri.SituazioniDeiQuartieri || !Parametri.EventiNuovi) yield break; // con le situazioni della parte 4
            for (TipoEvento t = TipoEvento.Sfratto; t <= TipoEvento.Fornitore; t++)
                if (EsceQui(t) && SituazionePossibile(t)) yield return t;
        }

        /// <summary>In quali quartieri (e con quali partenze) esce ognuna. Nel misto le prime sei, con il loro peso.</summary>
        private bool EsceQui(TipoEvento t)
        {
            TipoQuartiere q = TipoDiQuartiere;
            bool misto = q == TipoQuartiere.Misto;
            switch (t)
            {
                case TipoEvento.Sfratto: return misto || q == TipoQuartiere.Povero || q == TipoQuartiere.InCrisi;
                case TipoEvento.CassaComune: return misto || q == TipoQuartiere.Povero || q == TipoQuartiere.MoltoUnito;
                case TipoEvento.Investitore: return misto || q == TipoQuartiere.Benestante;
                case TipoEvento.FestaGrande: return misto || q == TipoQuartiere.MoltoUnito;
                case TipoEvento.DuePiazze: return misto || q == TipoQuartiere.Diviso;
                case TipoEvento.FabbricaOccupata: return misto || q == TipoQuartiere.InCrisi;
                case TipoEvento.VecchioAmico: return TipoDiPartenza == TipoPartenza.DallaStrada;
                case TipoEvento.Fornitore: return TipoDiPartenza == TipoPartenza.Negoziante || AttivitaTue() >= Parametri.AttivitaFornitore;
                default: return false;
            }
        }

        private bool SituazionePossibile(TipoEvento t)
        {
            switch (t)
            {
                case TipoEvento.Sfratto: return DaSfrattare().Count > 0;
                case TipoEvento.Investitore: return CaselleDellInvestitore().Count > 0;
                case TipoEvento.DuePiazze: return CoppieDiPiazze().Count > 0;
                case TipoEvento.Fornitore: return _debitoFornitoreIn == 0 && SettimanaInCorso > _resaFornitoreFinoA;
                default: return true;
            }
        }

        /// <summary>Il peso di un evento a caso (in mezzi): 1 per le sei dei quartieri nel misto, 2 per tutti gli altri.</summary>
        private int PesoDellEvento(TipoEvento t) =>
            TipoDiQuartiere == TipoQuartiere.Misto && t >= TipoEvento.Sfratto && t <= TipoEvento.FabbricaOccupata
                ? Math.Max(0, (int)Math.Round(Parametri.PesoNelMisto * 2)) : 2;

        private TipoEvento PescaConIPesi(List<TipoEvento> possibili, IRng dado)
        {
            int totale = 0;
            foreach (TipoEvento t in possibili) totale += PesoDellEvento(t);
            if (totale <= 0) return possibili[dado.ProssimoIntero(possibili.Count)];
            int r = dado.ProssimoIntero(totale);
            foreach (TipoEvento t in possibili)
            {
                r -= PesoDellEvento(t);
                if (r < 0) return t;
            }

            return possibili[possibili.Count - 1];
        }

        /// <summary>
        /// T64: la stessa situazione non torna prima di 12 settimane; prima quelle mai uscite; se sono tutte uscite da poco,
        /// la piu' vecchia, se e' uscita almeno 6 settimane fa. Storie e offerta restano come sono (la retata non passa da qui).
        /// </summary>
        private List<TipoEvento> SenzaRipetere(List<TipoEvento> possibili)
        {
            var esenti = new List<TipoEvento>();
            var altri = new List<TipoEvento>();
            foreach (TipoEvento t in possibili)
                (EStoria(t) || t == TipoEvento.Offerta ? esenti : altri).Add(t);

            int settimana = SettimanaInCorso;
            List<TipoEvento> mai = altri.FindAll(t => !_vistaLUltimaVolta.ContainsKey(t));
            List<TipoEvento> scelti = mai.Count > 0 ? mai
                : altri.FindAll(t => settimana - _vistaLUltimaVolta[t] >= Parametri.SettimaneSenzaRipetere);
            if (scelti.Count == 0 && altri.Count > 0)
            {
                TipoEvento vecchia = altri[0];
                foreach (TipoEvento t in altri)
                    if (_vistaLUltimaVolta[t] < _vistaLUltimaVolta[vecchia]) vecchia = t;
                if (settimana - _vistaLUltimaVolta[vecchia] >= Parametri.SettimaneRipetereComunque) scelti.Add(vecchia);
            }

            esenti.AddRange(scelti);
            return esenti;
        }

        /// <summary>
        /// T64: il poliziotto, al suo turno. Vero se la finestra si apre; senza finestra (meno di 10 settimane dall'ultima)
        /// resta una riga nella cronaca e si puo' denunciare con l'azione.
        /// </summary>
        private bool ApriIlPoliziotto()
        {
            int settimana = SettimanaInCorso;
            if (Parametri.PoliziottoPiuRaro && _finestraPoliziotto > 0 && settimana - _finestraPoliziotto < Parametri.SettimaneTraIPoliziotti)
            {
                _poliziottoIn = 0;
                if (PoliziaCorrottaDa != IdFazione.Rivale) return false;
                PostoDiPolizia(out int dove);
                _poliziottoDaDenunciare = true;
                _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.PoliziottoSenzaFinestra, IdFazione.Rivale, dove));
                return false;
            }

            Apri(TipoEvento.PoliziottoChiudeUnOcchio);
            if (EventoInAttesa == null) return false;
            _finestraPoliziotto = settimana;
            return true;
        }

        // ------------------------------------------------------------------ chi e dove

        private int AttivitaTue()
        {
            int n = 0;
            foreach (Attivita a in TutteLeAttivita())
                if (a.Di == IdFazione.Giocatore) n++;
            return n;
        }

        private int AttivitaTuePronte()
        {
            int n = 0;
            foreach (Attivita a in TutteLeAttivita())
                if (a.Di == IdFazione.Giocatore && a.Pronta(SettimanaInCorso)) n++;
            return n;
        }

        /// <summary>Chi puo' essere sfrattato: chi abita in un isolato con ricchezza sotto la soglia.</summary>
        private List<Abitante> DaSfrattare()
        {
            var chi = new List<Abitante>();
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.Ricchezza < Parametri.RicchezzaSfratto) chi.AddRange(isolato.Abitanti);
            return chi;
        }

        /// <summary>Le caselle libere (senza niente sopra ne' macerie), in ordine di isolato e di casella.</summary>
        private List<(Isolato Isolato, int Casella)> CaselleDellInvestitore()
        {
            var libere = new List<(Isolato, int)>();
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                bool[] occupate = Occupate(isolato);
                for (int c = 0; c < occupate.Length; c++)
                    if (!occupate[c] && !isolato.Macerie(c)) libere.Add((isolato, c));
            }

            return libere;
        }

        private List<(int, int)> CoppieDiPiazze()
        {
            var coppie = new List<(int, int)>();
            foreach (Isolato a in Quartiere.Isolati)
                foreach (Isolato b in Quartiere.Isolati)
                    if (a.Id < b.Id && Rete.Confinanti(a.Id, b.Id)) coppie.Add((a.Id, b.Id));
            return coppie;
        }

        /// <summary>Le persone dell'isolato, dalla piu' vicina alla fazione (sostegno, poi id); escluso chi la segue gia', se richiesto.</summary>
        private List<Abitante> PiuVicini(Isolato isolato, IdFazione fazione, int quanti, bool senzaChiLaSegue)
        {
            var elenco = new List<Abitante>();
            foreach (Abitante a in isolato.Abitanti)
                if (!senzaChiLaSegue || !PosizioneDi(a).Segue(fazione)) elenco.Add(a);
            elenco.Sort((x, y) =>
            {
                int c = y.Sostegno(fazione).CompareTo(x.Sostegno(fazione));
                return c != 0 ? c : x.Id.CompareTo(y.Id);
            });
            if (elenco.Count > quanti) elenco.RemoveRange(quanti, elenco.Count - quanti);
            return elenco;
        }

        private bool MilitanteQui(Isolato isolato)
        {
            foreach (Abitante a in isolato.Abitanti)
                if (EMilitante(a, IdFazione.Giocatore)) return true;
            return false;
        }

        // ------------------------------------------------------------------ aprirle

        private Evento CreaSituazioneNuova(TipoEvento tipo)
        {
            IRng dado = DadoEventi;
            int settimana = SettimanaInCorso;
            int partenza = Fazione(IdFazione.Giocatore).IsolatoDiPartenza;
            Evento Con(int? abitante, int[] isolati, int casella = -1) =>
                ConLeScelte(new Evento(tipo, settimana, abitante, isolati, Array.Empty<SceltaEvento>(), Casella: casella));

            switch (tipo)
            {
                case TipoEvento.Sfratto:
                {
                    List<Abitante> chi = DaSfrattare();
                    if (chi.Count == 0) return null;
                    Abitante lei = chi[dado.ProssimoIntero(chi.Count)];
                    return Con(lei.Id, new[] { lei.Isolato });
                }

                case TipoEvento.CassaComune:
                case TipoEvento.FestaGrande:
                case TipoEvento.FabbricaOccupata:
                    return Con(null, new[] { dado.ProssimoIntero(Quartiere.Isolati.Count) });

                case TipoEvento.Investitore:
                {
                    var libere = CaselleDellInvestitore();
                    if (libere.Count == 0) return null;
                    (Isolato isolato, int casella) = libere[dado.ProssimoIntero(libere.Count)];
                    return Con(null, new[] { isolato.Id }, casella);
                }

                case TipoEvento.DuePiazze:
                {
                    var coppie = CoppieDiPiazze();
                    if (coppie.Count == 0) return null;
                    (int a, int b) = coppie[dado.ProssimoIntero(coppie.Count)];
                    // Prima la piazza dove ti seguono di piu': e' quella a cui "dare ragione" (a pari, la prima).
                    int sa = SeguonoQui(Quartiere.Isolati[a], IdFazione.Giocatore), sb = SeguonoQui(Quartiere.Isolati[b], IdFazione.Giocatore);
                    return Con(null, sb > sa ? new[] { b, a } : new[] { a, b });
                }

                case TipoEvento.VecchioAmico:
                    return Con(null, new[] { partenza });

                case TipoEvento.Fornitore:
                {
                    int dove = partenza;
                    foreach (Attivita a in TutteLeAttivita())
                        if (a.Di == IdFazione.Giocatore)
                        {
                            dove = a.Isolato;
                            break;
                        }

                    return Con(null, new[] { dove });
                }

                default: return null;
            }
        }

        private static SceltaEvento[] ScelteNuove(Evento e)
        {
            switch (e.Tipo)
            {
                case TipoEvento.Sfratto: return new[] { SceltaEvento.PagareLAffitto, SceltaEvento.PresidioControLoSfratto, SceltaEvento.LasciareCheSiaSfrattata };
                case TipoEvento.CassaComune: return new[] { SceltaEvento.MetterciICrediti, SceltaEvento.AffidarlaAUnaMilitante, SceltaEvento.LasciarlaAlRivale };
                case TipoEvento.Investitore: return new[] { SceltaEvento.VendereLaCasella, SceltaEvento.RifiutareLInvestitore, SceltaEvento.DecidereInAssemblea };
                case TipoEvento.FestaGrande: return new[] { SceltaEvento.OrganizzarlaTu, SceltaEvento.DividerlaColRivale, SceltaEvento.NonAndarci };
                case TipoEvento.DuePiazze: return new[] { SceltaEvento.Mediare, SceltaEvento.DareRagioneAUnaPiazza, SceltaEvento.LasciarLitigare };
                case TipoEvento.FabbricaOccupata: return new[] { SceltaEvento.StareConGliOperai, SceltaEvento.TrattareColPadrone, SceltaEvento.RestareFuori };
                case TipoEvento.VecchioAmico: return new[] { SceltaEvento.PrenderloConTe, SceltaEvento.TrovargliUnLavoro, SceltaEvento.MandarloVia };
                case TipoEvento.Fornitore: return new[] { SceltaEvento.ComprareACredito, SceltaEvento.PagareSubitoConLoSconto, SceltaEvento.CambiareFornitore };
                default: return null;
            }
        }

        private (int Tempo, int Denaro) CostoSceltaNuova(SceltaEvento s)
        {
            ParametriSimulazione p = Parametri;
            switch (s)
            {
                case SceltaEvento.PagareLAffitto: return (0, p.CostoAffitto);
                case SceltaEvento.PresidioControLoSfratto: return (p.TempoPresidioSfratto, 0);
                case SceltaEvento.MetterciICrediti: return (0, p.CostoCassaComune);
                case SceltaEvento.AffidarlaAUnaMilitante: return (p.TempoCassaMilitante, 0);
                case SceltaEvento.DecidereInAssemblea: return (p.TempoAssembleaInvestitore, 0);
                case SceltaEvento.OrganizzarlaTu: return (p.TempoFestaGrande, p.CostoFestaGrande);
                case SceltaEvento.DividerlaColRivale: return (p.TempoFestaDivisa, p.CostoFestaDivisa);
                case SceltaEvento.Mediare: return (p.TempoMediare, 0);
                case SceltaEvento.DareRagioneAUnaPiazza: return (p.TempoDareRagione, 0);
                case SceltaEvento.StareConGliOperai: return (p.TempoOperai, 0);
                case SceltaEvento.TrattareColPadrone: return (p.TempoPadrone, p.CostoPadrone);
                case SceltaEvento.TrovargliUnLavoro: return (p.TempoLavoroAmico, p.CostoLavoroAmico);
                case SceltaEvento.PagareSubitoConLoSconto: return (0, p.CostoSconto);
                case SceltaEvento.CambiareFornitore: return (p.TempoCambiareFornitore, 0);
                default: return (0, 0);
            }
        }

        private MotivoRifiuto CondizioneSceltaNuova(Evento e, SceltaEvento s)
        {
            switch (s)
            {
                case SceltaEvento.AffidarlaAUnaMilitante:
                    return MilitanteQui(Quartiere.Isolati[e.Isolati[0]]) ? MotivoRifiuto.Nessuno : MotivoRifiuto.NessunaMilitanteQui;
                case SceltaEvento.VendereLaCasella:
                    return CasellaOccupata(Quartiere.Isolati[e.Isolati[0]], e.Casella) ? MotivoRifiuto.LottoOccupato : MotivoRifiuto.Nessuno;
                default: return MotivoRifiuto.Nessuno;
            }
        }

        // ------------------------------------------------------------------ le scelte

        private void ApplicaSceltaDeiQuartieri(Evento evento, SceltaEvento scelta)
        {
            const IdFazione io = IdFazione.Giocatore;
            const IdFazione lui = IdFazione.Rivale;
            Fazione giocatore = Fazione(io);
            bool rivaleInScena = Fazione(lui).InScena;
            ParametriSimulazione p = Parametri;
            Isolato isolato = Quartiere.Isolati[evento.Isolati[0]];
            int settimana = SettimanaInCorso;
            const Causa causa = Causa.Situazione;

            void Coesione(Isolato i, double quanto) => i.Coesione = Math.Max(0, Math.Min(100, i.Coesione + quanto));
            void Ricchezza(Isolato i, double quanto) => i.Ricchezza = Math.Max(0, Math.Min(100, i.Ricchezza + quanto));
            void ATe(Abitante a, double quanto)
            {
                a.Incontra(io);
                Spinge(a, io, quanto, causa);
            }

            void AlRivale(Abitante a, double quanto)
            {
                if (!rivaleInScena) return;
                a.Incontra(lui);
                Varia(a, lui, Grandezza.Sostegno, quanto, causa);
            }

            IEnumerable<Abitante> Conoscenti(Abitante a)
            {
                foreach (int id in Quartiere.Rete.Conoscenti(a.Id)) yield return Quartiere.Abitanti[id];
            }

            switch (scelta)
            {
                // Lo sfratto
                case SceltaEvento.PagareLAffitto:
                {
                    Abitante lei = Quartiere.Abitanti[evento.Abitante.Value];
                    ATe(lei, p.SostegnoAffitto);
                    foreach (Abitante c in Conoscenti(lei)) ATe(c, p.SostegnoAffittoConoscenti);
                    break;
                }

                case SceltaEvento.PresidioControLoSfratto:
                    Coesione(isolato, p.CoesionePresidioSfratto);
                    ATe(Quartiere.Abitanti[evento.Abitante.Value], p.SostegnoPresidioSfratto);
                    AggiungiSospetto(giocatore, p.SospettoPresidioSfratto);
                    break;

                case SceltaEvento.LasciareCheSiaSfrattata:
                {
                    // La versione leggera: resta, ma non ti sostiene piu'; i suoi conoscenti ce l'hanno con te.
                    Abitante lei = Quartiere.Abitanti[evento.Abitante.Value];
                    Varia(lei, io, Grandezza.Sostegno, -lei.Sostegno(io), causa);
                    Coesione(isolato, -p.CoesioneSfratto);
                    foreach (Abitante c in Conoscenti(lei)) Varia(c, io, Grandezza.Rancore, p.RancoreSfratto, causa, lei.Id);
                    break;
                }

                // La cassa comune
                case SceltaEvento.MetterciICrediti:
                    foreach (Abitante a in isolato.Abitanti) ATe(a, p.SostegnoCassaComune);
                    Coesione(isolato, p.CoesioneCassaComune);
                    break;

                case SceltaEvento.AffidarlaAUnaMilitante:
                {
                    Abitante militante = null;
                    foreach (Abitante a in isolato.Abitanti)
                        if (EMilitante(a, io) && (militante == null || a.Sostegno(io) > militante.Sostegno(io))) militante = a;
                    if (militante != null)
                        foreach (Abitante c in Conoscenti(militante)) ATe(c, p.SostegnoCassaMilitante);
                    Coesione(isolato, p.CoesioneCassaComune);
                    break;
                }

                case SceltaEvento.LasciarlaAlRivale:
                    foreach (Abitante a in isolato.Abitanti)
                        if (a.Conosce(lui)) AlRivale(a, p.SostegnoCassaRivale);
                    break;

                // L'investitore
                case SceltaEvento.VendereLaCasella:
                    giocatore.Denaro += p.CreditiInvestitore;
                    isolato.ImpostaPalazzo(evento.Casella);
                    AggiornaAmbienti();
                    break;

                case SceltaEvento.RifiutareLInvestitore: break;

                case SceltaEvento.DecidereInAssemblea:
                    Coesione(isolato, p.CoesioneAssembleaInvestitore);
                    foreach (Abitante a in isolato.Abitanti)
                        if (a.Conosce(io)) ATe(a, p.SostegnoAssembleaInvestitore);
                    break;

                // La festa grande
                case SceltaEvento.OrganizzarlaTu:
                    foreach (Abitante a in PiuVicini(isolato, io, p.PersoneFestaGrande, senzaChiLaSegue: true)) ATe(a, p.SostegnoFestaGrande);
                    Coesione(isolato, p.CoesioneFestaGrande);
                    break;

                case SceltaEvento.DividerlaColRivale:
                    foreach (Isolato i in Quartiere.Isolati) Coesione(i, p.CoesioneFestaDivisa);
                    foreach (Abitante a in isolato.Abitanti)
                    {
                        a.Incontra(io);
                        Varia(a, io, Grandezza.Sostegno, p.SostegnoFestaDivisa, causa);
                        AlRivale(a, p.SostegnoFestaDivisa);
                    }

                    break;

                case SceltaEvento.NonAndarci:
                    if (rivaleInScena)
                        foreach (Abitante a in PiuVicini(isolato, lui, p.PersoneFestaDelRivale, senzaChiLaSegue: false)) AlRivale(a, p.SostegnoFestaDelRivale);
                    break;

                // Le due piazze
                case SceltaEvento.Mediare:
                    foreach (int id in evento.Isolati) Coesione(Quartiere.Isolati[id], p.CoesioneMediare);
                    break;

                case SceltaEvento.DareRagioneAUnaPiazza:
                    foreach (Abitante a in Quartiere.Isolati[evento.Isolati[0]].Abitanti)
                        if (a.Conosce(io)) Spinge(a, io, p.SostegnoDareRagione, causa);
                    foreach (Abitante a in Quartiere.Isolati[evento.Isolati[1]].Abitanti)
                        if (a.Conosce(io)) Varia(a, io, Grandezza.Sostegno, -p.CaloDareRagione, causa);
                    break;

                case SceltaEvento.LasciarLitigare:
                    foreach (int id in evento.Isolati) Coesione(Quartiere.Isolati[id], -p.CoesioneLitePiazze);
                    break;

                // La fabbrica occupata: chi abita nell'isolato ci lavora.
                case SceltaEvento.StareConGliOperai:
                    foreach (Abitante a in isolato.Abitanti) ATe(a, p.SostegnoOperai);
                    AggiungiSospetto(giocatore, p.SospettoOperai);
                    break;

                case SceltaEvento.TrattareColPadrone:
                    Ricchezza(isolato, p.RicchezzaPadrone);
                    foreach (Abitante a in isolato.Abitanti) ATe(a, p.SostegnoPadrone);
                    break;

                case SceltaEvento.RestareFuori:
                    Ricchezza(isolato, -p.RicchezzaFabbricaOccupata);
                    break;

                // Il vecchio amico
                case SceltaEvento.PrenderloConTe:
                    giocatore.UominiNonAssegnati++;
                    AggiungiSospetto(giocatore, p.SospettoVecchioAmico);
                    break;

                case SceltaEvento.TrovargliUnLavoro: break;

                case SceltaEvento.MandarloVia:
                    if (DadoEventi.ProssimoDouble() < p.ProbabilitaAmicoParla)
                    {
                        AggiungiSospetto(giocatore, p.SospettoAmicoParla);
                        _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.AmicoHaParlato, io));
                    }

                    break;

                // Il fornitore
                case SceltaEvento.ComprareACredito:
                    giocatore.Denaro += p.CreditiACredito;
                    _debitoFornitore = p.DebitoFornitore;
                    _debitoFornitoreIn = settimana + p.SettimaneDebitoFornitore;
                    break;

                case SceltaEvento.PagareSubitoConLoSconto:
                    _resaFornitore = p.ScontoPerAttivita;
                    _resaFornitoreFinoA = settimana + p.SettimaneSconto - 1;
                    break;

                case SceltaEvento.CambiareFornitore:
                {
                    bool buono = DadoEventi.ProssimoDouble() < p.ProbabilitaFornitoreBuono;
                    _resaFornitore = buono ? p.CambioBuonoPerAttivita : -p.CambioCattivoPerAttivita;
                    _resaFornitoreFinoA = settimana + (buono ? p.SettimaneCambioBuono : p.SettimaneCambioCattivo) - 1;
                    _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.FornitoreNuovo, io, Quanti: buono ? 1 : 0));
                    break;
                }
            }
        }

        /// <summary>T64: la riga della cronaca con la scelta fatta in una situazione.</summary>
        private void ScriviLaScelta(Evento evento, SceltaEvento scelta)
        {
            if (!Parametri.SituazioniDeiQuartieri || !ESituazione(evento.Tipo)) return;
            _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.SceltaFatta, IdFazione.Giocatore,
                evento.Isolati.Count > 0 ? evento.Isolati[0] : -1, evento.Abitante ?? -1, (int)scelta, evento.Tipo));
        }

        // ------------------------------------------------------------------ il fornitore nel conto degli affari

        /// <summary>T64: le righe del fornitore nel conto del giocatore: la resa in piu' o in meno, il debito alla sua settimana.</summary>
        private void VociDelFornitore(IdFazione chi, List<VoceAffari> voci, List<VoceAffari> uscite)
        {
            if (chi != IdFazione.Giocatore) return;
            int settimana = SettimanaInCorso;
            if (settimana <= _resaFornitoreFinoA && _resaFornitore != 0)
            {
                int crediti = _resaFornitore * AttivitaTuePronte();
                if (crediti > 0) voci.Add(new VoceAffari(TipoVoceAffari.Fornitore, -1, -1, crediti));
                else if (crediti < 0) uscite.Add(new VoceAffari(TipoVoceAffari.Fornitore, -1, -1, crediti));
            }

            if (_debitoFornitoreIn > 0 && settimana >= _debitoFornitoreIn)
                uscite.Add(new VoceAffari(TipoVoceAffari.DebitoFornitore, -1, -1, -_debitoFornitore));
        }

        /// <summary>T64: le uscite del fornitore allo scatto. Il debito senza crediti: si paga quello che c'e', e le attivita' si fermano.</summary>
        private void PagaIlFornitore(Fazione fazione, VoceAffari v)
        {
            int dovuto = -v.Crediti;
            int pagato = Math.Min(fazione.Denaro, dovuto);
            fazione.Denaro -= pagato;
            fazione.Spende(VoceSpesa.Attivita, pagato);
            if (v.Tipo != TipoVoceAffari.DebitoFornitore) return;

            int settimana = SettimanaInCorso;
            _debitoFornitore = 0;
            _debitoFornitoreIn = 0;
            if (pagato >= dovuto)
            {
                _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.DebitoPagato, fazione.Id, Quanti: pagato));
                return;
            }

            _attivitaFermeFinoA = settimana + Parametri.SettimaneSenzaResa;
            _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.DebitoNonPagato, fazione.Id, Quanti: pagato));
        }

        /// <summary>T64: le tue attivita' non rendono per 4 settimane dopo il debito non pagato.</summary>
        private bool FermaPerIlFornitore(Attivita a) => a.Di == IdFazione.Giocatore && SettimanaInCorso <= _attivitaFermeFinoA;

        // ------------------------------------------------------------------ l'azione: denunciare il poliziotto

        private MotivoRifiuto RequisitiDenunciaDelPoliziotto(Azione azione)
        {
            if (!Parametri.PoliziottoPiuRaro || azione.Chi != IdFazione.Giocatore) return MotivoRifiuto.BersaglioNonValido;
            if (!PoliziottoDaDenunciare) return MotivoRifiuto.PoliziaNonComprata;
            PostoDiPolizia(out int dove);
            if (azione.Bersaglio != dove) return MotivoRifiuto.BersaglioNonValido;
            return CeUnTestimone() ? MotivoRifiuto.Nessuno : MotivoRifiuto.TestimoneNonValido;
        }

        /// <summary>Come la scelta di oggi nella finestra del poliziotto.</summary>
        private void DenunciaIlPoliziotto()
        {
            AggiungiSospetto(Fazione(IdFazione.Rivale), Parametri.SospettoPoliziotto);
            PuliscilaPolizia();
            Proteggi(SettimanaInCorso + Parametri.SettimaneProtettaDenuncia - 1); // T50: da questa settimana, per 8
        }
    }
}
