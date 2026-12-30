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
        SconfittaAllaFine,

        /// <summary>Fermento 1e: 4 settimane di fila senza pagare le uscite fisse, con attivita' o un prestito.</summary>
        Bancarotta,

        /// <summary>T71, solo senza scadenza: tutti gli isolati per 4 settimane di fila. Si legge da <see cref="Partita.QuartiereConquistato"/>.</summary>
        QuartiereConquistato
    }
}
