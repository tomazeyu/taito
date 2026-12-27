using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Le tinte delle persone; i colori veri li da' <see cref="Colori"/>.</summary>
    public enum Tinta
    {
        TuSeguaci,
        TuPiegati,
        RivaleSeguaci,
        RivalePiegati,
        Nessuno,

        /// <summary>Parte 1: nella vista Paura, chi non si piega e non e' diviso per paura.</summary>
        Grigia
    }

    /// <summary>
    /// Come si vede una persona (T22): corpo e testa in due meta' (uguali se non e' divisa), contorno del colore di chi
    /// teme se segue una parte e teme l'altra, curva in avanti se si piega.
    /// </summary>
    public readonly struct Aspetto
    {
        public Aspetto(Tinta meta, Tinta altraMeta, Tinta? contorno, bool piegato)
        {
            Meta = meta;
            AltraMeta = altraMeta;
            Contorno = contorno;
            Piegato = piegato;
        }

        public Tinta Meta { get; }
        public Tinta AltraMeta { get; }
        public Tinta? Contorno { get; }
        public bool Piegato { get; }
        public bool Divisa => Meta != AltraMeta;

        public override string ToString() => $"{Meta}/{AltraMeta} contorno {Contorno?.ToString() ?? "-"}{(Piegato ? " piegato" : "")}";
    }

    /// <summary>
    /// L'aspetto di ogni posizione (T22), al posto del viola dei divisi. Chi segue una fazione e teme l'altra: corpo
    /// di chi segue, contorno pieno di chi teme, dritto. Chi segue tutte e due: meta' e meta' nei colori pieni, dritto.
    /// Chi teme tutte e due: meta' e meta' nei colori scuri, piegato. Stesse soglie di <see cref="Posizione"/>.
    /// [inventata per il gioco]
    /// </summary>
    public static class AspettoPersona
    {
        /// <summary>Gli aspetti della legenda, nello stesso ordine di <see cref="Frasi.Legenda"/>.</summary>
        public static readonly Aspetto[] Legenda =
        {
            Uno(Tinta.TuSeguaci, false), Uno(Tinta.TuPiegati, true), Uno(Tinta.RivaleSeguaci, false), Uno(Tinta.RivalePiegati, true),
            new Aspetto(Tinta.TuSeguaci, Tinta.TuSeguaci, Tinta.RivaleSeguaci, false),
            new Aspetto(Tinta.TuSeguaci, Tinta.RivaleSeguaci, null, false),
            Uno(Tinta.Nessuno, false)
        };

        public static Aspetto Di(Partita partita, Abitante abitante)
        {
            Posizione posizione = partita.PosizioneVista(abitante);
            switch (posizione.Tipo)
            {
                case TipoPosizione.Segue: return Uno(DellaFazione(posizione.Fazione.Value, false), false);
                case TipoPosizione.SiPiega: return Uno(DellaFazione(posizione.Fazione.Value, true), true);
                case TipoPosizione.Diviso: return DelDiviso(partita, abitante);
                default: return Uno(Tinta.Nessuno, false);
            }
        }

        public static Tinta DellaFazione(IdFazione fazione, bool piegati) =>
            fazione == IdFazione.Giocatore
                ? piegati ? Tinta.TuPiegati : Tinta.TuSeguaci
                : piegati ? Tinta.RivalePiegati : Tinta.RivaleSeguaci;

        private static Aspetto Uno(Tinta tinta, bool piegato) => new Aspetto(tinta, tinta, null, piegato);

        private static Aspetto DelDiviso(Partita partita, Abitante abitante)
        {
            ParametriSimulazione p = partita.Parametri;
            return Diviso(abitante.Sostegno(IdFazione.Giocatore) >= p.SogliaSegue, abitante.Sostegno(IdFazione.Rivale) >= p.SogliaSegue);
        }

        /// <summary>Un diviso sta con tutte e due le parti: chi non segue, la teme (<see cref="Posizione"/>).</summary>
        public static Aspetto Diviso(bool segueTu, bool segueLui)
        {
            if (segueTu && segueLui) return new Aspetto(Tinta.TuSeguaci, Tinta.RivaleSeguaci, null, false);
            if (segueTu) return new Aspetto(Tinta.TuSeguaci, Tinta.TuSeguaci, Tinta.RivaleSeguaci, false);
            if (segueLui) return new Aspetto(Tinta.RivaleSeguaci, Tinta.RivaleSeguaci, Tinta.TuSeguaci, false);
            return new Aspetto(Tinta.TuPiegati, Tinta.RivalePiegati, null, true);
        }
    }
}
