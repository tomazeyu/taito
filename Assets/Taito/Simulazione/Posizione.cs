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

        internal static Posizione Calcola(Abitante abitante, Fazione[] fazioni, ParametriSimulazione p)
        {
            var risultato = new Posizione(TipoPosizione.Nessuno, default);
            foreach (Fazione fazione in fazioni)
            {
                if (!fazione.InScena) continue; // V18

                bool segue = abitante.Sostegno(fazione.Id) >= p.SogliaSegue;
                if (!segue && abitante.Paura(fazione.Id) < p.SogliaSiPiega) continue;

                if (risultato.Tipo != TipoPosizione.Nessuno)
                    return new Posizione(TipoPosizione.Diviso, default);

                risultato = new Posizione(segue ? TipoPosizione.Segue : TipoPosizione.SiPiega, fazione.Id);
            }

            return risultato;
        }
    }
}
