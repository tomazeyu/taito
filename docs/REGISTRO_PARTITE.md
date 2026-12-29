# Registro delle partite (formato 1)

Ogni partita giocata con "Registra la partita: sì" lascia un file di testo (T18).
Il codice sta in `Assets/Taito/Gioco/Registro/`; il nucleo non scrive file e non cambia.

## Dove
- **Editor:** `Partite/` nella radice del progetto (fuori da `Assets`, esclusa da git).
- **Gioco compilato:** `Partite/` dentro `Application.persistentDataPath`.
- **Argomento di avvio `-partite <cartella>`** (facoltativo, T24): il registro scrive lì, nell'Editor e nel gioco compilato. `Builds/Gioca.bat` apre l'ultima build con `-partite` e la cartella `Partite/` del progetto, quindi le partite di prova finiscono accanto a quelle dell'Editor. Senza l'argomento vale il percorso di sopra.
- Il menu di partenza mostra la cartella in uso.
- **Nome:** `AAAA-MM-GG_hh-mm-ss_semeN.jsonl`. Se il nome c'è già, si aggiunge `_2`, `_3`, …: non si sovrascrive mai.

## Interruttore
- Nel menu di partenza c'è la voce "Registra la partita", con sotto la cartella. La scelta si ricorda (`PlayerPrefs`, chiave `Taito.RegistraPartita`).
- **Valore iniziale** (finché non lo si cambia nel menu): acceso nell'Editor, nelle build di sviluppo e quando il gioco parte con `-partite <cartella>` (come da `Gioca.bat`, T30); spento nel gioco compilato aperto senza l'argomento.
- **La scelta vince:** se lo si spegne nel menu resta spento, anche con `-partite` e nelle sessioni dopo; se lo si accende resta acceso.
- **Spento:** nessun file, nessuna cartella, nessun lavoro in più.
- Il registro legge soltanto: acceso o spento, la partita è identica.

## Formato
- Una riga JSON per fatto, nell'ordine in cui succede, in UTF-8.
- Numeri sempre con il punto decimale, qualunque sia la lingua del PC.
- Ogni riga va subito su disco: un file di una partita interrotta resta leggibile.
- Se la scrittura fallisce: un avviso in Console, registro spento per quella partita, il gioco continua.

Campi comuni a ogni riga:

| Campo | Significato |
|---|---|
| `tipo` | che cosa è successo (tabella sotto) |
| `t` | secondi reali dall'inizio della partita, pause comprese |
| `vel` | velocità dell'orologio (1, 2, 3) |
| `sett` | settimana in corso (`Partita.SettimanaInCorso`) |

