using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Eventi con dilemma (§6).</summary>
    public enum TipoEvento
    {
        PizzoAlNegoziante,
        Retata,
        ChiudeLaFabbrica,

        /// <summary>V60: l'attivista rivale fa un'assemblea in un tuo isolato (priorita' 3).</summary>
        AssembleaDelRivale
    }

    /// <summary>Le tre scelte di ogni evento.</summary>
    public enum SceltaEvento
    {
        // Pizzo al negoziante
        OrganizzareIVicini,
        PagareTu,
        LasciarCorrere,

        // Retata
        FarSparireGliUomini,
        ComprareIlSilenzio,
        Rischiare,

        // Chiude la fabbrica
        AiutareLeFamiglie,
        OffrireLavoro,
        NonFareNiente,

        // Assemblea del rivale
        AndareERibattere,
        Screditarlo,
        LasciarFare
    }

    /// <summary>
    /// Un evento che aspetta la scelta del giocatore: la grafica mette la pausa automatica.
    /// <see cref="Scelte"/> contiene solo quelle possibili (V47).
    /// </summary>
    public sealed record Evento(
        TipoEvento Tipo,
        int Settimana,
        /* Il negoziante, per il pizzo al negoziante. */
        int? Abitante,
        IReadOnlyList<int> Isolati,
        IReadOnlyList<SceltaEvento> Scelte);
}
