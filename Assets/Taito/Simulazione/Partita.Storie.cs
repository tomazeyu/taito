using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Fermento 4: una persona si ricorda che cosa hai scelto in un momento della sua storia.</summary>
    public sealed record Ricordo(int Abitante, int Settimana, TipoEvento Storia, int Momento, SceltaEvento Scelta);

    // Fermento parte 4: le storie delle persone. Tre momenti legati, a 3-5 settimane l'uno dall'altro; ogni momento prende
    // il posto di un evento a caso. Tutte le regole [inventata per il gioco].
    public sealed partial class Partita
    {
        private const int SemeDelleStorie = 0x5703;

        private IRng _rngStorie;

        private sealed class Storia
        {
            public TipoEvento Tipo;
            /// <summary>L'ultimo momento aperto (1-3).</summary>
            public int Momento;
            /// <summary>Il prossimo momento arriva quando Settimana arriva qui.</summary>
            public int Prossimo;
            public int Abitante, Secondo = -1, Attivita = -1, Isolato;
            /// <summary>Gli aiuti al negoziante, o la conciliazione tra le famiglie (+1 / -1).</summary>
            public int Punti;
            public FineStoria Fine;

            public Storia Copia() => (Storia)MemberwiseClone();
        }

        private Storia _storia;
        private readonly HashSet<TipoEvento> _storieRaccontate = new HashSet<TipoEvento>();
        private readonly List<Ricordo> _ricordi = new List<Ricordo>();

        /// <summary>Il negoziante tenuto come testimone (-1: nessuno) e fino a quando.</summary>
        private int _testimone = -1;
        private int _testimoneFinoA;

        private static readonly TipoEvento[] Storie = { TipoEvento.StoriaNegoziante, TipoEvento.StoriaFamiglie, TipoEvento.StoriaLavoro };

        // ------------------------------------------------------------------ in lettura

        /// <summary>I ricordi di tutte le persone, dal primo.</summary>
        public IReadOnlyList<Ricordo> Ricordi => _ricordi;

        /// <summary>Che cosa ricorda questa persona delle tue scelte.</summary>
        public List<Ricordo> RicordiDi(int abitante) => _ricordi.FindAll(r => r.Abitante == abitante);

        public static bool EStoria(TipoEvento tipo) =>
            tipo == TipoEvento.StoriaNegoziante || tipo == TipoEvento.StoriaFamiglie || tipo == TipoEvento.StoriaLavoro;

        /// <summary>Il negoziante tenuto come testimone, se vale ancora (per la denuncia anche se hai denunciato da poco).</summary>
        public int? TestimoneTenuto => _testimone >= 0 && SettimanaInCorso <= _testimoneFinoA ? _testimone : (int?)null;

        /// <summary>La storia aperta: tipo, ultimo momento e protagonista; null se non ce n'e'.</summary>
        public (TipoEvento Tipo, int Momento, int Abitante)? StoriaAperta =>
            _storia == null ? ((TipoEvento, int, int)?)null : (_storia.Tipo, _storia.Momento, _storia.Abitante);

        // ------------------------------------------------------------------ per i test

        /// <summary>Per i test: apre un momento qualunque di una storia, con questi protagonisti.</summary>
        internal Evento MomentoPerProva(TipoEvento storia, int momento, FineStoria fine, int abitante, int secondo)
        {
            _storia = new Storia
            {
                Tipo = storia, Momento = momento, Abitante = abitante, Isolato = Quartiere.Abitanti[abitante].Isolato, Fine = fine,
                Secondo = storia == TipoEvento.StoriaFamiglie ? secondo : -1
            };
            EventoInAttesa = Momento(_storia);
            return EventoInAttesa;
        }

        /// <summary>Per i test: una bancarella indipendente, aperta da subito, in quell'isolato.</summary>
        internal Attivita ApreUnaBancarellaIndipendente(int isolato) => ApreIndipendente(Quartiere.Isolati[isolato], 1, SettimanaInCorso);

        /// <summary>Per i test: l'attivita' chiude (senza macerie).</summary>
        internal void ChiudePerProva(Attivita a) => Chiude(a, macerie: false);

        // ------------------------------------------------------------------ cominciare

        /// <summary>Le storie che possono cominciare adesso (una per volta, ognuna una volta sola, con tempo per finire).</summary>
        private IEnumerable<TipoEvento> StorieDaIniziare()
        {
            if (!Parametri.StoriePossibili || _storia != null) yield break;
            if (Settimana + Parametri.SettimanePerUnaStoria > Impostazioni.Durata - Parametri.SettimaneFinaliSenzaEventi) yield break;
            foreach (TipoEvento tipo in Storie)
                if (!_storieRaccontate.Contains(tipo) && Protagonisti(tipo).Count > 0) yield return tipo;
        }

        /// <summary>Chi puo' essere protagonista (con la seconda persona o l'attivita').</summary>
        private List<(Abitante Primo, int Secondo)> Protagonisti(TipoEvento tipo)
        {
            const IdFazione io = IdFazione.Giocatore;
            var lista = new List<(Abitante, int)>();
            Fazione rivale = Fazione(IdFazione.Rivale);
            switch (tipo)
            {
                case TipoEvento.StoriaNegoziante:
                    if (Rivale != TipoRivale.BandaDelMercato || !rivale.InScena) break;
                    foreach (Abitante a in CandidatiNegoziante())
                    {
                        Attivita negozio = NegozioDi(a.Id);
                        if (negozio != null) lista.Add((a, negozio.Id));
                    }

                    break;

                case TipoEvento.StoriaFamiglie:
                    foreach (Abitante a in Quartiere.Abitanti)
                        foreach (int id in Quartiere.Rete.Conoscenti(a.Id))
                            if (id > a.Id && Quartiere.Abitanti[id].Isolato == a.Isolato
                                && Quartiere.Isolati[a.Isolato].TenutoDa != IdFazione.Rivale)
                                lista.Add((a, id));
                    break;

                case TipoEvento.StoriaLavoro:
                    if (!rivale.InScena) break;
                    foreach (Abitante a in Quartiere.Abitanti)
                        if (a.Impiego == Impiego.Nessuno && !EGestore(a) && !EMilitante(a, io) && !EMilitante(a, IdFazione.Rivale)
                            && CollaboratoreDi(a.Id) == null && Quartiere.Isolati[a.Isolato].TenutoDa != IdFazione.Rivale
                            && !PosizioneDi(a).StaCon(IdFazione.Rivale))
                            lista.Add((a, -1));
                    break;
            }

            return lista;
        }

        /// <summary>Il negozio indipendente che questa persona gestisce (null se nessuno).</summary>
        private Attivita NegozioDi(int abitante)
        {
            foreach (Attivita a in TutteLeAttivita())
                if (a.Indipendente && a.Ramo == Ramo.Commercio && a.Gestore == abitante) return a;
            return null;
        }

        /// <summary>Il primo momento di una storia nuova, o il prossimo di quella aperta (null se si e' chiusa).</summary>
        private Evento CreaMomento(TipoEvento tipo)
        {
            if (!EStoria(tipo)) return null;
            if (_storia != null && _storia.Tipo == tipo) return ProssimoMomento();
            if (_storia != null || !Parametri.StoriePossibili) return null;

            List<(Abitante Primo, int Secondo)> candidati = Protagonisti(tipo);
            if (candidati.Count == 0) return null;
            (Abitante primo, int secondo) = candidati[_rngStorie.ProssimoIntero(candidati.Count)];
            var storia = new Storia { Tipo = tipo, Momento = 1, Abitante = primo.Id, Isolato = primo.Isolato };
            if (tipo == TipoEvento.StoriaNegoziante) storia.Attivita = secondo;
            if (tipo == TipoEvento.StoriaFamiglie)
            {
                // Prima chi ti sostiene di piu': "dare ragione" e' dare ragione a lei.
                Abitante altra = Quartiere.Abitanti[secondo];
                if (altra.Sostegno(IdFazione.Giocatore) > primo.Sostegno(IdFazione.Giocatore))
                {
                    storia.Abitante = altra.Id;
                    secondo = primo.Id;
                }

                storia.Secondo = secondo;
            }

            _storia = storia;
            _storieRaccontate.Add(tipo);
            return Momento(storia);
        }

        /// <summary>Il momento dopo: o la storia si chiude perche' un protagonista non puo' andare avanti.</summary>
        private Evento ProssimoMomento()
        {
            Storia s = _storia;
            FineStoria chiusa = PercheSiChiude(s);
            if (chiusa != FineStoria.Nessuna)
            {
                _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.StoriaChiusa, IdFazione.Giocatore, s.Isolato,
                    s.Abitante, (int)chiusa, s.Tipo));
                FinisceLaStoria();
                return null;
            }

            s.Momento++;
            if (s.Momento == 3) PreparaIlFinale(s);
            return Momento(s);
        }

        private FineStoria PercheSiChiude(Storia s)
        {
            bool rivale = Fazione(IdFazione.Rivale).InScena;
            switch (s.Tipo)
            {
                case TipoEvento.StoriaNegoziante:
                {
                    Attivita negozio = AttivitaConId(s.Attivita);
                    if (negozio == null || !negozio.Indipendente) return FineStoria.NegozioSparito;
                    return rivale ? FineStoria.Nessuna : FineStoria.RivaleSparito;
                }

                case TipoEvento.StoriaLavoro:
                {
                    if (!rivale) return FineStoria.RivaleSparito;
                    Abitante a = Quartiere.Abitanti[s.Abitante];
                    return a.Impiego != Impiego.Nessuno && a.ImpiegoDi == IdFazione.Rivale ? FineStoria.PersonaSparita : FineStoria.Nessuna;
                }

                default: return FineStoria.Nessuna;
            }
        }

        /// <summary>Al terzo momento: come va a finire, secondo che cosa hai scelto prima.</summary>
        private void PreparaIlFinale(Storia s)
        {
            switch (s.Tipo)
            {
                case TipoEvento.StoriaNegoziante:
                    s.Fine = s.Punti >= 2 ? FineStoria.Testimonia : s.Punti == 1 ? FineStoria.Cede : FineStoria.Chiude;
                    if (s.Fine == FineStoria.Chiude)
                    {
                        Attivita negozio = AttivitaConId(s.Attivita);
                        if (negozio != null) Chiude(negozio, macerie: false);
                    }

                    break;

                case TipoEvento.StoriaFamiglie:
                    s.Fine = s.Punti >= 1 ? FineStoria.Pace
                        : s.Punti < 0 && Fazione(IdFazione.Rivale).InScena ? FineStoria.PassaDallAltraParte
                        : FineStoria.SiIgnorano;
                    if (s.Fine == FineStoria.PassaDallAltraParte)
                    {
                        Abitante perso = Quartiere.Abitanti[s.Secondo];
                        perso.Incontra(IdFazione.Rivale);
                        Spinge(perso, IdFazione.Rivale, Parametri.SostegnoStoria, Causa.Storia);
                    }

                    break;
            }
        }

        private Evento Momento(Storia s) =>
            ConLeScelte(new Evento(s.Tipo, SettimanaInCorso, s.Abitante, new[] { s.Isolato }, Array.Empty<SceltaEvento>(),
                s.Secondo >= 0 ? s.Secondo : (int?)null, null, s.Attivita >= 0 ? s.Attivita : (int?)null, s.Momento, s.Fine));

        private void FinisceLaStoria()
        {
            _storia = null;
            _prossimoEvento = Settimana + ProssimoIntervallo(DadoEventi);
        }

        // ------------------------------------------------------------------ le scelte

        private SceltaEvento[] ScelteDelMomento(Evento e)
        {
            switch (e.Tipo)
            {
                case TipoEvento.StoriaNegoziante:
                    switch (e.Momento)
                    {
                        case 1: return new[] { SceltaEvento.StargliVicino, SceltaEvento.PagareTuLaPrimaVolta, SceltaEvento.NonImmischiarti };
                        case 2: return new[] { SceltaEvento.RipagareLaVetrina, SceltaEvento.GuardiaDeiVicini, SceltaEvento.LasciarStare };
                    }

                    switch (e.Variante)
                    {
                        case FineStoria.Testimonia:
                            return new[] { SceltaEvento.DenunciareSubito, SceltaEvento.TenerloComeTestimone, SceltaEvento.DirgliDiLasciarPerdere };
                        case FineStoria.Cede:
                            return new[] { SceltaEvento.ComprareIlSuoNegozio, SceltaEvento.PagareIlPizzoAlPostoSuo, SceltaEvento.Accettare };
                        default:
                            return new[] { SceltaEvento.RilevareLaCasella, SceltaEvento.AiutarloARipartire, SceltaEvento.NienteAlNegoziante };
                    }

                case TipoEvento.StoriaFamiglie:
                    switch (e.Momento)
                    {
                        case 1: return new[] { SceltaEvento.Paciere, SceltaEvento.DareRagione, SceltaEvento.StarneFuori };
                        case 2: return new[] { SceltaEvento.AssembleaDiRiconciliazione, SceltaEvento.Schierarsi, SceltaEvento.LasciarFareLaLite };
                        default: return new[] { SceltaEvento.FestaPerLaPace, SceltaEvento.FavoreAChiHaPerso, SceltaEvento.NienteAlleFamiglie };
                    }

                case TipoEvento.StoriaLavoro:
                    switch (e.Momento)
                    {
                        case 1: return new[] { SceltaEvento.AiutarlaSubito, SceltaEvento.TrovarleUnPosto, SceltaEvento.NonAdesso };
                        case 2: return new[] { SceltaEvento.Controfferta, SceltaEvento.ParlarleChiaro, SceltaEvento.LasciarlaScegliere };
                    }

                    // Correzione 6: una scelta che non si puo' fare diventa "lasciarla andare per la sua strada" (una volta).
                    var scelte = new List<SceltaEvento>();
                    foreach (SceltaEvento s in new[] { SceltaEvento.PrenderlaComeUomo, SceltaEvento.Assumerla, SceltaEvento.FarneUnaMilitante })
                        if (CondizioneDelMomento(e, s) == MotivoRifiuto.Nessuno) scelte.Add(s);
                    if (scelte.Count < 3) scelte.Add(SceltaEvento.LasciarlaAndare);
                    return scelte.ToArray();

                default: return Array.Empty<SceltaEvento>();
            }
        }

        private (int Tempo, int Denaro) CostoDelMomento(SceltaEvento s)
        {
            ParametriSimulazione p = Parametri;
            switch (s)
            {
                case SceltaEvento.StargliVicino:
                case SceltaEvento.Paciere:
                case SceltaEvento.TrovarleUnPosto:
                case SceltaEvento.ParlarleChiaro:
                    return (p.TempoStoriaPiccolo, 0);
                case SceltaEvento.GuardiaDeiVicini:
                case SceltaEvento.AssembleaDiRiconciliazione:
                    return (p.TempoStoriaGrande, 0);
                case SceltaEvento.DenunciareSubito: return Costo(new Azione(IdFazione.Giocatore, TipoAzione.Denunciare));
                case SceltaEvento.PagareTuLaPrimaVolta:
                case SceltaEvento.FestaPerLaPace:
                case SceltaEvento.Controfferta:
                    return (0, p.CostoStoriaMedio);
                case SceltaEvento.RipagareLaVetrina:
                case SceltaEvento.PagareIlPizzoAlPostoSuo:
                    return (0, p.CostoStoriaAlto);
                case SceltaEvento.ComprareIlSuoNegozio:
                case SceltaEvento.RilevareLaCasella:
                    return (0, p.CostoComprareNegozio);
                case SceltaEvento.AiutarloARipartire:
                case SceltaEvento.FavoreAChiHaPerso:
                case SceltaEvento.AiutarlaSubito:
                    return (0, p.CostoStoriaBasso);
                default: return (0, 0);
            }
        }

        private MotivoRifiuto CondizioneDelMomento(Evento e, SceltaEvento s)
        {
            const IdFazione io = IdFazione.Giocatore;
            Abitante a = e.Abitante.HasValue ? Quartiere.Abitanti[e.Abitante.Value] : null;
            switch (s)
            {
                case SceltaEvento.GuardiaDeiVicini:
                    return SeguonoQui(Quartiere.Isolati[e.Isolati[0]], io) == 0 ? MotivoRifiuto.NessunoTiSegue : MotivoRifiuto.Nessuno;
                case SceltaEvento.ComprareIlSuoNegozio:
                    return e.Attivita.HasValue && AttivitaConId(e.Attivita.Value) != null ? MotivoRifiuto.Nessuno : MotivoRifiuto.AttivitaNonValida;
                case SceltaEvento.RilevareLaCasella:
                    return PrimaCasellaPer(Quartiere.Isolati[e.Isolati[0]], 1) < 0 ? MotivoRifiuto.LottoOccupato : MotivoRifiuto.Nessuno;
                case SceltaEvento.PrenderlaComeUomo:
                    return HaAvutoUomini(io) ? MotivoRifiuto.Nessuno : MotivoRifiuto.MaiAvutoUomini;
                case SceltaEvento.Assumerla:
                    return a != null && a.Impiego == Impiego.Nessuno && !EGestore(a) && PostoLibero(a, io) != null
                        ? MotivoRifiuto.Nessuno : MotivoRifiuto.NessunPosto;
                case SceltaEvento.FarneUnaMilitante:
                    return a != null && PosizioneDi(a).Segue(io) ? MotivoRifiuto.Nessuno : MotivoRifiuto.NonTiSegue;
                default: return MotivoRifiuto.Nessuno;
            }
        }

        /// <summary>Un posto libero in una tua attivita' aperta nell'isolato della persona (null se non c'e').</summary>
        private Attivita PostoLibero(Abitante a, IdFazione chi)
        {
            if (!Parametri.LavoraPerTe) return null;
            int settimana = SettimanaInCorso;
            foreach (Attivita att in Quartiere.Isolati[a.Isolato].Attivita)
                if (att.Di == chi && att.Pronta(settimana) && att.Dipendenti.Count < Posti(att.Ramo, att.LivelloPronto(settimana)))
                    return att;
            return null;
        }

        private void ApplicaMomento(Evento e, SceltaEvento scelta, EsitoAzione esito)
        {
            const IdFazione io = IdFazione.Giocatore;
            const IdFazione banda = IdFazione.Rivale;
            ParametriSimulazione p = Parametri;
            Storia s = _storia;
            Abitante a = Quartiere.Abitanti[e.Abitante.Value];
            Isolato isolato = Quartiere.Isolati[e.Isolati[0]];
            int settimana = SettimanaInCorso;
            Attivita negozio = e.Attivita.HasValue ? AttivitaConId(e.Attivita.Value) : null;
            a.Incontra(io);

            switch (scelta)
            {
                // Storia 1: il negoziante minacciato.
                case SceltaEvento.StargliVicino:
                    Spinge(a, io, p.SostegnoStoria, Causa.Storia);
                    Varia(a, banda, Grandezza.Paura, p.PauraStoriaPiccola, Causa.Storia);
                    s.Punti++;
                    break;
                case SceltaEvento.PagareTuLaPrimaVolta:
                    Fazione(banda).Denaro += p.CostoStoriaMedio;
                    Spinge(a, io, p.SostegnoStoriaMedio, Causa.Storia);
                    Conoscenti(a, io, p.SostegnoStoriaConoscenti);
                    s.Punti++;
                    break;
                case SceltaEvento.NonImmischiarti:
                    Varia(a, io, Grandezza.Sostegno, -p.CaloStoria, Causa.Storia);
                    Varia(a, banda, Grandezza.Paura, p.PauraStoria, Causa.Storia);
                    break;
                case SceltaEvento.RipagareLaVetrina:
                    Spinge(a, io, p.SostegnoStoria, Causa.Storia);
                    Conoscenti(a, io, p.SostegnoStoriaPiccolo);
                    s.Punti++;
                    break;
                case SceltaEvento.GuardiaDeiVicini:
                    isolato.Coesione = Math.Min(100, isolato.Coesione + p.CoesioneStoria);
                    AggiungiSospetto(Fazione(banda), p.SospettoStoria);
                    s.Punti++;
                    break;
                case SceltaEvento.LasciarStare:
                    if (negozio != null) negozio.ChiusaFinoA = Math.Max(negozio.ChiusaFinoA, settimana + p.SettimaneVetrinaRotta - 1);
                    Varia(a, banda, Grandezza.Paura, p.PauraStoria, Causa.Storia);
                    break;
                case SceltaEvento.DenunciareSubito:
                    Denuncia(a, io, esito, _rngStorie); // correzione 6: anche se hai denunciato da poco
                    break;
                case SceltaEvento.TenerloComeTestimone:
                    _testimone = a.Id;
                    _testimoneFinoA = settimana + p.SettimaneTestimone - 1;
                    break;
                case SceltaEvento.DirgliDiLasciarPerdere:
                case SceltaEvento.NonAdesso:
                case SceltaEvento.LasciarlaAndare:
                    Varia(a, io, Grandezza.Sostegno, -p.CaloStoria, Causa.Storia);
                    break;
                case SceltaEvento.ComprareIlSuoNegozio:
                    negozio.Di = io;
                    negozio.CostoUltimoLivello = p.CostoComprareNegozio;
                    if (a.Impiego == Impiego.Nessuno && p.LavoraPerTe) Impiega(a, negozio, Impiego.Dipendente);
                    break;
                case SceltaEvento.PagareIlPizzoAlPostoSuo:
                    Fazione(banda).Denaro += p.CostoStoriaAlto;
                    Spinge(a, io, p.SostegnoStoria, Causa.Storia);
                    break;
                case SceltaEvento.Accettare:
                    if (negozio != null) negozio.Di = banda;
                    break;
                case SceltaEvento.RilevareLaCasella:
                {
                    var nuovo = new Attivita(_prossimaAttivita++, Ramo.Commercio, io, isolato.Id, 2, settimana + 1)
                    {
                        Casella = PrimaCasellaPer(isolato, 1),
                        Larghezza = 1,
                        CostoUltimoLivello = p.CostoComprareNegozio
                    };
                    isolato.Aggiungi(nuovo);
                    SgomberaSotto(isolato);
                    if (a.Impiego == Impiego.Nessuno && !EGestore(a) && p.LavoraPerTe) Impiega(a, nuovo, Impiego.Dipendente);
                    break;
                }

                case SceltaEvento.AiutarloARipartire:
                    Spinge(a, io, p.SostegnoStoria, Causa.Storia);
                    isolato.Aggiungi(new Attivita(_prossimaAttivita++, Ramo.Commercio, null, isolato.Id, 1, settimana + 1) { Gestore = a.Id });
                    break;
                case SceltaEvento.NienteAlNegoziante:
                case SceltaEvento.NienteAlleFamiglie:
                    break;

                // Storia 2: due famiglie in lite.
                case SceltaEvento.Paciere:
                {
                    Abitante b = Quartiere.Abitanti[s.Secondo];
                    b.Incontra(io);
                    Spinge(a, io, p.SostegnoStoriaPiccolo, Causa.Storia);
                    Spinge(b, io, p.SostegnoStoriaPiccolo, Causa.Storia);
                    s.Punti++;
                    break;
                }

                case SceltaEvento.DareRagione:
                    Spinge(a, io, p.SostegnoStoria, Causa.Storia);
                    Varia(Quartiere.Abitanti[s.Secondo], io, Grandezza.Sostegno, -p.SostegnoStoria, Causa.Storia);
                    s.Punti--;
                    break;
                case SceltaEvento.StarneFuori:
                    isolato.Coesione = Math.Max(0, isolato.Coesione - p.CoesioneStoriaPiccola);
                    break;
                case SceltaEvento.AssembleaDiRiconciliazione:
                    isolato.Coesione = Math.Min(100, isolato.Coesione + p.CoesioneStoria);
                    foreach (Abitante chi in Partecipanti(isolato, io))
                    {
                        chi.Incontra(io);
                        Spinge(chi, io, p.SostegnoStoriaConoscenti, Causa.Storia);
                        esito.ListaCoinvolti.Add(chi.Id);
                    }

                    s.Punti++;
                    break;
                case SceltaEvento.Schierarsi:
                    Conoscenti(a, io, p.SostegnoStoriaPiccolo);
                    foreach (int id in Quartiere.Rete.Conoscenti(s.Secondo))
                        Varia(Quartiere.Abitanti[id], io, Grandezza.Sostegno, -p.SostegnoStoriaPiccolo, Causa.Storia, s.Secondo);
                    s.Punti--;
                    break;
                case SceltaEvento.LasciarFareLaLite:
                    isolato.Coesione = Math.Max(0, isolato.Coesione - p.CoesioneStoria);
                    break;
                case SceltaEvento.FestaPerLaPace:
                    isolato.Coesione = Math.Min(100, isolato.Coesione + p.CoesioneStoria);
                    break;
                case SceltaEvento.FavoreAChiHaPerso:
                {
                    Abitante b = Quartiere.Abitanti[s.Secondo];
                    b.Incontra(io);
                    Spinge(b, io, p.SostegnoStoria, Causa.Storia);
                    break;
                }

                // Storia 3: chi cerca lavoro.
                case SceltaEvento.AiutarlaSubito:
                    Spinge(a, io, p.SostegnoStoria, Causa.Storia);
                    break;
                case SceltaEvento.TrovarleUnPosto:
                {
                    Attivita posto = a.Impiego == Impiego.Nessuno && !EGestore(a) ? PostoLibero(a, io) : null;
                    if (posto != null) Impiega(a, posto, Impiego.Dipendente);
                    else Spinge(a, io, p.SostegnoStoriaPiccolo, Causa.Storia);
                    break;
                }

                case SceltaEvento.Controfferta:
                    Spinge(a, io, p.SostegnoStoria, Causa.Storia);
                    Varia(a, banda, Grandezza.Sostegno, -p.SostegnoStoria, Causa.Storia);
                    break;
                case SceltaEvento.ParlarleChiaro:
                    Parla(a, io);
                    Parla(a, io);
                    break;
                case SceltaEvento.LasciarlaScegliere:
                    a.Incontra(banda);
                    Spinge(a, banda, p.SostegnoStoria, Causa.Storia);
                    break;
                case SceltaEvento.PrenderlaComeUomo:
                    Fazione(io).UominiNonAssegnati++;
                    Spinge(a, io, p.SostegnoStoriaGrande, Causa.Storia);
                    break;
                case SceltaEvento.Assumerla:
                    Impiega(a, PostoLibero(a, io), Impiego.Dipendente);
                    break;
                case SceltaEvento.FarneUnaMilitante:
                    Spinge(a, io, p.SostegnoStoriaGrande, Causa.Storia);
                    break;
            }

            _ricordi.Add(new Ricordo(a.Id, settimana, e.Tipo, e.Momento, scelta));
            if (e.Tipo == TipoEvento.StoriaFamiglie) _ricordi.Add(new Ricordo(s.Secondo, settimana, e.Tipo, e.Momento, scelta));

            if (e.Momento < 3)
            {
                s.Prossimo = Settimana + TraEstremi(_rngStorie, p.SettimaneTraMomentiMinimo, p.SettimaneTraMomentiMassimo);
                return;
            }

            // Due famiglie: se non c'e' stata la pace, il legame si rompe, a meno della festa.
            if (e.Tipo == TipoEvento.StoriaFamiglie && e.Variante != FineStoria.Pace && scelta != SceltaEvento.FestaPerLaPace)
                Quartiere.Rete.Scollega(a.Id, s.Secondo);
            FinisceLaStoria();
        }

        private void Conoscenti(Abitante a, IdFazione chi, double quanto)
        {
            foreach (int id in Quartiere.Rete.Conoscenti(a.Id))
            {
                Abitante conoscente = Quartiere.Abitanti[id];
                conoscente.Incontra(chi);
                Spinge(conoscente, chi, quanto, Causa.Storia, a.Id);
            }
        }
    }
}
