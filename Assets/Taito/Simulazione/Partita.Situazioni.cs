using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Fermento 4: un fatto delle situazioni, per la cronaca e gli avvisi.</summary>
    public enum TipoFattoSituazione
    {
        /// <summary>La corruzione del posto di polizia e' stata scoperta (Fazione: chi aveva corrotto).</summary>
        CorruzioneScoperta,
        /// <summary>Le settimane della corruzione sono finite: il posto torna pulito.</summary>
        CorruzioneFinita,
        /// <summary>L'influenza non curata passa ai confinanti deboli (Isolato: da dove; Quanti: quanti isolati).</summary>
        Contagio,
        /// <summary>Le elezioni si sono tenute (Fazione: chi ha vinto; Quanti: 1 se a pari voti).</summary>
        Elezioni,
        /// <summary>Una storia si chiude prima della fine (Quanti: <see cref="FineStoria"/>; Abitante: il protagonista).</summary>
        StoriaChiusa,
        /// <summary>Fermento 5a: un uomo se ne va perche' sono oltre il limite (Fazione: di chi; Quanti: il limite).</summary>
        UomoOltreIlLimite,
        /// <summary>Fermento 5b: il rivale annuncia il tuo isolato piu' debole (Isolato), da 4 isolati tuoi.</summary>
        ReazioneAnnunciata,
        /// <summary>Fermento 5b: il rivale mette tutto sul tuo isolato piu' debole (Isolato), da 5 isolati tuoi.</summary>
        ReazioneForte,
        /// <summary>Rivale vivo 2.2: i rinforzi se ne vanno (Quanti: quanti uomini).</summary>
        RinforziSeNeVanno,
        /// <summary>Rivale vivo 3: il tuo informatore (Abitante, nell'Isolato) e' stato scoperto.</summary>
        InformatoreScoperto,
        /// <summary>Rivale vivo 3: il tuo informatore (Abitante) smette, finite le sue settimane.</summary>
        InformatoreFinito,
        /// <summary>Rivale vivo 4: tregua firmata (Fazione: chi l'ha proposta; Quanti: l'ultima settimana).</summary>
        TreguaFirmata,
        /// <summary>Rivale vivo 4: la tregua finisce (Quanti 1: perche' uno e' arrivato a 5 isolati).</summary>
        TreguaFinita,
        /// <summary>Rivale vivo 4c: la tregua e' rotta (Fazione: chi l'ha rotta).</summary>
        TreguaRotta,
        /// <summary>Rivale vivo 4a.2: scambio fatto (Isolato: il tuo di prima; Quanti: il suo di prima).</summary>
        ScambioFatto,
        /// <summary>Rivale vivo 4a.3: il rivale lascia l'Isolato (Quanti: i crediti pagati).</summary>
        IsolatoLasciato,
        /// <summary>Rivale vivo 4: proposta rifiutata (Fazione: chi l'ha fatta; Quanti: il TipoProposta).</summary>
        PropostaRifiutata,

        // Rivale vivo 5
        BancarottaDelRivale,
        OffertaAccettata,

        /// <summary>Rivale vivo 6: l'opera del quartiere ha aperto (Quanti: il TipoEdificio).</summary>
        OperaAperta,

        // T64
        /// <summary>La scelta fatta in una situazione (Storia: la situazione; Quanti: la SceltaEvento).</summary>
        SceltaFatta,
        /// <summary>Il poliziotto chiude un occhio, senza finestra: avviso e Denunciare il poliziotto (Isolato: il posto).</summary>
        PoliziottoSenzaFinestra,
        /// <summary>Il debito del fornitore pagato (Quanti: i crediti).</summary>
        DebitoPagato,
        /// <summary>Il debito del fornitore pagato solo in parte (Quanti: i crediti pagati): le attivita' non rendono per 4 settimane.</summary>
        DebitoNonPagato,
        /// <summary>Il vecchio amico mandato via ha parlato (sospetto).</summary>
        AmicoHaParlato,
        /// <summary>Il fornitore nuovo (Quanti 1: buono, 0: cattivo).</summary>
        FornitoreNuovo,

        // T71, solo senza scadenza
        /// <summary>Un traguardo raggiunto (Quanti: 3, 5 o 7 isolati).</summary>
        Traguardo,
        /// <summary>Il rivale alle strette lascia il quartiere (Quanti: gli isolati che teneva).</summary>
        RivaleLasciaIlQuartiere,
        /// <summary>Un isolato si unisce da solo (Isolato; Quanti: le persone che hanno cambiato idea).</summary>
        IsolatoSiUnisce,
        /// <summary>Il rivale si riorganizza (Quanti: i crediti).</summary>
        RivaleSiRiorganizza,

        // T73
        /// <summary>Il rivale lascia perdere il tuo Isolato: in tre settimane non ha convinto nessuno.</summary>
        ReazioneLasciata,
        /// <summary>Il rivale torna a difendere il suo Isolato in pericolo.</summary>
        TornaADifendere
    }

    public sealed record FattoSituazione(int Settimana, TipoFattoSituazione Tipo, IdFazione Fazione, int Isolato = -1,
        int Abitante = -1, int Quanti = 0, TipoEvento Storia = TipoEvento.PizzoAlNegoziante);

    // Fermento parte 4: le situazioni nuove (influenza, lotto conteso, negozianti, incendio, blackout, poliziotto),
    // corrompere il posto di polizia e riparare. Tutte le regole [inventata per il gioco].
    public sealed partial class Partita
    {
        private const int SemeDegliEventi = 0x4E7E;
        private const int SemeDellaPolizia = 0x9011;

        private IRng _rngEventi, _rngPolizia;

        /// <summary>Chi ha corrotto il posto di polizia, fino a quando (compresa) e da quando.</summary>
        private IdFazione? _corrottoDa;
        private int _corrottoFinoA, _corrottoIn;

        /// <summary>T50: fino a quale settimana (compresa) il posto ripulito non si puo' corrompere (0: mai protetto).</summary>
        private int _protettaFinoA;

        /// <summary>La settimana del poliziotto che chiude un occhio (0: niente).</summary>
        private int _poliziottoIn;

        /// <summary>Il supermercato appena iniziato che aspetta i negozianti (-1: nessuno).</summary>
        private int _supermercatoNuovo = -1;

        private readonly List<FattoSituazione> _fattiSituazioni = new List<FattoSituazione>();

        private void PreparaLaParte4()
        {
            _rngEventi = new Rng(Impostazioni.Seme ^ SemeDegliEventi);
            _rngPolizia = new Rng(Impostazioni.Seme ^ SemeDellaPolizia);
            _rngStorie = new Rng(Impostazioni.Seme ^ SemeDelleStorie);
        }

        private void CopiaLaParte4(Partita o, IRng dado)
        {
            _rngEventi = _rngPolizia = _rngStorie = dado;
            _corrottoDa = o._corrottoDa;
            _corrottoFinoA = o._corrottoFinoA;
            _corrottoIn = o._corrottoIn;
            _protettaFinoA = o._protettaFinoA;
            _poliziottoIn = o._poliziottoIn;
            _supermercatoNuovo = o._supermercatoNuovo;
            _fattiSituazioni.AddRange(o._fattiSituazioni);
            _elezioni = o._elezioni;
            _storia = o._storia?.Copia();
            _storieRaccontate.UnionWith(o._storieRaccontate);
            _ricordi.AddRange(o._ricordi);
            _testimone = o._testimone;
            _testimoneFinoA = o._testimoneFinoA;
            CopiaLeSituazioniNuove(o); // T64
        }

        /// <summary>Il dado degli eventi: con le novita' della parte 4 il suo, senza quello di sempre.</summary>
        private IRng DadoEventi => Parametri.EventiNuovi || Parametri.EventiPiuFitti ? _rngEventi : _rng;

        private static int TraEstremi(IRng dado, int minimo, int massimo) => minimo + dado.ProssimoIntero(massimo - minimo + 1);

        // ------------------------------------------------------------------ in lettura

        /// <summary>I fatti della parte 4, dal primo, per la cronaca.</summary>
        public IReadOnlyList<FattoSituazione> FattiSituazioni => _fattiSituazioni;

        /// <summary>Chi ha corrotto il posto di polizia, se e' ancora corrotto adesso.</summary>
        public IdFazione? PoliziaCorrottaDa =>
            _corrottoDa.HasValue && SettimanaInCorso <= _corrottoFinoA ? _corrottoDa : null;

        /// <summary>L'ultima settimana della corruzione (0 se il posto e' pulito).</summary>
        public int PoliziaCorrottaFinoA => PoliziaCorrottaDa.HasValue ? _corrottoFinoA : 0;

        /// <summary>T50: l'ultima settimana in cui il posto ripulito non si puo' corrompere (0 se non e' protetto adesso).</summary>
        public int PoliziaProtettaFinoA => SettimanaInCorso <= _protettaFinoA ? _protettaFinoA : 0;

        /// <summary>
        /// T50: il posto e' stato ripulito (denuncia, corruzione scoperta, pagare di piu'): nessuno lo corrompe fino a
        /// "fino" compresa. Con l'interruttore spento non fa niente.
        /// </summary>
        private void Proteggi(int fino)
        {
            if (Parametri.PoliziaProtettaDopoLaPulizia) _protettaFinoA = Math.Max(_protettaFinoA, fino);
        }

        /// <summary>Il posto di polizia fa effetto contro questa fazione (non l'ha corrotto lei).</summary>
        private bool PoliziaControDi(IdFazione fazione) => PoliziaCorrottaDa != fazione;

        /// <summary>L'isolato e' al buio (blackout) in questa settimana.</summary>
        public bool AlBuio(int isolato) => SettimanaInCorso <= Quartiere.Isolati[isolato].BuioFinoA;

        private double AmbienteAlBuio(Isolato isolato) =>
            Parametri.BlackoutPossibile && SettimanaInCorso <= isolato.BuioFinoA ? Parametri.AmbienteBlackout : 0;

        /// <summary>Quanto costa riparare l'edificio bruciato: il 40% del suo prezzo a pagamento (meta' se piccolo).</summary>
        /// <summary>
        /// Chi puo' riparare l'edificio. Rivale vivo, correzione 3 (con Sabotare acceso): chi tiene l'isolato, o chi l'ha
        /// costruito se non lo tiene nessuno. Senza: solo chi l'ha costruito, come prima.
        /// </summary>
        public bool RiparaChi(Isolato isolato, Edificio e, IdFazione chi) =>
            !Parametri.Sabotare ? e.Di == chi : (isolato.TenutoDa ?? e.Di) == chi;

        public int CostoRiparare(Edificio e)
        {
            int prezzo = CostoIntero(AzioneAPagamento(e.Tipo(SettimanaInCorso))).Denaro;
            if (e.Piccolo(SettimanaInCorso)) prezzo = Dimezza(prezzo);
            return Arrotonda(prezzo * Parametri.QuotaRiparare);
        }

        /// <summary>Quanto costa riparare l'attivita' bruciata: il 40% del prezzo del suo livello.</summary>
        public int CostoRiparare(Attivita a) => Arrotonda(CostoLivello(a.Ramo, a.Livello).Costo * Parametri.QuotaRiparare);

        private static int Arrotonda(double valore) => (int)Math.Round(valore, MidpointRounding.AwayFromZero);

        private static TipoAzione AzioneAPagamento(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Ambulatorio: return TipoAzione.AmbulatorioAPagamento;
                case TipoEdificio.Clinica: return TipoAzione.ClinicaAPagamento;
                case TipoEdificio.Scuola: return TipoAzione.ScuolaAPagamento;
                case TipoEdificio.Polizia: return TipoAzione.PostoDiPolizia;
                case TipoEdificio.CentroSociale: return TipoAzione.CentroSocialeAPagamento;
                case TipoEdificio.CampoSportivo: return TipoAzione.CampoSportivoAPagamento;
                case TipoEdificio.Mensa: return TipoAzione.MensaAPagamento;
                case TipoEdificio.Covo: return TipoAzione.Covo;
                default: return TipoAzione.ParcoAPagamento;
            }
        }

        // ------------------------------------------------------------------ azioni: corrompere e riparare

        internal static bool AzioneDelleSituazioni(TipoAzione tipo) =>
            tipo == TipoAzione.CorrompereLaPolizia || tipo == TipoAzione.Riparare || tipo == TipoAzione.DenunciareIlPoliziotto;

        private (int Tempo, int Denaro) CostoSituazioni(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            switch (azione.Tipo)
            {
                case TipoAzione.CorrompereLaPolizia: return (p.TempoCorrompere, p.CostoCorrompere);
                case TipoAzione.DenunciareIlPoliziotto: return (p.TempoDenunciareIlPoliziotto, 0); // T64
                case TipoAzione.Riparare:
                {
                    Isolato isolato = IsolatoValido(azione.Bersaglio);
                    if (isolato == null) return (0, 0);
                    if (azione.Da >= 0)
                    {
                        Attivita a = AttivitaConId(azione.Da);
                        return (0, a == null ? 0 : CostoRiparare(a));
                    }

                    Edificio e = azione.Quanti >= 0 && azione.Quanti <= (int)UltimoEdificio ? isolato.Edificio((TipoEdificio)azione.Quanti) : null;
                    return (0, e == null ? 0 : CostoRiparare(e));
                }

                default: return (0, 0);
            }
        }

        private MotivoRifiuto RequisitiSituazioni(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            IdFazione chi = azione.Chi;
            switch (azione.Tipo)
            {
                case TipoAzione.CorrompereLaPolizia:
                {
                    if (!p.CorromperePossibile) return MotivoRifiuto.BersaglioNonValido;
                    Edificio posto = PostoDiPolizia(out int dove);
                    if (posto == null || !Aperto(Quartiere.Isolati[dove], TipoEdificio.Polizia)) return MotivoRifiuto.NessunaPolizia;
                    if (PoliziaCorrottaDa.HasValue) return MotivoRifiuto.PoliziaGiaCorrotta;
                    if (PoliziaProtettaFinoA > 0) return MotivoRifiuto.PoliziaProtetta; // T50
                    return UominiTotali(chi) < p.UominiCorrompere ? MotivoRifiuto.UominiInsufficienti : MotivoRifiuto.Nessuno;
                }

                case TipoAzione.DenunciareIlPoliziotto: return RequisitiDenunciaDelPoliziotto(azione); // T64

                case TipoAzione.Riparare:
                {
                    Isolato isolato = IsolatoValido(azione.Bersaglio);
                    if (isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (azione.Da >= 0)
                    {
                        Attivita a = AttivitaConId(azione.Da);
                        if (a != null && a.Isolato == isolato.Id && RiapreChi(isolato, a, chi)) return MotivoRifiuto.Nessuno; // T62
                        if (!p.IncendioPossibile && !p.Sabotare) return MotivoRifiuto.BersaglioNonValido;
                        return a != null && a.Isolato == isolato.Id && a.Di == chi && a.DaRiparare
                            ? MotivoRifiuto.Nessuno : MotivoRifiuto.NienteDaRiparare;
                    }

                    if (!p.IncendioPossibile && !p.Sabotare) return MotivoRifiuto.BersaglioNonValido;
                    if (azione.Quanti < 0 || azione.Quanti > (int)UltimoEdificio) return MotivoRifiuto.BersaglioNonValido;
                    Edificio e = isolato.Edificio((TipoEdificio)azione.Quanti);
                    return e != null && e.DaRiparare && RiparaChi(isolato, e, chi) ? MotivoRifiuto.Nessuno : MotivoRifiuto.NienteDaRiparare;
                }

                default: return MotivoRifiuto.BersaglioNonValido;
            }
        }

        /// <summary>Le azioni della parte 4; falso se l'azione non e' sua.</summary>
        private bool ApplicaSituazioni(Azione azione)
        {
            if (!AzioneDelleSituazioni(azione.Tipo)) return false;
            IdFazione chi = azione.Chi;
            switch (azione.Tipo)
            {
                case TipoAzione.CorrompereLaPolizia:
                    _corrottoDa = chi;
                    _corrottoIn = SettimanaInCorso;
                    _corrottoFinoA = SettimanaInCorso + Parametri.SettimaneCorrotto - 1;
                    if (chi == IdFazione.Rivale && Rivale == TipoRivale.BandaDelMercato && Parametri.PoliziottoPossibile)
                        _poliziottoIn = SettimanaInCorso + Parametri.SettimanePoliziotto;
                    break;

                case TipoAzione.DenunciareIlPoliziotto: // T64
                    DenunciaIlPoliziotto();
                    break;

                case TipoAzione.Riparare:
                {
                    Isolato isolato = IsolatoValido(azione.Bersaglio);
                    if (azione.Da >= 0)
                    {
                        Attivita a = AttivitaConId(azione.Da);
                        a.Incendiata = false;
                        a.Sabotata = false; // rivale vivo 2.1
                        a.ChiusaPerLaCrisi = false; // T62
                    }
                    else
                    {
                        Edificio e = isolato.Edificio((TipoEdificio)azione.Quanti);
                        e.Incendiato = false;
                        e.Sabotato = false;
                    }
                    break;
                }
            }

            return true;
        }

        /// <summary>
        /// Nello scatto, dopo i pagamenti: la corruzione puo' essere scoperta (10% a settimana) o finire.
        /// </summary>
        private void SituazioniNelloScatto()
        {
            if (!_corrottoDa.HasValue) return;
            int settimana = SettimanaInCorso;
            IdFazione chi = _corrottoDa.Value;
            if (_rngPolizia.ProssimoDouble() < Parametri.ProbabilitaCorruzioneScoperta)
            {
                AggiungiSospetto(Fazione(chi), Parametri.SospettoCorruzioneScoperta);
                PuliscilaPolizia();
                Proteggi(settimana + Parametri.SettimaneProtettaDenuncia); // T50: dalla settimana dopo, per 8
                _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.CorruzioneScoperta, chi));
                return;
            }

            if (settimana < _corrottoFinoA) return;
            PuliscilaPolizia();
            _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.CorruzioneFinita, chi));
        }

        private void PuliscilaPolizia()
        {
            _corrottoDa = null;
            _corrottoFinoA = 0;
            _poliziottoIn = 0;
            _poliziottoDaDenunciare = false; // T64
        }

        /// <summary>All'inizio della settimana: l'influenza non curata passa ai confinanti deboli.</summary>
        private void Contagi()
        {
            if (!Parametri.InfluenzaPossibile) return;
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.ContagioIn == 0 || settimana < isolato.ContagioIn) continue;
                isolato.ContagioIn = 0;
                int quanti = 0;
                foreach (Isolato vicino in Quartiere.Isolati)
                    if (Rete.Confinanti(isolato.Id, vicino.Id) && vicino.Salute < Parametri.SaluteContagio)
                    {
                        vicino.Salute = Entro100(vicino.Salute - Parametri.CaloSaluteInfluenza);
                        quanti++;
                    }

                _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.Contagio, IdFazione.Giocatore, isolato.Id, Quanti: quanti));
            }
        }

        // ------------------------------------------------------------------ gli eventi nuovi: quando sono possibili

        /// <summary>Le situazioni a caso possibili adesso (non quelle a scatto: negozianti e poliziotto).</summary>
        private IEnumerable<TipoEvento> SituazioniACaso()
        {
            ParametriSimulazione p = Parametri;
            if (p.InfluenzaPossibile && IsolatiConInfluenza().Count > 0) yield return TipoEvento.Influenza;
            if (p.LottoContesoPossibile && LottiContesi().Count > 0) yield return TipoEvento.LottoConteso;
            if (p.IncendioPossibile && DaIncendiare().Count > 0) yield return TipoEvento.Incendio;
            if (p.BlackoutPossibile && IsolatiTuoi().Count > 0) yield return TipoEvento.Blackout;
        }

        private List<Isolato> IsolatiTuoi()
        {
            var tuoi = new List<Isolato>();
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa == IdFazione.Giocatore) tuoi.Add(isolato);
            return tuoi;
        }

        /// <summary>Gli isolati con salute sotto 35 e senza clinica aperta li' o accanto.</summary>
        private List<Isolato> IsolatiConInfluenza()
        {
            var malati = new List<Isolato>();
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.Salute >= Parametri.SaluteInfluenza) continue;
                bool clinica = false;
                foreach (Isolato vicino in Quartiere.Isolati)
                    if ((vicino.Id == isolato.Id || Rete.Confinanti(isolato.Id, vicino.Id)) && Aperto(vicino, TipoEdificio.Clinica))
                        clinica = true;
                if (!clinica) malati.Add(isolato);
            }

            return malati;
        }

        /// <summary>I tuoi isolati con una bancarella indipendente, una meta' libera e nessun parco.</summary>
        private List<(Isolato Isolato, Attivita Bancarella)> LottiContesi()
        {
            var lotti = new List<(Isolato, Attivita)>();
            foreach (Isolato isolato in IsolatiTuoi())
            {
                if (isolato.ParcoProntoDa != 0 || MetaLibera(isolato) < 0) continue;
                foreach (Attivita a in isolato.Attivita)
                    if (a.Indipendente && a.Livello == 1 && a.Pronta(SettimanaInCorso))
                    {
                        lotti.Add((isolato, a));
                        break;
                    }
            }

            return lotti;
        }

        /// <summary>I tuoi edifici e le tue attivita' pronti, nei tuoi isolati, non gia' bruciati. Id negativo: attivita' (-1 - id).</summary>
        private List<(Isolato Isolato, int Cosa)> DaIncendiare()
        {
            int settimana = SettimanaInCorso;
            var cose = new List<(Isolato, int)>();
            foreach (Isolato isolato in IsolatiTuoi())
            {
                foreach (Edificio e in isolato.Edifici)
                    if (e.Di == IdFazione.Giocatore && e.Pronto(settimana) && !e.Incendiato) cose.Add((isolato, e.Id));
                foreach (Attivita a in isolato.Attivita)
                    if (a.Di == IdFazione.Giocatore && a.Pronta(settimana) && !a.Incendiata) cose.Add((isolato, -1 - a.Id));
            }

            return cose;
        }

        /// <summary>I negozi indipendenti nell'isolato del supermercato o accanto.</summary>
        private List<Attivita> NegoziAccanto(int isolato)
        {
            var negozi = new List<Attivita>();
            foreach (Isolato vicino in Quartiere.Isolati)
            {
                if (vicino.Id != isolato && !Rete.Confinanti(isolato, vicino.Id)) continue;
                foreach (Attivita a in vicino.Attivita)
                    if (a.Indipendente && a.Ramo == Ramo.Commercio) negozi.Add(a);
            }

            return negozi;
        }

        /// <summary>Un testimone per denunciare il poliziotto: ti segue e ha poca paura della banda.</summary>
        private bool CeUnTestimone()
        {
            if (!Fazione(IdFazione.Rivale).InScena) return false;
            foreach (Abitante a in Quartiere.Abitanti)
                if (PosizioneDi(a).Segue(IdFazione.Giocatore) && a.Paura(IdFazione.Rivale) < Parametri.SogliaPauraTestimone) return true;
            return false;
        }

        private int SeguonoQui(Isolato isolato, IdFazione chi)
        {
            int n = 0;
            foreach (Abitante a in isolato.Abitanti)
                if (PosizioneDi(a).Segue(chi)) n++;
            return n;
        }

        // ------------------------------------------------------------------ gli eventi nuovi: aprirli

        /// <summary>Crea una situazione nuova (null se non e' possibile adesso).</summary>
        private Evento CreaSituazione(TipoEvento tipo)
        {
            IRng dado = DadoEventi;
            int settimana = SettimanaInCorso;
            switch (tipo)
            {
                case TipoEvento.Influenza:
                {
                    List<Isolato> malati = IsolatiConInfluenza();
                    if (malati.Count == 0) return null;
                    Isolato isolato = malati[dado.ProssimoIntero(malati.Count)];
                    return ConLeScelte(new Evento(tipo, settimana, null, new[] { isolato.Id }, Array.Empty<SceltaEvento>()));
                }

                case TipoEvento.LottoConteso:
                {
                    var lotti = LottiContesi();
                    if (lotti.Count == 0) return null;
                    (Isolato isolato, Attivita bancarella) = lotti[dado.ProssimoIntero(lotti.Count)];
                    return ConLeScelte(new Evento(tipo, settimana, bancarella.Gestore >= 0 ? bancarella.Gestore : (int?)null,
                        new[] { isolato.Id }, Array.Empty<SceltaEvento>(), Attivita: bancarella.Id));
                }

                case TipoEvento.NegoziantiControIlSupermercato:
                {
                    Attivita supermercato = _supermercatoNuovo >= 0 ? AttivitaConId(_supermercatoNuovo) : null;
                    _supermercatoNuovo = -1;
                    if (supermercato == null || supermercato.Di != IdFazione.Giocatore || NegoziAccanto(supermercato.Isolato).Count == 0) return null;
                    return ConLeScelte(new Evento(tipo, settimana, null, new[] { supermercato.Isolato }, Array.Empty<SceltaEvento>(),
                        Attivita: supermercato.Id));
                }

                case TipoEvento.Incendio:
                {
                    var cose = DaIncendiare();
                    if (cose.Count == 0) return null;
                    (Isolato isolato, int cosa) = cose[dado.ProssimoIntero(cose.Count)];
                    Evento e;
                    if (cosa >= 0)
                    {
                        Edificio edificio = EdificioConId(cosa);
                        edificio.Incendiato = true;
                        e = new Evento(tipo, settimana, null, new[] { isolato.Id }, Array.Empty<SceltaEvento>(), Edificio: cosa);
                    }
                    else
                    {
                        Attivita a = AttivitaConId(-1 - cosa);
                        a.Incendiata = true;
                        e = new Evento(tipo, settimana, null, new[] { isolato.Id }, Array.Empty<SceltaEvento>(), Attivita: a.Id);
                    }

                    return ConLeScelte(e);
                }

                case TipoEvento.Blackout:
                {
                    List<Isolato> tuoi = IsolatiTuoi();
                    if (tuoi.Count == 0) return null;
                    Isolato isolato = tuoi[dado.ProssimoIntero(tuoi.Count)];
                    var vicini = new List<Isolato>();
                    foreach (Isolato v in Quartiere.Isolati)
                        if (Rete.Confinanti(isolato.Id, v.Id)) vicini.Add(v);
                    Isolato vicino = vicini[dado.ProssimoIntero(vicini.Count)];
                    int fino = settimana + Parametri.SettimaneBlackout - 1;
                    foreach (Isolato b in new[] { isolato, vicino }) Spegni(b, fino);
                    AggiornaAmbienti();
                    return ConLeScelte(new Evento(tipo, settimana, null, new[] { isolato.Id, vicino.Id }, Array.Empty<SceltaEvento>()));
                }

                case TipoEvento.PoliziottoChiudeUnOcchio:
                {
                    _poliziottoIn = 0;
                    if (PoliziaCorrottaDa != IdFazione.Rivale) return null;
                    PostoDiPolizia(out int dove);
                    return ConLeScelte(new Evento(tipo, settimana, null, new[] { dove }, Array.Empty<SceltaEvento>()));
                }

                default:
                    return SituazioneNuova(tipo) ? CreaSituazioneNuova(tipo) : CreaMomento(tipo); // T64
            }
        }

        private static void Spegni(Isolato isolato, int fino)
        {
            isolato.BuioFinoA = fino;
            foreach (Edificio e in isolato.Edifici) e.SpentoFinoA = fino;
            foreach (Attivita a in isolato.Attivita) a.SpentaFinoA = fino;
        }

        /// <summary>L'evento con le scelte da mostrare e quelle possibili adesso.</summary>
        private Evento ConLeScelte(Evento e)
        {
            SceltaEvento[] mostrate = ScelteDa(e);
            var possibili = new List<SceltaEvento>();
            foreach (SceltaEvento s in mostrate)
                if (MotivoScelta(e with { Mostrate = mostrate }, s) == MotivoRifiuto.Nessuno) possibili.Add(s);
            return e with { Scelte = possibili, Mostrate = mostrate };
        }

        /// <summary>Le tre scelte di una situazione (o di un momento di una storia).</summary>
        private SceltaEvento[] ScelteDa(Evento e)
        {
            switch (e.Tipo)
            {
                case TipoEvento.Influenza: return new[] { SceltaEvento.CurareTutti, SceltaEvento.ChiedereAiVicini, SceltaEvento.Aspettare };
                case TipoEvento.LottoConteso: return new[] { SceltaEvento.ParcoAMetaPrezzo, SceltaEvento.NegozioSubito, SceltaEvento.NonDecidere };
                case TipoEvento.NegoziantiControIlSupermercato:
                    return new[] { SceltaEvento.AndareAvanti, SceltaEvento.Accordo, SceltaEvento.ComprareILoroNegozi };
                case TipoEvento.Incendio: return new[] { SceltaEvento.RiparareSubito, SceltaEvento.RiparareConIVicini, SceltaEvento.LasciarloChiuso };
                case TipoEvento.Blackout:
                    return new[] { SceltaEvento.SquadraPrivata, SceltaEvento.OrganizzareIViciniAlBuio, SceltaEvento.AspettareLaLuce };
                case TipoEvento.PoliziottoChiudeUnOcchio:
                    return new[] { SceltaEvento.DenunciareIlPoliziotto, SceltaEvento.PagareDiPiu, SceltaEvento.LasciarCorrereIlPoliziotto };
                default: return ScelteDellaTrattativa(e) ?? ScelteDellOfferta(e) ?? ScelteNuove(e) ?? ScelteDelMomento(e); // rivale vivo 4 e 5, T64
            }
        }

        /// <summary>
        /// Le scelte da mostrare per un evento: per quelli della parte 4 vengono dal nucleo (cambiano con il momento della
        /// storia); per gli altri null, e il gioco usa le sue.
        /// </summary>
        public IReadOnlyList<SceltaEvento> ScelteMostrate(Evento e) => e.Mostrate;

        /// <summary>Tempo e denaro di una scelta della parte 4, adesso.</summary>
        public (int Tempo, int Denaro) CostoScelta(Evento e, SceltaEvento s)
        {
            ParametriSimulazione p = Parametri;
            switch (s)
            {
                case SceltaEvento.CurareTutti:
                    return (0, Aperto(Quartiere.Isolati[e.Isolati[0]], TipoEdificio.Ambulatorio) ? p.CostoCurareConAmbulatorio : p.CostoCurare);
                case SceltaEvento.ChiedereAiVicini: return (p.TempoViciniInfluenza, 0);
                case SceltaEvento.ParcoAMetaPrezzo: return (0, Arrotonda(p.CostoParcoPagato * p.QuotaParcoConteso));
                case SceltaEvento.ComprareILoroNegozi:
                    return (0, e.Attivita.HasValue ? p.CostoNegozioDeiNegozianti * NegoziAccanto(e.Isolati[0]).Count : 0);
                case SceltaEvento.RiparareSubito:
                    if (e.Edificio.HasValue) return (0, CostoRiparare(EdificioConId(e.Edificio.Value)));
                    return (0, e.Attivita.HasValue && AttivitaConId(e.Attivita.Value) != null ? CostoRiparare(AttivitaConId(e.Attivita.Value)) : 0);
                case SceltaEvento.RiparareConIVicini: return (p.TempoRiparareConIVicini, 0);
                case SceltaEvento.SquadraPrivata: return (0, p.CostoSquadraPrivata);
                case SceltaEvento.OrganizzareIViciniAlBuio: return (p.TempoViciniBlackout, 0);
                case SceltaEvento.DenunciareIlPoliziotto: return (p.TempoAzione, 0);
                case SceltaEvento.PagareDiPiu: return (0, p.CostoPagareDiPiu);
                default: return SceltaNuova(s) ? CostoSceltaNuova(s) : CostoDelMomento(s); // T64
            }
        }

        /// <summary>Perche' una scelta della parte 4 non si puo' fare adesso (Nessuno se si puo').</summary>
        public MotivoRifiuto MotivoScelta(Evento e, SceltaEvento s)
        {
            if (e.Mostrate == null || !Contiene(e.Mostrate, s)) return MotivoRifiuto.SceltaNonDisponibile;
            Fazione tu = Fazione(IdFazione.Giocatore);
            (int tempo, int denaro) = CostoScelta(e, s);
            MotivoRifiuto condizione = CondizioneScelta(e, s);
            if (condizione != MotivoRifiuto.Nessuno) return condizione;
            if (tu.Tempo < tempo) return MotivoRifiuto.TempoInsufficiente;
            return tu.Denaro < denaro ? MotivoRifiuto.DenaroInsufficiente : MotivoRifiuto.Nessuno;
        }

        private MotivoRifiuto CondizioneScelta(Evento e, SceltaEvento s)
        {
            switch (s)
            {
                case SceltaEvento.RiparareConIVicini:
                    return SeguonoQui(Quartiere.Isolati[e.Isolati[0]], IdFazione.Giocatore) < Parametri.PersoneRiparareConIVicini
                        ? MotivoRifiuto.PocheConTe : MotivoRifiuto.Nessuno;
                case SceltaEvento.DenunciareIlPoliziotto:
                    return CeUnTestimone() ? MotivoRifiuto.Nessuno : MotivoRifiuto.TestimoneNonValido;
                case SceltaEvento.ParcoAMetaPrezzo:
                    return MetaLibera(Quartiere.Isolati[e.Isolati[0]]) < 0 ? MotivoRifiuto.LottoOccupato : MotivoRifiuto.Nessuno;
                case SceltaEvento.NegozioSubito:
                    return PrimaCasellaPer(Quartiere.Isolati[e.Isolati[0]], 1) < 0 ? MotivoRifiuto.LottoOccupato : MotivoRifiuto.Nessuno;
                case SceltaEvento.ChiedereCinquanta: // T69
                    return NonHaICrediti(Parametri.CreditiInPiuChiesti) ? MotivoRifiuto.NonHaICrediti : MotivoRifiuto.Nessuno;
                default: return SceltaNuova(s) ? CondizioneSceltaNuova(e, s) : CondizioneDelMomento(e, s); // T64
            }
        }

        // ------------------------------------------------------------------ gli eventi nuovi: le scelte

        /// <summary>Applica una scelta della parte 4; falso se la scelta non e' sua.</summary>
        private bool ApplicaSceltaNuova(Evento evento, SceltaEvento scelta, EsitoAzione esito)
        {
            if (evento.Mostrate == null) return false;
            const IdFazione io = IdFazione.Giocatore;
            Fazione giocatore = Fazione(io);
            ParametriSimulazione p = Parametri;
            (int tempo, int denaro) = CostoScelta(evento, scelta);
            giocatore.Tempo -= tempo;
            giocatore.Denaro -= denaro;
            giocatore.Spende(VoceSpesa.Eventi, denaro); // rivale vivo 6
            Isolato isolato = Quartiere.Isolati[evento.Isolati[0]];
            int settimana = SettimanaInCorso;
            if (ApplicaSceltaDellaTrattativa(scelta)) return true; // rivale vivo 4
            if (ApplicaSceltaDellOfferta(evento, scelta)) return true; // rivale vivo 5

            switch (scelta)
            {
                case SceltaEvento.CurareTutti:
                    isolato.Salute = Entro100(isolato.Salute + p.SaluteCurare);
                    break;
                case SceltaEvento.ChiedereAiVicini:
                    isolato.Salute = Entro100(isolato.Salute + p.SaluteVicini);
                    isolato.Coesione = Math.Min(100, isolato.Coesione + p.CoesioneViciniInfluenza);
                    break;
                case SceltaEvento.Aspettare:
                    isolato.Salute = Entro100(isolato.Salute - p.CaloSaluteInfluenza);
                    isolato.ContagioIn = settimana + p.SettimaneContagio;
                    break;

                case SceltaEvento.ParcoAMetaPrezzo:
                {
                    ApriIlCantiere(isolato, io, MetaLibera(isolato), piccolo: false);
                    if (evento.Abitante.HasValue)
                        Varia(Quartiere.Abitanti[evento.Abitante.Value], io, Grandezza.Sostegno, -p.SostegnoGestoreConteso, Causa.Situazione);
                    break;
                }

                case SceltaEvento.NegozioSubito:
                {
                    Attivita bancarella = AttivitaConId(evento.Attivita.Value);
                    if (bancarella != null)
                    {
                        bancarella.Casella = PrimaCasellaPer(isolato, 1);
                        bancarella.Larghezza = 1;
                        bancarella.LivelloPrima = 1;
                        bancarella.Livello = 2;
                        bancarella.ProntaDa = settimana;
                        SgomberaSotto(isolato);
                    }

                    foreach (Abitante a in isolato.Abitanti)
                        if (a.Id != evento.Abitante) Varia(a, io, Grandezza.Sostegno, -p.SostegnoAltriConteso, Causa.Situazione);
                    break;
                }

                case SceltaEvento.NonDecidere:
                    isolato.Coesione = Math.Max(0, isolato.Coesione - p.CoesioneConteso);
                    break;

                case SceltaEvento.AndareAvanti: break;
                case SceltaEvento.Accordo:
                {
                    Attivita supermercato = AttivitaConId(evento.Attivita.Value);
                    if (supermercato != null) supermercato.Accordo = true;
                    break;
                }

                case SceltaEvento.ComprareILoroNegozi:
                    foreach (Attivita a in NegoziAccanto(isolato.Id))
                    {
                        a.Di = io;
                        a.CostoUltimoLivello = p.CostoNegozioDeiNegozianti;
                        Abitante gestore = a.Gestore >= 0 ? Quartiere.Abitanti[a.Gestore] : null;
                        if (gestore != null && gestore.Impiego == Impiego.Nessuno && p.LavoraPerTe) Impiega(gestore, a, Impiego.Dipendente);
                    }

                    break;

                case SceltaEvento.RiparareSubito:
                case SceltaEvento.RiparareConIVicini:
                    if (Regola(TipoQuartiere.InCrisi)) SegnaMeritoDoppio(isolato.Id); // T62
                    if (evento.Edificio.HasValue) EdificioConId(evento.Edificio.Value).Incendiato = false;
                    else if (AttivitaConId(evento.Attivita.Value) is Attivita bruciata) bruciata.Incendiata = false;
                    break;
                case SceltaEvento.LasciarloChiuso: break;

                case SceltaEvento.SquadraPrivata:
                    foreach (int id in evento.Isolati) Spegni(Quartiere.Isolati[id], 0);
                    AggiornaAmbienti();
                    break;
                case SceltaEvento.OrganizzareIViciniAlBuio:
                    foreach (int id in evento.Isolati)
                        Quartiere.Isolati[id].Coesione = Math.Min(100, Quartiere.Isolati[id].Coesione + p.CoesioneBlackout);
                    break;
                case SceltaEvento.AspettareLaLuce:
                    foreach (int id in evento.Isolati)
                        foreach (Abitante a in Quartiere.Isolati[id].Abitanti)
                            Varia(a, io, Grandezza.Sostegno, -p.SostegnoBlackout, Causa.Situazione);
                    break;

                case SceltaEvento.DenunciareIlPoliziotto:
                    AggiungiSospetto(Fazione(IdFazione.Rivale), p.SospettoPoliziotto);
                    PuliscilaPolizia();
                    Proteggi(settimana + p.SettimaneProtettaDenuncia - 1); // T50: da questa settimana, per 8
                    break;
                case SceltaEvento.PagareDiPiu:
                    PuliscilaPolizia();
                    Proteggi(settimana + p.SettimaneProtettaPagando - 1); // T50: da questa settimana, per 4
                    break;
                case SceltaEvento.LasciarCorrereIlPoliziotto: break;

                default:
                    if (SceltaNuova(scelta)) ApplicaSceltaDeiQuartieri(evento, scelta); // T64
                    else ApplicaMomento(evento, scelta, esito);
                    break;
            }

            ScriviLaScelta(evento, scelta); // T64
            return true;
        }
    }
}
