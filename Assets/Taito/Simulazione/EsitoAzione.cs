using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Perche' un'azione o una scelta e' stata rifiutata.</summary>
    public enum MotivoRifiuto
    {
        /// <summary>Non rifiutata.</summary>
        Nessuno,

        PartitaFinita,
        EventoInAttesa,
        FuoriScena,
        BersaglioNonValido,
        TempoInsufficiente,
        DenaroInsufficiente,

        /// <summary>A1: una volta a settimana con la stessa persona.</summary>
        GiaParlatoQuestaSettimana,

        /// <summary>A2: non verrebbe nessuno (V28).</summary>
        NessunPartecipante,

        /// <summary>A4: serve un abitante che segue con sostegno almeno 85.</summary>
        NonEUnMilitante,

        /// <summary>A4: tutti i suoi conoscenti seguono gia' (V29).</summary>
        NessunoACuiParlare,

        /// <summary>A6: il testimone deve seguirti e avere paura dell'altra fazione sotto 50.</summary>
        TestimoneNonValido,

        /// <summary>A6: una denuncia ogni 4 settimane (V61).</summary>
        GiaDenunciatoDiRecente,

        UominiInsufficienti,
        NessunUomoNellIsolato,

        /// <summary>A5 dell'altra fazione: non si intimidisce ne' si punisce (V30).</summary>
        IsolatoDifeso,

        /// <summary>V14.</summary>
        IsolatoChiusoDopoRivolta,

        /// <summary>V36: dopo uno scontro perso, non si torna nella stessa settimana.</summary>
        RitiratoDopoUnoScontro,

        /// <summary>V44: uomini fatti sparire per una retata.</summary>
        PresidiSospesi,

        /// <summary>B4: l'isolato deve essere tuo.</summary>
        IsolatoNonTuo,

        PizzoGiaAttivo,

        /// <summary>V60: l'assemblea del rivale in un tuo isolato slitta se questa settimana c'e' gia' stato un evento.</summary>
        EventoGiaQuestaSettimana,

        NessunEvento,
        SceltaNonDisponibile,

        /// <summary>Quartiere vivo: un parco per isolato, anche se e' ancora un cantiere.</summary>
        ParcoGiaPresente,

        /// <summary>Quartiere vivo: il parco con i vicini vuole almeno 3 persone dell'isolato che ti seguono.</summary>
        SeguaciInsufficienti,

        // Parte 3.
        LottiPieni,
        EdificioGiaPresente,
        PoliziaGiaPresente,
        AmbulatorioMancante,
        AmbulatorioTroppoGiovane,
        NessunEdificio,
        EdificioInCantiere,
        EdificioGiaChiuso,
        EdificioGiaAperto,
        QuotaGiaScelta,
        QuotaFerma,
        NessunaRichiesta,
        GiaPromesso,
        LottoOccupato,

        /// <summary>Fermento 0.1: dopo aver abbassato la quota su richiesta, la quota alta resta bloccata.</summary>
        QuotaAltaBloccata,

        // Fermento parte 1
        /// <summary>1.0: la meta' scelta per un intero non e' libera.</summary>
        MetaOccupata,
        /// <summary>1.0: questo edificio non ha la versione piccola (clinica, polizia).</summary>
        SenzaVersionePiccola,
        /// <summary>1.0: ampliare: non c'e' un piccolo da ampliare, o e' gia' in cantiere.</summary>
        NienteDaAmpliare,
        /// <summary>1.0: ampliare: la casella accanto non e' libera.</summary>
        CasellaAccantoOccupata,
        /// <summary>1.0: la clinica nasce solo da un ambulatorio intero.</summary>
        AmbulatorioPiccolo,
        /// <summary>1b: attivita' solo in isolati non del rivale.</summary>
        IsolatoDelRivale,
        /// <summary>1b: gia' due attivita' tue nell'isolato.</summary>
        TroppeAttivita,
        /// <summary>1b: una bancarella (o bottega) c'e' gia' qui.</summary>
        AttivitaGiaPresente,
        /// <summary>1b: l'attivita' non c'e', non e' tua o non si puo' fare con lei.</summary>
        AttivitaNonValida,
        /// <summary>1b: per crescere deve essere aperta da piu' settimane.</summary>
        AttivitaTroppoGiovane,
        /// <summary>1b: e' gia' al livello piu' alto o in cantiere.</summary>
        AttivitaAlMassimo,
        /// <summary>1b: con il rivale che tiene l'isolato non cresce.</summary>
        AttivitaBloccata,
        /// <summary>1c: nessun posto libero (o troppi clienti).</summary>
        NessunPosto,
        /// <summary>1c: lavora gia' (o e' gia' cliente) da qualche parte.</summary>
        LavoraGia,
        /// <summary>1c: non lavora per te.</summary>
        NonLavoraPerTe,
        /// <summary>1c: l'abitante non vive in quell'isolato.</summary>
        AltroIsolato,
        /// <summary>1e: nessuno sciopero li'.</summary>
        NessunoSciopero,
        /// <summary>1f: serve il pizzo da qualche parte per la copertura.</summary>
        SenzaPizzo,
        /// <summary>1g: c'e' gia' un prestito, siamo alla fine o la banca non presta piu'.</summary>
        PrestitoNonPossibile,
        /// <summary>1g: la banca vuole almeno un isolato tuo.</summary>
        NessunIsolatoTuo,

        // Fermento parte 2.
        /// <summary>2a: la mensa solo dove la ricchezza e' bassa.</summary>
        IsolatoTroppoRicco,
        /// <summary>2a: il covo vuole 2 tuoi uomini li'.</summary>
        UominiPerIlCovo,
        /// <summary>2a: covo e posto di polizia non stanno nello stesso isolato.</summary>
        CovoEPolizia,
        /// <summary>2b: l'isolato e' gia' illuminato.</summary>
        GiaIlluminato,
        /// <summary>2c-2d, 2g: c'e' stata da poco (festa, volantini, un uomo portato via).</summary>
        TroppoPresto,
        /// <summary>2c: servono almeno 3 persone che stanno con te li'.</summary>
        PocheConTe,
        /// <summary>2e: deve essere un tuo militante o lavorare per te.</summary>
        NonPuoCollaborare,
        /// <summary>2e: hai gia' tutti i collaboratori che puoi avere.</summary>
        TroppiCollaboratori,
        /// <summary>2e: l'isolato ha gia' un collaboratore, o lui lo e' gia'.</summary>
        GiaCollaboratore,
        /// <summary>2e: non e' un tuo collaboratore.</summary>
        NonECollaboratore,
        /// <summary>2e: fa gia' quello.</summary>
        OrdineGiaDato,
        /// <summary>2f: una volta a settimana.</summary>
        GiaFattoIncontrare,
        /// <summary>2f: tutte e due devono conoscerti.</summary>
        NonTiConoscono,
        /// <summary>2f: almeno una deve stare con te.</summary>
        NessunaStaConTe,
        /// <summary>2f: stesso isolato o confinanti.</summary>
        TroppoLontani,
        /// <summary>2f: si conoscono gia'.</summary>
        SiConosconoGia,
        /// <summary>2f: una delle due ha gia' 8 conoscenti.</summary>
        TroppiConoscenti,
        /// <summary>2g: la banda rivale non ha uomini li'.</summary>
        NessunUomoDelRivale,
        /// <summary>2g: nessuno ti segue li'.</summary>
        NessunoTiSegue,
        /// <summary>2g: solo contro la banda.</summary>
        SoloControLaBanda,

        // Fermento parte 4.
        /// <summary>4: non c'e' un posto di polizia aperto.</summary>
        NessunaPolizia,
        /// <summary>4: il posto e' gia' corrotto.</summary>
        PoliziaGiaCorrotta,
        /// <summary>4: niente di bruciato da riparare.</summary>
        NienteDaRiparare,
        /// <summary>4: per prendere un uomo bisogna averne gia' avuti.</summary>
        MaiAvutoUomini,
        /// <summary>4: deve gia' seguirti.</summary>
        NonTiSegue,
        /// <summary>4: la scelta non si puo' fare in questo momento della storia.</summary>
        SceltaNonPossibile,

        /// <summary>Fermento 5a: hai gia' tutti gli uomini che i tuoi isolati reggono.</summary>
        TroppiUomini,

        /// <summary>T50: il posto di polizia e' stato ripulito da poco e per qualche settimana nessuno lo corrompe.</summary>
        PoliziaProtetta,

        /// <summary>T64: il posto di polizia non e' comprato dalla banda (Denunciare il poliziotto).</summary>
        PoliziaNonComprata,

        /// <summary>T64: nessuna tua militante nell'isolato (la cassa comune).</summary>
        NessunaMilitanteQui,

        /// <summary>Rivale vivo 2.1: nell'isolato non c'e' niente dell'altro da sabotare (o e' gia' fuori uso).</summary>
        NienteDaSabotare,

        /// <summary>Rivale vivo 2.3: chi lavora per l'altro e gli e' affezionato (sostegno almeno 60) non cambia padrone.</summary>
        FedeleAlPadrone,

        /// <summary>Rivale vivo 3: e' gia' il tuo informatore.</summary>
        GiaInformatore,

        /// <summary>Rivale vivo 3: e' stato scoperto da poco: per qualche settimana non si riusa.</summary>
        InformatoreBruciato,

        /// <summary>Rivale vivo 3: deve seguirti o lavorare per te.</summary>
        NeTiSegueNeLavora,

        /// <summary>Rivale vivo 3: abita lontano dal rivale (non in un suo isolato, non accanto, non dove ha uomini).</summary>
        LontanoDalRivale,

        /// <summary>Rivale vivo 3: hai gia' tutti gli informatori che puoi avere.</summary>
        TroppiInformatori,

        /// <summary>Rivale vivo 4: siete in tregua, e l'azione tocca un isolato tenuto dall'altro.</summary>
        InTregua,

        /// <summary>Rivale vivo 4: il rivale ha promesso di non tornare in questo isolato.</summary>
        PromessoDiNonTornare,

        /// <summary>Rivale vivo 4: non c'e' nessuna tregua da rompere.</summary>
        NonInTregua,

        /// <summary>Rivale vivo 4: siete gia' in tregua.</summary>
        GiaInTregua,

        /// <summary>Rivale vivo 4d: uno dei due tiene almeno 4 isolati.</summary>
        TroppiIsolatiPerTrattare,

        /// <summary>Rivale vivo 4d: le ultime 8 settimane.</summary>
        FinePartitaVicina,

        /// <summary>Rivale vivo 4c: hai rotto una tregua da poco: per 12 settimane non ne accetta.</summary>
        NonSiFida,

        /// <summary>Rivale vivo 4a.2: serve un tuo isolato e uno suo.</summary>
        ScambioNonValido,

        /// <summary>Rivale vivo 4a.2: l'isolato di casa non si scambia.</summary>
        IsolatoDiCasa,

        /// <summary>Rivale vivo 4a.2: ognuno dei due deve confinare con un isolato di chi lo riceve.</summary>
        ScambioLontano,

        /// <summary>Rivale vivo 4a.3: ha gia' promesso di non tornarci.</summary>
        GiaLasciato,

        /// <summary>Rivale vivo 4a.3: li' non ha uomini e la sua voce non lo nomina.</summary>
        NienteDaLasciare,

        /// <summary>Rivale vivo 6: l'opera del quartiere l'hai gia' fatta (una per partita).</summary>
        OperaGiaFatta,

        /// <summary>Rivale vivo 6: l'opera si fa dalla meta' della partita.</summary>
        OperaTroppoPresto,

        /// <summary>Rivale vivo 6: per l'opera servono almeno 3 isolati tenuti.</summary>
        IsolatiPerLOpera,

        /// <summary>T61: questo militante ha gia' un incarico.</summary>
        GiaIncaricato,

        /// <summary>T61: hai gia' tutti gli incarichi che puoi dare (1, 2 con 2 isolati, 3 con 4).</summary>
        TroppiIncarichi,

        /// <summary>T61: si affida solo l'isolato del militante o uno confinante.</summary>
        IsolatoLontano,

        /// <summary>T61: questo militante non ha un tuo incarico da revocare.</summary>
        NessunIncarico,

        /// <summary>T69: chiedi al rivale crediti che non ha.</summary>
        NonHaICrediti,

        /// <summary>T72: qui non chiedi il pizzo: niente da togliere.</summary>
        NessunPizzo
    }

    /// <summary>
    /// Come e' andata una Difesa (A5, V31), T32: solo informazione, le regole sono quelle di prima. Respinta se il rivale
    /// e' in scena e ha nell'isolato piu' uomini dei militanti di chi la organizza (contati prima del calo della paura).
    /// <see cref="DifesoFinoA"/> e' la difesa dell'isolato dopo l'azione: la nuova se riuscita, quella di prima
    /// (o una settimana gia' passata) se respinta.
    /// </summary>
    public sealed record EsitoDifesa(int Isolato, IdFazione Fazione, bool Respinta, int UominiDelRivale, int Militanti, int DifesoFinoA);

    /// <summary>Come e' andato uno scontro tra uomini (§3.4).</summary>
    public sealed record EsitoScontro(int Isolato, IdFazione Vincitore, IdFazione Perdente, int UominiVincitore, int UominiPerdente);

    /// <summary>
    /// Risultato di un'azione o di una scelta: i dati per la reazione immediata.
    /// Le frasi le costruisce la grafica.
    /// </summary>
    public sealed class EsitoAzione
    {
        private readonly List<Variazione> _variazioni = new List<Variazione>();
        private readonly List<int> _coinvolti = new List<int>();

        internal EsitoAzione(MotivoRifiuto motivo = MotivoRifiuto.Nessuno)
        {
            Motivo = motivo;
        }

        public MotivoRifiuto Motivo { get; }

        public bool Fatta => Motivo == MotivoRifiuto.Nessuno;

        /// <summary>Variazioni di sostegno, paura e rancore prodotte, nell'ordine.</summary>
        public IReadOnlyList<Variazione> Variazioni => _variazioni;

        /// <summary>Partecipanti all'assemblea (A2) o vicini del militante (A4).</summary>
        public IReadOnlyList<int> Coinvolti => _coinvolti;

        /// <summary>Lo scontro tra uomini, se c'e' stato.</summary>
        public EsitoScontro Scontro { get; internal set; }

        /// <summary>A5 (anche la scelta "Organizzare i vicini"): riuscita o respinta, con i numeri.</summary>
        public EsitoDifesa Difesa { get; internal set; }

        /// <summary>A6: l'altra fazione ha scoperto il testimone. Evento dell'assemblea: sei stato scoperto a screditarlo.</summary>
        public bool Scoperta { get; internal set; }

        /// <summary>Fermento 2c, 2g: il tiro dell'azione (festa rovinata, uomo portato via), con la sua probabilita'.</summary>
        public Tiro Tiro { get; internal set; }

        internal List<Variazione> ListaVariazioni => _variazioni;

        internal List<int> ListaCoinvolti => _coinvolti;
    }

    /// <summary>Un'assemblea fatta: la banda rivale intimidisce chi c'era (§3.2, A2; V53).</summary>
    public sealed record Assemblea(IdFazione Fazione, int Isolato, int Settimana, IReadOnlyList<int> Partecipanti);
}
