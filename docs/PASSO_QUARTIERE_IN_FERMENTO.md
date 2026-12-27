# Passo "Quartiere in fermento"

Testo della richiesta di Tommaso (27 dicembre 2026), copiato com'è. Si rilegge all'inizio di ogni parte. In fondo: la lista di che cosa è fatto.

---

Questo è il passo più grosso finora: voglio molte più cose da fare, più situazioni e un terzo modo di giocare, **l'imprenditore**. Ho scelto io le voci da un elenco. L'equilibrio lo tariamo dopo, giocando: qui conta che tutto funzioni, si capisca e si possa provare.

**Prima di tutto**
- Parti da `main` a `a0bb494` (T36–T40, V83–V101): sei regole del costruire tutte accese, build `4226cbd`. Il lavoro va bene, tranne le correzioni della parte 0.
- Salva questo testo in `docs/PASSO_QUARTIERE_IN_FERMENTO.md` e **rileggilo all'inizio di ogni parte**: è lungo e non voglio che si perdano pezzi. Tieni lì una lista di che cosa è fatto.
- **Dammi il piano in punti e aspetta la mia conferma.** Nel piano voglio: le contraddizioni che trovi con il codice, le regole che cambieresti, e come organizzi la barra delle azioni (sotto). Poi vai fino in fondo da solo.

**Come lavorare**
- Ramo `quartiere-in-fermento`, le parti da 0 a 6 in ordine. Ogni parte contiene regole nel nucleo, grafica, testi, guida e test, e finisce con commit e push. Tre build: dopo la parte 2, dopo la parte 4, alla fine.
- Ogni voce ha un interruttore in `ParametriSimulazione`, acceso per difetto. Con tutti spenti la partita è identica a quella di prima. I numeri qui sotto sono valori di prova e stanno tutti lì.
- Le regole senza fonte sono [inventata per il gioco]. Per ogni sorteggio nuovo usa un generatore a parte ricavato dal seme.
- Ogni azione nuova ha costo, effetto e rischio scritti prima di usarla, l'anteprima uguale all'esito e il motivo quando è spenta. Dove c'è un sorteggio, l'anteprima dice la probabilità e i due esiti.
- Fermati prima della fine solo se una regola è in contraddizione con il codice in un modo che cambia il gioco, se una misura già nota non torna con tutto spento, o se l'Editor di Taito è aperto. Per i dubbi piccoli scegli tu e segnalali alla fine.
- Non toccare le build esistenti né i file in `Partite/`. Non chiudere processi Unity di altri progetti.

**La barra delle azioni.** Con tutte queste voci non può restare una fila sola. Dividila in gruppi: **Persone**, **Isolato**, **Affari**, **Uomini**. Ciò che si costruisce sta nel menu delle caselle, non nella barra. Restano a portata di un clic le azioni che uso di più. Non si mostrano le azioni impossibili per come sto giocando, per esempio quelle con gli uomini se non ne ho mai avuti: stanno in un "altro" che le spiega.

---

## Parte 0. Correzioni al passo appena finito

1. **La quota alta non deve essere la mossa migliore.** Le misure dicono perché lo è: la tengo alta, la gente chiede di abbassarla, la abbasso e prendo +8 lì e +4 accanto, poi ricomincio (circa 7 volte a partita, attivista contro attivista da 28,0 a 42,7%). Senza le richieste la quota alta da sola non vince di più (24,7%). Quindi non rincaro la quota, tolgo il premio: **abbassare la quota su richiesta non dà sostegno**, né lì né accanto, e si evita solo la penalità. Dopo, in quell'isolato la quota alta non si può rimettere per 8 settimane. Vale anche se la abbasso mentre la richiesta è aperta. Le altre richieste restano come sono. Rimisura su 300 semi: "sempre alta" deve stare entro 5 punti da "sempre normale" in tutti e due gli incontri dell'attivista. I numeri nuovi sono la base delle misure della parte 5.
2. **Il menu del lotto copre l'isolato** di cui parla ed è già lungo con 7 voci; con le novità non ci starebbe. Rifallo così: una riga breve per edificio (icona, nome, costo più basso, motivo se è spento); scelto l'edificio, si aprono sotto le versioni (piccolo o intero, con i vicini o a pagamento) con tempo, mantenimento ed effetto. Sta di lato e lascia visibili l'isolato e i confinanti, a 1600×900 e 1920×1080. Puntando una versione, sull'isolato si vede in trasparenza dove andrebbe.
3. **Il riquadro della richiesta dopo una promessa** dice ancora "se la ignori: sostegno −8": deve dare i numeri della promessa mancata (−16, coesione −10, limite per 16 settimane).
4. **Il bilancio** avrà molte righe in più: raggruppa per isolato, con i totali sempre in vista e le righe che si aprono. L'obiettivo della partita non deve finire fuori dallo schermo quando è aperto.
5. Mancano le schermate di **clinica, scuola, posto di polizia, edificio chiuso** e della barra a 1600×900 con il saldo: falle, guardale e correggi ciò che non si riconosce.

---

## Parte 1. Caselle, demolizioni, negozi e attività

