namespace Taito.Simulazione
{
    public enum IdFazione
    {
        Giocatore = 0,
        Rivale = 1
    }

    /// <summary>Risorse e situazione di una fazione (§3.1). Gli uomini assegnati stanno negli isolati.</summary>
    public sealed class Fazione
    {
        internal Fazione(IdFazione id, int isolatoDiPartenza)
        {
            Id = id;
            IsolatoDiPartenza = isolatoDiPartenza;
        }

        public IdFazione Id { get; }

        public int IsolatoDiPartenza { get; }

        /// <summary>Mezze giornate rimaste questa settimana.</summary>
        public int Tempo { get; internal set; }

        /// <summary>Crediti.</summary>
        public int Denaro { get; internal set; }

        public int UominiNonAssegnati { get; internal set; }

        /// <summary>Sospetto della polizia, 0-100.</summary>
        public double Sospetto { get; internal set; }

        /// <summary>Falso quando il rivale e' uscito di scena (§4.1, V18).</summary>
        public bool InScena { get; internal set; } = true;

        /// <summary>Settimane di fila con abbastanza isolati per vincere (§5.1). A 1 scatta la pausa automatica.</summary>
        public int SettimaneInVantaggio { get; internal set; }

        /// <summary>Settimane di fila senza nessuno dalla sua parte, contate dalla settimana 8 (§5.2, V17).</summary>
        public int SettimaneSenzaNessuno { get; internal set; }
    }
}
