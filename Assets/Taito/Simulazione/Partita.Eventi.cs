using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Eventi con dilemma (§6, V42-V47): il nucleo li apre alla fine di uno scatto e aspetta la scelta.
    public sealed partial class Partita
    {
        private int _prossimoEvento;
        private TipoEvento? _ultimoEvento;
        private int _fabbriche;
        private bool _retataPronta = true;

        /// <summary>V60: settimana dell'ultimo evento aperto; l'isolato dell'assemblea del rivale che aspetta la tua scelta.</summary>
        private int _settimanaUltimoEvento;
        private int? _assembleaDelRivale;

        /// <summary>L'evento che aspetta la scelta; null se non ce n'e'. Finche' c'e', niente azioni ne' scatti.</summary>
        public Evento EventoInAttesa { get; private set; }

        /// <summary>Applica la scelta all'evento in attesa.</summary>
        public EsitoAzione Scegli(SceltaEvento scelta)
        {
            Evento evento = EventoInAttesa;
            if (Esito != EsitoPartita.InCorso) return new EsitoAzione(MotivoRifiuto.PartitaFinita);
            if (evento == null) return new EsitoAzione(MotivoRifiuto.NessunEvento);
            if (!Contiene(evento.Scelte, scelta)) return new EsitoAzione(MotivoRifiuto.SceltaNonDisponibile);

            EventoInAttesa = null;
            var esito = new EsitoAzione();
            _raccolta = esito.ListaVariazioni;
            try
            {
                ApplicaScelta(evento, scelta, esito);
            }
            finally
            {
                _raccolta = null;
            }

            ControllaArresto();
            if (_turnoDelRivale && EventoInAttesa == null) TurnoDelRivale();
            return esito;
        }

        /// <summary>Per i test: apre subito un evento di quel tipo.</summary>
        internal void ApriEvento(TipoEvento tipo)
        {
            EventoInAttesa = Crea(tipo) ?? throw new InvalidOperationException("Evento non possibile adesso.");
            _settimanaUltimoEvento = SettimanaInCorso;
            SegnaLEvento(tipo); // T64
        }

        private void Apri(TipoEvento tipo)
        {
            EventoInAttesa = Crea(tipo);
            if (EventoInAttesa == null) return;
            _settimanaUltimoEvento = SettimanaInCorso;
            SegnaLEvento(tipo); // T64
        }

        /// <summary>Alla fine dello scatto: prima la retata (V43), poi un evento a caso (V42).</summary>
        private void ApriEventi()
        {
            Fazione giocatore = Fazione(IdFazione.Giocatore);
            if (giocatore.Sospetto < Parametri.SogliaRetata)
            {
                _retataPronta = true;
            }
            else if (_retataPronta)
            {
                _retataPronta = false;
                Apri(TipoEvento.Retata);
                return;
            }

            if (EventiDellaTrattativa()) return; // rivale vivo 4: la tregua rotta o la sua proposta

            // Fermento 4: nessun evento nelle ultime 3 settimane.
            if (Parametri.EventiPiuFitti && SettimanaInCorso > Impostazioni.Durata - Parametri.SettimaneFinaliSenzaEventi) return;

            // Fermento 4: gli eventi a scatto vengono prima di quello a caso (uno solo a settimana).
            if (_supermercatoNuovo >= 0)
            {
                Apri(TipoEvento.NegoziantiControIlSupermercato);
                if (EventoInAttesa != null) return;
            }

            if (_poliziottoIn > 0 && SettimanaInCorso >= _poliziottoIn && ApriIlPoliziotto()) return; // T64: al massimo ogni 10 settimane

            // Fermento 4: con una storia aperta, il suo momento prende il posto dell'evento a caso.
            if (_storia != null)
            {
                if (Settimana >= _storia.Prossimo) Apri(_storia.Tipo);
                return;
            }

            if (Settimana < _prossimoEvento) return;

            var possibili = new List<TipoEvento>();
            foreach (TipoEvento tipo in new[] { TipoEvento.PizzoAlNegoziante, TipoEvento.ChiudeLaFabbrica })
                if (Possibile(tipo)) possibili.Add(tipo);
            if (Parametri.EventiNuovi)
            {
                possibili.AddRange(SituazioniACaso());
                possibili.AddRange(StorieDaIniziare());
            }

            possibili.AddRange(SituazioniDeiQuartieriPossibili()); // T64
            if (CandidatiOfferta().Count > 0) possibili.Add(TipoEvento.Offerta); // rivale vivo 5: solo con l'imprenditore

            if (possibili.Count == 0) return; // slitta allo scatto dopo
            if (possibili.Count > 1 && _ultimoEvento.HasValue) possibili.Remove(_ultimoEvento.Value);
            if (Parametri.SituazioniSenzaRipetere) possibili = SenzaRipetere(possibili); // T64
            if (possibili.Count == 0) return;

            IRng dado = DadoEventi;
            TipoEvento scelto = Parametri.SituazioniDeiQuartieri ? PescaConIPesi(possibili, dado) : possibili[dado.ProssimoIntero(possibili.Count)];
            Apri(scelto);
            _ultimoEvento = scelto;
            _prossimoEvento = Settimana + ProssimoIntervallo(dado);
        }

        /// <summary>Le settimane fino al prossimo evento a caso: 6-8, o 4-6 con gli eventi piu' fitti (fermento 4).</summary>
        private int ProssimoIntervallo(IRng dado) => IntervalloDellaCrisi // T62
            ? TraEstremi(dado, Parametri.IntervalloEventiMinimoCrisi, Parametri.IntervalloEventiMassimoCrisi)
            : Parametri.EventiPiuFitti
            ? TraEstremi(dado, Parametri.IntervalloEventiMinimoFitti, Parametri.IntervalloEventiMassimoFitti)
            : TraEstremi(dado, Parametri.IntervalloEventiMinimo, Parametri.IntervalloEventiMassimo);

        private bool Possibile(TipoEvento tipo)
        {
            switch (tipo)
            {
                case TipoEvento.PizzoAlNegoziante: return CandidatiNegoziante().Count > 0;
                case TipoEvento.ChiudeLaFabbrica: return _fabbriche < Parametri.FabbricheMassime;
                default: return true;
            }
        }

        /// <summary>V45: chi non si piega alla banda rivale, in un isolato confinante con uno suo.</summary>
        private List<Abitante> CandidatiNegoziante()
        {
            var candidati = new List<Abitante>();
            Fazione banda = Fazione(IdFazione.Rivale);
            if (Rivale != TipoRivale.BandaDelMercato || !banda.InScena) return candidati;

            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.TenutoDa == banda.Id) continue;
                bool confina = false;
                foreach (Isolato suo in Quartiere.Isolati)
                    if (suo.TenutoDa == banda.Id && Rete.Confinanti(isolato.Id, suo.Id)) confina = true;
                if (!confina) continue;

                foreach (Abitante abitante in isolato.Abitanti)
                    if (!PosizioneDi(abitante).SiPiega(banda.Id)) candidati.Add(abitante);
            }

            // Fermento 1a: se tra loro c'e' chi gestisce un negozio indipendente, la banda va da lui.
            if (Parametri.NegoziIndipendenti)
            {
                List<Abitante> gestori = candidati.FindAll(EGestore);
                if (gestori.Count > 0) return gestori;
            }

            return candidati;
        }

        private Evento Crea(TipoEvento tipo)
        {
            if (tipo == TipoEvento.Offerta) return CreaLOfferta(); // rivale vivo 5
            Fazione giocatore = Fazione(IdFazione.Giocatore);
            var scelte = new List<SceltaEvento>();
            int settimana = SettimanaInCorso;

            switch (tipo)
            {
                case TipoEvento.PizzoAlNegoziante:
                {
                    List<Abitante> candidati = CandidatiNegoziante();
                    if (candidati.Count == 0) return null;
                    Abitante negoziante = candidati[DadoEventi.ProssimoIntero(candidati.Count)];
                    if (giocatore.Tempo >= Parametri.TempoDifesa) scelte.Add(SceltaEvento.OrganizzareIVicini);
                    if (giocatore.Denaro >= Parametri.CostoNegoziante) scelte.Add(SceltaEvento.PagareTu);
                    scelte.Add(SceltaEvento.LasciarCorrere);
                    return new Evento(tipo, settimana, negoziante.Id, new[] { negoziante.Isolato }, scelte);
                }

                case TipoEvento.Retata:
                    scelte.Add(SceltaEvento.FarSparireGliUomini);
                    if (giocatore.Denaro >= Parametri.CostoSilenzioRetata) scelte.Add(SceltaEvento.ComprareIlSilenzio);
                    scelte.Add(SceltaEvento.Rischiare);
                    return new Evento(tipo, settimana, null, Array.Empty<int>(), scelte);

                case TipoEvento.ChiudeLaFabbrica:
                {
                    int primo = DadoEventi.ProssimoIntero(Quartiere.Isolati.Count);
                    int secondo = DadoEventi.ProssimoIntero(Quartiere.Isolati.Count - 1);
                    if (secondo >= primo) secondo++;
                    int[] isolati = { Math.Min(primo, secondo), Math.Max(primo, secondo) };

                    _fabbriche++;
                    foreach (int id in isolati)
                        Quartiere.Isolati[id].Ricchezza = Math.Max(0, Quartiere.Isolati[id].Ricchezza - Parametri.CaloRicchezzaFabbrica);

                    if (giocatore.Denaro >= Parametri.CostoFamiglie) scelte.Add(SceltaEvento.AiutareLeFamiglie);
                    if (giocatore.Denaro >= Parametri.CostoLavoro) scelte.Add(SceltaEvento.OffrireLavoro);
                    scelte.Add(SceltaEvento.NonFareNiente);
                    return new Evento(tipo, settimana, null, isolati, scelte);
                }

                case TipoEvento.AssembleaDelRivale:
                    if (!_assembleaDelRivale.HasValue) return null;
                    if (giocatore.Tempo >= Parametri.TempoRibattere) scelte.Add(SceltaEvento.AndareERibattere);
                    if (giocatore.Tempo >= Parametri.TempoScreditare) scelte.Add(SceltaEvento.Screditarlo);
                    scelte.Add(SceltaEvento.LasciarFare);
                    return new Evento(tipo, settimana, null, new[] { _assembleaDelRivale.Value }, scelte);

                default:
                    return CreaSituazione(tipo); // fermento 4
            }
        }

        /// <summary>V60: l'assemblea che il rivale ha gia' pagato, con l'effetto che la tua scelta le lascia.</summary>
        private void AssembleaDelRivale(Evento evento, EsitoAzione esito, double quota)
        {
            _assembleaDelRivale = null;
            FaiAssemblea(Quartiere.Isolati[evento.Isolati[0]], IdFazione.Rivale, esito, quota);
        }

        private void ApplicaScelta(Evento evento, SceltaEvento scelta, EsitoAzione esito)
        {
            const IdFazione io = IdFazione.Giocatore;
            Fazione giocatore = Fazione(io);
            int settimana = SettimanaInCorso;
            if (evento.Tipo == TipoEvento.Retata) ChiudiLaCopertura(io); // fermento 1f
            if (ApplicaSceltaNuova(evento, scelta, esito)) return; // fermento 4

            switch (scelta)
            {
                case SceltaEvento.OrganizzareIVicini:
                    giocatore.Tempo -= Parametri.TempoDifesa;
                    esito.Difesa = OrganizzaLaDifesa(Quartiere.Isolati[evento.Isolati[0]], io);
                    break;

                case SceltaEvento.PagareTu:
                {
                    Abitante negoziante = Quartiere.Abitanti[evento.Abitante.Value];
                    giocatore.Denaro -= Parametri.CostoNegoziante;
                    giocatore.Spende(VoceSpesa.Eventi, Parametri.CostoNegoziante); // rivale vivo 6
                    negoziante.Incontra(io);
                    Spinge(negoziante, io, Parametri.SostegnoNegoziante, Causa.PizzoAlNegoziante);
                    foreach (int id in Quartiere.Rete.Conoscenti(negoziante.Id))
                        Spinge(Quartiere.Abitanti[id], io, Parametri.SostegnoNegozianteConoscenti,
                            Causa.PizzoAlNegoziante, negoziante.Id);
                    break;
                }

                case SceltaEvento.LasciarCorrere:
                    foreach (Abitante abitante in Quartiere.Isolati[evento.Isolati[0]].Abitanti)
                        Varia(abitante, IdFazione.Rivale, Grandezza.Paura, Parametri.PauraLasciarCorrere,
                            Causa.PizzoAlNegoziante, evento.Abitante);
                    break;

                case SceltaEvento.FarSparireGliUomini:
                    foreach (Isolato isolato in Quartiere.Isolati)
                    {
                        giocatore.UominiNonAssegnati += isolato.Uomini(io);
                        isolato.ImpostaUomini(io, 0);
                    }

                    giocatore.PresidiSospesiFinoA = settimana + Parametri.SettimaneSenzaPresidi - 1;
                    break;

                case SceltaEvento.ComprareIlSilenzio:
                    giocatore.Denaro -= Parametri.CostoSilenzioRetata;
                    giocatore.Spende(VoceSpesa.Eventi, Parametri.CostoSilenzioRetata); // rivale vivo 6
                    AggiungiSospetto(giocatore, -Parametri.CaloSospettoSilenzio);
                    break;

                case SceltaEvento.Rischiare:
                    if (_rng.ProssimoDouble() < Parametri.ProbabilitaRischioRiuscito)
                    {
                        AggiungiSospetto(giocatore, -Parametri.CaloSospettoRischio);
                    }
                    else
                    {
                        PerdeUnUomo(giocatore);
                        AggiungiSospetto(giocatore, Parametri.AumentoSospettoRischio);
                    }

                    break;

                case SceltaEvento.AiutareLeFamiglie:
                    giocatore.Denaro -= Parametri.CostoFamiglie;
                    giocatore.Spende(VoceSpesa.Eventi, Parametri.CostoFamiglie); // rivale vivo 6
                    foreach (int id in evento.Isolati)
                        foreach (Abitante abitante in Quartiere.Isolati[id].Abitanti)
                        {
                            abitante.Incontra(io);
                            Spinge(abitante, io, Parametri.SostegnoFamiglie, Causa.ChiudeLaFabbrica);
                        }

                    break;

                case SceltaEvento.OffrireLavoro:
                    giocatore.Denaro -= Parametri.CostoLavoro;
                    giocatore.Spende(VoceSpesa.Eventi, Parametri.CostoLavoro); // rivale vivo 6
                    giocatore.UominiNonAssegnati += Parametri.UominiLavoro;
                    break;

                case SceltaEvento.AndareERibattere:
                    giocatore.Tempo -= Parametri.TempoRibattere;
                    AssembleaDelRivale(evento, esito, Parametri.QuotaRibattere);
                    break;

                case SceltaEvento.Screditarlo:
                {
                    giocatore.Tempo -= Parametri.TempoScreditare;
                    AssembleaDelRivale(evento, esito, 1);
                    var abitanti = Quartiere.Isolati[evento.Isolati[0]].Abitanti;
                    foreach (Abitante abitante in abitanti)
                        Varia(abitante, IdFazione.Rivale, Grandezza.Sostegno, -Parametri.CaloSostegnoScreditare, Causa.Screditare);
                    if (_rng.ProssimoDouble() >= Parametri.ProbabilitaScreditoScoperto) break;

                    esito.Scoperta = true;
                    foreach (Abitante abitante in abitanti)
                        Varia(abitante, io, Grandezza.Sostegno, -Parametri.CaloSostegnoScoperto, Causa.Screditare);
                    break;
                }

                case SceltaEvento.LasciarFare:
                    AssembleaDelRivale(evento, esito, 1);
                    break;

                case SceltaEvento.NonFareNiente:
                    foreach (int id in evento.Isolati)
                    {
                        Isolato isolato = Quartiere.Isolati[id];
                        isolato.FabbricaChiusaFinoA = settimana + Parametri.SettimaneFabbrica - 1;
                        foreach (Abitante abitante in isolato.Abitanti)
                            Varia(abitante, io, Grandezza.Sostegno, -Parametri.CaloSostegnoFabbrica, Causa.ChiudeLaFabbrica);
                    }

                    break;
            }
        }

        private static bool Contiene(IReadOnlyList<SceltaEvento> scelte, SceltaEvento scelta)
        {
            foreach (SceltaEvento s in scelte)
                if (s == scelta) return true;
            return false;
        }
    }
}