**1.0 Caselle, edifici interi e piccoli** [ispirata a: SimCity, le zone di taglia diversa]
- Il fondo di ogni isolato si divide in **4 caselle in fila**. I 2 lotti di oggi diventano 2 caselle ciascuno. Un edificio **intero** occupa le 2 caselle di una metà, uno **piccolo** ne occupa una. Come oggi (V101) scelgo il posto cliccando una casella: il piccolo va lì, l'intero prende tutta quella metà. Se la metà non è libera il menu dice perché e quale lo è. Senza casella indicata (rivale) si riempiono prima le metà già iniziate, così gli interi trovano spazio. Con la regola spenta restano i 2 lotti: ciò che occupa 1 o 2 caselle ne prende uno, il supermercato tutti e due.
- Hanno la versione piccola: **parco, ambulatorio, scuola, centro sociale, campo sportivo, mensa**. Non ce l'hanno la clinica (nasce solo da un ambulatorio intero), il posto di polizia e il covo, che restano interi.
- Il piccolo costa la **metà** in crediti, tempo, settimane di cantiere e mantenimento, e ha **metà effetto**, anche sui confinanti. Costi, tempo e mantenimento si arrotondano per eccesso all'intero: tanti piccoli convengono un po' meno di uno intero, ma lasciano più scelta. Gli effetti non si arrotondano. Dove l'effetto è una soglia o una frequenza: ogni 4 settimane invece di 2 e al massimo 3 legami per il centro, 57 invece di 50 per la socievolezza alle assemblee della scuola, al massimo 2 isolati per i legami del campo. La voce del parco dipende già dal merito: non dimezzarla una seconda volta.
- Restano **un solo edificio per tipo** in ogni isolato, piccolo o intero, e le 3 persone che mi seguono per farlo con i vicini.
- **Ampliare** un piccolo in intero: l'altra metà del costo e del tempo, se la casella accanto è libera. Intanto il piccolo funziona.
- **Richieste degli abitanti:** un edificio piccolo la esaudisce a metà (sostegno +4 lì e +2 accanto) e la chiude. Il pulsante lo dice prima.
- I rivali fanno l'intero se se lo possono permettere, altrimenti il piccolo.
- **Sulla mappa** il piccolo si riconosce dalla taglia e ha gli stessi segni dell'intero. Il menu mostra le due versioni una accanto all'altra. Quattro edifici piccoli in fila devono restare distinguibili, senza coprire le persone.

**1.0b Demolire costa e lascia disordine.** Aggiorna la demolizione che c'è già (1 mezza giornata, sostegno −3): ora costa anche **10 crediti**, 5 per un piccolo. Le caselle si possono riusare subito, ma finché restano vuote lì c'è un'**area di macerie**: ambiente dell'isolato −4 per un intero e −2 per un piccolo. Sparisce quando ci costruisco qualcosa, dall'inizio del cantiere, o quando la faccio sgomberare con "Illuminare e ripulire" (2b). Sulla mappa: terra smossa, detriti bassi e una rete, ben diversa da un cantiere, che ha il numero delle settimane. Vale anche per le attività mie, per gli edifici presi al rivale e per il rivale. I posti vuoti all'inizio della partita non sono macerie. Se chiude un negozio indipendente, la casella resta vuota senza macerie.

**1a. Negozi che nascono e chiudono da soli** [ispirata a: SimCity]
- Si parte con 3 negozi in isolati diversi, a caso. Un negozio occupa **una casella** e ha un **gestore**, un abitante con nome e volto. L'evento del pizzo al negoziante sceglie un gestore, se ce n'è uno adatto.
- Dove la qualità resta almeno 60 per 4 settimane apre una **bancarella** (nessuna casella, una sola per isolato). Dopo altre 4 settimane buone diventa negozio, se c'è una casella libera. Se intanto le occupo tutte io, resta bancarella. Dove la qualità resta sotto 35 per 4 settimane, uno chiude. Dove si paga il pizzo non ne aprono.
- Un negozio indipendente rende a chi tiene l'isolato **3 crediti** a settimana, **6** se lì c'è il pizzo. La quota non c'entra.
- Guarda come si distribuisce la qualità: se in una partita ne nascono meno di 2 o più di 6, sposta le due soglie.

**1b. Attività mie.** Due rami con tre livelli ciascuno, in ogni isolato **non del rivale**. Al massimo due mie attività per isolato.

| Ramo | Livello | Costo | Quando | Pronta dopo | Caselle | Posti | Rende a settimana |
|---|---|---|---|---|---|---|---|
| Commercio | Bancarella | 25 + 1 mezza giornata | subito | 1 scatto | 0 | 1 | 3 × (0,5 + ricchezza/100) |
| | Negozio | 50 + 2 | bancarella aperta da 4 settimane | 2 | 1 | 2 | 8 × (0,5 + ricchezza/100) |
| | Supermercato | 150 + 2 | negozio aperto da 5 settimane | 3 | 4 | 5 | 22 × (0,5 + ricchezza/100) |
| Artigianato | Bottega | 25 + 1 | subito | 1 | 0 | 1 | 3 |
| | Laboratorio | 50 + 2 | bottega aperta da 4 settimane | 2 | 1 | 2 | 7 |
| | Officina | 100 + 2 | laboratorio aperto da 5 settimane | 3 | 2 | 4 | 17 |

