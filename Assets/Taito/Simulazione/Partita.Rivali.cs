using System;

namespace Taito.Simulazione
{
    // Fermento parte 5: uomini legati agli isolati (5a) e lo stato della reazione del rivale (5b), da mostrare.
    // Tutto [inventata per il gioco].
    public sealed partial class Partita
    {
        private int? _isolatoAnnunciato, _isolatoDellaReazione, _isolatoCheDifende;

        private void CopiaLaParte5(Partita o)
        {
            _isolatoAnnunciato = o._isolatoAnnunciato;
            _isolatoDellaReazione = o._isolatoDellaReazione;
            _isolatoCheDifende = o._isolatoCheDifende;
        }

        /// <summary>
        /// 5a: quanti uomini puo' avere: <see cref="ParametriSimulazione.UominiBase"/> piu', per ogni isolato tenuto,
        /// <see cref="ParametriSimulazione.UominiPerIsolato"/> (con un campo sportivo aperto
        /// <see cref="ParametriSimulazione.UominiPerIsolatoConCampo"/>) e <see cref="ParametriSimulazione.UominiInPiuConCovo"/>
        /// con il proprio covo aperto. Senza la regola: nessun limite.
        /// </summary>
        public int LimiteUomini(IdFazione chi)
        {
            ParametriSimulazione p = Parametri;
            if (!p.UominiLegatiAgliIsolati) return int.MaxValue;
            int limite = p.UominiBase + UominiDeiRinforzi(chi); // rivale vivo 2.2: i rinforzi stanno oltre il limite
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.TenutoDa != chi) continue;
                limite += Aperto(isolato, TipoEdificio.CampoSportivo) ? p.UominiPerIsolatoConCampo : p.UominiPerIsolato;
                if (Aperto(isolato, TipoEdificio.Covo) && isolato.Edificio(TipoEdificio.Covo).Di == chi) limite += p.UominiInPiuConCovo;
            }

            return limite;
        }

        /// <summary>5a: con "in piu'" uomini nuovi andrebbe oltre il limite.</summary>
        internal bool OltreIlLimite(IdFazione chi, int inPiu) =>
            Parametri.UominiLegatiAgliIsolati && UominiTotali(chi) + inPiu > LimiteUomini(chi);

        /// <summary>5a, nello scatto dopo gli stipendi: chi e' oltre il limite perde un uomo, prima tra quelli liberi.</summary>
        private void UominiOltreIlLimite()
        {
            if (!Parametri.UominiLegatiAgliIsolati) return;
            foreach (Fazione fazione in _fazioni)
            {
                if (!fazione.InScena || !OltreIlLimite(fazione.Id, 0)) continue;
                if (PerdeUnUomo(fazione))
                    _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.UomoOltreIlLimite, fazione.Id,
                        Quanti: LimiteUomini(fazione.Id)));
            }
        }

        /// <summary>
        /// 5c: l'assemblea dell'attivista rivale dove hai dipendenti fa sindacato: rancore verso di te a chi partecipa.
        /// </summary>
        private void Sindacato(Isolato isolato, IdFazione chi, System.Collections.Generic.List<Abitante> partecipanti)
        {
            // Rivale vivo 2.4: con SindacatoPerTutti vale per chiunque faccia l'assemblea, contro l'altro.
            if (!Parametri.SindacatoPerTutti && (!Parametri.RivaleUsaLeNovita || chi != IdFazione.Rivale || Rivale != TipoRivale.AttivistaRivale))
                return;
            IdFazione padrone = Altra(chi);
            bool dipendenti = false;
            foreach (Abitante a in isolato.Abitanti) dipendenti |= a.LavoraPer == padrone;
            if (!dipendenti) return;
            foreach (Abitante a in partecipanti)
                Varia(a, padrone, Grandezza.Rancore, Parametri.RancoreSindacato, Causa.Sindacato);
        }

        /// <summary>5b: il tuo isolato che il rivale ha annunciato (da 4 tuoi), finche' dura; null se nessuno.</summary>
        public int? IsolatoAnnunciatoDalRivale => _isolatoAnnunciato;

        /// <summary>5b: il tuo isolato su cui il rivale mette tutto (da 5 tuoi); null se nessuno.</summary>
        public int? IsolatoDellaReazione => _isolatoDellaReazione;

        /// <summary>5b: il rivale annuncia o comincia la reazione (dal comportamento).</summary>
        internal void SegnaLaReazione(int? annunciato, int? reazione)
        {
            if (annunciato.HasValue && annunciato != _isolatoAnnunciato)
                _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.ReazioneAnnunciata, IdFazione.Rivale,
                    annunciato.Value));
            if (reazione.HasValue && reazione != _isolatoDellaReazione)
                _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.ReazioneForte, IdFazione.Rivale,
                    reazione.Value));
            _isolatoAnnunciato = annunciato;
            _isolatoDellaReazione = reazione;
        }

        /// <summary>T73: il suo isolato in pericolo che il rivale difende prima di colpire; null se nessuno.</summary>
        public int? IsolatoCheDifende => _isolatoCheDifende;

        /// <summary>T73: come <see cref="SegnaLaReazione"/>, con l'isolato che difende e quello che ha appena lasciato perdere.</summary>
        internal void SegnaLaReazioneMisurata(int? annunciato, int? reazione, int? difende, int? lasciato)
        {
            void Fatto(TipoFattoSituazione tipo, int isolato) =>
                _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, tipo, IdFazione.Rivale, isolato));

            if (lasciato.HasValue) Fatto(TipoFattoSituazione.ReazioneLasciata, lasciato.Value);
            if (difende.HasValue && difende != _isolatoCheDifende) Fatto(TipoFattoSituazione.TornaADifendere, difende.Value);
            _isolatoCheDifende = difende;
            SegnaLaReazione(annunciato, reazione);
        }
    }
}