| `tipo` | Quando | Contenuto |
|---|---|---|
| `inizio` | una volta, all'inizio | `formato`, `data`, `app` (`Application.version`; nelle build fatte con lo strumento c'è anche il commit, per esempio `0.1.0+abc1234`), `seme`, `rivaleScelto` (anche `ACaso`), `rivale` (in campo), `durata`, `tempoRivale`, `quartiere` (T62: lo scelto, anche `ACaso`; senza il campo vale `Misto`), `quartiereInCampo`, `partenza` (T63: la scelta, anche `ACaso`; senza il campo vale `Attivista`), `partenzaInCampo`, `temperamento` (rivale vivo 1b: `Prudente`, `Impulsivo`, `Calcolatore` o `Nessuno`), `parametri` (tutti i valori di `ParametriSimulazione`), `abitanti` (`id`, `nome`, `isolato`) |
| `situazione` | all'inizio, dopo ogni scatto, dopo ogni scelta e subito prima di `fine` o `interrotta` | `momento` (`inizio`, `scatto`, `scelta`, `fine`) e `stato`: per fazione `isolati`, `uomini`, `liberi`, `denaro`, `sospetto`, `tempo`, `vantaggio` (`SettimaneInVantaggio`), `inScena`, `arresti`; per isolato `tenutoDa`, `uomini`, `seguaci`, `piegati` (coppie [giocatore, rivale]), `pizzo`; dal Quartiere vivo (T35) anche `ambiente`, `ricchezza`, `salute`, `qualita` (arrotondate a 3 decimali), `merito` (`null` negli isolati di nessuno) e `parco`: `null`, oppure `stato` (`cantiere` o `pronto`), `prontoDa` (la settimana da cui è pronto) e `di` (chi l'ha fatto) |
| `azione` | ogni azione del giocatore, anche rifiutata | `azione` (`chi`, `tipo`, `bersaglio`, `da`, `quanti`), `motivo`, risorse `prima` e `dopo` (`tempo`, `denaro`, `uomini`, `liberi`, `sospetto`), `effetto` e `rischio` promessi (testi di `Frasi`), poi l'esito vero: `variazioni` (`ab`, `faz`, `gr`, `causa`, `q`, `orig`), `coinvolti`, `scontro`, `scoperta`, `difesa` (vedi sotto) |
| `scatto` | ogni scatto dell'orologio | `voceDelParco` (T35): il sostegno arrivato davvero dalla voce del parco in quello scatto, sommato per isolato e fazione: lista di `isolato`, `fazione`, `parco` (da dove arriva), `sostegno` (la somma sulle persone, 3 decimali); vuota se non è arrivato niente |
| `evento` | quando un evento si apre | `evento`, `settimanaEvento`, `abitante`, `isolati`, `scelte` possibili |
| `scelta` | ogni scelta per un evento | `evento`, `scelta`, `motivo`, risorse `prima` e `dopo`, `effetto` e `rischio` promessi, esito vero come per `azione` |
| `rivale` | azioni nuove del rivale (da `Partita.Azioni`), dopo ogni scatto, azione e scelta, senza doppioni | `settimanaAzione`, `azione` (`da`: per gli uomini spostati, l'isolato da cui vengono; -1 se nuovi), `motivo`; per una Difesa fatta anche `difesa` (vedi sotto); rivale vivo 7: `perche`, il passo del suo turno in cui l'ha fatta (`Piano`, `Difesa`, `Risposta`, `Reazione`, `Conti`, `Crescita`, `Crediti`; assente per le mosse fuori dal turno). Sabotaggi, rinforzi, proposte e rotture della tregua sue sono azioni come le altre; le tue stanno nelle righe `azione`. Il resto dell'esito non è esposto dal nucleo: si ricava rigiocando |
| `voce` | voci nuove (`Partita.Voci`) | `fazione`, `isolato` (quello vero), `settimanaVoce`, `dallaSettimana`; rivale vivo 1d: `altro` (il secondo isolato credibile, o `null`) e `doppia` (se la voce ne nomina due) |
| `piano` | rivale vivo 1a: ogni piano nuovo del rivale | `piano` (`Prendere`, `Togliere`, `Difendere`, `Colpire`), `isolato`, `settimanaPiano`, `dallaSettimana`, `perche` (`Nuovo`, `NonFunziona`, `MeglioAltrove`, `Raggiunto`, `NonPiuPossibile`, `Scoperto`), `mancano`, `punteggio` |
| `trattativa` | rivale vivo 7: ogni proposta, tua o sua, con la risposta | `settimanaProposta`, `chi`, `proposta` (`Tregua`, `Scambio`, `Lasciare`), `isolato` e `suo` (gli isolati, -1 se non servono), `crediti`, `accettata`, `probabilita` (quella che aveva di passare) |
| `fatto` | rivale vivo 7: i fatti della partita (`Partita.FattiSituazioni`) | `settimanaFatto`, `fatto` (tra gli altri: `InformatoreScoperto`, `InformatoreFinito`, `TreguaFirmata`, `TreguaFinita`, `TreguaRotta`, `ScambioFatto`, `IsolatoLasciato`, `PropostaRifiutata`, `BancarottaDelRivale`, `OffertaAccettata`, `OperaAperta`; T64: `SceltaFatta` con `quanti` la scelta, `PoliziottoSenzaFinestra`, `DebitoPagato`, `DebitoNonPagato`, `AmicoHaParlato`, `FornitoreNuovo`), `fazione`, `isolato`, `abitante`, `quanti`. Gli informatori presi sono le tue azioni `Ascoltare` |
| `ripresa` | una volta, nella partita ripresa da «Riprendi» (fermento 6d), dopo le mosse rigiocate dal salvataggio | `mosse`: quante mosse (azioni, scelte e scatti) sono state rigiocate. Prima di questa riga il registro della partita ripresa contiene le stesse righe di una partita giocata (inizio, azioni, scelte, scatti, situazioni): si legge e si rigioca come le altre |
| `clic` | T60: a ogni clic su una riga di «Da guardare» o di «Che cosa posso fare» | `pannello` (`daGuardare` o `cosaPossoFare`), `riga` (il testo della riga), `azione` (il tipo, solo per «Che cosa posso fare»), `isolato` (o null). Il replay non lo legge |
| `esitoClic` | T60: subito dopo l'azione che il clic proponeva (fatta), o al clic successivo o prima dello scatto (non fatta) | `pannello`, `riga`, `settimanaClic`, `fatta`: per «Che cosa posso fare» un'azione fatta dello stesso tipo, per «Da guardare» un'azione fatta in quell'isolato, nella stessa settimana |
| `ordine` | T66: dopo ogni ordine a un gruppo (dopo le sue righe `azione`) | `come` (`lazo`, `isolato`, `ricordato`, `unoPerUno`, `misto`: come è stato scelto il gruppo), `azione` (il tipo), `persone` (a quante è stato dato), `fatte` (quante riuscite). Il replay non lo legge: le azioni stanno già nelle righe `azione` |
| `clicSettimana` | T66: prima di ogni scatto, e alla fine se la settimana ha clic | `mappa` (clic sulla mappa), `interfaccia` (clic su pannelli e pulsanti), `tasti` (tasti premuti, senza Maiusc, Ctrl e Alt), della settimana appena finita. Il replay non lo legge |
| `fine` / `interrotta` | una volta sola: a partita finita, oppure se si esce prima (nuova partita, chiusura del gioco, uscita da Play) | `esito`, `isolati` delle due fazioni, `durataReale` |

**`difesa`** (T32): com'è andata una Difesa, anche quella della scelta «Organizzare i vicini»; `null` per le altre azioni. Campi: `isolato`, `respinta` (vero se gli uomini del rivale nell'isolato erano più dei militanti), `uominiDelRivale`, `militanti` (contati prima del calo della paura, come nella regola), `difesoFinoA` (la difesa dell'isolato dopo l'azione: la nuova se riuscita; se respinta quella di prima, oppure una settimana già passata). È solo un'informazione: le partite registrate prima non hanno il campo, si leggono e si rigiocano lo stesso.