- La resa è già tolti gli stipendi e si riduce in proporzione ai **posti vuoti**. Mentre si ingrandisce, il livello di prima continua a funzionare.
- **Comprare** un negozio indipendente: 60 crediti e 2 mezze giornate. Il gestore resta e lavora per me.
- Il supermercato vuole tutte e 4 le caselle, compresa quella del negozio da cui cresce.
- L'officina toglie 10 all'ambiente dell'isolato.
- **Crisi:** il commercio con ricchezza sotto 30; tutte le attività nei due isolati di "Chiude la fabbrica" per 8 settimane. In crisi rendono 0 e perdono 0, 2 o 8 crediti a settimana secondo il livello del commercio (0, 2 o 6 l'artigianato).
- Se il rivale prende l'isolato l'attività resta mia, ma con la banda rivale paga il pizzo: un terzo della resa va a lei e non si può ingrandire. Con l'attivista rivale continua senza crescere.
- Vendere un'attività mia: metà di quanto è costato il suo ultimo livello, 1 mezza giornata.

**1c. "Lavora per te".** È la terza posizione di una persona, oltre a chi mi segue e a chi si piega.
- **Assumere:** 1 mezza giornata, una persona dello stesso isolato, se c'è un posto libero. Chi lavora per me conta per il 60% e il 40% dell'isolato. Se segue o teme il rivale è diviso. Se mi segue anche, conta una volta sola e vale come chi mi segue.
- **Clienti:** con un'officina o un supermercato, 1 mezza giornata e poi 3 crediti a settimana a testa, al massimo 4 per attività. Contano come chi lavora per me finché li pago.
- Chi perde il posto prende rancore +10 e non conta più. Licenziare è possibile, gratis.
- Chi lavora per me senza seguirmi **non** conta per il passaparola, per i militanti e per la quota. Conta invece per non essere "abbandonato" e per la vittoria. Se vinco soprattutto così, il finale lo racconta: un quartiere che lavora per me.
- Sulla persona: corpo bianco con grembiule azzurro se lavora per me, borsa azzurra se è cliente. Per il rivale lo stesso in arancio.

**1d. Il supermercato soffoca i piccoli** [ispirata a: Jia 2008]. Nel suo isolato e nei confinanti bancarelle e negozi, anche miei, rendono la metà. Quelli indipendenti chiudono dopo 4 settimane se la qualità dell'isolato è sotto 60. Dove uno chiude per questo: coesione −5 e sostegno verso il padrone −5. Le vetrine vicine si spengono.

**1e. Scioperi e bancarotta**
- **Sciopero** [ispirata a: Granovetter 1978]: succede in un'attività con almeno 2 dipendenti quando più di metà ha rancore verso di me oltre la propria prudenza. Resa zero e nessuno conta, finché decido: pagare 10 crediti a testa · chiudere una settimana e ascoltarli (rancore −10) · mandare un uomo (paura +15, rancore +20, sospetto +10). Lavorare porta il fondo del rancore a 10 in officina e a 15 al supermercato. Ogni settimana di crisi dà +5 di rancore ai dipendenti.
- **Bancarotta**, sconfitta nuova: per 4 settimane di fila non riesco a pagare le uscite fisse, se ho almeno un'attività o un prestito. Il bilancio lo dice dalla prima settimana.

**1f. Attività di copertura.** Se incasso il pizzo da qualche parte, ogni mia attività mi dà sospetto +1 a settimana. Posso segnarne una come **copertura**: rende 4 crediti in più e dà un altro +1 di sospetto. Con una retata o una denuncia contro di me resta chiusa 4 settimane.

**1g. Prestiti.** Uno per volta, non nelle ultime 12 settimane. Le rate stanno nelle uscite del bilancio.
- **Banca:** serve almeno un isolato mio. 100 crediti subito, 12 rate da 10. Se salto due rate, si prende la mia ultima attività; se non ne ho, sostegno −5 nei miei isolati e niente più prestiti.
- **Strozzino:** sempre disponibile. 100 crediti subito, 10 rate da 15. Ogni rata saltata aggiunge 5 crediti alle successive e porta una minaccia: sostegno −5 nel mio isolato di casa. Se il rivale è la banda, lo strozzino è un suo uomo: le rate vanno a lei e la minaccia dà anche paura di lei +10 lì.

**Sulla mappa:** negozi con la tenda a righe rosa, artigianato con il tetto a denti di sega, più grandi a ogni livello, con cantiere, aperto e chiuso ben distinti e la bandierina del padrone. Bancarella e bottega stanno sul marciapiede. Mai azzurro né arancio sugli edifici, tranne la bandierina. Il clic su un'attività apre una scheda: posti, chi ci lavora, resa e perché, ingrandire, assumere, vendere. La vista Soldi e il Bilancio comprendono attività, clienti e rate.

---

## Parte 2. Edifici, lavori e azioni

La tabella dà i numeri degli edifici **interi**.

**2a. Edifici nuovi.** Stesse regole di spazio, mantenimento, chiusura e passaggio di mano del passo precedente. "Con i vicini" richiede sempre 3 persone lì che mi seguono.

| Edificio | Con i vicini | A pagamento | Pronto dopo | A settimana | Effetto |
|---|---|---|---|---|---|
| **Centro sociale** | 40 crediti + 4 mezze giornate | 120 + 1 | 4 scatti | 5 | ogni 2 settimane nasce un legame tra due persone dell'isolato, o di un confinante, che non si conoscono (al massimo 6). Le assemblee lì danno 3 punti in più a chi viene |
| **Campo sportivo** | 30 + 4 | 100 + 1 | 3 | 3 | quando apre nasce un legame con ogni isolato confinante. +1 di sostegno a settimana per chi tiene l'isolato, a chi ha socievolezza almeno 50. Una banda che tiene quell'isolato può avere 2 uomini in più invece di 3 (parte 5) |
| **Mensa popolare** | 20 + 4 | 80 + 1 | 2 | 6 | solo con ricchezza sotto 45. Fondo della salute +10, sommato a quello dell'ambulatorio. Fondo del rancore verso chi tiene l'isolato −10. Se la ricchezza torna sopra 45 resta aperta |
| **Covo** (solo in un mio isolato) | non si può | 60 + 1 | 2 | 4 | servono 2 uomini lì. Tre uomini in più nel limite (parte 5), paura di me +1 a settimana nei confinanti che non sono miei, sospetto +1 a settimana. Una denuncia contro di me vale 10 in più. Non può stare con il posto di polizia |

**2b. Illuminare e ripulire** un mio isolato: 15 crediti e 1 mezza giornata, nessuna casella. Sgombera anche le macerie. Ambiente +10 per 6 settimane, paura di tutti −5 subito. Si può rifare quando finisce. L'aspetto dell'isolato migliora finché dura.

**2c. Festa di quartiere:** 40 crediti e 3 mezze giornate, in un isolato dove almeno 3 persone stanno con me, una volta ogni 6 settimane per isolato. Vengono gli abitanti lì che mi conoscono, più i loro conoscenti dei confinanti con socievolezza almeno 50. Sostegno +6 (con testardaggine), coesione +5, due legami nuovi. Se la banda rivale ha uomini lì, 50% che la rovini: metà effetto e paura +5. Se c'è l'attivista rivale, chi viene dà +2 anche a lui.

**2d. Volantini:** 10 crediti e 1 mezza giornata su un isolato intero, una volta ogni 3 settimane per isolato. Sostegno +2 (con testardaggine) a chi non sta con il rivale, ma **mai oltre 40**: un volantino incuriosisce, non convince. Chi ha socievolezza almeno 50 da allora mi conosce.

**2e. Collaboratore:** affido un isolato a una persona che ci vive, un mio militante o uno che lavora per me. 1 mezza giornata per nominarlo, poi 5 crediti a settimana. Al massimo 3 in tutto, e non più di uno ogni due isolati miei arrotondati per eccesso (uno anche se non ne ho). Non usa il mio tempo e segue un ordine che cambio quando voglio:
- **Convincere:** parla ogni settimana con 2 persone, con metà effetto.
- **Difendere:** paura del rivale −3 a settimana lì, e lì l'intimidazione fa metà effetto.
- **Aiutare:** ogni 2 settimane un aiuto da 20 crediti a chi è più vicino a seguirmi, solo se me ne restano almeno 40.
Se smette di stare con me, l'incarico finisce. Sulla mappa si riconosce, e la cronaca racconta che cosa ha fatto.

**2f. Far incontrare due persone:** 1 mezza giornata, una volta a settimana. Tutte e due mi conoscono, almeno una sta con me, stanno nello stesso isolato o in due confinanti e non si conoscono ancora. Nasce un legame che resta. Nessuno supera 8 conoscenti, neanche con centro, campo e feste. L'anteprima dice se il passaparola ne arriva a qualcuno. La scelta della seconda persona si fa sulla mappa, nella vista Legami, che si apre da sola.

**2g. Portare via un uomo alla banda rivale:** 30 crediti e 2 mezze giornate, una volta ogni 4 settimane, dove ha uomini e almeno una persona mi segue. 60%: perde quell'uomo, che passa con me se ho posto e se ho già avuto uomini, altrimenti lascia il quartiere. 40%: imboscata, cioè perdo un uomo se ne ho lì, altrimenti paura +15 a chi mi segue lì.

**Build 1.** Prima di farla, controlla da te le schermate a 1600×900 e 1920×1080 in tutte le viste con un isolato pieno: quattro edifici piccoli, bancarella, persone e targa devono restare leggibili.

---

## Parte 3. Le persone

**3a. Caratteri.** Ogni persona ne ha al massimo uno, sempre visibile nella scheda con una frase e un'icona piccola. Il 28% non ne ha, gli altri sei sono al 12% ciascuno.

| Carattere | Che cosa funziona meglio | Che cosa funziona peggio |
|---|---|---|
| **Altruista** | se aiuto o faccio un favore a un suo conoscente, su di lui vale doppio | se intimidisco un suo conoscente, il suo rancore è doppio |
| **Ambizioso** | se lo assumo, sostegno +10; da collaboratore rende la metà in più | Parlare × 0,75 |
| **Brontolone** | merito e richieste esaudite valgono doppio | Parlare × 0,5; cali di sostegno per richieste ignorate e merito negativo doppi |
| **Orgoglioso** | Parlare × 1,25 | Aiutare e favori × 0,5; se lo intimidisco, paura metà e rancore doppio |
| **Festaiolo** | assemblee, feste e volantini × 1,5 | Parlare × 0,75 |
| **Riservato** | Parlare × 1,5 | assemblee, feste e volantini × 0,5 |

Valgono allo stesso modo per il rivale.

**3b. "Perché non ti segue"** [ispirata a: OpenSim, giudizio come indole × contesto × vincoli]. Nella scheda di chi non sta con me, tre righe brevi con dati veri: **com'è** (tratti e carattere), **che cosa ha intorno** (uomini, conoscenti che seguono qualcuno, qualità dell'isolato), **che cosa ha da perdere** (negozio, posto di lavoro, paura). Poi una riga "Con lei funziona": una o due azioni adatte, prese dalle anteprime del nucleo. Per chi mi segue la stessa scheda dice perché, e che cosa potrebbe farmelo perdere.

