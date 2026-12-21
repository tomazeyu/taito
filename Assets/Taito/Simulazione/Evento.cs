using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Eventi con dilemma (§6). L'evento dell'attivista rivale arriva al passo 3.</summary>
    public enum TipoEvento
    {
        PizzoAlNegoziante,
        Retata,
        ChiudeLaFabbrica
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
        NonFareNiente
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