**Attenzione:** dopo uno scatto senza evento in attesa, la `situazione` contiene già le mosse del rivale. Se lo scatto apre un evento, il rivale agisce dopo la scelta, e le sue righe stanno tra la `scelta` e la sua `situazione`.

## Rigiocare
`RigiocaPartita.DaFile(percorso)`:
1. ricrea la partita con seme e impostazioni del file;
2. usa i `parametri` del file (T69): ogni valore che il codice conosce; le regole nuove che il file non ha restano spente (`ParametriDelFile.NuoviInerti`). Si ferma con un messaggio che dice quali parametri sono nuovi o tolti quando manca un parametro nuovo che conta o il file ne ha uno tolto che conta (per esempio «Nuovi in questo codice: CongedoPossibile (True), CreditiContributo (5).»), o quando il `rivale` in campo è un altro;
3. riesegue in ordine `azione`, `scelta` e `scatto`;
4. `StessaSituazione` confronta il risultato con l'ultima `situazione` del file.

Rivale ed eventi rifanno da soli le stesse mosse. Un cambio di numeri non ferma più il rigioco (T69); un cambio di regole nel codice sì, se cambia le mosse.

**Partite registrate prima delle regole dei crediti (T31).** Le partite registrate prima del congedo e dei contributi non si rigiocano più: al rigioco mancano `CongedoPossibile` e `CreditiContributo` e il rigioco si ferma con il messaggio. È previsto: con i contributi le stesse mosse darebbero un'altra partita. Le azioni `Congedare` finiscono nel registro come le altre (`tipo`: `Congedare`).

**Partite registrate prima del Quartiere vivo (T34, T35).** I file vecchi si leggono ancora (i campi nuovi mancano e basta), ma non si rigiocano: al rigioco mancano `QualitaEMerito`, `PizzoImpoverisce`, `ParcoPossibile`, `ParcoDelRivale`, `VoceDelParco` e gli altri valori del Quartiere vivo, e il rigioco si ferma con il messaggio. È previsto: con le regole nuove le stesse mosse darebbero un'altra partita (un test lo controlla con un file di prima ricostruito).

**Partite registrate prima del Quartiere in fermento (T41–T47).** I file vecchi si leggono ancora, ma non si rigiocano più: al rigioco mancano i parametri nuovi (caselle, attività, lavori, persone, situazioni, uomini legati agli isolati e gli altri) e il rigioco si ferma con il messaggio. È previsto: con le regole nuove le stesse mosse darebbero un'altra partita.

**Il salvataggio non è il registro (fermento 6d).** «Riprendi» usa un file suo, `Salvataggio/partita.jsonl` in `Application.persistentDataPath` (o la cartella data con `-salvataggio`), mai in `Partite/` e scritto anche con il registro spento. Contiene i parametri e una riga per azione, scelta e scatto; riprendere rigioca quelle mosse. Riprendere usa i parametri del file (T69) e la partita continua con quelli, anche nelle anteprime e nei testi. Un salvataggio di un'altra versione (formato diverso, o un parametro nuovo o tolto che conta) dà un messaggio e non si riprende. È provvisorio (T47). T66: anche una riga `gruppi` (i gruppi ricordati, liste di id; vale l'ultima); un salvataggio senza si riprende senza gruppi.

Il confronto usa i totali (isolati, uomini, seguaci, piegati), non i valori di ogni persona. I test confrontano anche quelli, partita contro partita.

## Peso
Una partita da 52 settimane con circa 10 azioni a settimana pesa intorno ai 400–450 KB.
Esempio misurato: seme 11, vittoria alla settimana 43, 364 KB, 813 righe.
