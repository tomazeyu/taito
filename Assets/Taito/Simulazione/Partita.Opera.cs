namespace Taito.Simulazione
{
    /// <summary>Rivale vivo 6: dove sono andati i crediti, per la riga di fine partita.</summary>
    public enum VoceSpesa
    {
        Uomini,
        Edifici,
        Attivita,
        Persone,
        Trattative,
        Opera,
        Eventi,
        Altro
    }

    // Un rivale vivo, parte 6: l'opera del quartiere e i crediti spesi per voce. Tutto [inventata per il gioco].
    // Con OperaDelQuartiere spento non si puo' fare e niente cambia; le spese si contano sempre ma non toccano la partita.
    public sealed partial class Partita
    {
        internal static bool AzioneDellOpera(TipoAzione tipo) =>
            tipo == TipoAzione.OperaPiazza || tipo == TipoAzione.OperaPoliambulatorio || tipo == TipoAzione.OperaMercatoCoperto;

        public static bool EOpera(TipoEdificio tipo) =>
            tipo == TipoEdificio.Piazza || tipo == TipoEdificio.Poliambulatorio || tipo == TipoEdificio.MercatoCoperto;

        /// <summary>6: la settimana da cui si puo' fare l'opera (la meta' della partita).</summary>
        public int SettimanaDellOpera => Impostazioni.Durata / 2;

        /// <summary>6: una per parte, dalla meta' della partita, tenendo almeno 3 isolati.</summary>
        private MotivoRifiuto RequisitiOpera(Azione azione)
        {
            if (!AzioneDellOpera(azione.Tipo)) return MotivoRifiuto.Nessuno;
            if (Fazione(azione.Chi).OperaFatta) return MotivoRifiuto.OperaGiaFatta;
            if (SettimanaInCorso < SettimanaDellOpera) return MotivoRifiuto.OperaTroppoPresto;
            return IsolatiTenuti(azione.Chi) < Parametri.IsolatiPerOpera ? MotivoRifiuto.IsolatiPerLOpera : MotivoRifiuto.Nessuno;
        }

        /// <summary>
        /// 6: quanto aggiunge un'opera di quel tipo aperta qui o in un isolato confinante (conta una volta sola, come il
        /// parco): ambiente per la piazza, salute per il poliambulatorio, ricchezza per il mercato coperto.
        /// </summary>
        public double EffettoOpera(Isolato isolato, TipoEdificio tipo)
        {
            if (!Parametri.OperaDelQuartiere) return 0;
            int settimana = SettimanaInCorso;
            foreach (Isolato b in Quartiere.Isolati)
            {
                if (b.Id != isolato.Id && !Rete.Confinanti(isolato.Id, b.Id)) continue;
                Edificio e = b.Edificio(tipo);
                if (e != null && e.Aperto(settimana)) return Parametri.EffettoOpera;
            }

            return 0;
        }

        /// <summary>6: l'opera appena aperta da' sostegno a chi tiene l'isolato, li' e nei confinanti (una volta sola).</summary>
        private void OpereInaugurate()
        {
            if (!Parametri.OperaDelQuartiere) return;
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Edificio e in isolato.Edifici)
                {
                    if (!EOpera(e.Base) || e.HaAperto || !e.Aperto(settimana) || isolato.TenutoDa == null) continue;
                    e.HaAperto = true;
                    IdFazione chi = isolato.TenutoDa.Value;
                    foreach (Isolato vicino in Quartiere.Isolati)
                        if (vicino.Id == isolato.Id || Rete.Confinanti(isolato.Id, vicino.Id))
                            foreach (Abitante abitante in vicino.Abitanti)
                                Spinge(abitante, chi, Parametri.SostegnoAperturaOpera, Causa.Opera);
                    _fattiSituazioni.Add(new FattoSituazione(settimana, TipoFattoSituazione.OperaAperta, chi, isolato.Id,
                        Quanti: (int)e.Base));
                }
        }

        /// <summary>6: la voce di spesa di un'azione.</summary>
        public static VoceSpesa VoceDellAzione(TipoAzione tipo)
        {
            if (AzioneDellOpera(tipo)) return VoceSpesa.Opera;
            if (Costruisce(tipo)) return VoceSpesa.Edifici;
            switch (tipo)
            {
                case TipoAzione.Reclutare:
                case TipoAzione.Presidiare:
                case TipoAzione.Rinforzi:
                case TipoAzione.CorrompereLaPolizia:
                case TipoAzione.ComprareIlSilenzio:
                    return VoceSpesa.Uomini;
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento:
                case TipoAzione.Ampliare:
                case TipoAzione.ChiudereEdificio:
                case TipoAzione.RiaprireEdificio:
                case TipoAzione.Demolire:
                case TipoAzione.CambiareQuota:
                case TipoAzione.Promettere:
                case TipoAzione.IlluminareERipulire:
                case TipoAzione.Riparare:
                    return VoceSpesa.Edifici;
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                case TipoAzione.IngrandireAttivita:
                case TipoAzione.ComprareNegozio:
                case TipoAzione.VendereAttivita:
                case TipoAzione.DemolireAttivita:
                case TipoAzione.Assumere:
                case TipoAzione.PrendereCliente:
                case TipoAzione.Licenziare:
                case TipoAzione.RisolvereSciopero:
                case TipoAzione.Copertura:
                case TipoAzione.ChiedereUnPrestito:
                    return VoceSpesa.Attivita;
                case TipoAzione.Parlare:
                case TipoAzione.Assemblea:
                case TipoAzione.Aiutare:
                case TipoAzione.FareUnFavore:
                case TipoAzione.FestaDiQuartiere:
                case TipoAzione.Volantini:
                case TipoAzione.FarIncontrare:
                case TipoAzione.NominareCollaboratore:
                case TipoAzione.OrdineCollaboratore:
                    return VoceSpesa.Persone;
                case TipoAzione.Ascoltare:
                case TipoAzione.Trattare:
                    return VoceSpesa.Trattative;
                default:
                    return VoceSpesa.Altro;
            }
        }
    }
}
