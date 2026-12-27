namespace Taito.Simulazione
{
    /// <summary>Le azioni dell'attivista (A1-A6) e della banda (B1-B7), §3.2 e §3.3.</summary>
    public enum TipoAzione
    {
        Parlare,
        Assemblea,
        Aiutare,
        ChiedereAUnMilitante,
        OrganizzareLaDifesa,
        Denunciare,
        Reclutare,
        Presidiare,
        Intimidire,
        ChiedereIlPizzo,
        PunizioneEsemplare,
        ComprareIlSilenzio,
        FareUnFavore,

        /// <summary>Regole dei crediti, 1: manda via un uomo non assegnato (gratis, non passa al rivale).</summary>
        Congedare,

        /// <summary>Quartiere vivo: parco in un isolato tuo, con almeno 3 persone che ti seguono; poco denaro, molto tempo.</summary>
        ParcoConIVicini,

        /// <summary>Quartiere vivo: parco in un isolato tuo, pagato; molto denaro, poco tempo.</summary>
        ParcoAPagamento,

        // Parte 3: costruire. Il bersaglio e' l'isolato.
        AmbulatorioConIVicini,
        AmbulatorioAPagamento,
        ClinicaConIVicini,
        ClinicaAPagamento,
        ScuolaConIVicini,
        ScuolaAPagamento,
        PostoDiPolizia,

        /// <summary>Parte 3: Quanti e' il TipoEdificio. Chiudere e riaprire sono gratis e valgono dallo scatto.</summary>
        ChiudereEdificio,
        RiaprireEdificio,

        /// <summary>Parte 3: Quanti e' il TipoEdificio (anche il parco).</summary>
        Demolire,

        /// <summary>Parte 3: Quanti e' la Quota nuova; gratis, vale dallo scatto.</summary>
        CambiareQuota,

        /// <summary>Parte 3: altre settimane per rispondere alla richiesta dell'isolato (una volta sola).</summary>
        Promettere
    }

    /// <summary>Un'azione chiesta, fatta o rifiutata, nella settimana in cui e' stata chiesta.</summary>
    public sealed record AzioneFatta(int Settimana, Azione Azione, MotivoRifiuto Motivo)
    {
        public bool Fatta => Motivo == MotivoRifiuto.Nessuno;

        /// <summary>T32: per una Difesa fatta, come e' andata; null per le altre azioni.</summary>
        public EsitoDifesa Difesa { get; init; }
    }

    /// <summary>
    /// Una richiesta di azione. <see cref="Bersaglio"/> e' un abitante o un isolato secondo il tipo;
    /// per Presidiare <see cref="Da"/> e <see cref="Bersaglio"/> sono isolati o <see cref="NonAssegnati"/>.
    /// </summary>
    public sealed record Azione(IdFazione Chi, TipoAzione Tipo, int Bersaglio = Azione.Nessuno, int Da = Azione.Nessuno, int Quanti = 0)
    {
        public const int Nessuno = -1;

        /// <summary>Gli uomini che non stanno in nessun isolato.</summary>
        public const int NonAssegnati = -1;

        public static Azione Parlare(IdFazione chi, int abitante) => new Azione(chi, TipoAzione.Parlare, abitante);

        public static Azione Assemblea(IdFazione chi, int isolato) => new Azione(chi, TipoAzione.Assemblea, isolato);

        public static Azione Aiutare(IdFazione chi, int abitante) => new Azione(chi, TipoAzione.Aiutare, abitante);

        public static Azione ChiedereAUnMilitante(IdFazione chi, int militante) =>
            new Azione(chi, TipoAzione.ChiedereAUnMilitante, militante);

        public static Azione OrganizzareLaDifesa(IdFazione chi, int isolato) =>
            new Azione(chi, TipoAzione.OrganizzareLaDifesa, isolato);

        public static Azione Denunciare(IdFazione chi, int testimone) => new Azione(chi, TipoAzione.Denunciare, testimone);

        public static Azione Reclutare(IdFazione chi) => new Azione(chi, TipoAzione.Reclutare);

        public static Azione Congedare(IdFazione chi) => new Azione(chi, TipoAzione.Congedare);

        public static Azione Presidiare(IdFazione chi, int da, int a, int quanti) =>
            new Azione(chi, TipoAzione.Presidiare, a, da, quanti);

        public static Azione Intimidire(IdFazione chi, int abitante) => new Azione(chi, TipoAzione.Intimidire, abitante);

        public static Azione ChiedereIlPizzo(IdFazione chi, int isolato) => new Azione(chi, TipoAzione.ChiedereIlPizzo, isolato);

        public static Azione PunizioneEsemplare(IdFazione chi, int abitante) =>
            new Azione(chi, TipoAzione.PunizioneEsemplare, abitante);

        public static Azione ComprareIlSilenzio(IdFazione chi) => new Azione(chi, TipoAzione.ComprareIlSilenzio);

        public static Azione FareUnFavore(IdFazione chi, int abitante) => new Azione(chi, TipoAzione.FareUnFavore, abitante);

        /// <param name="lotto">Parte 3: il lotto (da 0); null, il primo libero. In Quanti: lotto + 1, 0 per il primo libero.</param>
        public static Azione ParcoConIVicini(IdFazione chi, int isolato, int? lotto = null) =>
            new Azione(chi, TipoAzione.ParcoConIVicini, isolato, Quanti: lotto + 1 ?? 0);

        public static Azione ParcoAPagamento(IdFazione chi, int isolato, int? lotto = null) =>
            new Azione(chi, TipoAzione.ParcoAPagamento, isolato, Quanti: lotto + 1 ?? 0);

        /// <param name="lotto">Il lotto (da 0); null, il primo libero. La clinica ingrandisce l'ambulatorio e non lo guarda.</param>
        public static Azione Costruisci(IdFazione chi, TipoAzione tipo, int isolato, int? lotto = null) =>
            new Azione(chi, tipo, isolato, Quanti: lotto + 1 ?? 0);

        public static Azione Chiudi(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.ChiudereEdificio, isolato, Quanti: (int)edificio);

        public static Azione Riapri(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.RiaprireEdificio, isolato, Quanti: (int)edificio);

        public static Azione Demolisci(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.Demolire, isolato, Quanti: (int)edificio);

        public static Azione CambiaQuota(IdFazione chi, int isolato, Quota quota) =>
            new Azione(chi, TipoAzione.CambiareQuota, isolato, Quanti: (int)quota);

        public static Azione Prometti(IdFazione chi, int isolato) => new Azione(chi, TipoAzione.Promettere, isolato);
    }
}
