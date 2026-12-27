namespace Taito.Simulazione
{
    public enum TipoPosizione
    {
        Nessuno,
        Segue,
        SiPiega,
        Diviso,

        /// <summary>Fermento 1c: lavora per la fazione (dipendente o cliente) senza seguirla.</summary>
        LavoraPer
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

        /// <summary>Fermento 3c: come appare un incerto, piegato al rivale (solo per quello che vede il giocatore).</summary>
        internal static Posizione Piegata(IdFazione fazione) => new Posizione(TipoPosizione.SiPiega, fazione);

        /// <summary>Fazione con cui sta; null se e' diviso o con nessuno.</summary>
        public IdFazione? Fazione =>
            Tipo == TipoPosizione.Segue || Tipo == TipoPosizione.SiPiega || Tipo == TipoPosizione.LavoraPer ? _fazione : (IdFazione?)null;

        public bool Segue(IdFazione fazione) => Tipo == TipoPosizione.Segue && _fazione == fazione;

        public bool SiPiega(IdFazione fazione) => Tipo == TipoPosizione.SiPiega && _fazione == fazione;

        /// <summary>Fermento 1c: lavora per la fazione senza seguirla (chi lavora e si piega vale come chi lavora).</summary>
        public bool LavoraPer(IdFazione fazione) => Tipo == TipoPosizione.LavoraPer && _fazione == fazione;

        /// <summary>Sta con la fazione: la segue, si piega o lavora per lei (conta per il 60%, il 40% e la vittoria).</summary>
        public bool StaCon(IdFazione fazione) => Segue(fazione) || SiPiega(fazione) || LavoraPer(fazione);

        /// <summary>La segue o si piega, non chi ci lavora soltanto: il passaparola resta com'era.</summary>
        public bool SegueOSiPiega(IdFazione fazione) => Segue(fazione) || SiPiega(fazione);

        /// <param name="dueAttivisti">Il rivale e' l'attivista rivale: solo allora vale T36.</param>
        internal static Posizione Calcola(Abitante abitante, Fazione[] fazioni, ParametriSimulazione p, bool dueAttivisti)
        {
            var risultato = new Posizione(TipoPosizione.Nessuno, default);
            foreach (Fazione fazione in fazioni)
            {
                if (!fazione.InScena) continue; // V18

                bool segue = abitante.Sostegno(fazione.Id) >= p.SogliaSegue;
                bool lavora = p.LavoraPerTe && abitante.LavoraPer == fazione.Id; // fermento 1c
                if (!segue && !lavora && abitante.Paura(fazione.Id) < p.SogliaSiPiega) continue;

                if (risultato.Tipo != TipoPosizione.Nessuno)
                    return segue && risultato.Tipo == TipoPosizione.Segue && dueAttivisti && p.SiSegueChiConvinceDiPiu
                        ? ChiConvinceDiPiu(abitante, risultato._fazione, fazione.Id, p)
                        : new Posizione(TipoPosizione.Diviso, default);

                risultato = new Posizione(
                    segue ? TipoPosizione.Segue : lavora ? TipoPosizione.LavoraPer : TipoPosizione.SiPiega, fazione.Id);
            }

            return risultato;
        }

        /// <summary>T36: sostegno almeno SogliaSegue verso tutti e due; segue chi ha almeno DistanzaPerSeguire punti in piu'.</summary>
        private static Posizione ChiConvinceDiPiu(Abitante abitante, IdFazione una, IdFazione altra, ParametriSimulazione p)
        {
            double distanza = abitante.Sostegno(una) - abitante.Sostegno(altra);
            if (distanza >= p.DistanzaPerSeguire) return new Posizione(TipoPosizione.Segue, una);
            if (-distanza >= p.DistanzaPerSeguire) return new Posizione(TipoPosizione.Segue, altra);
            return new Posizione(TipoPosizione.Diviso, default);
        }
    }
}
