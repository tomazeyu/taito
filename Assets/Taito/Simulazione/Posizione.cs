namespace Taito.Simulazione
{
    public enum TipoPosizione
    {
        Nessuno,
        Segue,
        SiPiega,
        Diviso
    }

    /// <summary>Da che parte sta un abitante (§1.4).</summary>
    public readonly struct Posizione
    {
        private readonly IdFazione _fazione;

        private Posizione(TipoPosizione tipo, IdFazione fazione)
        {
            Tipo = tipo;
            _fazione = fazione;
        }

        public TipoPosizione Tipo { get; }

        /// <summary>Fazione con cui sta; null se e' diviso o con nessuno.</summary>
        public IdFazione? Fazione =>
            Tipo == TipoPosizione.Segue || Tipo == TipoPosizione.SiPiega ? _fazione : (IdFazione?)null;

        public bool Segue(IdFazione fazione) => Tipo == TipoPosizione.Segue && _fazione == fazione;

        public bool SiPiega(IdFazione fazione) => Tipo == TipoPosizione.SiPiega && _fazione == fazione;

        public bool StaCon(IdFazione fazione) => Segue(fazione) || SiPiega(fazione);

        /// <param name="dueAttivisti">Il rivale e' l'attivista rivale: solo allora vale la variante D.</param>
        internal static Posizione Calcola(Abitante abitante, Fazione[] fazioni, ParametriSimulazione p, bool dueAttivisti)
        {
            var risultato = new Posizione(TipoPosizione.Nessuno, default);
            foreach (Fazione fazione in fazioni)
            {
                if (!fazione.InScena) continue; // V18

                bool segue = abitante.Sostegno(fazione.Id) >= p.SogliaSegue;
                if (!segue && abitante.Paura(fazione.Id) < p.SogliaSiPiega) continue;

                if (risultato.Tipo != TipoPosizione.Nessuno)
                    return segue && risultato.Tipo == TipoPosizione.Segue && dueAttivisti && p.SiSegueChiConvinceDiPiu
                        ? ChiConvinceDiPiu(abitante, risultato._fazione, fazione.Id, p)
                        : new Posizione(TipoPosizione.Diviso, default);

                risultato = new Posizione(segue ? TipoPosizione.Segue : TipoPosizione.SiPiega, fazione.Id);
            }

            return risultato;
        }

        /// <summary>Variante D: sostegno almeno SogliaSegue verso tutti e due; segue chi ha almeno DistanzaPerSeguire punti in piu'.</summary>
        private static Posizione ChiConvinceDiPiu(Abitante abitante, IdFazione una, IdFazione altra, ParametriSimulazione p)
        {
            double distanza = abitante.Sostegno(una) - abitante.Sostegno(altra);
            if (distanza >= p.DistanzaPerSeguire) return new Posizione(TipoPosizione.Segue, una);
            if (-distanza >= p.DistanzaPerSeguire) return new Posizione(TipoPosizione.Segue, altra);
            return new Posizione(TipoPosizione.Diviso, default);
        }
    }
}
