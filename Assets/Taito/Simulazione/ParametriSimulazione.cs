namespace Taito.Simulazione
{
    /// <summary>
    /// Tutti i numeri del nucleo in un posto solo, da provare giocando.
    /// Le sigle V rimandano a docs/REGOLE_PRIMO_PEZZO.md §10, le altre ai paragrafi indicati.
    /// </summary>
    public sealed class ParametriSimulazione
    {
        // --- Generazione ---

        /// <summary>§1.1: abitanti per isolato, estremi compresi.</summary>
        public int AbitantiMinimi { get; init; } = 10;
        public int AbitantiMassimi { get; init; } = 14;

        /// <summary>V1: limiti dei tratti.</summary>
        public int TrattoMinimo { get; init; } = 5;
        public int TrattoMassimo { get; init; } = 95;

        /// <summary>V2 e §1.2: coesione e ricchezza iniziali, estremi compresi.</summary>
        public int CoesioneMinima { get; init; } = 20;
        public int CoesioneMassima { get; init; } = 80;
        public int RicchezzaMinima { get; init; } = 20;
        public int RicchezzaMassima { get; init; } = 80;

        /// <summary>V3: conoscenti dentro l'isolato.</summary>
        public int ConoscentiDiBase { get; init; } = 4;
        public int ConoscentiMassimi { get; init; } = 6;
        public double ProbabilitaScorciatoia { get; init; } = 0.5;

        /// <summary>V4: conoscente in un isolato confinante (al massimo uno a testa).</summary>
        public double ProbabilitaConoscenteFuori { get; init; } = 0.15;

        /// <summary>V6 e §4: seguaci alla partenza.</summary>
        public int SeguaciInizialiGiocatore { get; init; } = 3;
        public int SeguaciInizialiAttivistaRivale { get; init; } = 4;
        public double SostegnoSeguaciIniziali { get; init; } = 70;

        /// <summary>V7: sostegno iniziale degli altri abitanti dell'isolato di partenza (da 0 a questo).</summary>
        public int SostegnoInizialeMassimo { get; init; } = 20;

        /// <summary>V8 e §4.2: isolato del mercato.</summary>
        public int PercentualePiegatiMercato { get; init; } = 80;
        public double PauraPiegatiMercato { get; init; } = 65;
        public double PauraAltriMercato { get; init; } = 35;
        public int UominiInizialiBanda { get; init; } = 3;

        /// <summary>§3.1 e §4: denaro alla partenza.</summary>
        public int DenaroInizialeAttivista { get; init; } = 100;
        public int DenaroInizialeBanda { get; init; } = 60;

        // --- Posizioni e isolati (§1.4, §2) ---

        public double SogliaSegue { get; init; } = 60;
        public double SogliaSiPiega { get; init; } = 50;
        public int PercentualeConquista { get; init; } = 60;
        public int PercentualePerdita { get; init; } = 40;

        // --- Sostegno (§2.1, V10, §4.3) ---

        public int ConoscentiPerContagio { get; init; } = 2;
        public double ContagioPerConoscente { get; init; } = 3;
        public double ContagioMassimo { get; init; } = 8;
        public double CaloSostegno { get; init; } = 1;

        /// <summary>V10, V23: l'aumento si moltiplica per (1 - peso x testardaggine/100).</summary>
        public double PesoTestardaggine { get; init; } = 0.4;

        /// <summary>§4.3: quota dell'aumento verso un attivista che si perde verso l'altro.</summary>
        public double QuotaIdeeInConcorrenza { get; init; } = 0.5;

        /// <summary>
        /// Interruttore [inventata per il gioco] (T36): tra due attivisti si segue chi convince di piu'.
        /// 1) Per le azioni e le scelte degli eventi l'altro perde <see cref="QuotaIdeeInConcorrenza"/> della spinta (dopo la
        /// testardaggine, prima del limite a 100), non dell'aumento vero: le idee pesano anche su chi e' gia' a 100.
        /// Contagio, merito e voce del parco restano come V24. 2) Chi ha sostegno almeno <see cref="SogliaSegue"/> verso tutti
        /// e due segue quello con almeno <see cref="DistanzaPerSeguire"/> punti in piu'; sotto quella distanza resta diviso.
        /// La paura non cambia. 3) Il rivale attivista parla e aiuta anche i divisi, dopo gli indecisi.
        /// </summary>
        public bool SiSegueChiConvinceDiPiu { get; init; } = true;

        /// <summary>T36: i punti di sostegno in piu' che servono per seguire uno dei due attivisti.</summary>
        public double DistanzaPerSeguire { get; init; } = 15;

        // --- Paura, presidio, pizzo (§2.2, §3.3, V11) ---

        public double CaloPaura { get; init; } = 5;
        public double PauraPerUomo { get; init; } = 1.5;
        public double SospettoPresidio { get; init; } = 1;
        public int CreditiPizzo { get; init; } = 3;

        // --- Rancore (V19, V20) ---

        /// <summary>V20: parte della distanza dal livello di fondo percorsa ogni settimana.</summary>
        public double QuotaRancoreASettimana { get; init; } = 0.1;

        /// <summary>V20: fondo per chi si piega in un isolato presidiato.</summary>
        public double FondoRancorePresidio { get; init; } = 25;

        /// <summary>V19: fondo in piu' per chi paga il pizzo, con ricchezza 0.</summary>
        public double FondoRancorePizzo { get; init; } = 20;

        /// <summary>V19: quota del fondo da pizzo tolta da una ricchezza di 100.</summary>
        public double RiduzioneRancoreRicchezza { get; init; } = 0.5;

        // --- Rivolta (§5.2, V14) ---

        /// <summary>La rivolta scoppia quando la quota di abitanti oltre la soglia supera questa.</summary>
        public int PercentualeRivolta { get; init; } = 50;
        public int DurataRivolta { get; init; } = 4;

        // --- Risorse (§3.1) ---

        public int TempoSettimanale { get; init; } = 10;
        public int CreditiLavoro { get; init; } = 10;
        public int StipendioUomo { get; init; } = 5;

        /// <summary>
        /// Regole dei crediti, 1 [inventata per il gioco]: si puo' congedare un uomo non assegnato, gratis e subito;
        /// dallo scatto non si paga piu'. Falso: regola spenta.
        /// </summary>
        public bool CongedoPossibile { get; init; } = true;

        /// <summary>
        /// Regole dei crediti, 2 [inventata per il gioco]: a ogni scatto, insieme al lavoro e prima degli stipendi, crediti per
        /// ogni isolato tenuto dove chi segue la fazione e' piu' di chi si piega a lei (conta la situazione a inizio scatto,
        /// come il pizzo). 0: regola spenta. 5: un isolato che ti segue paga lo stipendio di un uomo (T31).
        /// </summary>
        public int CreditiContributo { get; init; } = 5;
        public double CaloSospetto { get; init; } = 2;
        public double SospettoArresto { get; init; } = 100;

        /// <summary>§3.1.1: numero di pallini della notorieta'.</summary>
        public int PalliniNotorieta { get; init; } = 4;

        // --- Attivista (§3.2, V23-V31) ---

        public int TempoAzione { get; init; } = 1;
        public double SostegnoParlare { get; init; } = 12;
        public double SogliaSchierato { get; init; } = 60;
        public double QuotaSuGliSchierati { get; init; } = 1.0 / 3;

        public int TempoAssemblea { get; init; } = 2;
        public double SogliaSostegnoAssemblea { get; init; } = 30;
        public int SocievolezzaAlta { get; init; } = 65;
        public double SostegnoAssemblea { get; init; } = 4;
        public int PartecipantiPerPunto { get; init; } = 3;
        public double SostegnoAssembleaMassimo { get; init; } = 10;
        public double CoesioneAssemblea { get; init; } = 3;

        public int CostoAiuto { get; init; } = 20;
        public double SostegnoAiuto { get; init; } = 15;
        public double SostegnoAiutoConoscenti { get; init; } = 3;

        public double SogliaMilitante { get; init; } = 85;
        public int VicinDelMilitante { get; init; } = 3;
        public double SostegnoMilitante { get; init; } = 6;
        public double PauraRiferito { get; init; } = 10;

        public int TempoDifesa { get; init; } = 4;
        public double CaloPauraDifesa { get; init; } = 15;
        public double CoesioneDifesa { get; init; } = 5;
        public int SettimaneDifesa { get; init; } = 2;
        public double PenalitaDifesaRespinta { get; init; } = 10;

        public double SospettoDenuncia { get; init; } = 20;

        /// <summary>V61 (sostituisce V33): una denuncia ogni tante settimane per fazione.</summary>
        public int SettimaneTraDenunce { get; init; } = 4;

        public double SogliaPauraTestimone { get; init; } = 50;
        public double ProbabilitaDenunciaScoperta { get; init; } = 0.5;

        // --- Banda (§3.3, §3.4, V35-V40) ---

        public int CostoUomo { get; init; } = 30;

        public double PauraIntimidazione { get; init; } = 25;
        public double PauraIntimidazioneConoscenti { get; init; } = 5;
        public double RancoreIntimidazione { get; init; } = 10;
        public double RancoreIntimidazioneConoscenti { get; init; } = 3;
        public double SospettoIntimidazione { get; init; } = 3;
        public double QuotaSostegnoPersa { get; init; } = 0.2;

        public int TempoPunizione { get; init; } = 2;
        public int UominiPunizione { get; init; } = 2;
        public double PauraPunizione { get; init; } = 40;
        public double PauraPunizioneIsolato { get; init; } = 15;
        public double RancorePunizione { get; init; } = 20;
        public double SospettoPunizione { get; init; } = 25;
        public double SogliaContraccolpo { get; init; } = 60;
        public double SostegnoContraccolpo { get; init; } = 10;

        public int CostoSilenzio { get; init; } = 40;
        public double CaloSospettoSilenzio { get; init; } = 15;

        public int CostoFavore { get; init; } = 20;
        public double CaloRancoreFavore { get; init; } = 15;
        public double SostegnoFavore { get; init; } = 5;

        public double ProbabilitaSfavorito { get; init; } = 0.25;
        public double ProbabilitaParita { get; init; } = 0.5;
        /// <summary>V62, §3.4: sospetto a tutte e due le fazioni per uno scontro (era 15 fino al passo 3).</summary>
        public double SospettoScontro { get; init; } = 5;
        public double PauraScontro { get; init; } = 10;

        // --- Eventi (§6, V42-V47) ---

        public int PrimoEventoMinimo { get; init; } = 6;
        public int PrimoEventoMassimo { get; init; } = 8;
        public int IntervalloEventiMinimo { get; init; } = 6;
        public int IntervalloEventiMassimo { get; init; } = 8;

        public double SogliaRetata { get; init; } = 60;
        public int SettimaneSenzaPresidi { get; init; } = 2;
        public int CostoSilenzioRetata { get; init; } = 80;
        public double ProbabilitaRischioRiuscito { get; init; } = 0.5;
        public double CaloSospettoRischio { get; init; } = 20;
        public double AumentoSospettoRischio { get; init; } = 10;

        public int CostoNegoziante { get; init; } = 40;
        public double SostegnoNegoziante { get; init; } = 20;
        public double SostegnoNegozianteConoscenti { get; init; } = 5;
        public double PauraLasciarCorrere { get; init; } = 10;

        public int FabbricheMassime { get; init; } = 2;
        public double CaloRicchezzaFabbrica { get; init; } = 20;
        public int CostoFamiglie { get; init; } = 60;
        public double SostegnoFamiglie { get; init; } = 8;
        public int CostoLavoro { get; init; } = 30;
        public int UominiLavoro { get; init; } = 2;
        public double CaloSostegnoFabbrica { get; init; } = 5;
        public int SettimaneFabbrica { get; init; } = 8;
        public double MoltiplicatorePauraFabbrica { get; init; } = 1.5;

        // --- Rivale (§4, V48-V60) ---

        /// <summary>V51: la banda si nasconde da questo sospetto, per tante settimane (questa compresa).</summary>
        public double SogliaNascondersi { get; init; } = 60;
        public int SettimaneNascosta { get; init; } = 4;

        /// <summary>§4.2, priorita' 2: quota dell'isolato a tanti punti o meno dalla soglia di rivolta.</summary>
        public int PercentualeVicinoAllaRivolta { get; init; } = 35;
        public double MargineRivolta { get; init; } = 10;

        /// <summary>V52: settimane (questa compresa) in cui il rivale arrestato fa solo la priorita' 5.</summary>
        public int SettimaneArresto { get; init; } = 6;

        /// <summary>V53: partecipanti di un'assemblea intimiditi al massimo.</summary>
        public int PartecipantiDaIntimidire { get; init; } = 3;

        /// <summary>V50: limiti della priorita' 4 a settimana.</summary>
        public int IntimidazioniPerAllargarsi { get; init; } = 3;
        public int ParlatePerAllargarsi { get; init; } = 4;

        /// <summary>V55, V63: la banda recluta un uomo a settimana sopra questi crediti, secondo la difficolta'.</summary>
        public int CreditiPerReclutareFacile { get; init; } = 450;
        public int CreditiPerReclutare { get; init; } = 350;
        public int CreditiPerReclutareDifficile { get; init; } = 250;

        /// <summary>§4.3: denuncia da questo tuo sospetto; aiuta sopra questi crediti (V59).</summary>
        public double SogliaDenunciaRivale { get; init; } = 40;
        public int CreditiPerAiutare { get; init; } = 40;

        /// <summary>V58: partecipanti che servono all'attivista rivale per fare l'assemblea.</summary>
        public int PartecipantiMinimiRivale { get; init; } = 3;

        /// <summary>V60 e §6: l'assemblea del rivale in un tuo isolato.</summary>
        public int TempoRibattere { get; init; } = 2;
        public double QuotaRibattere { get; init; } = 0.5;
        public int TempoScreditare { get; init; } = 1;
        public double CaloSostegnoScreditare { get; init; } = 8;
        public double ProbabilitaScreditoScoperto { get; init; } = 0.3;
        public double CaloSostegnoScoperto { get; init; } = 5;

        // --- Fine partita (§5, V17) ---

        public int IsolatiPerVittoria { get; init; } = 5;
        public int SettimanePerVittoria { get; init; } = 4;
        public int IsolatiMinimiAllaFine { get; init; } = 3;
        public int PrimaSettimanaAbbandono { get; init; } = 8;
        public int SettimanePerAbbandono { get; init; } = 4;

        // --- Quartiere vivo, primo pezzo: qualita' della vita, giudizio della gente, parco ---
        // Numeri di prova: si decidono dopo le misure. Con i quattro interruttori spenti la partita e' quella di prima.

        /// <summary>
        /// Interruttore [inventata per il gioco]: ricchezza che torna al suo fondo, salute, qualita' della vita (media di
        /// ricchezza, ambiente e salute) e merito di chi tiene l'isolato, che muove sostegno e fondo del rancore.
        /// Con questo la fabbrica (V46) toglie ricchezza ma non il fondo: la ricchezza risale da sola.
        /// </summary>
        public bool QualitaEMerito { get; init; } = true;

        /// <summary>
        /// Interruttore [ispirata a: Pinotti 2015]: il fondo della ricchezza scende di <see cref="CaloRicchezzaPizzo"/> nelle
        /// settimane in cui almeno una persona dell'isolato paga il pizzo. Conta solo con <see cref="QualitaEMerito"/>.
        /// </summary>
        public bool PizzoImpoverisce { get; init; } = true;

        /// <summary>Interruttore [inventata per il gioco]: le due azioni del parco.</summary>
        public bool ParcoPossibile { get; init; } = true;

        /// <summary>Interruttore [inventata per il gioco]: anche il rivale fa parchi (con <see cref="ParcoPossibile"/>).</summary>
        public bool ParcoDelRivale { get; init; } = true;

        /// <summary>Ogni settimana la ricchezza si sposta di questa quota verso il suo fondo, come il rancore (V20).</summary>
        public double QuotaRicchezzaASettimana { get; init; } = 0.1;
        public double CaloRicchezzaPizzo { get; init; } = 10;

        /// <summary>Ambiente iniziale a caso tra questi due, con un generatore a parte ricavato dal seme.</summary>
        public int AmbienteMinimo { get; init; } = 30;
        public int AmbienteMassimo { get; init; } = 70;

        /// <summary>Ambiente in piu' con un parco pronto nell'isolato; con almeno un parco pronto in un isolato confinante.</summary>
        public double AmbienteParco { get; init; } = 25;
        public double AmbienteParcoVicino { get; init; } = 10;

        /// <summary>La salute va di questa quota a settimana verso SaluteBase + SalutePerAmbiente x ambiente + SalutePerRicchezza x ricchezza.</summary>
        public double SaluteBase { get; init; } = 15;
        public double SalutePerAmbiente { get; init; } = 0.4;
        public double SalutePerRicchezza { get; init; } = 0.3;
        public double QuotaSaluteASettimana { get; init; } = 0.1;

        /// <summary>
        /// [ispirata a: Fiorina 1981, si giudica chi governa dai risultati]. Merito = qualita' di oggi - qualita' alla presa.
        /// Ogni settimana, a tutti gli abitanti, sostegno verso chi tiene l'isolato + merito x questo, entro +-SostegnoMeritoMassimo.
        /// </summary>
        public double MeritoPerSostegno { get; init; } = 0.1;
        public double SostegnoMeritoMassimo { get; init; } = 2;

        /// <summary>Fondo del rancore verso chi tiene l'isolato: - merito x questo, entro +-RancoreMeritoMassimo, mai sotto 0.</summary>
        public double MeritoPerRancore { get; init; } = 0.5;
        public double RancoreMeritoMassimo { get; init; } = 10;

        /// <summary>Parco con i vicini: crediti, mezze giornate e persone dell'isolato che ti seguono.</summary>
        public int CostoParcoVicini { get; init; } = 20;
        public int TempoParcoVicini { get; init; } = 2;
        public int SeguaciParcoVicini { get; init; } = 3;

        /// <summary>Parco a pagamento: crediti e mezze giornate.</summary>
        public int CostoParcoPagato { get; init; } = 80;
        public int TempoParcoPagato { get; init; } = 1;

        /// <summary>Settimane dal cantiere al parco pronto.</summary>
        public int SettimaneParco { get; init; } = 3;

        /// <summary>L'attivista rivale fa il parco con i vicini solo con almeno questi crediti.</summary>
        public int CreditiParcoAttivistaRivale { get; init; } = 60;

        /// <summary>
        /// La voce gira (variante A, scelta dopo le misure) [inventata per il gioco]: a ogni scatto, negli isolati che la fazione non tiene e che
        /// confinano con un suo isolato con il parco pronto, sostegno a tutti + merito di quell'isolato x MeritoPerVoceDelParco,
        /// al massimo SostegnoVoceDelParcoMassimo; conta il parco vicino migliore, un merito negativo non conta.
        /// </summary>
        public bool VoceDelParco { get; init; } = true;
        public double MeritoPerVoceDelParco { get; init; } = 0.05;
        public double SostegnoVoceDelParcoMassimo { get; init; } = 1;

        // --- Parte 3: costruire, quota, richieste degli abitanti (valori di prova) ---
        // Un interruttore per ogni novita'. Con tutti spenti la partita e' quella della parte 2.

        /// <summary>Interruttore [ispirata a: Bailey e Goodman-Bacon 2015]: l'ambulatorio.</summary>
        public bool AmbulatorioPossibile { get; init; } = true;

        /// <summary>Interruttore [inventata per il gioco]: l'ambulatorio si ingrandisce in clinica.</summary>
        public bool ClinicaPossibile { get; init; } = true;

        /// <summary>Interruttore [ispirata a: Dee 2004]: la scuola.</summary>
        public bool ScuolaPossibile { get; init; } = true;

        /// <summary>Interruttore [ispirata a: SimCity]: il posto di polizia, uno solo nel quartiere.</summary>
        public bool PoliziaPossibile { get; init; } = true;

        /// <summary>Interruttore [ispirata a: SimCity]: la quota per la cassa comune al posto dei contributi fissi.</summary>
        public bool QuotaPossibile { get; init; } = true;

        /// <summary>Interruttore [inventata per il gioco]: le richieste degli abitanti.</summary>
        public bool RichiestePossibili { get; init; } = true;

        /// <summary>Lotti per isolato: il parco ne occupa uno, ogni edificio uno (la clinica quello dell'ambulatorio).</summary>
        public int LottiPerIsolato { get; init; } = 2;

        /// <summary>Con i vicini servono almeno queste persone dell'isolato che ti seguono (ambulatorio, clinica, scuola).</summary>
        public int SeguaciEdificioVicini { get; init; } = 3;

        public int CostoAmbulatorioVicini { get; init; } = 50;
        public int TempoAmbulatorioVicini { get; init; } = 6;
        public int CostoAmbulatorioPagato { get; init; } = 150;
        public int TempoAmbulatorioPagato { get; init; } = 1;
        public int SettimaneAmbulatorio { get; init; } = 4;

        /// <summary>Fondo della salute in piu' li' e negli isolati confinanti; non si sommano: conta l'aiuto piu' alto.</summary>
        public double SaluteAmbulatorio { get; init; } = 25;
        public double SaluteAmbulatorioVicino { get; init; } = 10;
        public int MantenimentoAmbulatorio { get; init; } = 5;

        public int CostoClinicaVicini { get; init; } = 40;
        public int TempoClinicaVicini { get; init; } = 6;
        public int CostoClinicaPagata { get; init; } = 120;
        public int TempoClinicaPagata { get; init; } = 1;
        public int SettimaneClinica { get; init; } = 4;

        /// <summary>La clinica si puo' fare quando l'ambulatorio e' stato aperto almeno queste settimane in tutto.</summary>
        public int SettimaneAmbulatorioPerClinica { get; init; } = 8;
        public double SaluteClinica { get; init; } = 35;
        public double SaluteClinicaVicino { get; init; } = 20;

        /// <summary>Il mantenimento della clinica, in tutto (al posto di quello dell'ambulatorio).</summary>
        public int MantenimentoClinica { get; init; } = 10;

        public int CostoScuolaVicini { get; init; } = 50;
        public int TempoScuolaVicini { get; init; } = 6;
        public int CostoScuolaPagata { get; init; } = 150;
        public int TempoScuolaPagata { get; init; } = 1;
        public int SettimaneScuola { get; init; } = 6;

        /// <summary>Con la scuola aperta la coesione sale di tanto a settimana, fino al massimo (se e' piu' alta non cambia).</summary>
        public double CoesioneScuola { get; init; } = 1;
        public double CoesioneScuolaMassima { get; init; } = 80;

        /// <summary>Con la scuola aperta all'assemblea viene anche chi ha almeno questa socievolezza (invece di SocievolezzaAlta).</summary>
        public int SocievolezzaAssembleaScuola { get; init; } = 50;
        public int MantenimentoScuola { get; init; } = 5;

        public int CostoPolizia { get; init; } = 100;
        public int TempoPolizia { get; init; } = 1;
        public int SettimanePolizia { get; init; } = 2;
        public int MantenimentoPolizia { get; init; } = 5;

        /// <summary>Con la polizia aperta la paura cala di tanto in piu' a settimana, per tutti e verso tutte e due le parti.</summary>
        public double CaloPauraPolizia { get; init; } = 2;

        /// <summary>Con la polizia aperta le azioni violente li' danno sospetto con tanti pallini di notorieta' in piu'.</summary>
        public int PalliniPolizia { get; init; } = 1;

        /// <summary>Demolire (anche il parco): mezze giornate, e sostegno in meno a tutti nell'isolato verso chi demolisce.</summary>
        public int TempoDemolire { get; init; } = 1;
        public double CaloSostegnoDemolire { get; init; } = 3;

        /// <summary>Quota alta: crediti a settimana (la normale vale CreditiContributo, la nessuna 0).</summary>
        public int CreditiQuotaAlta { get; init; } = 10;

        /// <summary>Quota nessuna: sostegno a tutti a settimana verso chi tiene l'isolato.</summary>
        public double SostegnoQuotaNessuna { get; init; } = 1;

        /// <summary>Quota alta (e richiesta ignorata): il sostegno non supera questo; con merito almeno MeritoPerLimiteAlto l'altro.</summary>
        public double LimiteSostegno { get; init; } = 80;
        public double LimiteSostegnoConMerito { get; init; } = 90;
        public double MeritoPerLimiteAlto { get; init; } = 10;

        /// <summary>Chi sta sopra il limite scende di tanto a settimana, fino al limite.</summary>
        public double CaloSopraIlLimite { get; init; } = 3;
        public double FondoRancoreQuotaAlta { get; init; } = 5;

        /// <summary>Dopo un cambio la quota resta ferma tante settimane.</summary>
        public int SettimaneQuotaFerma { get; init; } = 4;

        // --- Passo "Quartiere in fermento", parte 0 ---

        /// <summary>
        /// Interruttore [inventata per il gioco] (fermento 0.1, V102): abbassare la quota quando gli abitanti lo chiedono
        /// chiude la richiesta senza sostegno (si evita solo la penalita'); poi li' la quota alta resta bloccata.
        /// </summary>
        public bool QuotaSuRichiestaSenzaPremio { get; init; } = true;

        /// <summary>Dopo aver abbassato la quota su richiesta, la quota alta non si rimette per tante settimane.</summary>
        public int SettimaneQuotaAltaBloccata { get; init; } = 8;

        /// <summary>Il limite del sostegno con la sola quota alta (quello delle richieste ignorate resta LimiteSostegno).</summary>
        public double LimiteSostegnoQuotaAlta { get; init; } = 80;
        public double LimiteSostegnoQuotaAltaConMerito { get; init; } = 90;

        /// <summary>Richieste: isolato tenuto da almeno tante settimane; tante settimane tra la chiusura di una e la successiva.</summary>
        public int SettimaneTenutoPerRichiesta { get; init; } = 4;
        public int SettimaneTraRichieste { get; init; } = 4;

        /// <summary>Si chiede ambulatorio, clinica, parco o scuola con salute, ambiente o coesione sotto questa soglia.</summary>
        public double SogliaRichiesta { get; init; } = 45;

        /// <summary>Si chiede il posto di polizia con la paura media verso l'altra parte almeno questa.</summary>
        public double PauraRichiestaPolizia { get; init; } = 30;

        /// <summary>Si chiede una quota piu' bassa se e' alta da tante settimane (e non manca niente).</summary>
        public int SettimaneQuotaAltaPerRichiesta { get; init; } = 8;

        public int SettimaneRisposta { get; init; } = 8;
        public int SettimanePromessa { get; init; } = 4;
        public double SostegnoRichiestaEsaudita { get; init; } = 8;
        public double SostegnoRichiestaEsauditaVicini { get; init; } = 4;
        public double CaloRichiestaIgnorata { get; init; } = 8;
        public double CoesioneRichiestaIgnorata { get; init; } = 5;
        public int SettimaneLimiteIgnorata { get; init; } = 8;
        public double CaloPromessaMancata { get; init; } = 16;
        public double CoesionePromessaMancata { get; init; } = 10;
        public int SettimaneLimitePromessaMancata { get; init; } = 16;

        /// <summary>L'attivista rivale costruisce solo se dopo aver pagato gli restano almeno questi crediti.</summary>
        public int CreditiRestantiEdificioRivale { get; init; } = 40;

        /// <summary>L'attivista rivale fa il posto di polizia dove la tua paura media e' almeno questa.</summary>
        public double PauraPoliziaRivale { get; init; } = 30;

        // --- Passo "Quartiere in fermento", parte 1: caselle, demolizioni, negozi e attivita' ---

        /// <summary>
        /// Interruttore [ispirata a: SimCity, le zone di taglia diversa] (1.0): il fondo dell'isolato ha 4 caselle in fila;
        /// un edificio intero ne prende 2 (una meta'), uno piccolo 1, a meta' prezzo e meta' effetto. Spento: 2 lotti.
        /// </summary>
        public bool CaselleEPiccoli { get; init; } = true;
        public int CasellePerIsolato { get; init; } = 4;

        /// <summary>Il piccolo: costi, tempo, settimane e mantenimento per questo (arrotondati per eccesso), effetti per questo.</summary>
        public double QuotaPiccolo { get; init; } = 0.5;

        /// <summary>Scuola piccola: all'assemblea viene chi ha almeno questa socievolezza (invece di SocievolezzaAssembleaScuola).</summary>
        public int SocievolezzaAssembleaScuolaPiccola { get; init; } = 57;

        /// <summary>Richiesta esaudita con un edificio piccolo: sostegno li' e nei confinanti non tuoi.</summary>
        public double SostegnoRichiestaPiccolo { get; init; } = 4;
        public double SostegnoRichiestaPiccoloVicini { get; init; } = 2;

        /// <summary>
        /// Interruttore [inventata per il gioco] (1.0b): demolire costa crediti (meta' per un piccolo) e lascia macerie, che
        /// tolgono ambiente all'isolato finche' non ci si costruisce o non si ripulisce.
        /// </summary>
        public bool DemolireConMacerie { get; init; } = true;
        public int CostoDemolire { get; init; } = 10;

        /// <summary>Ambiente in meno per ogni casella con le macerie (un intero ne lascia 2, un piccolo 1; spenta CaselleEPiccoli, un lotto vale 2).</summary>
        public double AmbienteMaceriePerCasella { get; init; } = 2;

        /// <summary>Interruttore [ispirata a: SimCity] (1a): negozi indipendenti che nascono e chiudono da soli.</summary>
        public bool NegoziIndipendenti { get; init; } = true;
        public int NegoziIniziali { get; init; } = 3;

        /// <summary>Qualita' almeno questa per tante settimane: apre una bancarella; altre tante: diventa negozio.</summary>
        public double QualitaPerAprire { get; init; } = 67; // misura 1a: 60 ne faceva nascere 10-14 a partita
        public int SettimaneQualitaBuona { get; init; } = 4;

        /// <summary>Qualita' sotto questa per tante settimane: chiude un negozio (o la bancarella) indipendente.</summary>
        public double QualitaPerChiudere { get; init; } = 40;
        public int SettimaneQualitaCattiva { get; init; } = 4;

        /// <summary>Un negozio indipendente rende tanto a settimana a chi tiene l'isolato; con il pizzo l'altro numero.</summary>
        public int CreditiNegozioIndipendente { get; init; } = 3;
        public int CreditiNegozioIndipendenteConPizzo { get; init; } = 6;

        /// <summary>Interruttore [inventata per il gioco] (1b): le attivita' tue, commercio e artigianato a tre livelli.</summary>
        public bool AttivitaPossibili { get; init; } = true;
        public int AttivitaPerIsolato { get; init; } = 2;

        // Commercio: bancarella, negozio, supermercato. Artigianato: bottega, laboratorio, officina. Rende: gia' tolti gli
        // stipendi; il commercio per (0,5 + ricchezza/100).
        public int CostoBancarella { get; init; } = 25;
        public int TempoBancarella { get; init; } = 1;
        public int SettimaneBancarella { get; init; } = 1;
        public int PostiBancarella { get; init; } = 1;
        public double RendeBancarella { get; init; } = 3;
        public int CostoNegozio { get; init; } = 50;
        public int TempoNegozio { get; init; } = 2;
        public int SettimaneNegozio { get; init; } = 2;
        public int PostiNegozio { get; init; } = 2;
        public double RendeNegozio { get; init; } = 8;
        public int CostoSupermercato { get; init; } = 150;
        public int TempoSupermercato { get; init; } = 2;
        public int SettimaneSupermercato { get; init; } = 3;
        /// <summary>Fermento 5d: da 5 a 9, il supermercato prende tutte le caselle (l'officina la meta': due per isolato).</summary>
        public int PostiSupermercato { get; init; } = 9;
        public double RendeSupermercato { get; init; } = 22;
        public int CostoBottega { get; init; } = 25;
        public int TempoBottega { get; init; } = 1;
        public int SettimaneBottega { get; init; } = 1;
        public int PostiBottega { get; init; } = 1;
        public double RendeBottega { get; init; } = 3;
        public int CostoLaboratorio { get; init; } = 50;
        public int TempoLaboratorio { get; init; } = 2;
        public int SettimaneLaboratorio { get; init; } = 2;
        public int PostiLaboratorio { get; init; } = 2;
        public double RendeLaboratorio { get; init; } = 7;
        public int CostoOfficina { get; init; } = 100;
        public int TempoOfficina { get; init; } = 2;
        public int SettimaneOfficina { get; init; } = 3;
        /// <summary>Fermento 5d: da 4 a 3 (con due officine per isolato l'artigianato vinceva sempre piu' del commercio).</summary>
        public int PostiOfficina { get; init; } = 3;
        public double RendeOfficina { get; init; } = 17;

        /// <summary>Si ingrandisce al secondo livello dopo tante settimane aperta, al terzo dopo le altre.</summary>
        public int SettimanePerIlSecondo { get; init; } = 4;
        public int SettimanePerIlTerzo { get; init; } = 5;

        public int CostoComprareNegozio { get; init; } = 60;
        public int TempoComprareNegozio { get; init; } = 2;
        public int TempoVendere { get; init; } = 1;
        public double AmbienteOfficina { get; init; } = 10;

        /// <summary>Crisi: il commercio con la ricchezza sotto questa; tutte le attivita' negli isolati della fabbrica per tante settimane.</summary>
        public double RicchezzaCrisiCommercio { get; init; } = 30;
        public int PerditaCrisiNegozio { get; init; } = 2;
        public int PerditaCrisiSupermercato { get; init; } = 8;
        public int PerditaCrisiLaboratorio { get; init; } = 2;
        public int PerditaCrisiOfficina { get; init; } = 6;

        /// <summary>Con la banda rivale che tiene l'isolato, questa parte della resa va a lei (pizzo sull'attivita').</summary>
        public double QuotaPizzoAttivita { get; init; } = 1.0 / 3;

        /// <summary>Interruttore [inventata per il gioco] (1c): "lavora per te", la terza posizione; assumere, clienti, licenziare.</summary>
        public bool LavoraPerTe { get; init; } = true;
        public int TempoAssumere { get; init; } = 1;
        public int TempoCliente { get; init; } = 1;
        public int CreditiCliente { get; init; } = 3;
        public int ClientiPerAttivita { get; init; } = 4;
        public double RancorePostoPerso { get; init; } = 10;

        /// <summary>Interruttore [ispirata a: Jia 2008] (1d): il supermercato soffoca bancarelle e negozi li' e accanto.</summary>
        public bool SupermercatoSoffoca { get; init; } = true;
        public double QuotaSoffocati { get; init; } = 0.5;
        public int SettimaneSoffocati { get; init; } = 4;
        public double QualitaSoffocati { get; init; } = 60;
        public double CoesioneSoffocati { get; init; } = 5;
        public double SostegnoSoffocati { get; init; } = 5;

        /// <summary>Interruttore [ispirata a: Granovetter 1978] (1e): lo sciopero dei dipendenti.</summary>
        public bool Scioperi { get; init; } = true;
        public int DipendentiPerSciopero { get; init; } = 2;
        public int CostoScioperoATesta { get; init; } = 10;
        public double RancoreAscolto { get; init; } = 10;
        public double PauraUomoSciopero { get; init; } = 15;
        public double RancoreUomoSciopero { get; init; } = 20;
        public double SospettoUomoSciopero { get; init; } = 10;
        public double FondoRancoreOfficina { get; init; } = 10;
        public double FondoRancoreSupermercato { get; init; } = 15;
        public double RancoreCrisi { get; init; } = 5;

        /// <summary>Scelta mia: dopo uno sciopero risolto, settimane senza uno nuovo (se no ripartirebbe subito).</summary>
        public int SettimaneTreguaSciopero { get; init; } = 4;

        /// <summary>Interruttore [inventata per il gioco] (1e): la bancarotta, sconfitta nuova.</summary>
        public bool Bancarotta { get; init; } = true;
        public int SettimaneBancarotta { get; init; } = 4;

        /// <summary>Interruttore [inventata per il gioco] (1f): attivita' di copertura e sospetto dalle attivita' con il pizzo.</summary>
        public bool CoperturaPossibile { get; init; } = true;
        public double SospettoAttivitaConPizzo { get; init; } = 1;

        /// <summary>
        /// Interruttore [inventata per il gioco] (T72): le attivita' danno sospetto solo nelle settimane in cui qualcuno paga il
        /// pizzo; la copertura, che rende da sola, da' sempre il suo. Spento: basta aver chiesto il pizzo da qualche parte.
        /// </summary>
        public bool SospettoSoloSePagano { get; init; } = true;
        public int CreditiCopertura { get; init; } = 4;
        public double SospettoCopertura { get; init; } = 1;
        public int SettimaneCoperturaChiusa { get; init; } = 4;

        /// <summary>Interruttore [inventata per il gioco] (1g): prestiti dalla banca o dallo strozzino.</summary>
        public bool PrestitiPossibili { get; init; } = true;
        public int SettimaneFinaliSenzaPrestito { get; init; } = 12;
        public int CreditiPrestito { get; init; } = 100;
        public int RateBanca { get; init; } = 12;
        public int RataBanca { get; init; } = 10;
        public int RateSaltateBanca { get; init; } = 2;
        public double CaloSostegnoBanca { get; init; } = 5;
        public int RateStrozzino { get; init; } = 10;
        public int RataStrozzino { get; init; } = 15;
        public int RincaroRataStrozzino { get; init; } = 5;
        public double CaloSostegnoStrozzino { get; init; } = 5;
        public double PauraStrozzino { get; init; } = 10;

        // ------------------------------------------------------------------ fermento parte 2: edifici, lavori e azioni

        /// <summary>2a: centro sociale (legami nuovi, assemblee piu' forti).</summary>
        public bool CentroSocialePossibile { get; init; } = true;
        public int CostoCentroVicini { get; init; } = 40;
        public int TempoCentroVicini { get; init; } = 4;
        public int CostoCentroPagato { get; init; } = 120;
        public int TempoCentroPagato { get; init; } = 1;
        public int SettimaneCentro { get; init; } = 4;
        public int MantenimentoCentro { get; init; } = 5;
        /// <summary>Ogni quante settimane nasce un legame (il piccolo: il doppio).</summary>
        public int SettimaneLegameCentro { get; init; } = 2;
        public int SettimaneLegameCentroPiccolo { get; init; } = 4;
        /// <summary>Quanti legami fa in tutto (il piccolo: 3).</summary>
        public int LegamiCentro { get; init; } = 6;
        public int LegamiCentroPiccolo { get; init; } = 3;
        /// <summary>Punti in piu' a chi viene all'assemblea (il piccolo: meta').</summary>
        public double AssembleaCentro { get; init; } = 3;

        /// <summary>2a: campo sportivo (legami coi confinanti, sostegno ai socievoli).</summary>
        public bool CampoSportivoPossibile { get; init; } = true;
        public int CostoCampoVicini { get; init; } = 30;
        public int TempoCampoVicini { get; init; } = 4;
        public int CostoCampoPagato { get; init; } = 100;
        public int TempoCampoPagato { get; init; } = 1;
        public int SettimaneCampo { get; init; } = 3;
        public int MantenimentoCampo { get; init; } = 3;
        public double SostegnoCampo { get; init; } = 1;
        public int SocievolezzaCampo { get; init; } = 50;
        /// <summary>Il piccolo fa legami con al massimo 2 isolati confinanti.</summary>
        public int IsolatiCampoPiccolo { get; init; } = 2;

        /// <summary>2a: mensa popolare (salute e meno rancore, dove si e' poveri).</summary>
        public bool MensaPossibile { get; init; } = true;
        public int CostoMensaVicini { get; init; } = 20;
        public int TempoMensaVicini { get; init; } = 4;
        public int CostoMensaPagata { get; init; } = 80;
        public int TempoMensaPagata { get; init; } = 1;
        public int SettimaneMensa { get; init; } = 2;
        public int MantenimentoMensa { get; init; } = 6;
        public double RicchezzaMensa { get; init; } = 45;
        public double SaluteMensa { get; init; } = 10;
        public double FondoRancoreMensa { get; init; } = 10;

        /// <summary>2a: covo (solo a pagamento, con 2 uomini li').</summary>
        public bool CovoPossibile { get; init; } = true;
        public int CostoCovo { get; init; } = 60;
        public int TempoCovo { get; init; } = 1;
        public int SettimaneCovo { get; init; } = 2;
        public int MantenimentoCovo { get; init; } = 4;
        public int UominiCovo { get; init; } = 2;
        public double PauraCovo { get; init; } = 1;
        public double SospettoCovo { get; init; } = 1;
        public double SospettoDenunciaCovo { get; init; } = 10;

        /// <summary>2b: illuminare e ripulire un isolato tuo.</summary>
        public bool IlluminarePossibile { get; init; } = true;
        public int CostoIlluminare { get; init; } = 15;
        public int TempoIlluminare { get; init; } = 1;
        public double AmbienteIlluminare { get; init; } = 10;
        public int SettimaneIlluminare { get; init; } = 6;
        public double PauraIlluminare { get; init; } = 5;

        /// <summary>2c: festa di quartiere.</summary>
        public bool FestaPossibile { get; init; } = true;
        public int CostoFesta { get; init; } = 40;
        public int TempoFesta { get; init; } = 3;
        public int PersoneFesta { get; init; } = 3;
        public int SettimaneTraFeste { get; init; } = 6;
        public int SocievolezzaFesta { get; init; } = 50;
        public double SostegnoFesta { get; init; } = 6;
        public double CoesioneFesta { get; init; } = 5;
        public int LegamiFesta { get; init; } = 2;
        public double ProbabilitaFestaRovinata { get; init; } = 0.5;
        public double PauraFestaRovinata { get; init; } = 5;
        public double SostegnoFestaAttivistaRivale { get; init; } = 2;

        /// <summary>2d: volantini.</summary>
        public bool VolantiniPossibili { get; init; } = true;
        public int CostoVolantini { get; init; } = 10;
        public int TempoVolantini { get; init; } = 1;
        public int SettimaneTraVolantini { get; init; } = 3;
        public double SostegnoVolantini { get; init; } = 2;
        public double LimiteVolantini { get; init; } = 40;
        public int SocievolezzaVolantini { get; init; } = 50;

        /// <summary>2e: collaboratori.</summary>
        public bool CollaboratoriPossibili { get; init; } = true;
        public int TempoCollaboratore { get; init; } = 1;
        public int CreditiCollaboratore { get; init; } = 5;
        public int CollaboratoriMassimi { get; init; } = 3;
        public int PersoneConvinceCollaboratore { get; init; } = 2;
        public double QuotaConvinceCollaboratore { get; init; } = 0.5;
        public double PauraDifendereCollaboratore { get; init; } = 3;
        public double QuotaIntimidireDifeso { get; init; } = 0.5;
        public int SettimaneAiutoCollaboratore { get; init; } = 2;
        public int CreditiRestantiAiutoCollaboratore { get; init; } = 40;

        /// <summary>2f: far incontrare due persone; il limite dei conoscenti vale per tutti i legami nuovi.</summary>
        public bool FarIncontrarePossibile { get; init; } = true;
        public int ConoscentiMassimiNuovi { get; init; } = 8;

        /// <summary>2g: portare via un uomo alla banda rivale.</summary>
        public bool PortareViaUnUomoPossibile { get; init; } = true;
        public int CostoPortareVia { get; init; } = 30;
        public int TempoPortareVia { get; init; } = 2;
        public int SettimaneTraPortareVia { get; init; } = 4;
        public double ProbabilitaPortareVia { get; init; } = 0.6;
        public double PauraImboscata { get; init; } = 15;

        // ------------------------------------------------------------------ fermento parte 3: le persone

        /// <summary>3a: ogni persona ha al massimo un carattere; il 28% nessuno, gli altri sei al 12% ciascuno.</summary>
        public bool CaratteriPossibili { get; init; } = true;
        public int PercentualeSenzaCarattere { get; init; } = 28;

        /// <summary>3a: quanto vale Parlare secondo il carattere.</summary>
        public double ParlareAmbizioso { get; init; } = 0.75;
        public double ParlareBrontolone { get; init; } = 0.5;
        public double ParlareOrgoglioso { get; init; } = 1.25;
        public double ParlareFestaiolo { get; init; } = 0.75;
        public double ParlareRiservato { get; init; } = 1.5;

        /// <summary>3a: assemblee, feste e volantini per il festaiolo e il riservato.</summary>
        public double RiunioniFestaiolo { get; init; } = 1.5;
        public double RiunioniRiservato { get; init; } = 0.5;

        /// <summary>3a: aiutare e favori all'orgoglioso; l'intimidazione all'orgoglioso (paura e rancore).</summary>
        public double AiutoOrgoglioso { get; init; } = 0.5;
        public double PauraIntimidazioneOrgoglioso { get; init; } = 0.5;
        public double RancoreIntimidazioneOrgoglioso { get; init; } = 2;

        /// <summary>3a: l'altruista sente doppio l'aiuto, il favore e l'intimidazione a un suo conoscente.</summary>
        public double AltruistaConoscenti { get; init; } = 2;

        /// <summary>3a: l'ambizioso assunto (sostegno verso chi lo assume) e da collaboratore (quanto rende).</summary>
        public double SostegnoAssuntoAmbizioso { get; init; } = 10;
        public double CollaboratoreAmbizioso { get; init; } = 1.5;

        /// <summary>3a: il brontolone sente doppio il merito e le richieste, nel bene e nel male.</summary>
        public double Brontolone { get; init; } = 2;

        /// <summary>
        /// 3c: chi teme il rivale almeno 50 non dice che cosa pensa. Solo quello che vede il giocatore: le regole usano il
        /// valore vero. Intervallo largo 30; il numero esatto per 4 settimane dopo una conversazione o un aiuto.
        /// </summary>
        public bool IncertiPossibili { get; init; } = true;
        public double SogliaPauraIncerto { get; init; } = 50;
        public int LarghezzaIncerto { get; init; } = 30;
        public int SettimaneVistoDaVicino { get; init; } = 4;

        // --- Fermento parte 4: situazioni (tutto [inventata per il gioco]) ---

        /// <summary>4: un evento a caso ogni 4-6 settimane (invece di 6-8), uno solo a settimana, nessuno nelle ultime 3.</summary>
        public bool EventiPiuFitti { get; init; } = true;
        public int IntervalloEventiMinimoFitti { get; init; } = 4;
        public int IntervalloEventiMassimoFitti { get; init; } = 6;
        public int SettimaneFinaliSenzaEventi { get; init; } = 3;

        /// <summary>Influenza: un isolato con salute sotto 35, senza clinica li' o accanto.</summary>
        public bool InfluenzaPossibile { get; init; } = true;
        public double SaluteInfluenza { get; init; } = 35;
        public int CostoCurare { get; init; } = 40;
        public int CostoCurareConAmbulatorio { get; init; } = 20;
        public double SaluteCurare { get; init; } = 15;
        public int TempoViciniInfluenza { get; init; } = 3;
        public double SaluteVicini { get; init; } = 8;
        public double CoesioneViciniInfluenza { get; init; } = 3;
        public double CaloSaluteInfluenza { get; init; } = 10;
        public int SettimaneContagio { get; init; } = 2;
        public double SaluteContagio { get; init; } = 45;

        /// <summary>Il lotto conteso: un tuo isolato con una bancarella indipendente e una meta' libera, senza parco.</summary>
        public bool LottoContesoPossibile { get; init; } = true;
        public double QuotaParcoConteso { get; init; } = 0.5;
        public double SostegnoGestoreConteso { get; init; } = 10;
        public double SostegnoAltriConteso { get; init; } = 3;
        public double CoesioneConteso { get; init; } = 5;

        /// <summary>I negozianti contro il supermercato: quando ne inizi uno con negozi indipendenti li' o accanto.</summary>
        public bool NegoziantiPossibile { get; init; } = true;
        public double QuotaAccordo { get; init; } = 0.75;
        public int CostoNegozioDeiNegozianti { get; init; } = 60;

        /// <summary>Incendio: un edificio o un'attivita' tua in un tuo isolato resta chiuso finche' non lo ripari.</summary>
        public bool IncendioPossibile { get; init; } = true;
        public double QuotaRiparare { get; init; } = 0.4;
        public int TempoRiparareConIVicini { get; init; } = 3;
        public int PersoneRiparareConIVicini { get; init; } = 3;
        public int TempoRiparare { get; init; } = 1;

        /// <summary>Blackout: un tuo isolato e un confinante, 2 settimane: tutto chiuso, ambiente -10.</summary>
        public bool BlackoutPossibile { get; init; } = true;
        public int SettimaneBlackout { get; init; } = 2;
        public double AmbienteBlackout { get; init; } = 10;
        public int CostoSquadraPrivata { get; init; } = 30;
        public int TempoViciniBlackout { get; init; } = 2;
        public double CoesioneBlackout { get; init; } = 5;
        public double SostegnoBlackout { get; init; } = 3;

        /// <summary>Il poliziotto chiude un occhio: 2 settimane dopo che la banda rivale ha corrotto il posto.</summary>
        public bool PoliziottoPossibile { get; init; } = true;
        public int SettimanePoliziotto { get; init; } = 2;
        public double SospettoPoliziotto { get; init; } = 20;
        public int CostoPagareDiPiu { get; init; } = 60;

        /// <summary>Corrompere il posto di polizia: per 8 settimane non fa effetto contro chi corrompe; ogni settimana il 10% di essere scoperto.</summary>
        public bool CorromperePossibile { get; init; } = true;
        public int UominiCorrompere { get; init; } = 2;
        public int CostoCorrompere { get; init; } = 80;
        public int TempoCorrompere { get; init; } = 1;
        public int SettimaneCorrotto { get; init; } = 8;
        public double ProbabilitaCorruzioneScoperta { get; init; } = 0.10;
        public double SospettoCorruzioneScoperta { get; init; } = 20;

        /// <summary>
        /// Polizia chiara (T50) [inventata per il gioco]: un posto ripulito da una denuncia o da una corruzione scoperta non
        /// si corrompe per 8 settimane; ripulito pagando di piu', per 4. Se la corruzione finisce da sola, niente. Vale per
        /// tutti e due. Spento: le partite sono quelle di prima.
        /// </summary>
        public bool PoliziaProtettaDopoLaPulizia { get; init; } = true;
        public int SettimaneProtettaDenuncia { get; init; } = 8;
        public int SettimaneProtettaPagando { get; init; } = 4;

        // --- Un rivale vivo, parte 1 (docs/PASSO_RIVALE_VIVO.md) [inventate per il gioco] ---

        /// <summary>
        /// 1a: al posto di "si allarga" il rivale ha un piano (prendere, togliermi, difendere) con un punteggio per isolato;
        /// ogni <see cref="SettimaneControlloPiano"/> settimane guarda se la gente che gli manca e' diminuita, se no lascia
        /// l'isolato per <see cref="SettimaneIsolatoLasciato"/> settimane; cambia prima solo per un isolato che vale
        /// <see cref="FattoreCambioPiano"/> volte tanto. Gli uomini non restano dove non servono.
        /// </summary>
        public bool PianoDelRivale { get; init; } = true;
        public int SettimaneControlloPiano { get; init; } = 3;
        public int SettimaneIsolatoLasciato { get; init; } = 6;
        public double FattoreCambioPiano { get; init; } = 1.5;

        /// <summary>
        /// 1a: al controllo, il piano funziona se la gente che gli manca (contata con le frazioni: chi non sta con nessuno conta
        /// per quanto gli manca alla soglia) e' calata almeno di tanto. Misurato su 300 semi: con 2,5 gli uomini fermi scendono
        /// sotto il 30% e gli incontri restano tra 20 e 80. Rivale vivo 7: 3, con i pesi qui sotto (taratura sui 12 incontri).
        /// </summary>
        public double ProgressoMinimoPiano { get; init; } = 3.0;

        /// <summary>
        /// Rivale vivo 7 (taratura): i pesi dell'attivista rivale e dell'imprenditore nel piano. Quanto vale togliere a te un
        /// isolato rispetto a prenderne uno libero, e quante settimane di pazienza in piu' (o in meno) prima del controllo.
        /// La banda resta con 1 e 0. Misurato su 300 semi: con 1 e 0 l'attivista rivale vinceva 15-18 punti in piu' di prima
        /// del piano e l'imprenditore perdeva l'85% contro il copione dell'imprenditore.
        /// </summary>
        public double PesoTogliereAttivista { get; init; } = 2.5;
        public int PazienzaInPiuAttivista { get; init; } = 0;
        public double PesoTogliereImprenditore { get; init; } = 0.25;
        public int PazienzaInPiuImprenditore { get; init; } = 1;

        /// <summary>1a: un isolato suo e' in bilico se ha al massimo questa gente in piu' della soglia per perderlo e tu ci sei.</summary>
        public int MargineInBilico { get; init; } = 2;

        /// <summary>1b: un temperamento per partita (prudente, impulsivo, calcolatore), dal seme con il suo generatore.</summary>
        public bool Temperamento { get; init; } = true;

        /// <summary>1c: tolti stipendi e spese fisse di queste settimane, i crediti che restano il rivale li usa.</summary>
        public bool RivaleUsaICrediti { get; init; } = true;
        public int SettimaneCreditiDaTenere { get; init; } = 4;

        /// <summary>1d: la voce nomina due isolati possibili, in ordine di id (uno solo, sicuro, se non ce n'e' un altro credibile).</summary>
        public bool VociDoppie { get; init; } = true;

        // --- Un rivale vivo, parte 2: mosse nuove, per te e per il rivale. Tutto [inventata per il gioco].

        /// <summary>2.1: Sabotare un edificio o un'attivita' dell'altro (resta chiuso finche' non si ripara).</summary>
        public bool Sabotare { get; init; } = true;
        public int TempoSabotare { get; init; } = 2;
        public int UominiSabotare { get; init; } = 2;
        public double SospettoSabotare { get; init; } = 15;
        /// <summary>2.1: con un posto di polizia pulito nell'isolato o accanto.</summary>
        public double SospettoSabotareConPolizia { get; init; } = 30;
        public double PauraSabotare { get; init; } = 5;
        public int SettimaneTraSabotaggi { get; init; } = 6;
        /// <summary>2.1: la banda rivale sabota solo se il sospetto, dopo, resta sotto questo (l'arresto e' a 100).</summary>
        public double SospettoMassimoSabotaggioRivale { get; init; } = 80;

        /// <summary>2.2: i rinforzi, uomini in piu' per qualche settimana, oltre il limite.</summary>
        public bool Rinforzi { get; init; } = true;
        public int CostoRinforzi { get; init; } = 80;
        public int TempoRinforzi { get; init; } = 1;
        public int UominiRinforzi { get; init; } = 3;
        public int SettimaneRinforzi { get; init; } = 4;
        public double SospettoRinforzi { get; init; } = 10;
        public int SettimaneTraRinforzi { get; init; } = 8;

        /// <summary>2.3: Assumere chi lavora per l'altro nello stesso isolato.</summary>
        public bool StrappareDipendenti { get; init; } = true;
        public int CostoStrappare { get; init; } = 20;
        /// <summary>2.3: con sostegno almeno questo per il padrone di oggi rifiuta.</summary>
        public double SostegnoFedele { get; init; } = 60;

        /// <summary>2.4: il sindacato vale per tutti e due; il rivale risolve gli scioperi delle sue attivita'.</summary>
        public bool SindacatoPerTutti { get; init; } = true;

        // --- Un rivale vivo, parte 3: Ascoltare. Tutto [inventata per il gioco].

        /// <summary>3: una persona che ti segue o lavora per te, vicino al rivale, ti fa da informatore.</summary>
        public bool Ascoltare { get; init; } = true;
        public int TempoAscoltare { get; init; } = 1;
        public int CostoAscoltare { get; init; } = 10;
        public int SettimaneInformatore { get; init; } = 4;
        /// <summary>3: con almeno tanti isolati tenuti, due informatori invece di uno.</summary>
        public int IsolatiPerDueInformatori { get; init; } = 3;
        public double ProbabilitaInformatoreScoperto { get; init; } = 0.15;
        public double ProbabilitaInformatoreScopertoRiservato { get; init; } = 0.10;
        public double ProbabilitaInformatoreScopertoFestaiolo { get; init; } = 0.20;
        public double CaloSostegnoInformatoreScoperto { get; init; } = 8;
        /// <summary>3: con la banda, paura di lei all'informatore scoperto.</summary>
        public double PauraInformatoreScoperto { get; init; } = 15;
        public int SettimaneInformatoreBruciato { get; init; } = 8;

        // --- Un rivale vivo, parte 4: trattare. Tutto [inventata per il gioco].

        /// <summary>4: tregua, scambio di isolati, pagare perche' il rivale lasci un isolato; anche lui propone e tradisce.</summary>
        public bool Trattare { get; init; } = true;
        public int TempoProposta { get; init; } = 1;
        public int SettimaneTraProposte { get; init; } = 4;
        public int SettimaneTregua { get; init; } = 6;
        public int SettimaneScambioProtetto { get; init; } = 6;
        /// <summary>4a.2: chi cede un isolato perde tanto di sostegno e di paura tra chi ci abita.</summary>
        public double CaloScambio { get; init; } = 10;
        public int CostoLasciare { get; init; } = 80;
        public int AumentoLasciare { get; init; } = 40;
        public int SettimaneLasciato { get; init; } = 8;
        public int SettimaneTraProposteRivale { get; init; } = 8;
        /// <summary>4b: quanto chiedi in piu' quando la tregua la propone lui.</summary>
        public int CreditiInPiuChiesti { get; init; } = 50;

        /// <summary>
        /// T69: chiedere al rivale crediti che non ha non si puo' (la scelta della sua tregua e la proposta restano visibili,
        /// spente, con il motivo). Spento: come prima, la proposta si fa e lui rifiuta. [inventata per il gioco]
        /// </summary>
        public bool ChiedereSoloCreditiCheHa { get; init; } = true;
        /// <summary>4c: chi rompe la tregua perde tanto di sostegno da chi lo segue.</summary>
        public double CaloSostegnoTradimento { get; init; } = 5;
        public int SettimaneSenzaTregue { get; init; } = 12;
        /// <summary>4c: se la rompe il rivale, sostegno per te negli isolati accanto ai suoi.</summary>
        public double SostegnoTradimentoRivale { get; init; } = 5;
        /// <summary>4d: niente tregue ne' scambi se uno dei due tiene almeno tanti isolati.</summary>
        public int IsolatiMassimiTrattare { get; init; } = 4;
        /// <summary>4d: la tregua finisce se uno arriva a tanti isolati.</summary>
        public int IsolatiFineTregua { get; init; } = 5;
        public int SettimaneFinaliSenzaTrattative { get; init; } = 8;
        /// <summary>4c: la probabilita' a settimana che il rivale decida di rompere la tregua, per temperamento.</summary>
        public double TradimentoPrudente { get; init; } = 0.03;
        public double TradimentoImpulsivo { get; init; } = 0.2;
        /// <summary>4c: il calcolatore solo se ci guadagna un isolato.</summary>
        public double TradimentoCalcolatore { get; init; } = 0.6;
        public double TradimentoSenzaTemperamento { get; init; } = 0.08;

        // --- Un rivale vivo, parte 5: il rivale imprenditore. Tutto [inventata per il gioco].

        /// <summary>5: l'imprenditore anche con "A caso", la sua bancarotta e l'evento "L'offerta". Spento: i rivali di oggi.</summary>
        public bool RivaleImprenditore { get; init; } = true;

        /// <summary>5: i crediti in piu' di quelli dell'attivista rivale, alla partenza (con la bancarella aperta).</summary>
        public int DenaroInPiuImprenditore { get; init; } = 60;

        /// <summary>5: "A caso" sceglie l'imprenditore una volta su questo numero.</summary>
        public int ImprenditoreACasoUnoSu { get; init; } = 3;

        /// <summary>5: l'imprenditore ingrandisce, compra e apre solo se dopo gli restano questi crediti liberi.</summary>
        public int CreditiRiservaImprenditore { get; init; } = 40;

        /// <summary>5: nella bancarotta l'ultima attivita' e' venduta a questa quota della vendita solita.</summary>
        public double QuotaVenditaBancarotta { get; init; } = 0.5;

        // --- Un rivale vivo, parte 6: i crediti nella seconda meta'. Tutto [inventata per il gioco].

        /// <summary>6: l'opera del quartiere (piazza, poliambulatorio, mercato coperto). Spento: non c'e'.</summary>
        public bool OperaDelQuartiere { get; init; } = true;

        public int CostoOpera { get; init; } = 250;
        public int TempoOpera { get; init; } = 4;
        public int SettimaneOpera { get; init; } = 6;
        public int MantenimentoOpera { get; init; } = 6;

        /// <summary>
        /// Ritocchi (T58): il covo che la banda rivale si costruisce si paga e si apre come quello del giocatore (V117); gli
        /// altri edifici nei suoi isolati restano chiusi (V95). Spento: anche il suo covo resta chiuso, come prima.
        /// [inventata per il gioco]
        /// </summary>
        public bool CovoDellaBandaRivale { get; init; } = true;

        /// <summary>6: gli isolati da tenere per farla (e si fa dalla meta' della partita).</summary>
        public int IsolatiPerOpera { get; init; } = 3;

        /// <summary>6: ambiente, salute o ricchezza in piu', li' e nei confinanti, finche' e' aperta.</summary>
        public double EffettoOpera { get; init; } = 10;

        /// <summary>6: quando apre, sostegno in piu' a chi tiene l'isolato da tutti quelli che ci abitano e nei confinanti.</summary>
        public double SostegnoAperturaOpera { get; init; } = 5;

        /// <summary>Elezioni di quartiere a meta' partita, annunciate 4 settimane prima.</summary>
        public bool ElezioniPossibili { get; init; } = true;
        public int SettimaneCampagna { get; init; } = 4;
        public double QuotaCampagna { get; init; } = 1.5;
        public double SostegnoVotoLibero { get; init; } = 30;
        public int PremioElezioni { get; init; } = 100;
        public int SettimaneEdificiAMeta { get; init; } = 8;
        public double QuotaEdificiElezioni { get; init; } = 0.5;

        /// <summary>Storie delle persone: una per volta, 3 momenti a 3-5 settimane l'uno dall'altro.</summary>
        public bool StoriePossibili { get; init; } = true;
        public int SettimaneTraMomentiMinimo { get; init; } = 3;
        public int SettimaneTraMomentiMassimo { get; init; } = 5;
        /// <summary>Una storia comincia solo se restano almeno tante settimane prima di quelle senza eventi.</summary>
        public int SettimanePerUnaStoria { get; init; } = 10;
        public int SettimaneTestimone { get; init; } = 8;
        public int SettimaneVetrinaRotta { get; init; } = 2;
        public int TempoStoriaPiccolo { get; init; } = 1;
        public int TempoStoriaGrande { get; init; } = 2;
        public int CostoStoriaBasso { get; init; } = 20;
        public int CostoStoriaMedio { get; init; } = 30;
        public int CostoStoriaAlto { get; init; } = 40;
        public double SostegnoStoriaPiccolo { get; init; } = 5;
        public double SostegnoStoria { get; init; } = 10;
        public double SostegnoStoriaMedio { get; init; } = 15;
        /// <summary>Correzione 6: "farne una militante" e "prenderla come uomo" danno +15, non portano di colpo a 85.</summary>
        public double SostegnoStoriaGrande { get; init; } = 15;
        public double SostegnoStoriaConoscenti { get; init; } = 3;
        public double CaloStoria { get; init; } = 5;
        public double PauraStoriaPiccola { get; init; } = 5;
        public double PauraStoria { get; init; } = 10;
        public double CoesioneStoriaPiccola { get; init; } = 3;
        public double CoesioneStoria { get; init; } = 5;
        public double SospettoStoria { get; init; } = 5;

        // --- Fermento, parte 5: rivali ed equilibrio. Tutto [inventata per il gioco]. ---

        /// <summary>
        /// 5a: al massimo <see cref="UominiBase"/> uomini, piu' <see cref="UominiPerIsolato"/> per ogni isolato tenuto
        /// (<see cref="UominiPerIsolatoConCampo"/> dove c'e' un campo sportivo aperto, <see cref="UominiInPiuConCovo"/> in piu'
        /// con il proprio covo aperto). Oltre il limite si perde un uomo a settimana, prima tra quelli liberi. Per tutti e due.
        /// Sostituisce, per la banda rivale, la soglia di crediti di V55 e V63.
        /// </summary>
        public bool UominiLegatiAgliIsolati { get; init; } = true;
        public int UominiBase { get; init; } = 3;
        public int UominiPerIsolato { get; init; } = 3;
        public int UominiPerIsolatoConCampo { get; init; } = 2;
        public int UominiInPiuConCovo { get; init; } = 3;

        /// <summary>5a: la banda rivale recluta se, dopo, le restano gli stipendi di queste settimane (per difficolta').</summary>
        public int SettimaneStipendiReclutare { get; init; } = 4;
        public int SettimaneStipendiReclutareFacile { get; init; } = 8;
        public int SettimaneStipendiReclutareDifficile { get; init; } = 2;

        /// <summary>
        /// 5b: da <see cref="IsolatiPerAnnuncio"/> tuoi isolati il rivale annuncia il tuo isolato piu' debole; da
        /// <see cref="IsolatiPerVittoria"/> ci mette tutto il suo tempo e i suoi crediti, prima di ogni altra priorita'
        /// tranne nascondersi e spegnere una rivolta.
        /// </summary>
        public bool ReazioneForte { get; init; } = true;
        public int IsolatiPerAnnuncio { get; init; } = 4;

        /// <summary>
        /// Interruttori [inventata per il gioco] (T73), uno per rivale: la reazione comincia dal suo isolato in pericolo e dai
        /// cantieri, colpisce dove gli manca meno gente e cambia se non funziona. Imprenditore e banda ci mettono al massimo
        /// <see cref="QuotaTempoReazione"/> del tempo; l'attivista tutto quello che resta dopo i cantieri. Spento: tutto il tempo sul tuo isolato piu' debole, sempre lo stesso (V139).
        /// </summary>
        public bool ReazioneMisurataAttivista { get; init; } = true;
        public bool ReazioneMisurataImprenditore { get; init; } = true;
        public bool ReazioneMisurataBanda { get; init; } = true;
        public double QuotaTempoReazione { get; init; } = 0.8;

        /// <summary>5c: il rivale usa le novita' accese (edifici nuovi, lavori, attivita' della banda, corruzione).</summary>
        public bool RivaleUsaLeNovita { get; init; } = true;

        /// <summary>5c: l'assemblea dell'attivista rivale dove hai dipendenti: rancore verso di te a chi partecipa.</summary>
        public double RancoreSindacato { get; init; } = 10;

        /// <summary>5c: il rivale fa feste e corrompe solo se dopo gli restano questi crediti.</summary>
        public int CreditiRestantiNovitaRivale { get; init; } = 60;

        /// <summary>5c: l'attivista rivale nomina un collaboratore da questi isolati in su.</summary>
        public int IsolatiCollaboratoreRivale { get; init; } = 3;

        // --- Quartieri diversi, parte 1 (T61): affidare un isolato. Valori di prova. [inventata per il gioco] ---

        /// <summary>T61: un tuo militante parla ogni settimana con i vicini di un isolato al posto tuo.</summary>
        public bool Affidare { get; init; } = true;

        /// <summary>T61: mezze giornate per dare l'incarico, una volta.</summary>
        public int TempoAffidare { get; init; } = 1;

        /// <summary>T61: crediti a settimana per ogni incarico; senza, quella settimana non parla.</summary>
        public int CostoIncarico { get; init; } = 5;

        /// <summary>
        /// T61: con quante persone parla a settimana (misure 5.1: con 3 a +5 l'attivista contro l'attivista vinceva 25 punti in
        /// piu'; misure T69 in Misure/parlare-e-affida: 3 a +5 con Parlare ripetuto lasciava «vario» oltre l'80% contro
        /// l'imprenditore, e anche con 2 a +4). Valore di prova.
        /// </summary>
        public int PersoneIncarico { get; init; } = 2;

        /// <summary>T61, T69: sostegno di base a testa (una tua Parlare: <see cref="SostegnoParlare"/>), con carattere e testardaggine. Valore di prova (era 3).</summary>
        public double SostegnoIncarico { get; init; } = 4;

        /// <summary>T61: sotto questo sostegno il militante smette.</summary>
        public double SostegnoMinimoIncarico { get; init; } = 70;

        /// <summary>T61: paura del rivale a settimana per il militante, dove il rivale ha uomini.</summary>
        public double PauraIncarico { get; init; } = 4;

        /// <summary>T61: con questi isolati tenuti, 2 incarichi; con <see cref="IsolatiPerTerzoIncarico"/>, 3.</summary>
        public int IsolatiPerSecondoIncarico { get; init; } = 3;
        public int IsolatiPerTerzoIncarico { get; init; } = 5;

        /// <summary>
        /// T61, T69, variante spenta: Parlare di nuovo con la stessa persona entro <see cref="SettimaneParlareRipetuto"/> settimane
        /// rende <see cref="QuotaParlareRipetuto"/>. Vale per i due giocatori; le parlate dei militanti con un incarico e quelle
        /// delle scelte degli eventi non contano; il rivale parla prima a chi non ha sentito da poco. Resta spenta: con 0,5, 0,6
        /// e 0,75 (Affida 2 a +4) il copione «vario» vince dall'86% all'89% contro l'imprenditore (misure T69). [inventata per il gioco]
        /// </summary>
        public bool ParlareRipetuto { get; init; } = false;
        public double QuotaParlareRipetuto { get; init; } = 0.75;
        public int SettimaneParlareRipetuto { get; init; } = 2;

        // --- Quartieri diversi, parte 2 (T62): i tipi di quartiere. Valori di prova. [inventata per il gioco] ---
        // I valori di partenza seguono il tipo scelto (misto: come prima); l'interruttore accende le regole di ognuno.

        /// <summary>T62: le regole dei quartieri (aiuti, riunioni, rancore, voce tra isolati, eventi e merito in crisi).</summary>
        public bool RegoleDeiQuartieri { get; init; } = true;

        public int RicchezzaMinimaPovero { get; init; } = 10;
        public int RicchezzaMassimaPovero { get; init; } = 45;
        /// <summary>T62: povero, Aiutare e i favori (anche il rancore tolto) rendono 1/4 in piu'.</summary>
        public double QuotaAiutoPovero { get; init; } = 1.25;

        public int RicchezzaMinimaBenestante { get; init; } = 55;
        public int RicchezzaMassimaBenestante { get; init; } = 90;
        public int CoesioneMinimaBenestante { get; init; } = 20;
        public int CoesioneMassimaBenestante { get; init; } = 60;
        /// <summary>T62: benestante, Aiutare e i favori rendono 1/4 in meno.</summary>
        public double QuotaAiutoBenestante { get; init; } = 0.75;
        /// <summary>T62: benestante, bancarella e bottega costano tanto (25 altrove).</summary>
        public int CostoPiccolaAttivitaBenestante { get; init; } = 35;

        /// <summary>T65: 40-70 (era 60-90): con 60-90 chi gioca contro la banda vinceva il 93-95%.</summary>
        public int CoesioneMinimaUnito { get; init; } = 40;
        public int CoesioneMassimaUnito { get; init; } = 70;
        /// <summary>T62: molto unito, assemblee e feste rendono 1/4 in piu'.</summary>
        public double QuotaRiunioniUnito { get; init; } = 1.25;
        /// <summary>T62: molto unito, intimidire lascia 1/4 di rancore in piu'.</summary>
        public double QuotaRancoreUnito { get; init; } = 1.25;

        /// <summary>T65: 20-50 (era 10-40): con 10-40 la banda contro l'attivista vinceva il 95%.</summary>
        public int CoesioneMinimaDiviso { get; init; } = 20;
        public int CoesioneMassimaDiviso { get; init; } = 50;
        /// <summary>T62: diviso, la quota delle conoscenze tra isolati tolte all'inizio (non e' una regola: la mappa).</summary>
        public double QuotaConoscenzeTolteDiviso { get; init; } = 0.5;
        /// <summary>T62: diviso, nella voce tra persone un conoscente di un altro isolato conta questa quota.</summary>
        public double QuotaVoceTraIsolati { get; init; } = 0.5;

        public int RicchezzaMinimaCrisi { get; init; } = 20;
        public int RicchezzaMassimaCrisi { get; init; } = 50;
        /// <summary>T62: in crisi, caselle con le macerie all'inizio, in un isolato che non e' di partenza.</summary>
        public int MacerieCrisi { get; init; } = 2;
        /// <summary>T62: in crisi, settimane tra un evento a caso e l'altro.</summary>
        public int IntervalloEventiMinimoCrisi { get; init; } = 3;
        public int IntervalloEventiMassimoCrisi { get; init; } = 5;
        /// <summary>T62: in crisi, dopo una riparazione o una costruzione il merito (se positivo) dell'isolato conta tanto, per settimane.</summary>
        public double QuotaMeritoCrisi { get; init; } = 2;
        public int SettimaneMeritoCrisi { get; init; } = 8;

        // --- Quartieri diversi, parte 3 (T63): chi sei. Valori di prova. [inventata per il gioco] ---
        // I valori di partenza seguono la partenza scelta (attivista: come prima); l'interruttore accende le regole di ognuna.

        /// <summary>T63: le regole delle partenze (assemblee del negoziante, Parlare di chi viene dalla strada).</summary>
        public bool RegoleDellePartenze { get; init; } = true;

        public int SeguaciNegoziante { get; init; } = 1;
        /// <summary>T65: 110 (era 140): con 140 il negoziante era il migliore contro tutti e tre i rivali.</summary>
        public int DenaroNegoziante { get; init; } = 110;
        /// <summary>T63: per le prime settimane le assemblee del negoziante rendono 1/4 in meno.</summary>
        public int SettimaneAssembleaNegoziante { get; init; } = 12;
        public double QuotaAssembleaNegoziante { get; init; } = 0.75;

        public int SeguaciDallaStrada { get; init; } = 2;
        /// <summary>T65: 80 (era 60) e sospetto 10 (era 15): contro l'imprenditore vinceva il 6%.</summary>
        public int DenaroDallaStrada { get; init; } = 80;
        /// <summary>T63: uomini non assegnati, pagati come gli altri.</summary>
        public int UominiDallaStrada { get; init; } = 2;
        public int SospettoDallaStrada { get; init; } = 10;
        /// <summary>T63: chi viene dalla strada, parlando con chi ha almeno questa prudenza, convince 1/4 in meno.</summary>
        public int PrudenzaPrudenti { get; init; } = 60;
        public double QuotaParlarePrudenti { get; init; } = 0.75;

        // --- Quartieri diversi, parte 4 (T64): situazioni nuove. Valori di prova. [inventata per il gioco] ---

        /// <summary>T64: le otto situazioni dei quartieri e delle partenze.</summary>
        public bool SituazioniDeiQuartieri { get; init; } = true;
        /// <summary>T64: nel misto le sei dei quartieri escono con questo peso (le altre 1).</summary>
        public double PesoNelMisto { get; init; } = 0.5;

        /// <summary>T64: la stessa situazione non torna prima di 12 settimane; prima quelle mai uscite (storie, retata e offerta escluse).</summary>
        public bool SituazioniSenzaRipetere { get; init; } = true;
        public int SettimaneSenzaRipetere { get; init; } = 12;
        /// <summary>T64: se sono tutte uscite da poco, torna la piu' vecchia, se e' uscita almeno 6 settimane fa.</summary>
        public int SettimaneRipetereComunque { get; init; } = 6;

        /// <summary>T64: la finestra del poliziotto al massimo ogni 10 settimane; le altre volte cronaca, avviso e l'azione Denunciare il poliziotto.</summary>
        public bool PoliziottoPiuRaro { get; init; } = true;
        public int SettimaneTraIPoliziotti { get; init; } = 10;
        public int TempoDenunciareIlPoliziotto { get; init; } = 1;

        // Lo sfratto (povero, in crisi): una persona di un isolato con ricchezza sotto 50.
        public int RicchezzaSfratto { get; init; } = 50;
        public int CostoAffitto { get; init; } = 40;
        public double SostegnoAffitto { get; init; } = 15;
        public double SostegnoAffittoConoscenti { get; init; } = 3;
        public int TempoPresidioSfratto { get; init; } = 2;
        public double CoesionePresidioSfratto { get; init; } = 5;
        public double SostegnoPresidioSfratto { get; init; } = 10;
        public double SospettoPresidioSfratto { get; init; } = 5;
        public double CoesioneSfratto { get; init; } = 3;
        public double RancoreSfratto { get; init; } = 5;

        // La cassa comune (povero, molto unito): un isolato.
        public int CostoCassaComune { get; init; } = 30;
        public double SostegnoCassaComune { get; init; } = 3;
        public double CoesioneCassaComune { get; init; } = 3;
        public int TempoCassaMilitante { get; init; } = 2;
        public double SostegnoCassaMilitante { get; init; } = 5;
        public double SostegnoCassaRivale { get; init; } = 5;

        // L'investitore (benestante): una casella libera.
        public int CreditiInvestitore { get; init; } = 60;
        /// <summary>T64: ambiente in meno per sempre per ogni palazzo dell'investitore.</summary>
        public double AmbientePalazzo { get; init; } = 10;
        public int TempoAssembleaInvestitore { get; init; } = 2;
        public double CoesioneAssembleaInvestitore { get; init; } = 5;
        public double SostegnoAssembleaInvestitore { get; init; } = 4;

        // La festa grande (molto unito): un isolato.
        public int CostoFestaGrande { get; init; } = 40;
        public int TempoFestaGrande { get; init; } = 3;
        public double SostegnoFestaGrande { get; init; } = 8;
        public int PersoneFestaGrande { get; init; } = 5;
        public double CoesioneFestaGrande { get; init; } = 5;
        public int CostoFestaDivisa { get; init; } = 20;
        public int TempoFestaDivisa { get; init; } = 2;
        public double CoesioneFestaDivisa { get; init; } = 3;
        public double SostegnoFestaDivisa { get; init; } = 4;
        public double SostegnoFestaDelRivale { get; init; } = 6;
        public int PersoneFestaDelRivale { get; init; } = 3;

        // Le due piazze (diviso): due isolati che confinano.
        public int TempoMediare { get; init; } = 2;
        public double CoesioneMediare { get; init; } = 5;
        public int TempoDareRagione { get; init; } = 1;
        public double SostegnoDareRagione { get; init; } = 8;
        public double CaloDareRagione { get; init; } = 5;
        public double CoesioneLitePiazze { get; init; } = 5;

        // La fabbrica occupata (in crisi): un isolato.
        public int TempoOperai { get; init; } = 2;
        public double SostegnoOperai { get; init; } = 10;
        public double SospettoOperai { get; init; } = 5;
        public int TempoPadrone { get; init; } = 1;
        public int CostoPadrone { get; init; } = 20;
        public double RicchezzaPadrone { get; init; } = 5;
        public double SostegnoPadrone { get; init; } = 4;
        public double RicchezzaFabbricaOccupata { get; init; } = 10;

        // Il vecchio amico (dalla strada).
        public double SospettoVecchioAmico { get; init; } = 10;
        public int CostoLavoroAmico { get; init; } = 30;
        public int TempoLavoroAmico { get; init; } = 1;
        public double ProbabilitaAmicoParla { get; init; } = 0.5;
        public double SospettoAmicoParla { get; init; } = 15;

        // Il fornitore (negoziante, o almeno 2 attivita').
        public int AttivitaFornitore { get; init; } = 2;
        public int CreditiACredito { get; init; } = 40;
        public int DebitoFornitore { get; init; } = 50;
        public int SettimaneDebitoFornitore { get; init; } = 6;
        /// <summary>T64: senza i crediti per il debito si paga quello che c'e', e le attivita' non rendono per 4 settimane.</summary>
        public int SettimaneSenzaResa { get; init; } = 4;
        public int CostoSconto { get; init; } = 30;
        public int ScontoPerAttivita { get; init; } = 2;
        public int SettimaneSconto { get; init; } = 8;
        public int TempoCambiareFornitore { get; init; } = 1;
        public double ProbabilitaFornitoreBuono { get; init; } = 0.5;
        public int CambioBuonoPerAttivita { get; init; } = 1;
        public int SettimaneCambioBuono { get; init; } = 8;
        public int CambioCattivoPerAttivita { get; init; } = 1;
        public int SettimaneCambioCattivo { get; init; } = 4;

        // --- Senza scadenza (T71): valgono solo nelle partite senza durata. Valori di prova. [inventata per il gioco] ---

        /// <summary>T71: la settimana delle cose che di solito succedono a meta' partita (primo voto, opera, temperamento).</summary>
        public int MetaSenzaScadenza { get; init; } = 26;

        /// <summary>T71: si vota di nuovo ogni tante settimane; il premio dura fino al voto dopo. Spenta: un voto solo.</summary>
        public bool ElezioniRicorrenti { get; init; } = true;
        public int SettimaneTraElezioni { get; init; } = 40;

        /// <summary>T71: il rivale vince anche tenendo tanti isolati mentre tu non ne hai nessuno, per tante settimane di fila.</summary>
        public bool RivaleDomina { get; init; } = true;
        public int IsolatiDominio { get; init; } = 7;
        public int SettimaneDominio { get; init; } = 8;

        /// <summary>
        /// T71: il rivale lascia il quartiere dopo tante settimane di fila senza isolati (se ne ha tenuto almeno uno), o con al
        /// massimo <see cref="IsolatiDelRivaleCheLascia"/> isolati mentre tu ne tieni almeno <see cref="IsolatiTuoiSeLascia"/>.
        /// </summary>
        public bool RivaleLascia { get; init; } = true;
        public int SettimaneSenzaIsolatiPerLasciare { get; init; } = 4;
        public int IsolatiDelRivaleCheLascia { get; init; } = 2;
        public int IsolatiTuoiSeLascia { get; init; } = 6;

        /// <summary>
        /// T71: senza piu' il rivale e con tanti isolati tuoi, i restanti si uniscono da soli, uno a settimana: le persone piu'
        /// vicine a seguirti arrivano a <see cref="PuntiSopraLaSogliaUnione"/> punti sopra la soglia, quante ne servono per il 60%.
        /// </summary>
        public bool IsolatiSiUniscono { get; init; } = true;
        public int IsolatiPerUnione { get; init; } = 7;
        public double PuntiSopraLaSogliaUnione { get; init; } = 5;

        /// <summary>T71: un premio la prima volta che arrivi a 3, 5 e 7 isolati.</summary>
        public bool Traguardi { get; init; } = true;
        public int CreditiTraguardo { get; init; } = 60;
        public double SospettoTraguardo { get; init; } = 25;
        /// <summary>T71: ogni punto di sospetto che non avevi da togliere vale questi crediti.</summary>
        public int CreditiPerPuntoSospetto { get; init; } = 2;
        public double SostegnoTraguardo { get; init; } = 3;
        public double RancoreTraguardo { get; init; } = 5;

        /// <summary>T71: ogni settimana la qualita' di riferimento del merito si avvicina a quella di oggi, se oggi e' piu' alta.</summary>
        public bool LaGenteSiAbitua { get; init; } = true;
        public double QuotaAbitudine { get; init; } = 0.02;

        /// <summary>
        /// T71: ogni tante settimane il rivale con almeno un isolato e meno dei tuoi riceve crediti per ogni isolato di distacco.
        /// Niente se gliene resta uno solo e tu ne hai almeno <see cref="IsolatiSenzaRiorganizzazione"/>.
        /// </summary>
        public bool RivaleSiRiorganizza { get; init; } = true;
        public int SettimaneTraRiorganizzazioni { get; init; } = 13;
        public int CreditiPerIsolatoDiDistacco { get; init; } = 15;
        public int IsolatiSenzaRiorganizzazione { get; init; } = 7;

        /// <summary>
        /// T71, giro 1 delle misure: il passaparola porta al massimo tanto a settimana (di solito <see cref="ContagioMassimo"/>, 8):
        /// con 8 un isolato gia' convinto cancella ogni settimana quello che ci fai.
        /// </summary>
        public double ContagioMassimoSenzaScadenza { get; init; } = 4;

        /// <summary>T71, giro 2: un militante con un incarico parla con tante persone a settimana (di solito <see cref="PersoneIncarico"/>, 2).</summary>
        public int PersoneIncaricoSenzaScadenza { get; init; } = 6;

        /// <summary>T71: dopo un'assemblea del rivale in un tuo isolato (dove decidi tu) la prossima arriva almeno tante settimane dopo; 0: come con una durata.</summary>
        public int SettimaneTraAssembleeDelRivale { get; init; } = 4;

        /// <summary>T71: tregue e scambi restano possibili piu' a lungo (di solito 4 e 5 isolati).</summary>
        public bool TrattarePiuALungo { get; init; } = true;
        public int IsolatiMassimiTrattareSenzaScadenza { get; init; } = 6;
        public int IsolatiFineTreguaSenzaScadenza { get; init; } = 7;

        /// <summary>Almeno un edificio e' possibile: valgono i lotti, chiudere, riaprire e demolire.</summary>
        internal bool Costruire => AmbulatorioPossibile || ScuolaPossibile || PoliziaPossibile || EdificiNuovi;

        /// <summary>Fermento 2a: almeno uno degli edifici nuovi.</summary>
        internal bool EdificiNuovi => CentroSocialePossibile || CampoSportivoPossibile || MensaPossibile || CovoPossibile;

        /// <summary>Fermento 2: almeno una delle regole della parte 2.</summary>
        internal bool Lavori => EdificiNuovi || IlluminarePossibile || FestaPossibile || VolantiniPossibili || CollaboratoriPossibili
                                || FarIncontrarePossibile || PortareViaUnUomoPossibile;

        /// <summary>Fermento 1.0: quante caselle ha il fondo di un isolato (spento CaselleEPiccoli, i lotti).</summary>
        internal int Caselle => CaselleEPiccoli ? CasellePerIsolato : LottiPerIsolato;

        /// <summary>Fermento 1: ci sono le caselle per le attivita'.</summary>
        internal bool Attivita => NegoziIndipendenti || AttivitaPossibili;

        /// <summary>Fermento 4: un evento nuovo, o le storie, entrano tra quelli a caso (con il loro generatore).</summary>
        internal bool EventiNuovi => InfluenzaPossibile || LottoContesoPossibile || IncendioPossibile || BlackoutPossibile || StoriePossibili;
    }
}
