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
        AssembleaDelRivale,

        // Fermento parte 4: situazioni.
        Influenza,
        LottoConteso,
        NegoziantiControIlSupermercato,
        Incendio,
        Blackout,
        PoliziottoChiudeUnOcchio,

        // Fermento 4: i momenti delle storie (Evento.Momento da 1 a 3).
        StoriaNegoziante,
        StoriaFamiglie,
        StoriaLavoro,

        // Rivale vivo 4
        /// <summary>4b: il rivale propone una tregua.</summary>
        TreguaDalRivale,

        /// <summary>4c: il rivale rompe la tregua.</summary>
        TreguaRotta,

        // Rivale vivo 5
        /// <summary>5: l'imprenditore offre un lavoro ben pagato a un tuo militante.</summary>
        Offerta,

        // Quartieri diversi, parte 4 (T64): le situazioni dei quartieri e delle partenze.
        Sfratto,
        CassaComune,
        Investitore,
        FestaGrande,
        DuePiazze,
        FabbricaOccupata,
        VecchioAmico,
        Fornitore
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
        LasciarFare,

        // Fermento 4: influenza
        CurareTutti,
        ChiedereAiVicini,
        Aspettare,

        // Lotto conteso
        ParcoAMetaPrezzo,
        NegozioSubito,
        NonDecidere,

        // Negozianti contro il supermercato
        AndareAvanti,
        Accordo,
        ComprareILoroNegozi,

        // Incendio
        RiparareSubito,
        RiparareConIVicini,
        LasciarloChiuso,

        // Blackout
        SquadraPrivata,
        OrganizzareIViciniAlBuio,
        AspettareLaLuce,

        // Il poliziotto chiude un occhio
        DenunciareIlPoliziotto,
        PagareDiPiu,
        LasciarCorrereIlPoliziotto,

        // Storia 1: il negoziante minacciato
        StargliVicino,
        PagareTuLaPrimaVolta,
        NonImmischiarti,
        RipagareLaVetrina,
        GuardiaDeiVicini,
        LasciarStare,
        DenunciareSubito,
        TenerloComeTestimone,
        DirgliDiLasciarPerdere,
        ComprareIlSuoNegozio,
        PagareIlPizzoAlPostoSuo,
        Accettare,
        RilevareLaCasella,
        AiutarloARipartire,
        NienteAlNegoziante,

        // Storia 2: due famiglie in lite
        Paciere,
        DareRagione,
        StarneFuori,
        AssembleaDiRiconciliazione,
        Schierarsi,
        LasciarFareLaLite,
        FestaPerLaPace,
        FavoreAChiHaPerso,
        NienteAlleFamiglie,

        // Storia 3: chi cerca lavoro
        AiutarlaSubito,
        TrovarleUnPosto,
        NonAdesso,
        Controfferta,
        ParlarleChiaro,
        LasciarlaScegliere,
        PrenderlaComeUomo,
        Assumerla,
        FarneUnaMilitante,
        LasciarlaAndare,

        // Rivale vivo 4: la tregua proposta dal rivale, la tregua rotta
        AccettareLaTregua,
        ChiedereCinquanta,
        RifiutareLaTregua,
        PrenderneAtto,

        // T64: lo sfratto
        PagareLAffitto,
        PresidioControLoSfratto,
        LasciareCheSiaSfrattata,

        // La cassa comune
        MetterciICrediti,
        AffidarlaAUnaMilitante,
        LasciarlaAlRivale,

        // L'investitore
        VendereLaCasella,
        RifiutareLInvestitore,
        DecidereInAssemblea,

        // La festa grande
        OrganizzarlaTu,
        DividerlaColRivale,
        NonAndarci,

        // Le due piazze
        Mediare,
        DareRagioneAUnaPiazza,
        LasciarLitigare,

        // La fabbrica occupata
        StareConGliOperai,
        TrattareColPadrone,
        RestareFuori,

        // Il vecchio amico
        PrenderloConTe,
        TrovargliUnLavoro,
        MandarloVia,

        // Il fornitore
        ComprareACredito,
        PagareSubitoConLoSconto,
        CambiareFornitore
    }

    /// <summary>
    /// Un evento che aspetta la scelta del giocatore: la grafica mette la pausa automatica.
    /// <see cref="Scelte"/> contiene solo quelle possibili (V47).
    /// </summary>
    /// <param name="Secondo">Fermento 4: la seconda persona (le famiglie in lite).</param>
    /// <param name="Edificio">Fermento 4: l'edificio toccato (incendio).</param>
    /// <param name="Attivita">Fermento 4: l'attivita' toccata (incendio, lotto conteso, supermercato, negoziante).</param>
    /// <param name="Momento">Fermento 4: il momento della storia, da 1 a 3 (0 per gli altri eventi).</param>
    /// <param name="Mostrate">Fermento 4: le scelte da mostrare (anche quelle che non si possono fare); null per gli eventi di prima.</param>
    /// <param name="Variante">Fermento 4: come si chiude la storia al terzo momento (<see cref="FineStoria"/>).</param>
    /// <param name="Casella">T64: la casella dell'investitore (-1 per gli altri).</param>
    public sealed record Evento(
        TipoEvento Tipo,
        int Settimana,
        /* Il negoziante, per il pizzo al negoziante. */
        int? Abitante,
        IReadOnlyList<int> Isolati,
        IReadOnlyList<SceltaEvento> Scelte,
        int? Secondo = null,
        int? Edificio = null,
        int? Attivita = null,
        int Momento = 0,
        FineStoria Variante = FineStoria.Nessuna,
        IReadOnlyList<SceltaEvento> Mostrate = null,
        int Casella = -1);

    /// <summary>Fermento 4: come va a finire una storia (il terzo momento), o perche' si chiude prima.</summary>
    public enum FineStoria
    {
        Nessuna,

        // Il negoziante minacciato: secondo gli aiuti ricevuti.
        Testimonia,
        Cede,
        Chiude,

        // Due famiglie in lite.
        Pace,
        SiIgnorano,
        PassaDallAltraParte,

        // Chiusa prima: un protagonista non puo' andare avanti.
        NegozioSparito,
        RivaleSparito,
        PersonaSparita
    }
}
