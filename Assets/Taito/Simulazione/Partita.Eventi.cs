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
                ApplicaScelta(evento, scelta);
            }
            finally
            {
                _raccolta = null;
            }

            ControllaArresto();
            return esito;
        }

        /// <summary>Per i test: apre subito un evento di quel tipo.</summary>
        internal void ApriEvento(TipoEvento tipo)
        {
            EventoInAttesa = Crea(tipo) ?? throw new InvalidOperationException("Evento non possibile adesso.");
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
                EventoInAttesa = Crea(TipoEvento.Retata);
                return;
            }

            if (Settimana < _prossimoEvento) return;

            var possibili = new List<TipoEvento>();
            foreach (TipoEvento tipo in new[] { TipoEvento.PizzoAlNegoziante, TipoEvento.ChiudeLaFabbrica })
                if (Possibile(tipo)) possibili.Add(tipo);
            if (possibili.Count == 0) return; // slitta allo scatto dopo
            if (possibili.Count > 1 && _ultimoEvento.HasValue) possibili.Remove(_ultimoEvento.Value);

            TipoEvento scelto = possibili[_rng.ProssimoIntero(possibili.Count)];
            EventoInAttesa = Crea(scelto);
            _ultimoEvento = scelto;
            _prossimoEvento = Settimana + TraEstremi(Parametri.IntervalloEventiMinimo, Parametri.IntervalloEventiMassimo);
        }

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

            return candidati;
        }

        private Evento Crea(TipoEvento tipo)
        {
            Fazione giocatore = Fazione(IdFazione.Giocatore);
            var scelte = new List<SceltaEvento>();
            int settimana = SettimanaInCorso;

            switch (tipo)
            {
                case TipoEvento.PizzoAlNegoziante:
                {
                    List<Abitante> candidati = CandidatiNegoziante();
                    if (candidati.Count == 0) return null;
                    Abitante negoziante = candidati[_rng.ProssimoIntero(candidati.Count)];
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
                    int primo = _rng.ProssimoIntero(Quartiere.Isolati.Count);
                    int secondo = _rng.ProssimoIntero(Quartiere.Isolati.Count - 1);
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

                default:
                    return null;
            }
        }

        private void ApplicaScelta(Evento evento, SceltaEvento scelta)
        {
            const IdFazione io = IdFazione.Giocatore;
            Fazione giocatore = Fazione(io);
            int settimana = SettimanaInCorso;

            switch (scelta)
            {
                case SceltaEvento.OrganizzareIVicini:
                    giocatore.Tempo -= Parametri.TempoDifesa;
                    OrganizzaLaDifesa(Quartiere.Isolati[evento.Isolati[0]], io);
                    break;

                case SceltaEvento.PagareTu:
                {
                    Abitante negoziante = Quartiere.Abitanti[evento.Abitante.Value];
                    giocatore.Denaro -= Parametri.CostoNegoziante;
                    negoziante.Incontra(io);
                    AumentaSostegno(negoziante, io, Parametri.SostegnoNegoziante, Causa.PizzoAlNegoziante);
                    foreach (int id in Quartiere.Rete.Conoscenti(negoziante.Id))
                        AumentaSostegno(Quartiere.Abitanti[id], io, Parametri.SostegnoNegozianteConoscenti,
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
                    foreach (int id in evento.Isolati)
                        foreach (Abitante abitante in Quartiere.Isolati[id].Abitanti)
                        {
                            abitante.Incontra(io);
                            AumentaSostegno(abitante, io, Parametri.SostegnoFamiglie, Causa.ChiudeLaFabbrica);
                        }

                    break;

                case SceltaEvento.OffrireLavoro:
                    giocatore.Denaro -= Parametri.CostoLavoro;
                    giocatore.UominiNonAssegnati += Parametri.UominiLavoro;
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
