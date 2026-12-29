using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Rivale vivo 4: che cosa si propone.</summary>
    public enum TipoProposta
    {
        Nessuna = 0,

        /// <summary>Tregua: per qualche settimana nessuno agisce negli isolati dell'altro.</summary>
        Tregua = 1,

        /// <summary>Scambio: un tuo isolato per uno suo.</summary>
        Scambio = 2,

        /// <summary>Lasciare: lo paghi perche' ritiri gli uomini da un isolato e non ci torni per un po'.</summary>
        Lasciare = 3
    }

    /// <summary>Rivale vivo 4: che cosa rispondera'.</summary>
    public enum RispostaPrevista
    {
        Accettera,
        Incerta,
        Rifiutera
    }

    /// <summary>Rivale vivo 4: le ragioni che pesano sulla risposta.</summary>
    public enum RagioneTrattativa
    {
        /// <summary>Chi e' in vantaggio (gli isolati tenuti).</summary>
        Vantaggio,

        /// <summary>Gli isolati che nomina la sua voce (pubblica): mai quale e' il vero.</summary>
        Piano,

        /// <summary>I crediti in gioco, e se lui puo' pagare.</summary>
        Crediti,

        /// <summary>Le tregue che hai rotto.</summary>
        Promesse,

        /// <summary>Il suo temperamento.</summary>
        Temperamento,

        /// <summary>Lasciare: i suoi uomini in quell'isolato.</summary>
        Uomini
    }

    /// <summary>Rivale vivo 4: una ragione con il suo peso (positivo: verso il si').</summary>
    public sealed record Ragione(RagioneTrattativa Tipo, double Peso);

    /// <summary>
    /// Rivale vivo 4: la risposta prevista prima di proporre. Accettera' con probabilita' 1, rifiutera' con 0, incerta con
    /// la probabilita' in mezzo (tirata con un generatore suo). <see cref="Ragioni"/>: dalla piu' pesante.
    /// </summary>
    public sealed record PrevisioneTrattativa(RispostaPrevista Risposta, double Probabilita, IReadOnlyList<Ragione> Ragioni);

    /// <summary>Rivale vivo 4: una proposta fatta, di chi, e come e' andata.</summary>
    public sealed record Trattativa(int Settimana, IdFazione Chi, TipoProposta Tipo, int Isolato, int Suo, int Crediti, bool Accettata,
        double Probabilita);

    /// <summary>Rivale vivo 4: che cosa continua da solo durante la tregua (correzione 4).</summary>
    public enum TipoEffettoAutomatico
    {
        /// <summary>Il covo di Di nell'Isolato fa paura nell'isolato Verso, tenuto dall'altro.</summary>
        CovoFaPaura,

        /// <summary>Le attivita' di Di nell'Isolato, tenuto dall'altro, danno lavoro: chi ci lavora conta per Di.</summary>
        AttivitaDannoLavoro
    }

    public sealed record EffettoAutomatico(TipoEffettoAutomatico Tipo, IdFazione Di, int Isolato, int Verso);

    /// <summary>
    /// Un rivale vivo, parte 4 (docs/PASSO_RIVALE_VIVO.md): trattare. Tregua, scambio di isolati, pagare perche' lasci un
    /// isolato; la risposta prevista prima di proporre; il rivale che propone la tregua e che la rompe. Tutto
    /// [inventata per il gioco], sotto l'interruttore <see cref="ParametriSimulazione.Trattare"/>.
    /// </summary>
    public sealed partial class Partita
    {
        private const int SemeDellaTrattativa = 0x7EA7A4;

        private IRng _rngTratta;
        private int _treguaDa, _treguaFinoA;
        private IdFazione _treguaDi;
        private int _tradimentoIn;
        private int _tregueRotteDaTe;
        private int _nienteTregueFinoA;
        private int _ultimaPropostaRivale;
        private int _volteLasciare;
        private readonly Dictionary<int, (IdFazione Di, int FinoA)> _protetti = new Dictionary<int, (IdFazione, int)>();
        private readonly Dictionary<int, int> _lasciatiDalRivale = new Dictionary<int, int>();
        private readonly List<Trattativa> _trattative = new List<Trattativa>();

        private void PreparaLaTrattativa() => _rngTratta = new Rng(Impostazioni.Seme ^ SemeDellaTrattativa);

        private void CopiaLaTrattativa(Partita o, IRng dado)
        {
            _rngTratta = dado;
            _treguaDa = o._treguaDa;
            _treguaFinoA = o._treguaFinoA;
            _treguaDi = o._treguaDi;
            _tradimentoIn = o._tradimentoIn;
            _tregueRotteDaTe = o._tregueRotteDaTe;
            _nienteTregueFinoA = o._nienteTregueFinoA;
            _ultimaPropostaRivale = o._ultimaPropostaRivale;
            _volteLasciare = o._volteLasciare;
            foreach (KeyValuePair<int, (IdFazione, int)> kv in o._protetti) _protetti[kv.Key] = kv.Value;
            foreach (KeyValuePair<int, int> kv in o._lasciatiDalRivale) _lasciatiDalRivale[kv.Key] = kv.Value;
            _trattative.AddRange(o._trattative);
        }

        // ------------------------------------------------------------------ lo stato pubblico

        /// <summary>4: c'e' una tregua adesso.</summary>
        public bool InTregua => _treguaFinoA > 0;

        /// <summary>4: l'ultima settimana della tregua (0: nessuna tregua).</summary>
        public int TreguaFinoA => _treguaFinoA;

        /// <summary>4: da quale settimana dura la tregua, e chi l'ha proposta.</summary>
        public int TreguaDa => _treguaDa;

        public IdFazione TreguaPropostaDa => _treguaDi;

        /// <summary>4: le proposte fatte, tue e sue, in ordine.</summary>
        public IReadOnlyList<Trattativa> Trattative => _trattative;

        /// <summary>4: quante tregue hai rotto.</summary>
        public int TregueRotteDaTe => _tregueRotteDaTe;

        /// <summary>4: fino a quale settimana il rivale non accetta tregue, perche' hai rotto l'ultima (0: nessun limite).</summary>
        public int NienteTregueFinoA => _nienteTregueFinoA;

        /// <summary>4: il prezzo di Lasciare adesso: 80, poi 40 in piu' ogni volta che lo rifai.</summary>
        public int PrezzoLasciare => Parametri.CostoLasciare + _volteLasciare * Parametri.AumentoLasciare;

        /// <summary>4: lo scambio protegge l'isolato ricevuto: fino a quale settimana (0: non protetto) e per chi.</summary>
        public int ProtettoFinoA(int isolato) => _protetti.TryGetValue(isolato, out var p) && SettimanaInCorso <= p.FinoA ? p.FinoA : 0;

        /// <summary>4: fino a quale settimana il rivale ha promesso di non tornare in quell'isolato (0: nessuna promessa).</summary>
        public int LasciatoFinoA(int isolato) =>
            _lasciatiDalRivale.TryGetValue(isolato, out int fino) && SettimanaInCorso <= fino ? fino : 0;

        /// <summary>4: con un informatore, se il rivale ha deciso di rompere la tregua (la settimana dopo).</summary>
        internal bool RivalePensaDiTradire => InTregua && _tradimentoIn > 0;

        /// <summary>Per l'informatore (parte 3): il rivale rompera' la tregua la settimana dopo. Pubblico solo con un informatore.</summary>
        public bool TradimentoAnnunciato => HaUnInformatore && RivalePensaDiTradire;

        /// <summary>4: da quale settimana puoi fare la prossima proposta (una ogni 4 settimane).</summary>
        public int ProssimaProposta(IdFazione chi) =>
            UltimaFatta(chi, TipoAzione.Trattare) is int s ? s + Parametri.SettimaneTraProposte : 0;

        /// <summary>
        /// 4d: tregua e scambio non si fanno se uno dei due tiene almeno 4 isolati, ne' nelle ultime 8 settimane;
        /// Nessuno se si puo'.
        /// </summary>
        public MotivoRifiuto LimitiDellAccordo()
        {
            ParametriSimulazione p = Parametri;
            int massimi = IsolatiMassimiPerTrattare;
            if (IsolatiTenuti(IdFazione.Giocatore) >= massimi || IsolatiTenuti(IdFazione.Rivale) >= massimi)
                return MotivoRifiuto.TroppiIsolatiPerTrattare;
            return RestanoAlmeno(p.SettimaneFinaliSenzaTrattative, SettimanaInCorso) ? MotivoRifiuto.Nessuno : MotivoRifiuto.FinePartitaVicina;
        }

        // ------------------------------------------------------------------ le azioni

        private static bool AzioneDellaTrattativa(TipoAzione tipo) => tipo == TipoAzione.Trattare || tipo == TipoAzione.RompereLaTregua;

        private (int Tempo, int Denaro) CostoTrattativa(Azione azione) =>
            azione.Tipo == TipoAzione.Trattare ? (Parametri.TempoProposta, 0) : (0, 0);

        private MotivoRifiuto RequisitiTrattativa(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            if (!p.Trattare || azione.Chi != IdFazione.Giocatore) return MotivoRifiuto.BersaglioNonValido;
            if (azione.Tipo == TipoAzione.RompereLaTregua) return InTregua ? MotivoRifiuto.Nessuno : MotivoRifiuto.NonInTregua;

            int k = azione.Quanti / 10;
            TipoProposta tipo = azione.Proposta;
            bool creditiValidi = k == 0 || k == 1 || k == 2 || k == 4 || k == -1 || k == -2 || k == -4;
            if (tipo == TipoProposta.Nessuna || !creditiValidi || (tipo == TipoProposta.Lasciare && k != 0))
                return MotivoRifiuto.BersaglioNonValido;
            if (SettimanaInCorso < ProssimaProposta(azione.Chi)) return MotivoRifiuto.TroppoPresto;

            Fazione tu = Fazione(IdFazione.Giocatore);
            IdFazione lui = IdFazione.Rivale;
            switch (tipo)
            {
                case TipoProposta.Tregua:
                {
                    if (InTregua) return MotivoRifiuto.GiaInTregua;
                    MotivoRifiuto limiti = LimitiDellAccordo();
                    if (limiti != MotivoRifiuto.Nessuno) return limiti;
                    if (SettimanaInCorso <= _nienteTregueFinoA) return MotivoRifiuto.NonSiFida;
                    break;
                }

                case TipoProposta.Scambio:
                {
                    MotivoRifiuto limiti = LimitiDellAccordo();
                    if (limiti != MotivoRifiuto.Nessuno) return limiti;
                    Isolato mio = IsolatoValido(azione.Bersaglio), suo = IsolatoValido(azione.Da);
                    if (mio == null || suo == null || mio.TenutoDa != IdFazione.Giocatore || suo.TenutoDa != lui) return MotivoRifiuto.ScambioNonValido;
                    if (mio.Id == tu.IsolatoDiPartenza || suo.Id == Fazione(lui).IsolatoDiPartenza) return MotivoRifiuto.IsolatoDiCasa;
                    if (!ConfinaCon(mio.Id, lui, suo.Id) || !ConfinaCon(suo.Id, IdFazione.Giocatore, mio.Id)) return MotivoRifiuto.ScambioLontano;
                    break;
                }

                default:
                {
                    Isolato dove = IsolatoValido(azione.Bersaglio);
                    if (dove == null || dove.TenutoDa == lui) return MotivoRifiuto.BersaglioNonValido;
                    if (LasciatoFinoA(dove.Id) > 0) return MotivoRifiuto.GiaLasciato;
                    bool nomina = UltimaVoceDelRivale() is Voce v && v.Nomina(dove.Id);
                    if (dove.Uomini(lui) == 0 && !nomina) return MotivoRifiuto.NienteDaLasciare;
                    if (tu.Denaro < PrezzoLasciare) return MotivoRifiuto.DenaroInsufficiente;
                    break;
                }
            }

            int crediti = azione.CreditiOfferti;
            if (crediti < 0 && NonHaICrediti(-crediti)) return MotivoRifiuto.NonHaICrediti; // T69
            return crediti > 0 && tu.Denaro < crediti ? MotivoRifiuto.DenaroInsufficiente : MotivoRifiuto.Nessuno;
        }

        /// <summary>T69: chiedi al rivale crediti che non ha (con la regola accesa).</summary>
        private bool NonHaICrediti(int crediti) => Parametri.ChiedereSoloCreditiCheHa && Fazione(IdFazione.Rivale).Denaro < crediti;

        /// <summary>L'isolato confina con uno tenuto da chi (escluso quello indicato).</summary>
        private bool ConfinaCon(int isolato, IdFazione chi, int escluso)
        {
            foreach (Isolato b in Quartiere.Isolati)
                if (b.Id != escluso && b.TenutoDa == chi && Rete.Confinanti(b.Id, isolato)) return true;
            return false;
        }

        private Voce UltimaVoceDelRivale()
        {
            for (int i = _voci.Count - 1; i >= 0; i--)
                if (_voci[i].Fazione == IdFazione.Rivale) return _voci[i];
            return null;
        }

        /// <summary>
        /// 4b: che cosa rispondera' il rivale alla proposta, con le ragioni. Usa solo lo stato pubblico (la voce, non il piano
        /// vero: correzione 1) piu' il suo temperamento e i suoi crediti, che sono suoi. Punteggio s: probabilita' 0,5 + s,
        /// tra 0 e 1. [inventata per il gioco]
        /// </summary>
        public PrevisioneTrattativa Prevedi(Azione azione)
        {
            var ragioni = new List<Ragione>();
            void Aggiungi(RagioneTrattativa r, double peso)
            {
                if (Math.Abs(peso) > 1e-9) ragioni.Add(new Ragione(r, peso));
            }

            ParametriSimulazione p = Parametri;
            IdFazione lui = IdFazione.Rivale;
            int vantaggio = IsolatiTenuti(IdFazione.Giocatore) - IsolatiTenuti(lui);
            Voce voce = UltimaVoceDelRivale();
            int crediti = azione.CreditiOfferti;
            Temperamento t = TemperamentoRivale;
            double basso = 0;
            switch (azione.Proposta)
            {
                case TipoProposta.Tregua:
                {
                    Aggiungi(RagioneTrattativa.Vantaggio, 0.15 * vantaggio);
                    bool vuoleUnTuo = false, difendeUnSuo = false;
                    if (voce != null)
                        foreach (int id in voce.Possibili)
                        {
                            vuoleUnTuo |= Quartiere.Isolati[id].TenutoDa == IdFazione.Giocatore;
                            difendeUnSuo |= Quartiere.Isolati[id].TenutoDa == lui;
                        }

                    Aggiungi(RagioneTrattativa.Piano, vuoleUnTuo ? -0.3 : difendeUnSuo ? 0.25 : 0);
                    Aggiungi(RagioneTrattativa.Crediti, CreditiNellaProposta(crediti));
                    Aggiungi(RagioneTrattativa.Promesse, -0.25 * _tregueRotteDaTe);
                    Aggiungi(RagioneTrattativa.Temperamento, t == Temperamento.Prudente ? 0.2 : t == Temperamento.Impulsivo ? -0.2 : 0);
                    break;
                }

                case TipoProposta.Scambio:
                    basso = -0.1;
                    Aggiungi(RagioneTrattativa.Piano,
                        (voce != null && voce.Nomina(azione.Bersaglio) ? 0.35 : 0) - (voce != null && voce.Nomina(azione.Da) ? 0.35 : 0));
                    Aggiungi(RagioneTrattativa.Crediti, CreditiNellaProposta(crediti));
                    Aggiungi(RagioneTrattativa.Promesse, -0.15 * _tregueRotteDaTe);
                    Aggiungi(RagioneTrattativa.Temperamento, t == Temperamento.Calcolatore ? 0.15 : t == Temperamento.Impulsivo ? -0.15 : 0);
                    break;

                default:
                {
                    basso = 0.1;
                    Isolato dove = IsolatoValido(azione.Bersaglio);
                    Aggiungi(RagioneTrattativa.Vantaggio, 0.1 * vantaggio);
                    Aggiungi(RagioneTrattativa.Piano, voce != null && dove != null && voce.Nomina(dove.Id) ? -0.45 : 0);
                    Aggiungi(RagioneTrattativa.Crediti, 0.2 + 0.1 * _volteLasciare);
                    Aggiungi(RagioneTrattativa.Uomini, dove == null ? 0 : -0.1 * dove.Uomini(lui));
                    Aggiungi(RagioneTrattativa.Promesse, -0.15 * _tregueRotteDaTe);
                    Aggiungi(RagioneTrattativa.Temperamento, t == Temperamento.Prudente ? 0.15 : t == Temperamento.Impulsivo ? -0.2 : 0);
                    break;
                }
            }

            double s = basso;
            foreach (Ragione r in ragioni) s += r.Peso;
            double probabilita = Math.Max(0, Math.Min(1, 0.5 + s));
            probabilita = Math.Round(probabilita * 20) / 20; // a passi del 5%
            ragioni.Sort((a, b) => Math.Abs(b.Peso).CompareTo(Math.Abs(a.Peso)) is int c && c != 0 ? c : a.Tipo.CompareTo(b.Tipo));
            RispostaPrevista risposta = probabilita >= 1 ? RispostaPrevista.Accettera : probabilita <= 0 ? RispostaPrevista.Rifiutera : RispostaPrevista.Incerta;
            return new PrevisioneTrattativa(risposta, probabilita, ragioni);
        }

        /// <summary>I crediti offerti: +0,2 ogni 50 che gli dai; se li chiedi a lui e non li ha, rifiuta.</summary>
        private double CreditiNellaProposta(int crediti) =>
            crediti < 0 && Fazione(IdFazione.Rivale).Denaro < -crediti ? -2 : 0.2 * crediti / 50.0;

        private bool ApplicaTrattativa(Azione azione, EsitoAzione esito)
        {
            if (!AzioneDellaTrattativa(azione.Tipo)) return false;
            int settimana = SettimanaInCorso;
            if (azione.Tipo == TipoAzione.RompereLaTregua)
            {
                FineDellaTregua();
                foreach (Abitante a in Quartiere.Abitanti)
                    if (PosizioneDi(a).Segue(IdFazione.Giocatore))
                        Varia(a, IdFazione.Giocatore, Grandezza.Sostegno, -Parametri.CaloSostegnoTradimento, Causa.Tradimento);
                _nienteTregueFinoA = settimana + Parametri.SettimaneSenzaTregue;
                _tregueRotteDaTe++;
                _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.TreguaRotta, IdFazione.Giocatore));
                return true;
            }

            PrevisioneTrattativa previsione = Prevedi(azione);
            bool accetta = previsione.Risposta == RispostaPrevista.Accettera;
            if (previsione.Risposta == RispostaPrevista.Incerta)
            {
                accetta = _rngTratta.ProssimoDouble() < previsione.Probabilita;
                esito.Tiro = new Tiro(TipoTiro.Trattativa, previsione.Probabilita, null);
            }

            TipoProposta tipo = azione.Proposta;
            int crediti = tipo == TipoProposta.Lasciare ? PrezzoLasciare : azione.CreditiOfferti;
            _trattative.Add(new Trattativa(settimana, IdFazione.Giocatore, tipo, azione.Bersaglio, azione.Da, crediti, accetta,
                previsione.Probabilita));
            if (!accetta)
            {
                _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.PropostaRifiutata, IdFazione.Giocatore,
                    azione.Bersaglio, Quanti: (int)tipo));
                return true;
            }

            Passano(IdFazione.Giocatore, crediti);
            switch (tipo)
            {
                case TipoProposta.Tregua:
                    CominciaLaTregua(IdFazione.Giocatore);
                    break;
                case TipoProposta.Scambio:
                    Scambia(Quartiere.Isolati[azione.Bersaglio], Quartiere.Isolati[azione.Da]);
                    break;
                default:
                {
                    Isolato dove = Quartiere.Isolati[azione.Bersaglio];
                    Fazione(IdFazione.Rivale).UominiNonAssegnati += dove.Uomini(IdFazione.Rivale);
                    dove.ImpostaUomini(IdFazione.Rivale, 0);
                    _lasciatiDalRivale[dove.Id] = settimana + Parametri.SettimaneLasciato;
                    _volteLasciare++;
                    _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.IsolatoLasciato, IdFazione.Rivale, dove.Id,
                        Quanti: crediti));
                    break;
                }
            }

            return true;
        }

        /// <summary>I crediti passano da chi a l'altro (negativi: dall'altro a chi).</summary>
        private void Passano(IdFazione chi, int crediti)
        {
            Fazione(chi).Denaro -= crediti;
            Fazione(chi).Spende(VoceSpesa.Trattative, crediti); // rivale vivo 6
            Fazione(Altra(chi)).Denaro += crediti;
        }

        private void CominciaLaTregua(IdFazione chi)
        {
            int settimana = SettimanaInCorso;
            _treguaDa = settimana;
            _treguaFinoA = settimana + Parametri.SettimaneTregua - 1;
            _treguaDi = chi;
            _tradimentoIn = 0;
            // Gli uomini negli isolati tenuti dall'altro tornano subito liberi.
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (!isolato.TenutoDa.HasValue) continue;
                IdFazione altra = Altra(isolato.TenutoDa.Value);
                int uomini = isolato.Uomini(altra);
                if (uomini == 0) continue;
                Fazione(altra).UominiNonAssegnati += uomini;
                isolato.ImpostaUomini(altra, 0);
            }

            _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.TreguaFirmata, chi, Quanti: _treguaFinoA));
        }

        private void FineDellaTregua()
        {
            _treguaFinoA = 0;
            _treguaDa = 0;
            _tradimentoIn = 0;
        }

        /// <summary>
        /// 4a.2: chi cede ritira gli uomini e perde 10 di sostegno e di paura tra chi ci abita; per 6 settimane l'isolato
        /// ricevuto non si perde. Edifici e attivita' come quando un isolato si prende.
        /// </summary>
        private void Scambia(Isolato mio, Isolato suo)
        {
            int settimana = SettimanaInCorso;
            foreach ((Isolato isolato, IdFazione cede) in new[] { (mio, IdFazione.Giocatore), (suo, IdFazione.Rivale) })
            {
                IdFazione riceve = Altra(cede);
                Fazione(cede).UominiNonAssegnati += isolato.Uomini(cede);
                isolato.ImpostaUomini(cede, 0);
                foreach (Abitante a in isolato.Abitanti)
                {
                    Varia(a, cede, Grandezza.Sostegno, -Parametri.CaloScambio, Causa.Scambio);
                    Varia(a, cede, Grandezza.Paura, -Parametri.CaloScambio, Causa.Scambio);
                }

                isolato.PassaA(riceve, settimana);
                _protetti[isolato.Id] = (riceve, settimana + Parametri.SettimaneScambioProtetto - 1);
            }

            _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.ScambioFatto, IdFazione.Giocatore, mio.Id,
                Quanti: suo.Id));
        }

        /// <summary>4a.2, nello scatto: l'isolato ricevuto con uno scambio resta a chi l'ha ricevuto finche' e' protetto.</summary>
        private bool ProtettoPer(Isolato isolato, out IdFazione chi)
        {
            chi = default;
            if (!_protetti.TryGetValue(isolato.Id, out var p) || SettimanaInCorso > p.FinoA || isolato.TenutoDa != p.Di) return false;
            chi = p.Di;
            return true;
        }

        // ------------------------------------------------------------------ la tregua nelle azioni

        /// <summary>Le azioni il cui bersaglio e' una persona (con Far incontrare anche Da).</summary>
        private static bool SuUnaPersona(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.Parlare:
                case TipoAzione.Aiutare:
                case TipoAzione.ChiedereAUnMilitante:
                case TipoAzione.Denunciare:
                case TipoAzione.Intimidire:
                case TipoAzione.PunizioneEsemplare:
                case TipoAzione.FareUnFavore:
                case TipoAzione.Assumere:
                case TipoAzione.PrendereCliente:
                case TipoAzione.Licenziare:
                case TipoAzione.NominareCollaboratore:
                case TipoAzione.OrdineCollaboratore:
                case TipoAzione.RevocareCollaboratore:
                case TipoAzione.FarIncontrare:
                case TipoAzione.Ascoltare:
                    return true;
                default: return false;
            }
        }

        /// <summary>Le azioni senza un isolato toccato.</summary>
        private static bool SenzaIsolato(TipoAzione tipo) =>
            tipo == TipoAzione.Reclutare || tipo == TipoAzione.ComprareIlSilenzio || tipo == TipoAzione.Congedare
            || tipo == TipoAzione.ChiedereUnPrestito || tipo == TipoAzione.Rinforzi || AzioneDellaTrattativa(tipo);

        /// <summary>4a.1: in tregua si agisce sulle proprie attivita' e sui propri dipendenti anche negli isolati dell'altro.</summary>
        private bool SulSuo(Azione azione)
        {
            switch (azione.Tipo)
            {
                case TipoAzione.IngrandireAttivita:
                case TipoAzione.VendereAttivita:
                case TipoAzione.DemolireAttivita:
                case TipoAzione.RisolvereSciopero:
                case TipoAzione.Copertura:
                case TipoAzione.Licenziare:
                    return true;
                case TipoAzione.Riparare:
                    return azione.Da != Azione.Nessuno; // un'attivita' (un edificio ha Quanti)
                default: return false;
            }
        }

        private void IsolatiToccati(Azione azione, List<int> isolati)
        {
            if (SenzaIsolato(azione.Tipo)) return;
            if (SuUnaPersona(azione.Tipo))
            {
                if (AbitanteValido(azione.Bersaglio) is Abitante a) isolati.Add(a.Isolato);
                if (azione.Tipo == TipoAzione.FarIncontrare && AbitanteValido(azione.Da) is Abitante b) isolati.Add(b.Isolato);
                return;
            }

            if (IsolatoValido(azione.Bersaglio) is Isolato i) isolati.Add(i.Id);
        }

        /// <summary>
        /// 4a.1 e 4a.3: in tregua nessuno agisce negli isolati tenuti dall'altro (tranne sulle proprie attivita' e sui
        /// propri dipendenti); il rivale non torna dove ha promesso. Nessuno se l'azione si puo'.
        /// </summary>
        private MotivoRifiuto VietatoDallaTrattativa(Azione azione)
        {
            bool tregua = InTregua;
            bool promessa = azione.Chi == IdFazione.Rivale && _lasciatiDalRivale.Count > 0;
            if (!tregua && !promessa) return MotivoRifiuto.Nessuno;
            var toccati = new List<int>(2);
            IsolatiToccati(azione, toccati);
            IdFazione altra = Altra(azione.Chi);
            foreach (int id in toccati)
            {
                if (tregua && Quartiere.Isolati[id].TenutoDa == altra && !SulSuo(azione)) return MotivoRifiuto.InTregua;
                if (promessa && LasciatoFinoA(id) > 0) return MotivoRifiuto.PromessoDiNonTornare;
            }

            return MotivoRifiuto.Nessuno;
        }

        /// <summary>4: per il rivale, gli isolati dove non puo' andare adesso (tregua, promessa).</summary>
        internal bool VietatoAlRivale(int isolato) =>
            (InTregua && Quartiere.Isolati[isolato].TenutoDa == IdFazione.Giocatore) || LasciatoFinoA(isolato) > 0;

        // ------------------------------------------------------------------ nello scatto e negli eventi

        /// <summary>4d, nello scatto dopo gli isolati: la tregua finisce alla sua ultima settimana o se uno arriva a 5 isolati.</summary>
        private void LaTregua()
        {
            if (!InTregua) return;
            int settimana = SettimanaInCorso;
            bool cinque = IsolatiTenuti(IdFazione.Giocatore) >= IsolatiCheChiudonoLaTregua
                          || IsolatiTenuti(IdFazione.Rivale) >= IsolatiCheChiudonoLaTregua;
            if (!cinque && settimana < _treguaFinoA) return;
            FineDellaTregua();
            _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.TreguaFinita, IdFazione.Giocatore, Quanti: cinque ? 1 : 0));
        }

        /// <summary>
        /// 4b e 4c, all'apertura degli eventi: il rivale rompe la tregua (deciso la settimana prima), decide se romperla, o
        /// propone una tregua. Vero se ha aperto un evento.
        /// </summary>
        private bool EventiDellaTrattativa()
        {
            // Come le sue mosse: solo se il rivale agisce (nei test costruiti a mano non agisce).
            if (!Parametri.Trattare || !Fazione(IdFazione.Rivale).InScena || Comportamento == null) return false;
            int settimana = SettimanaInCorso;
            if (InTregua)
            {
                if (_tradimentoIn > 0 && settimana >= _tradimentoIn)
                {
                    IlRivaleRompeLaTregua();
                    return EventoInAttesa != null;
                }

                if (_tradimentoIn == 0 && _rngTratta.ProssimoDouble() < ProbabilitaDiTradire()) _tradimentoIn = settimana + 1;
                return false;
            }

            if (!ConvieneProporre()) return false;
            _ultimaPropostaRivale = settimana;
            var proposta = new Evento(TipoEvento.TreguaDalRivale, settimana, null, new[] { Fazione(IdFazione.Rivale).IsolatoDiPartenza },
                Array.Empty<SceltaEvento>());
            EventoInAttesa = ConLeScelte(proposta);
            _settimanaUltimoEvento = settimana;
            return true;
        }

        /// <summary>
        /// 4c: quanto spesso il rivale decide di rompere la tregua, a settimana: l'impulsivo spesso, il prudente quasi mai, il
        /// calcolatore solo se ci guadagna un isolato (uno tuo, accanto a uno suo, dove gli manca al massimo una persona).
        /// </summary>
        private double ProbabilitaDiTradire()
        {
            ParametriSimulazione p = Parametri;
            switch (TemperamentoRivale)
            {
                case Temperamento.Prudente: return p.TradimentoPrudente;
                case Temperamento.Impulsivo: return p.TradimentoImpulsivo;
                case Temperamento.Calcolatore: return UnIsolatoDaGuadagnare() ? p.TradimentoCalcolatore : 0;
                default: return p.TradimentoSenzaTemperamento;
            }
        }

        private bool UnIsolatoDaGuadagnare()
        {
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.TenutoDa != IdFazione.Giocatore || !ConfinaCon(isolato.Id, IdFazione.Rivale, -1)) continue;
                int con = 0;
                foreach (Abitante a in isolato.Abitanti)
                    if (PosizioneDi(a).StaCon(IdFazione.Rivale)) con++;
                int serve = (int)Math.Ceiling(isolato.Abitanti.Count * Parametri.PercentualeConquista / 100.0);
                if (serve - con <= 1) return true;
            }

            return false;
        }

        /// <summary>
        /// 4b: il rivale propone una tregua (senza crediti) al massimo una volta ogni 8 settimane, quando gli conviene: se tieni
        /// piu' isolati di lui o se difende un suo isolato in bilico; non se hai rotto una tregua da poco.
        /// </summary>
        private bool ConvieneProporre()
        {
            int settimana = SettimanaInCorso;
            if (LimitiDellAccordo() != MotivoRifiuto.Nessuno || settimana <= _nienteTregueFinoA) return false;
            if (_ultimaPropostaRivale > 0 && settimana < _ultimaPropostaRivale + Parametri.SettimaneTraProposteRivale) return false;
            bool indietro = IsolatiTenuti(IdFazione.Giocatore) > IsolatiTenuti(IdFazione.Rivale);
            bool difende = PianoDelRivale?.Tipo == TipoPiano.Difendere;
            return indietro || difende;
        }

        /// <summary>4c: il rivale rompe la tregua: sostegno -5 da chi lo segue, +5 verso di te negli isolati accanto ai suoi.</summary>
        private void IlRivaleRompeLaTregua()
        {
            ParametriSimulazione p = Parametri;
            int settimana = SettimanaInCorso;
            FineDellaTregua();
            foreach (Abitante a in Quartiere.Abitanti)
                if (PosizioneDi(a).Segue(IdFazione.Rivale))
                    Varia(a, IdFazione.Rivale, Grandezza.Sostegno, -p.CaloSostegnoTradimento, Causa.Tradimento);
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa != IdFazione.Rivale && ConfinaCon(isolato.Id, IdFazione.Rivale, -1))
                    foreach (Abitante a in isolato.Abitanti)
                        Varia(a, IdFazione.Giocatore, Grandezza.Sostegno, p.SostegnoTradimentoRivale, Causa.Tradimento);
            _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.TreguaRotta, IdFazione.Rivale));
            EventoInAttesa = ConLeScelte(new Evento(TipoEvento.TreguaRotta, settimana, null,
                new[] { Fazione(IdFazione.Rivale).IsolatoDiPartenza }, Array.Empty<SceltaEvento>()));
            _settimanaUltimoEvento = settimana;
        }

        private static SceltaEvento[] ScelteDellaTrattativa(Evento e)
        {
            switch (e.Tipo)
            {
                case TipoEvento.TreguaDalRivale:
                    return new[] { SceltaEvento.AccettareLaTregua, SceltaEvento.ChiedereCinquanta, SceltaEvento.RifiutareLaTregua };
                case TipoEvento.TreguaRotta: return new[] { SceltaEvento.PrenderneAtto };
                default: return null;
            }
        }

        /// <summary>4b: la tua risposta alla sua proposta. Chiedere 50 crediti: accetta e paga se li ha, se no niente tregua.</summary>
        private bool ApplicaSceltaDellaTrattativa(SceltaEvento scelta)
        {
            int settimana = SettimanaInCorso;
            switch (scelta)
            {
                case SceltaEvento.AccettareLaTregua:
                    _trattative.Add(new Trattativa(settimana, IdFazione.Rivale, TipoProposta.Tregua, Azione.Nessuno, Azione.Nessuno, 0, true, 1));
                    CominciaLaTregua(IdFazione.Rivale);
                    return true;
                case SceltaEvento.ChiedereCinquanta:
                {
                    bool paga = Fazione(IdFazione.Rivale).Denaro >= Parametri.CreditiInPiuChiesti;
                    _trattative.Add(new Trattativa(settimana, IdFazione.Rivale, TipoProposta.Tregua, Azione.Nessuno, Azione.Nessuno,
                        -Parametri.CreditiInPiuChiesti, paga, paga ? 1 : 0));
                    if (!paga)
                    {
                        _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.PropostaRifiutata, IdFazione.Rivale,
                            Quanti: (int)TipoProposta.Tregua));
                        return true;
                    }

                    Passano(IdFazione.Rivale, Parametri.CreditiInPiuChiesti);
                    CominciaLaTregua(IdFazione.Rivale);
                    return true;
                }

                case SceltaEvento.RifiutareLaTregua:
                    _trattative.Add(new Trattativa(settimana, IdFazione.Rivale, TipoProposta.Tregua, Azione.Nessuno, Azione.Nessuno, 0, false, 0));
                    return true;
                case SceltaEvento.PrenderneAtto:
                    return true;
                default: return false;
            }
        }

        /// <summary>
        /// Correzione 4: che cosa continua da solo durante una tregua, adesso: i covi che fanno paura negli isolati
        /// dell'altro e le attivita' negli isolati dell'altro, che danno lavoro. In ordine di id.
        /// </summary>
        public List<EffettoAutomatico> EffettiCheContinuano()
        {
            var effetti = new List<EffettoAutomatico>();
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (Parametri.CovoPossibile && isolato.Edificio(TipoEdificio.Covo) is Edificio covo && covo.Aperto(settimana))
                    foreach (Isolato vicino in Quartiere.Isolati)
                        if (Rete.Confinanti(isolato.Id, vicino.Id) && vicino.TenutoDa.HasValue && vicino.TenutoDa != covo.Di)
                            effetti.Add(new EffettoAutomatico(TipoEffettoAutomatico.CovoFaPaura, covo.Di, isolato.Id, vicino.Id));
                if (!isolato.TenutoDa.HasValue) continue;
                foreach (Attivita a in isolato.Attivita)
                    if (a.Di.HasValue && a.Di != isolato.TenutoDa && a.Dipendenti.Count > 0)
                    {
                        effetti.Add(new EffettoAutomatico(TipoEffettoAutomatico.AttivitaDannoLavoro, a.Di.Value, isolato.Id, isolato.Id));
                        break;
                    }
            }

            return effetti;
        }
    }
}
