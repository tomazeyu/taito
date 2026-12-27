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
        /// Variante C, interruttore [inventata per il gioco]: tra due attivisti, per le azioni e le scelte degli eventi,
        /// l'altro perde <see cref="QuotaIdeeInConcorrenza"/> della spinta (dopo la testardaggine, prima del limite a 100),
        /// non dell'aumento vero: le idee pesano anche su chi e' gia' a 100. Contagio, merito e voce del parco restano come V24.
        /// Il rivale attivista parla e aiuta anche i divisi, dopo gli indecisi.
        /// </summary>
        public bool IdeePesanoAncheA100 { get; init; } = false;

        /// <summary>
        /// Variante D, interruttore [inventata per il gioco]: come la C, e in piu' tra due attivisti chi ha sostegno almeno
        /// <see cref="SogliaSegue"/> verso tutti e due segue quello con almeno <see cref="DistanzaPerSeguire"/> punti in piu';
        /// sotto quella distanza resta diviso. La paura non cambia.
        /// </summary>
        public bool SiSegueChiConvinceDiPiu { get; init; } = false;

        /// <summary>Variante D: i punti di sostegno in piu' che servono per seguire uno dei due attivisti.</summary>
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
    }
}