**3c. Chi ha paura non dice che cosa pensa.** Il sostegno verso di me di chi teme il rivale almeno 50 appare come un intervallo largo 30 ("tra 45 e 75"), che non sia centrato sul valore vero. Dopo che gli ho parlato o l'ho aiutato vedo il numero esatto per 4 settimane. È **solo quello che vedo**: le regole usano il valore vero. Intanto la persona appare come chi si piega, con un "?", la targa dice quanti sono incerti, e anteprime, medie e vista Consenso non devono svelare il numero. Un'opzione nel menu la spegne.

---

## Parte 4. Situazioni

**Ritmo.** Un evento a caso ogni 4–6 settimane invece di 6–8, uno solo a settimana, nessuno nelle ultime 3. La finestra non deve coprire l'isolato di cui parla. Le scelte gratuite ci sono sempre.

| Evento | Quando | Scelte |
|---|---|---|
| **Influenza** | un isolato con salute sotto 35, senza clinica lì o accanto | curare tutti (40 crediti, 20 con un ambulatorio lì: salute +15) · chiedere ai vicini (3 mezze giornate: salute +8, coesione +3) · aspettare (salute −10, e dopo 2 settimane anche nei confinanti sotto 45) |
| **Il lotto conteso** | un mio isolato con una bancarella indipendente e una metà libera (2 caselle), senza parco | parco a metà prezzo, cantiere subito (sostegno del gestore −10) · negozio subito (sostegno degli altri −3) · non decidere (coesione −5) |
| **I negozianti contro il supermercato** | quando ne inizio uno e ci sono negozi indipendenti lì o accanto | andare avanti · accordo (rende un quarto in meno, non soffoca nessuno) · comprare i loro negozi (60 crediti l'uno) |
| **Incendio** | un edificio o un'attività in un mio isolato | riparare subito (40% del costo) · con i vicini (3 mezze giornate, 3 persone che mi seguono) · lasciarlo chiuso; il pulsante Ripara resta |
| **Blackout** | un mio isolato e un confinante, 2 settimane: tutto chiuso, ambiente −10 | squadra privata (30 crediti: torna subito) · organizzare i vicini (2 mezze giornate: coesione +5) · aspettare (sostegno −3) |
| **Il poliziotto chiude un occhio** | 2 settimane dopo che la banda rivale ha corrotto il posto | denunciare (1 mezza giornata, serve un testimone: sospetto suo +20, posto pulito) · pagare di più (60 crediti: il posto torna a funzionare) · lasciar correre |

**Corrompere il posto di polizia** (azione per chi ha almeno 2 uomini): 80 crediti e 1 mezza giornata. Per 8 settimane il posto non fa effetto contro di me. Ogni settimana il 10% di essere scoperto: sospetto +20 e il posto torna pulito.

**Elezioni di quartiere.** A metà partita, annunciate 4 settimane prima con il conto sulla mappa. Nelle 4 settimane di campagna feste, assemblee e volantini valgono metà in più, per me e per il rivale. Votano tutti: chi segue, chi lavora e chi si piega vota per quella parte; chi si piega dove c'è un posto di polizia funzionante vota libero. Divisi e indecisi votano per chi sostengono di più, se arriva a 30, altrimenti si astengono. **Chi vince:** 100 crediti, e per 8 settimane i suoi edifici costano la metà. A pari voti non vince nessuno. Il risultato si vede isolato per isolato. Prima del voto mostra solo una stima, senza svelare chi è incerto.

**Storie delle persone.** Episodi legati tra loro, con abitanti veri che si ricordano che cosa ho scelto. Una sola storia aperta per volta, 3 momenti a distanza di 3–5 settimane, ognuno con 3 scelte; un momento prende il posto di un evento a caso. Se un protagonista non può più andare avanti, la storia si chiude con una frase.
1. **Il negoziante minacciato** (con la banda rivale). Il gestore riceve una visita; poi gli rompono la vetrina; infine testimonia, cede o se ne va, secondo l'aiuto ricevuto. In gioco: il negozio, il suo sostegno e quello dei suoi conoscenti, un testimone valido per la denuncia.
2. **Due famiglie in lite.** Due persone che si conoscono litigano; l'isolato si divide; infine fanno pace, si ignorano o una se ne va con l'altra parte. In gioco: il legame tra loro, coesione, sostegno di tutte e due.
3. **Chi cerca lavoro.** Una persona in difficoltà chiede una mano; riceve un'offerta dagli uomini della banda o dal rivale; infine diventa un mio uomo, un dipendente, un militante, oppure passa di là. In gioco: una persona che sta con me o contro di me.

Scrivi tu i testi, brevi e realistici, e gli effetti: ogni momento sposta circa quanto uno degli eventi di oggi, e nessuna scelta è sempre la migliore. Metti la tabella delle tre storie nel piano, così la vedo prima.

**Build 2.**

---

## Parte 5. Rivali ed equilibrio

**5a. Uomini legati agli isolati.** È la soluzione definitiva che sostituisce la soglia di crediti per reclutare (V55, V63). Vale per me e per il rivale: al massimo **3 uomini, più 3 per ogni isolato tenuto** (2 dove c'è un campo sportivo, 3 in più con un covo). Chi supera il limite perdendo isolati perde un uomo a settimana, prima tra quelli liberi. La banda rivale recluta un uomo a settimana se è sotto il limite e dopo gli restano gli stipendi di 4 settimane (8 a difficoltà bassa, 2 a difficoltà alta).

**5b. Reazione più forte quando sto per vincere.** Da **4 isolati miei** il rivale lo annuncia; a 5 mette **tutto il suo tempo e i suoi crediti** sul mio isolato più debole, prima di ogni altra priorità tranne nascondersi e spegnere una rivolta. La banda può anche fare una punizione a settimana lì. L'attivista fa assemblea, poi festa o volantini, poi parla. Niente tempo o crediti regalati: usa le stesse regole mie. Il pannello del rivale lo dice.

**5c. Il rivale usa le novità**, con gli stessi costi e un cantiere alla volta.
- **Attivista rivale:** centro sociale e mensa dopo ambulatorio e scuola, dove servono; volantini nell'isolato che ha annunciato; festa quando ha i crediti; un collaboratore da 3 isolati in su; ripara gli incendi. Non apre attività, ma incassa dai negozi indipendenti. La sua assemblea dove ho dipendenti fa **sindacato**: rancore verso di me +10 a quelli che partecipano. Se ho uomini, può portarmene via uno.
- **Banda rivale:** un covo; una bottega o una bancarella nei suoi isolati, usata come copertura; pizzo sulle mie attività nei suoi isolati; rovina le feste; corrompe il posto di polizia se le dà fastidio.
- Le sue mosse nuove compaiono nella cronaca e, quando si allarga, nelle voci come oggi.

**5d. Misure**, in `Misure/fermento/`, 300 semi, difficoltà 10, in parallelo. Sei incontri: attivista, banda e **imprenditore**, ognuno contro i due rivali. Copioni aggiornati che usano le novità, più uno **misto** (attivista che apre attività).
1. Tutto spento, parte 0 compresa: deve tornare la base di oggi (tutto insieme: attivista contro banda 75,0%, banda contro banda 29,0%, attivista contro attivista 42,7%, banda contro attivista 63,7%). Poi la base nuova, con la sola parte 0. Poi tutto acceso, e tutto acceso meno un gruppo per volta: edifici piccoli e macerie, attività, edifici nuovi, azioni nuove, caratteri, eventi e storie, uomini e reazione.
2. Per ogni incontro: vittorie con il margine, come finisce, quando arriva il primo e il quinto isolato, crediti fermi alla fine, quote delle azioni (Parlare soprattutto), che cosa si costruisce, scioperi, bancarotte, eventi, elezioni vinte.
3. Controlla che nessuna di queste sia la scelta sempre migliore: solo commercio, solo artigianato, misto, volantini ovunque, un collaboratore in ogni isolato, lo stesso edificio sempre per primo, solo edifici piccoli, solo interi, quota sempre alta.
4. **Costruire deve convenire un po'.** Oggi chi costruisce fa tra −3 e +1 punti rispetto a chi non lo fa. Misura di nuovo il vantaggio: cerco tra 0 e +10. Se resta sotto zero, dimmi quale edificio pesa di più e perché, e puoi usare una delle correzioni qui sotto. Controlla anche che i copioni della banda costruiscano davvero: nelle ultime misure non costruivano mai.

**Limiti.** L'obiettivo resta 25–75%, ma per ora accetto 20–80% e voglio **giocare con tutto acceso**. Se un incontro è fuori da 20–80, puoi fare **due giri** di correzione, cambiando al massimo tre numeri in tutto. Se resta fuori, lascia acceso e segnalalo in cima al riassunto. Spegni una novità solo se porta sotto il 10% o sopra il 90%, o se rompe qualcosa. Attenzione ad attivista contro banda, che era già vicino al massimo, e al misto, che rischia di avere il meglio di due strade.

---

## Parte 6. Capire, seguire, riprendere

**6a. Obiettivi guidati.** Uno alla volta, in un riquadro piccolo: fai parlare 3 persone con te, prendi il primo isolato, costruisci qualcosa, apri un'attività, usa la vista Influenze, e così via, circa 10. Ognuno dice perché serve e indica dove cliccare. Si adattano a come gioco: a chi usa gli uomini non chiedono assemblee. Nessun premio che cambi l'equilibrio. Si possono saltare o spegnere, e il gioco lo ricorda.

**6b. Avvisi cliccabili.** Una lista breve, al massimo 5, con le cose che aspettano una decisione o stanno per andare male: richiesta in scadenza, isolato vicino alla perdita, crediti che non basteranno, posto di lavoro vuoto, cantiere finito, edificio rotto. Un clic porta sul posto. Un avviso sparisce quando il problema è risolto o lo chiudo io. Non deve ripetere la cronaca.

**6c. Grafici.** Isolati, crediti, sostegno medio, persone con me, miei e del rivale, settimana per settimana, con segnati gli eventi grossi. Si aprono durante la partita e a fine partita. Alla fine aggiungi i tre momenti che l'hanno decisa, con la causa.

**6d. Salvare e riprendere.** Un salvataggio automatico a ogni scatto e a ogni scelta, più "Salva ed esci" e "Riprendi" nel menu. Puoi usare il rigioco dalle mosse registrate, che c'è già, ma con un file suo, separato da `Partite/` e indipendente dal registro acceso o spento. Riprendere deve dare esattamente la stessa partita, anche a metà settimana e con un evento aperto, in meno di 2 secondi alla settimana 52. Se il file viene da un'altra versione del gioco, un messaggio chiaro e niente errori. Il registro della partita ripresa deve restare leggibile. Dichiara che cosa di questa scelta è provvisorio.

**6e. Suoni e musica.** Suoni brevi e discreti **generati dal codice**, così non servono file né licenze: azione riuscita, azione rifiutata, isolato preso, isolato perso, cantiere finito, evento, avviso, crediti. Un sottofondo leggero, sempre generato. Nel menu: volume di effetti e musica, e muto. Il gioco lo ricorda. È un **workaround**: la soluzione definitiva sono suoni e musica scelti, quindi tieni i nomi dei suoni separati da come sono fatti.

---

## Chiusura
- Test: anteprima uguale all'esito per ogni azione nuova, soldi che non bastano, isolato che passa di mano con attività e collaboratori dentro, dipendente che segue o teme il rivale, caselle piene, ampliare con la casella accanto occupata, macerie che spariscono, limite di 8 conoscenti, sciopero, bancarotta, prestiti, elezioni in parità, storie interrotte, salvataggio e ripresa, limite degli uomini. Una partita si rigioca identica.
- Guida del giocatore, cronaca, registro e rigioco conoscono tutto. La guida ha una pagina per ognuno dei tre modi di giocare. Le partite registrate prima non si rigiocano più: è previsto, scrivilo.
- Tempo per fotogramma prima e dopo, con il quartiere pieno.
- `docs/DECISIONI.md` e `docs/REGOLE_PRIMO_PEZZO.md` aggiornati. Commit in italiano, `git pull --rebase`, push. Alla fine unisci su `main`, anche se qualche novità è rimasta spenta. Fermati senza unire solo se con tutto spento qualcosa non torna.
- **Build 3** in una cartella nuova; `Gioca.bat` apre l'ultima.
- **Riassunto finale:** prima ciò che è fuori dai limiti o rimasto spento, poi la tabella delle misure, le schermate (attività a ogni livello, isolato con quattro edifici piccoli, macerie, scheda della persona, ogni evento nuovo, elezioni, grafici, avvisi, obiettivi), le scelte fatte da te e i workaround aperti. Poi fermati.

---

## Piano confermato (27 dicembre) e correzioni di Tommaso

Confermati: le letture dei punti 1–7 del piano (uomini non sono abitanti: «diventa un mio uomo» = +1 uomo e la persona resta e mi segue, «se ne va» = chiude o passa all'altra parte e resta lì; rete dei conoscenti modificabile con limite 8; incerti contati a parte; il gestore è la sua pedina con un segno e il nome; la mensa si somma all'ambulatorio come eccezione a V86; l'imprenditore è un modo di giocare, senza scelta nel menu e senza rivale imprenditore; un generatore a parte per ogni sorteggio nuovo), il menu del lotto nella colonna di destra, la barra a quattro gruppi con «altro», le tre storie del piano.

Correzioni:
1. **Quota alta (0.1).** Se "sempre alta" resta oltre 5 punti sopra "sempre normale", prova una volta sola ad abbassare il limite del sostegno da 80 a 75 (con il merito da 90 a 85), soltanto per la quota alta, e rimisura. Se non basta, vai avanti e scrivilo in cima al riassunto.
2. **Barra.** Al massimo 5 azioni visibili per gruppo, anche quando "altro" si svuota: a 1600×900 deve stare su una fila sola. Quando un'azione serve ed è possibile, la trovo comunque nella scheda della persona o dell'isolato, sotto "Fai subito". Ciò che sta in "altro" si può usare da lì se è possibile. Le azioni che oggi hanno un tasto lo tengono anche dentro "altro". Per chi ha uomini, i 5 visibili del gruppo Uomini sono Reclutare, Presidiare, Intimidire, Pizzo e Silenzio.
3. **Attività fuori dai miei isolati.** Il menu delle caselle deve aprirsi anche negli isolati di nessuno: lì mostra solo le attività, e i servizi spenti con il motivo. Bancarella e bottega, che non occupano caselle, stanno anche in quel menu.
4. **Chi lavora per me e si piega a me** vale come "lavora per te" e quindi non paga il pizzo. L'anteprima di Assumere lo dice.
5. **Incerti (3c).** Quando un isolato passa di mano o è vicino al 60%, il testo non deve far capire quanti incerti mi sostengono davvero. Mostra il conto sicuro e, a parte, "2 incerti".
6. **Storie.** Ogni momento ha sempre almeno una scelta gratuita e possibile. Nella terza storia, "Farne una militante" si può solo se mi segue già e dà sostegno +15, non porta di colpo a 85. Se una delle tre scelte non è possibile, al suo posto c'è "Lasciarla andare per la sua strada" (sostegno −5). La denuncia con il negoziante che testimonia si può fare anche se ho denunciato da poco, poi le 4 settimane ripartono.
7. **Costruire deve convenire (parte 5).** Ricordati di rimisurare il vantaggio di chi costruisce (cerco tra 0 e +10) e di fare in modo che i copioni della banda costruiscano davvero.
8. **Build 1.** Il rivale lì non usa ancora le novità: scrivilo nel menu di quella build, così non la giudico per quello. Lo stesso vale per la build 2.

Altre scelte dal piano: se «sempre alta» resta fuori anche dopo la correzione 1, si va avanti e la base nuova è quella misurata; «lavora per te» con «segue» vale come «segue»; nello sciopero «mandare un uomo» solo con un uomo libero; elezioni annunciate 4 settimane prima della metà della durata.

Storie (dal piano):

| Storia | Momento | Scelte |
|---|---|---|
| 1. Il negoziante minacciato | La visita | Stargli vicino (1 mezza giornata: +10, paura della banda +5) · Pagare tu la prima volta (30 cr alla banda: +15, conoscenti +3) · Non immischiarti (−5, paura +10) |
| | La vetrina rotta | Ripagarla (40 cr: +10, conoscenti +5) · Guardia dei vicini (2 mezze giornate, uno che ti segue lì: coesione +5, sospetto della banda +5) · Lasciar stare (negozio chiuso 2 settimane, paura +10) |
| | Testimonia (2 aiuti) / cede (1) / chiude (0) | Testimonia: denunciare subito · tenerlo come testimone 8 settimane · dirgli di lasciar perdere (−5). Cede: comprare il negozio (60) · pagare il pizzo al posto suo (40: +10) · accettare. Chiude: rilevare la casella (60) · aiutarlo a ripartire (20: +10) · niente |
| 2. Due famiglie in lite | La lite | Paciere (1 mezza giornata: tutte e due +5) · Dare ragione a una (+10 / −10) · Starne fuori (coesione −3) |
| | L'isolato si divide | Assemblea di riconciliazione (2 mezze giornate: coesione +5, +3 a chi viene) · Schierarsi (conoscenti di quella parte +5, gli altri −5) · Lasciar fare (coesione −5) |
| | Pace / si ignorano / una passa con l'altra parte | Festa per la pace (30 cr: il legame resta, coesione +5) · Un favore a chi ha perso (20 cr: +10) · Niente |
| 3. Chi cerca lavoro | Chiede una mano | Aiutarla (20 cr: +10) · Trovarle un posto (1 mezza giornata: dipendente se c'è un posto, se no +5) · Non adesso (−5) |
| | L'offerta del rivale | Controfferta (30 cr: +10 a te, −10 al rivale) · Parlarle chiaro (1 mezza giornata, come due conversazioni) · Lasciarla scegliere |
| | Decide | Prenderla come uomo (+1 uomo, se ne hai già avuti) · Assumerla (se c'è un posto) · Farne una militante (solo se ti segue già: +15); una scelta impossibile diventa «Lasciarla andare per la sua strada» (−5) |

---

## Che cosa è fatto

| Parte | Stato | Commit |
|---|---|---|
| Piano | confermato con 8 correzioni (27 dicembre) | — |
| 0. Correzioni | fatta (T41, V102); misura quota: dentro i 5 punti, 75/85 non servito | vedi git log |
| 1. Caselle, demolizioni, negozi, attività | fatta (T42, V103–V113); soglie dei negozi 67/40 dopo la misura | vedi git log |
| 2. Edifici, lavori, azioni (build 1) | fatta (T43, V114–V123); build 1: `Builds\Taito_2026-12-27_14-41-23_580c2fb` | vedi git log |
| 3. Le persone | fatta (T44, V124–V127) | vedi git log |
| 4. Situazioni (build 2) | fatta (T45, V128–V137); build 2: `Builds\Taito_2026-12-27_15-50-37_0ffec8b` | vedi git log |
| 5. Rivali ed equilibrio | fatta (T46, V138–V142); tutti gli incontri tra 25 e 75; costruire ancora tra −5 e 0 | vedi git log |
| 6. Capire, seguire, riprendere | fatta (T47, V143–V148); salvataggio e suoni provvisori (workaround dichiarati) | vedi git log |
| Chiusura (build 3, unione su main) | da fare | — |
