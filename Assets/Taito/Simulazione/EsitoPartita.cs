namespace Taito.Simulazione
{
    /// <summary>Come e' finita la partita (§5).</summary>
    public enum EsitoPartita
    {
        InCorso,

        /// <summary>5 isolati per 4 settimane di fila.</summary>
        VittoriaPerControllo,

        /// <summary>In testa alla fine della durata, con almeno 3 isolati.</summary>
        VittoriaAllaFine,

        BattutoDalRivale,
        Arrestato,
        RovesciatoDaUnaRivolta,
        Abbandonato,

        /// <summary>Durata finita senza essere in testa.</summary>
        SconfittaAllaFine
    }
}
