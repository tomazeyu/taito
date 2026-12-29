using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Un rivale vivo, parte 5: il rivale imprenditore. Tutto [inventata per il gioco].
    // Compra negozi e assume la gente: chi lavora per lui conta come chi lavora per te (V108). Non ha uomini; riceve i
    // contributi come l'attivista; tra te e lui valgono "chi convince di piu'" e le idee in concorrenza (V83, V24).
    // Con RivaleImprenditore spento "A caso" non lo sceglie mai, e niente bancarotta del rivale ne' "L'offerta".
    public sealed partial class Partita
    {
        /// <summary>5: il generatore a parte di "A caso", per non toccare l'estrazione di oggi.</summary>
        private const int SemeImprenditoreACaso = 0x1A9E50;

        /// <summary>V83, V24: il rivale convince come un attivista (l'attivista rivale e l'imprenditore).</summary>
        internal bool RivaleCheConvince => Rivale == TipoRivale.AttivistaRivale || Rivale == TipoRivale.Imprenditore;

        /// <summary>5: il rivale e' l'imprenditore.</summary>
        public bool ControLImprenditore => Rivale == TipoRivale.Imprenditore;

        /// <summary>5: "A caso" con l'imprenditore una volta su tre, da un generatore suo; spento, il rivale di oggi.</summary>
        private static TipoRivale ScegliIlRivale(ImpostazioniPartita impostazioni, ParametriSimulazione p, bool bandaACaso)
        {
            if (impostazioni.Rivale != TipoRivale.ACaso) return impostazioni.Rivale;
            if (p.RivaleImprenditore && new Rng(impostazioni.Seme ^ SemeImprenditoreACaso).ProssimoIntero(p.ImprenditoreACasoUnoSu) == 0)
                return TipoRivale.Imprenditore;
            return bandaACaso ? TipoRivale.BandaDelMercato : TipoRivale.AttivistaRivale;
        }

        /// <summary>5: la bancarella aperta nel suo isolato, dalla prima settimana.</summary>
        private void PreparaLImprenditore()
        {
            if (!ControLImprenditore || !Parametri.AttivitaPossibili) return;
            Isolato casa = Quartiere.Isolati[Fazione(IdFazione.Rivale).IsolatoDiPartenza];
            (int costo, _, _) = CostoLivello(Ramo.Commercio, 1);
            casa.Aggiungi(new Attivita(_prossimaAttivita++, Ramo.Commercio, IdFazione.Rivale, casa.Id, 1, 0) { CostoUltimoLivello = costo });
        }

        // ------------------------------------------------------------------ la bancarotta

        /// <summary>
        /// 5: dopo <see cref="ParametriSimulazione.SettimaneBancarotta"/> settimane di conti non pagati l'imprenditore perde
        /// l'ultima attivita' aperta, venduta a meta' del solito. La partita non finisce; il conto riparte da zero.
        /// </summary>
        private void BancarottaDelRivale()
        {
            if (!Parametri.RivaleImprenditore || !Parametri.Bancarotta || !ControLImprenditore) return;
            Fazione rivale = Fazione(IdFazione.Rivale);
            if (rivale.SettimaneSenzaPagare < Parametri.SettimaneBancarotta) return;
            Attivita ultima = null;
            foreach (Attivita a in TutteLeAttivita())
                if (a.Di == IdFazione.Rivale && (ultima == null || a.Id > ultima.Id)) ultima = a;
            if (ultima == null) return;

            int incasso = (int)Math.Round(ultima.CostoUltimoLivello / 2.0 * Parametri.QuotaVenditaBancarotta);
            rivale.Denaro += incasso;
            int isolato = ultima.Isolato;
            Chiude(ultima, macerie: false);
            rivale.SettimaneSenzaPagare = 0;
            _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.BancarottaDelRivale, IdFazione.Rivale,
                isolato, Quanti: incasso));
        }

        // ------------------------------------------------------------------ "L'offerta"

        /// <summary>
        /// 5: i tuoi militanti (non suoi dipendenti, non gestori), con l'attivita' pronta dell'imprenditore dove andrebbero:
        /// la piu' grande (a parita', l'id piu' basso). I suoi posti sono quasi sempre pieni: l'offerta crea un posto in piu',
        /// solo per lei (finche' ci lavora, lui non assume altri li').
        /// </summary>
        private List<(Abitante Chi, Attivita Dove)> CandidatiOfferta()
        {
            var candidati = new List<(Abitante, Attivita)>();
            if (!Parametri.RivaleImprenditore || !ControLImprenditore || !Fazione(IdFazione.Rivale).InScena || !Parametri.LavoraPerTe)
                return candidati;
            int settimana = SettimanaInCorso;
            Attivita grande = null;
            foreach (Attivita a in TutteLeAttivita())
                if (a.Di == IdFazione.Rivale && a.Pronta(settimana)
                    && (grande == null || a.LivelloPronto(settimana) > grande.LivelloPronto(settimana)
                        || a.LivelloPronto(settimana) == grande.LivelloPronto(settimana) && a.Id < grande.Id))
                    grande = a;
            if (grande == null) return candidati;
            foreach (Abitante a in Quartiere.Abitanti)
            {
                if (!EMilitante(a, IdFazione.Giocatore) || EGestore(a)) continue;
                if (a.Impiego != Impiego.Nessuno && a.ImpiegoDi == IdFazione.Rivale) continue;
                candidati.Add((a, grande));
            }

            return candidati;
        }

        private Evento CreaLOfferta()
        {
            List<(Abitante Chi, Attivita Dove)> candidati = CandidatiOfferta();
            if (candidati.Count == 0) return null;
            // T61: prima chi ha un incarico tuo (stesso tiro, tra meno persone). Senza incarichi la lista e' quella di prima.
            List<(Abitante Chi, Attivita Dove)> incaricati = candidati.FindAll(c => IncaricoDi(c.Chi.Id) is Incarico i && i.Di == IdFazione.Giocatore);
            if (incaricati.Count > 0) candidati = incaricati;
            (Abitante chi, Attivita dove) = candidati[DadoEventi.ProssimoIntero(candidati.Count)];
            return ConLeScelte(new Evento(TipoEvento.Offerta, SettimanaInCorso, chi.Id, new[] { chi.Isolato }, Array.Empty<SceltaEvento>(),
                Attivita: dove.Id));
        }

        private static SceltaEvento[] ScelteDellOfferta(Evento e) =>
            e.Tipo == TipoEvento.Offerta
                ? new[] { SceltaEvento.Controfferta, SceltaEvento.ParlarleChiaro, SceltaEvento.LasciarlaScegliere }
                : null;

        /// <summary>
        /// 5: controfferta (resta, sostegno +10), parlarle chiaro (resta, come due conversazioni), lasciarla scegliere (va a
        /// lavorare per lui: se lavorava per te lascia il tuo posto; ti segue ancora, quindi e' divisa).
        /// </summary>
        private bool ApplicaSceltaDellOfferta(Evento e, SceltaEvento scelta)
        {
            if (e.Tipo != TipoEvento.Offerta || !e.Abitante.HasValue) return false;
            const IdFazione io = IdFazione.Giocatore;
            Abitante a = Quartiere.Abitanti[e.Abitante.Value];
            switch (scelta)
            {
                case SceltaEvento.Controfferta:
                    Spinge(a, io, Parametri.SostegnoStoria, Causa.Situazione);
                    break;
                case SceltaEvento.ParlarleChiaro:
                    Parla(a, io);
                    Parla(a, io);
                    break;
                case SceltaEvento.LasciarlaScegliere:
                {
                    Attivita posto = e.Attivita.HasValue ? AttivitaConId(e.Attivita.Value) : null;
                    if (posto == null || posto.Di != IdFazione.Rivale || !posto.Pronta(SettimanaInCorso)) break;
                    if (a.Impiego != Impiego.Nessuno) PerdeIlPosto(a, rancore: false);
                    Impiega(a, posto, Impiego.Dipendente);
                    _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.OffertaAccettata, IdFazione.Rivale,
                        a.Isolato, a.Id));
                    break;
                }
            }

            return true;
        }
    }
}
