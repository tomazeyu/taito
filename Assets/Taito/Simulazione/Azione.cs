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
        Promettere,

        // Fermento parte 1. Il bersaglio e' l'isolato, salvo dove e' detto; Da e' l'attivita'.
        /// <summary>1.0: un piccolo diventa intero (Quanti e' il TipoEdificio), con la casella accanto libera.</summary>
        Ampliare,
        /// <summary>1b: apre una bancarella (commercio, livello 1).</summary>
        ApriBancarella,
        /// <summary>1b: apre una bottega (artigianato, livello 1).</summary>
        ApriBottega,
        /// <summary>1b: al livello dopo; Quanti e' la casella + 1 (0: la prima adatta).</summary>
        IngrandireAttivita,
        /// <summary>1b: compra un negozio indipendente; il gestore resta e lavora per te.</summary>
        ComprareNegozio,
        /// <summary>1b: vende un'attivita' tua per meta' di quanto e' costato l'ultimo livello.</summary>
        VendereAttivita,
        /// <summary>1.0b: demolisce un'attivita' tua: costa e lascia macerie.</summary>
        DemolireAttivita,
        /// <summary>1c: il bersaglio e' l'abitante, Da l'attivita'.</summary>
        Assumere,
        /// <summary>1c: il bersaglio e' l'abitante, Da l'attivita' (officina o supermercato).</summary>
        PrendereCliente,
        /// <summary>1c: il bersaglio e' l'abitante; gratis.</summary>
        Licenziare,
        /// <summary>1e: Quanti 0 pagare, 1 chiudere e ascoltare, 2 mandare un uomo.</summary>
        RisolvereSciopero,
        /// <summary>1f: segna (o toglie) l'attivita' come copertura.</summary>
        Copertura,
        /// <summary>1g: Quanti e' il TipoPrestito; nessun bersaglio.</summary>
        ChiedereUnPrestito,

        // Fermento parte 2. Il bersaglio e' l'isolato, salvo dove e' detto.
        CentroSocialeConIVicini,
        CentroSocialeAPagamento,
        CampoSportivoConIVicini,
        CampoSportivoAPagamento,
        MensaConIVicini,
        MensaAPagamento,
        /// <summary>2a: solo a pagamento, in un isolato tuo con 2 tuoi uomini.</summary>
        Covo,
        /// <summary>2b: ambiente in piu' per qualche settimana, meno paura, via le macerie.</summary>
        IlluminareERipulire,
        /// <summary>2c: con un tiro se la banda rivale ha uomini li'.</summary>
        FestaDiQuartiere,
        /// <summary>2d: sostegno poco, a tutto l'isolato, mai oltre 40.</summary>
        Volantini,
        /// <summary>2e: il bersaglio e' l'abitante; Quanti e' l'OrdineCollaboratore.</summary>
        NominareCollaboratore,
        /// <summary>2e: il bersaglio e' l'abitante (il collaboratore); Quanti e' l'ordine nuovo; gratis.</summary>
        OrdineCollaboratore,
        /// <summary>2e: il bersaglio e' l'abitante (il collaboratore); gratis.</summary>
        RevocareCollaboratore,
        /// <summary>2f: il bersaglio e' un abitante, Da l'altro.</summary>
        FarIncontrare,
        /// <summary>2g: con un tiro; il bersaglio e' l'isolato dove la banda rivale ha uomini.</summary>
        PortareViaUnUomo,

        // Fermento parte 4
        /// <summary>4: il posto di polizia; nessun bersaglio (ce n'e' uno solo).</summary>
        CorrompereLaPolizia,
        /// <summary>4: il bersaglio e' l'isolato; Quanti il tipo di edificio, oppure Da l'attivita' (Da &gt;= 0).</summary>
        Riparare,

        // Un rivale vivo, parte 2
        /// <summary>2.1: come Riparare: il bersaglio e' l'isolato; Quanti il tipo di edificio, oppure Da l'attivita' (Da &gt;= 0).</summary>
        Sabotare,
        /// <summary>2.2: tre uomini per qualche settimana; nessun bersaglio.</summary>
        Rinforzi,

        // Un rivale vivo, parte 3
        /// <summary>3: il bersaglio e' la persona che diventa il tuo informatore.</summary>
        Ascoltare,

        // Un rivale vivo, parte 4
        /// <summary>4: una proposta al rivale (<see cref="Azione.Tratta"/>): Quanti dice che cosa e con quanti crediti.</summary>
        Trattare,

        /// <summary>4c: rompi la tregua; nessun bersaglio.</summary>
        RompereLaTregua,

        // Un rivale vivo, parte 6: l'opera del quartiere. Bersaglio l'isolato, Quanti come per gli edifici (casella + 1).
        OperaPiazza,
        OperaPoliambulatorio,
        OperaMercatoCoperto,

        // Quartieri diversi, parte 1 (T61)
        /// <summary>T61: affidare un isolato a un militante: Bersaglio il militante, Da l'isolato.</summary>
        Affidare,

        /// <summary>T61: revocare l'incarico: Bersaglio il militante. Gratis.</summary>
        RevocareIncarico,

        // Quartieri diversi, parte 4 (T64)
        /// <summary>T64: denunciare il poliziotto comprato dalla banda: Bersaglio l'isolato del posto di polizia. Ci vuole un testimone.</summary>
        DenunciareIlPoliziotto,

        /// <summary>T72: smettere di chiedere il pizzo: Bersaglio l'isolato. Gratis.</summary>
        TogliereIlPizzo
    }

    /// <summary>Un'azione chiesta, fatta o rifiutata, nella settimana in cui e' stata chiesta.</summary>
    public sealed record AzioneFatta(int Settimana, Azione Azione, MotivoRifiuto Motivo)
    {
        public bool Fatta => Motivo == MotivoRifiuto.Nessuno;

        /// <summary>T32: per una Difesa fatta, come e' andata; null per le altre azioni.</summary>
        public EsitoDifesa Difesa { get; init; }

        /// <summary>Rivale vivo 7: per una mossa del rivale, perche' l'ha fatta (per la cronaca e il registro); null per le tue.</summary>
        public PercheMossa? Perche { get; init; }
    }

    /// <summary>Rivale vivo 7: il motivo di una mossa del rivale, dal passo del suo turno in cui l'ha fatta.</summary>
    public enum PercheMossa
    {
        Piano,
        Difesa,
        Risposta,
        Reazione,
        Conti,
        Crescita,
        Crediti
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

        /// <summary>Fermento 1.0: in Da, costruire la versione piccola.</summary>
        public const int Piccolo = 1;

        /// <summary>Fermento 1.0: la versione piccola (parco e edifici: Da vale <see cref="Piccolo"/>).</summary>
        public bool EPiccolo => Da == Piccolo && (Tipo == TipoAzione.ParcoConIVicini || Tipo == TipoAzione.ParcoAPagamento
                                                  || Partita.Costruisce(Tipo));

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
        public static Azione ParcoConIVicini(IdFazione chi, int isolato, int? lotto = null, bool piccolo = false) =>
            new Azione(chi, TipoAzione.ParcoConIVicini, isolato, piccolo ? Piccolo : Nessuno, lotto + 1 ?? 0);

        public static Azione ParcoAPagamento(IdFazione chi, int isolato, int? lotto = null, bool piccolo = false) =>
            new Azione(chi, TipoAzione.ParcoAPagamento, isolato, piccolo ? Piccolo : Nessuno, lotto + 1 ?? 0);

        /// <param name="lotto">Il lotto (da 0); null, il primo libero. La clinica ingrandisce l'ambulatorio e non lo guarda.</param>
        public static Azione Costruisci(IdFazione chi, TipoAzione tipo, int isolato, int? lotto = null, bool piccolo = false) =>
            new Azione(chi, tipo, isolato, piccolo ? Piccolo : Nessuno, lotto + 1 ?? 0);

        public static Azione Chiudi(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.ChiudereEdificio, isolato, Quanti: (int)edificio);

        public static Azione Riapri(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.RiaprireEdificio, isolato, Quanti: (int)edificio);

        public static Azione Demolisci(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.Demolire, isolato, Quanti: (int)edificio);

        public static Azione CambiaQuota(IdFazione chi, int isolato, Quota quota) =>
            new Azione(chi, TipoAzione.CambiareQuota, isolato, Quanti: (int)quota);

        public static Azione Prometti(IdFazione chi, int isolato) => new Azione(chi, TipoAzione.Promettere, isolato);

        // Fermento parte 1
        public static Azione Amplia(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.Ampliare, isolato, Quanti: (int)edificio);

        public static Azione ApriBancarella(IdFazione chi, int isolato) => new Azione(chi, TipoAzione.ApriBancarella, isolato);
        // Fermento parte 4
        public static Azione Corrompere(IdFazione chi) => new Azione(chi, TipoAzione.CorrompereLaPolizia);
        public static Azione RiparaEdificio(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.Riparare, isolato, Quanti: (int)edificio);
        public static Azione RiparaAttivita(IdFazione chi, int isolato, int attivita) =>
            new Azione(chi, TipoAzione.Riparare, isolato, attivita);

        // Un rivale vivo, parte 2
        public static Azione SabotaEdificio(IdFazione chi, int isolato, TipoEdificio edificio) =>
            new Azione(chi, TipoAzione.Sabotare, isolato, Quanti: (int)edificio);
        public static Azione SabotaAttivita(IdFazione chi, int isolato, int attivita) =>
            new Azione(chi, TipoAzione.Sabotare, isolato, attivita);
        public static Azione Rinforzi(IdFazione chi) => new Azione(chi, TipoAzione.Rinforzi);
        public static Azione Ascolta(IdFazione chi, int abitante) => new Azione(chi, TipoAzione.Ascoltare, abitante);

        /// <summary>
        /// Rivale vivo 4: una proposta. Tregua senza isolati; scambio con il tuo isolato (Bersaglio) e il suo (Da); lasciare
        /// con l'isolato (Bersaglio). Crediti: 0, 50, 100 o 200, positivi se li dai tu, negativi se li chiedi a lui (lasciare: 0,
        /// il prezzo e' fisso). In Quanti: il tipo piu' 10 per ogni 50 crediti.
        /// </summary>
        public static Azione Tratta(IdFazione chi, TipoProposta tipo, int crediti = 0, int isolato = Nessuno, int suo = Nessuno) =>
            new Azione(chi, TipoAzione.Trattare, isolato, suo, (int)tipo + 10 * (crediti / 50));

        public static Azione RompiLaTregua(IdFazione chi) => new Azione(chi, TipoAzione.RompereLaTregua);

        /// <summary>Rivale vivo 4: che cosa propone un'azione Trattare.</summary>
        public TipoProposta Proposta => Tipo == TipoAzione.Trattare ? (TipoProposta)(((Quanti % 10) + 10) % 10) : TipoProposta.Nessuna;

        /// <summary>Rivale vivo 4: i crediti che chi propone da' (negativi: li chiede).</summary>
        public int CreditiOfferti => Tipo == TipoAzione.Trattare ? (Quanti - (int)Proposta) / 10 * 50 : 0;

        public static Azione ApriBottega(IdFazione chi, int isolato) => new Azione(chi, TipoAzione.ApriBottega, isolato);

        public static Azione Ingrandisci(IdFazione chi, int isolato, int attivita, int? casella = null) =>
            new Azione(chi, TipoAzione.IngrandireAttivita, isolato, attivita, casella + 1 ?? 0);

        public static Azione ComprareNegozio(IdFazione chi, int isolato, int attivita) =>
            new Azione(chi, TipoAzione.ComprareNegozio, isolato, attivita);

        public static Azione Vendi(IdFazione chi, int isolato, int attivita) => new Azione(chi, TipoAzione.VendereAttivita, isolato, attivita);

        public static Azione DemolisciAttivita(IdFazione chi, int isolato, int attivita) =>
            new Azione(chi, TipoAzione.DemolireAttivita, isolato, attivita);

        public static Azione Assumi(IdFazione chi, int abitante, int attivita) => new Azione(chi, TipoAzione.Assumere, abitante, attivita);

        public static Azione Cliente(IdFazione chi, int abitante, int attivita) =>
            new Azione(chi, TipoAzione.PrendereCliente, abitante, attivita);

        public static Azione Licenzia(IdFazione chi, int abitante) => new Azione(chi, TipoAzione.Licenziare, abitante);

        public static Azione Sciopero(IdFazione chi, int isolato, int attivita, int scelta) =>
            new Azione(chi, TipoAzione.RisolvereSciopero, isolato, attivita, scelta);

        public static Azione Copertura(IdFazione chi, int isolato, int attivita) => new Azione(chi, TipoAzione.Copertura, isolato, attivita);

        public static Azione Prestito(IdFazione chi, TipoPrestito tipo) => new Azione(chi, TipoAzione.ChiedereUnPrestito, Quanti: (int)tipo);
    }
}
