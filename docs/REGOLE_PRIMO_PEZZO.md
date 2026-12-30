# Taitō — Regole del primo pezzo

**Stato: Approvata da Tommaso il 21 dicembre 2026 (T10). I numeri sono valori di partenza da provare giocando.**
Riferimenti: `docs/VISIONE_GIOCO.md` §1, §2, §4, §6, §10 (questioni 1–2); `docs/DECISIONI.md` T2, T5, T7, T9; bozza visiva "Taitō – bozza del primo pezzo".

Legenda: **[ispirata a: fonte]** = la regola prende l'idea da una fonte, senza pretesa di dimostrare; **[inventata per il gioco]** = scelta di design. Le fonti citate qui non sono state rilette per questo documento: sono ispirazioni, non riscontri (T8). Quelle segnate *(Kyoudou)* sono già state lette sul testo nel laboratorio.

**Tutti i numeri sono valori di partenza da provare giocando**, non valori decisi. Sono scritti per avere un primo prototipo giocabile.

---

## 0. In breve

- Un quartiere di **9 isolati** (griglia 3×3), circa **12 abitanti** per isolato.
- **Non è a turni:** il tempo scorre da solo (pausa, 1×, 2×, 3×) e le azioni si scelgono in qualunque momento, anche in pausa. Sotto, la simulazione avanza a **scatti di una settimana** di gioco (T5). La **durata** della partita si sceglie all'inizio (52 settimane se non si cambia).
- Il giocatore può usare **tutte le azioni dell'attivista e della banda** fin dall'inizio, e mescolarle.
- Un isolato è **tuo** quando almeno il **60%** dei suoi abitanti sta con te. L'attivista lo prende con il **sostegno** (lento, regge da solo); la banda con la **paura** (veloce, ma serve tenerci gli uomini).
- **Vinci** tenendo **5 isolati su 9 per 4 settimane di fila**. **Perdi** se ci riesce prima il rivale, se vieni arrestato, se una rivolta colpisce il tuo isolato di casa, se resti senza seguaci, o se finiscono le settimane senza essere in testa. In prova, a scelta: il quartiere **senza scadenza** (§10.13).
- **Il rivale** si sceglie all'inizio: **la banda del mercato** o **un attivista rivale**. Usa **le stesse regole e lo stesso tempo** del giocatore, con priorità semplici e annunciate.
- **Notorietà:** quanto il quartiere ti conosce. Aiuta l'attivista (più gente alle assemblee) ed espone la banda (più sospetto).

---

## 1. Il quartiere e gli abitanti

### 1.1 Mappa, tempo, rete

| Regola | Valore di partenza | Segno |
|---|---|---|
| 9 isolati in griglia 3×3; due isolati sono vicini se hanno un lato in comune | — | [inventata per il gioco] (dalla bozza visiva) |
| ~12 abitanti per isolato (in tutto ~108) | 10–14 a caso per isolato | [inventata per il gioco] |
| Ogni abitante conosce 4–6 persone del suo isolato e, con probabilità bassa, 1 persona di un isolato vicino | 4–6 conoscenti nell'isolato; valori precisi in §10 (V3, V4) | [ispirata a: rete small-world di Watts e Strogatz 1998, già usata in Kyoudou] |
| Tempo reale con pausa, non a turni: il giocatore agisce quando vuole; la simulazione calcola gli effetti lenti a ogni **scatto** (1 scatto = 1 settimana di gioco; a 1× dura ~15 secondi). La reazione immediata di un'azione si vede subito, il resto allo scatto successivo | — | [inventata per il gioco] (T5) |
| **Durata impostabile** a inizio partita: 26, 39, **52** (proposta) o 78 settimane. A 1× 52 settimane sono ~13 minuti più le pause (T7: 15–20 minuti). Il bilanciamento si prova prima su 52 | — | [inventata per il gioco] |
| Numeri mostrati sempre come interi da 0 a 100 | — | [inventata per il gioco] (leggibilità, visione §5.3) |

### 1.2 Isolati diversi (perché ogni strada possa vincere)

Ogni isolato nasce con due numeri:
- **Coesione** (0–100): quanto i vicini si fidano tra loro. Iniziale tra 20 e 80.
- **Ricchezza** (0–100): quanto stanno bene. Iniziale tra 20 e 80.

| Regola | Segno |
|---|---|
| Dove la coesione è alta la paura cresce più piano e il sostegno si diffonde più in fretta: lì conviene l'attivista | [ispirata a: Sampson, Raudenbush e Earls 1997, "efficacia collettiva"] |
| Dove la coesione è bassa la banda è avvantaggiata: la paura cresce più in fretta (V11) | [ispirata a: Gambetta 1993, la mafia come industria della protezione dove manca la fiducia] |
| Dove la ricchezza è alta il pizzo pesa meno sul rancore (§3.3, V19) | [ispirata a: Mello 2025, una multa pesa di più su chi ha meno denaro *(Kyoudou, FONTI_CONFISCA)*] |
| Il seme della partita decide la mappa: stesse condizioni con lo stesso seme | [inventata per il gioco] (CLAUDE.md, determinismo) |

### 1.3 L'abitante

Tre tratti fissi, mostrati come etichette (come nella bozza: "socievole", "prudente", "poco testarda"):

| Tratto | Che cosa fa | Segno |
|---|---|---|
| **Socievolezza** | quanto pesa la sua opinione sui vicini e quanto partecipa alle assemblee | [ispirata a: idee sugli abitanti di Kyoudou, `IDEE_ABITANTI.md` §1; Kyoudou "socievolezza"] |
| **Testardaggine** | quanto resiste a essere convinto (da chiunque) | [ispirata a: Muthukrishna e altri 2016 *(Kyoudou, TRATTI §2.5)*] |
| **Prudenza** | quanto in fretta ha paura, e quanto ci mette a ribellarsi | [inventata per il gioco] |

Stato che cambia ogni settimana, **per ogni fazione** (tu, il rivale):

| Stato | Significato |
|---|---|
| **Sostegno** verso la fazione (0–100) | quanto ne condivide le idee |
| **Paura** della fazione (0–100) | quanto teme i suoi uomini |
| **Rancore** verso la fazione (0–100) | quanto ce l'ha con lei per quello che ha subito |

Ogni variazione si salva con la sua causa (azione, vicino, evento, settimana), per la scheda "perché è cambiata" della bozza. [inventata per il gioco] (visione §5.4)

### 1.4 Da che parte sta un abitante

Ogni settimana ogni abitante ha **una posizione**:

1. **Ti segue**: sostegno verso di te ≥ 60.
2. **Si piega a te**: paura di te ≥ 50 e non segue nessuno.
3. Lo stesso verso il rivale.
4. **Diviso**: soddisfa le condizioni per due fazioni (es. ti segue ma ha paura del rivale). Non conta per nessuno.
5. **Nessuno**: altrimenti.

Se segue una fazione e si piega all'altra conta come **diviso**: la paura non cancella le idee, ma le zittisce. [inventata per il gioco]

**Tra due attivisti si segue chi convince di più** (V83, T36): chi ha sostegno ≥ 60 verso tutti e due **segue quello con almeno 15 punti in più**; sotto i 15 punti di distanza resta diviso. Conta solo la distanza, anche se ha paura di uno dei due. Chi segue una parte e teme l'altra resta diviso come sopra. Contro la banda non cambia niente. [inventata per il gioco]

Un abitante che ti segue con sostegno ≥ 85 è un **militante**: può parlare ai vicini per te (§3.1, azione 4). [ispirata a: Centola e altri 2018, una minoranza impegnata fa ribaltare una convenzione]

---

## 2. Che cosa vuol dire conquistare un isolato (questione 1)

**Regola comune:** un isolato è **tuo** quando almeno il **60%** dei suoi abitanti ti segue o si piega a te. Lo **perdi** quando scendi sotto il **40%** (la differenza evita che la mappa cambi colore a ogni settimana). Se una fazione arriva al 60% mentre l'altra è ancora al 40% esatto, l'isolato passa a chi arriva al 60%. [inventata per il gioco]

Sulla mappa l'isolato prende il colore della fazione; la tonalità dice **come** è tenuto (più seguaci o più piegati). [inventata per il gioco] (T9)

### 2.1 Per l'attivista: il sostegno

- Si conquista quando la maggioranza **ti segue**.
- **Regge da solo**: il sostegno cala solo di 1 a settimana e solo per chi non ha nessun vicino che ti segue. [inventata per il gioco] (visione §2: "stabile, si regge da solo")
- **Si diffonde da vicino a vicino**, ma un abitante si muove verso di te solo se **almeno 2 dei suoi conoscenti** ti seguono: un amico solo non basta. [ispirata a: Centola e Macy 2007, contagio complesso]
- Ritmo atteso: un isolato in 6–10 settimane.

### 2.2 Per la banda: la paura

- Si conquista quando la maggioranza **si piega**.
- **Va tenuto**: la paura cala di 5 a settimana in un isolato senza uomini della fazione. Un isolato tenuto con la paura e lasciato senza uomini si perde in 2–4 settimane. [ispirata a: Levi 1988 e Tyler 2006, l'obbedienza ottenuta con la forza richiede sorveglianza continua]
- Il controllo con la paura produce **rancore** (§3.3), che può finire in rivolta. Il rancore non cresce all'infinito: ogni settimana si sposta del 10% verso un **livello di fondo**, più alto dove la banda presidia e chiede il pizzo, 0 dove non c'è (V20). [inventata per il gioco]
- Ritmo atteso: un isolato in 2–4 settimane.

### 2.3 Isolato conteso

Se due fazioni presidiano lo stesso isolato con i loro uomini, gli abitanti hanno paura di tutte e due e molti finiscono **divisi**: l'isolato di norma non è di nessuno finché uno dei due non se ne va o non perde uno scontro (§3.4). [inventata per il gioco]

---

## 3. Le azioni delle due strade

### 3.1 Risorse del giocatore

| Risorsa | Inizio | Come si ricarica | Segno |
|---|---|---|---|
| **Tempo** | 10 mezze giornate a settimana | si azzera e si ricarica ogni settimana, non si accumula | [inventata per il gioco] (bozza: "Tempo 6/10", azioni da ½ e 1 giornata) |
| **Denaro** (crediti) | 100 | +10 a settimana dal tuo lavoro; pizzo (§3.3); **contributi**: +5 a settimana per ogni isolato che tieni dove chi ti segue è più di chi si piega a te (V66) | [inventata per il gioco] |
| **Uomini** | 0 | si reclutano (§3.3); costano 5 crediti a settimana ciascuno; un uomo libero si può **congedare** (B8) | [inventata per il gioco] |
| **Sospetto** della polizia | 0 | sale con le azioni violente, cala di 2 a settimana | [ispirata a: Nagin 2013, conta più la certezza di essere presi che la severità *(Kyoudou, FONTI_MULTE)*] |
| **Notorietà** | ●○○○ | si calcola (§3.1.1) | [inventata per il gioco] (bozza visiva) |

#### 3.1.1 Notorietà

- Ogni abitante **ti conosce** o no. Ti conosce chi hai incontrato (A1, A2, A3, B3, B5, B7, eventi) e, una volta a settimana, chi ha un conoscente che ti segue o si piega a te (passaparola). Non si torna indietro. [inventata per il gioco]
- La notorietà è la quota del quartiere che ti conosce, mostrata con 4 pallini (uno ogni 25%, arrotondati per eccesso: 1–25% = un pallino). [inventata per il gioco] (bozza: ●●○○)
- **Effetti:** all'assemblea (A2) partecipano solo abitanti che ti conoscono; il sospetto prodotto dalle azioni violente (B3, B5, scontri) è moltiplicato per 1 + pallini/4 (fino al doppio): più sei conosciuto, più testimoni ti riconoscono. Così la notorietà aiuta l'attivista ed espone la banda. [inventata per il gioco]
- Vale anche per il rivale, con le stesse regole.

Se a fine settimana non puoi pagare gli uomini, **uno se ne va** e passa al rivale se ha posto. [inventata per il gioco]

Ogni azione dà **subito** una reazione visibile (frase, icona, numero sopra la testa); gli effetti lenti si vedono nello scatto dopo. [inventata per il gioco] (visione §5.1)

### 3.2 Attivista

| # | Azione | Costo | Effetto | Rischio / effetto collaterale | Segno |
|---|---|---|---|---|---|
| A1 | **Parlare** a una persona | 1 mezza giornata | sostegno +12 × (1 − 0,4 × testardaggine/100). Su chi è già schierato con il rivale (sostegno o paura ≥ 60 verso il rivale) l'effetto è un terzo | nessuno, ma è lento: una persona alla volta; alla stessa persona si parla al massimo una volta a settimana [inventata per il gioco] | [ispirata a: Broockman e Kalla 2016 (una conversazione sposta un'opinione) e Kalla e Broockman 2018 (sugli schierati quasi niente) *(Kyoudou, TRATTI §2.4)*] |
| A2 | **Assemblea** in un isolato | 2 mezze giornate | partecipano gli abitanti con sostegno ≥ 30 o socievolezza alta; a ciascun partecipante sostegno +4, più 1 ogni 3 partecipanti (fino a +10); coesione dell'isolato +3 | se il rivale ha uomini nell'isolato, la settimana dopo intimidisce chi ha partecipato (§4) | [ispirata a: Antonakis e altri 2022, l'effetto di un discorso è più forte se ascoltato insieme *(Kyoudou, TRATTI §2.3)*] |
| A3 | **Aiutare** una persona (un favore concreto) | 20 crediti + 1 mezza giornata | sostegno +15 su di lei; i suoi conoscenti +3 ("ha aiutato mio figlio") | il denaro finisce; nessun effetto sulla paura | [ispirata a: reciprocità indiretta, Nowak 2006 *(Kyoudou, GDD §2)*] |
| A4 | **Chiedere a un militante** di parlare ai vicini | 1 mezza giornata; richiede un militante (§1.4) | 3 suoi conoscenti: sostegno +6 ciascuno (bozza: "Rosa ne parla con 3 vicini") | se uno dei tre si piega al rivale, lo riferisce: paura del rivale +10 sul militante | [ispirata a: contagio complesso, Centola e Macy 2007] |
| A5 | **Organizzare la difesa** di un isolato | 4 mezze giornate | paura del rivale −15 a tutti gli abitanti dell'isolato con sostegno verso di te ≥ 60, divisi compresi (T21); coesione +5; il rivale non può intimidire lì per 2 settimane. Vale allo stesso modo per la Difesa del rivale e per la scelta «Organizzare i vicini» | **scontro** se il rivale ha più uomini nell'isolato di quanti militanti hai lì, contati prima del calo della paura (un diviso sbloccato da questa stessa Difesa non conta): ogni tuo militante perde 10 di sostegno e acquista 10 di paura | [ispirata a: Sampson e altri 1997] per l'effetto; rischio ed estensione ai divisi (T21) [inventata per il gioco] |
| A6 | **Denunciare** il rivale alla polizia | 1 mezza giornata, al massimo una volta ogni 4 settimane (V61); richiede un **testimone** (ti segue e ha paura del rivale < 50) | sospetto del rivale +20 | il rivale lo viene a sapere con probabilità 50%: punizione sul testimone (§3.3, B5) | [inventata per il gioco] |

Ogni aumento di sostegno che nasce dal convincere (A1, A2, A4 e il contagio) è moltiplicato per (1 − 0,4 × testardaggine/100). [inventata per il gioco] (V23)

### 3.3 Banda

| # | Azione | Costo | Effetto | Rischio / effetto collaterale | Segno |
|---|---|---|---|---|---|
| B1 | **Reclutare** un uomo | 30 crediti + 1 mezza giornata | uomini +1 | stipendio 5 crediti a settimana | [inventata per il gioco] |
| B2 | **Presidiare** un isolato (assegnare uomini) | nessun tempo; gli uomini restano lì finché non li sposti | ogni settimana, a ogni abitante: paura +1,5 per ogni uomo, × prudenza, ridotto dalla coesione | porta a 25 il fondo del rancore di chi si piega (V20); sospetto +1 a settimana per isolato presidiato | [ispirata a: Levi 1988; Tyler 2006] |
| B3 | **Intimidire** una persona | 1 mezza giornata; richiede un uomo nell'isolato | paura +25 su di lei; i suoi conoscenti paura +5 | rancore +10 su di lei, +3 sui conoscenti; sospetto +3. Se ti seguiva, perde il 20% del sostegno | [ispirata a: Cheng e altri 2013, rango per dominio *(Kyoudou, TRATTI §2.3)*]; perdita di sostegno [ispirata a: Falk e Kosfeld 2006, il costo nascosto del controllo, intervallo 7–38% *(Kyoudou, FONTI_K2)*] |
| B4 | **Chiedere il pizzo** in un isolato che tieni | 1 mezza giornata, una volta per isolato; resta attivo finché tieni l'isolato o lo togli (V233) | +3 crediti a settimana per ogni abitante che si piega; l'isolato è "protetto": il rivale non può intimidire lì senza scontro | alza fino a 20 il fondo del rancore di chi paga, meno se la ricchezza è alta (V19, V20) | [ispirata a: Gambetta 1993; Schelling 1971] |
| B5 | **Punizione esemplare** su una persona | 2 mezze giornate + 2 uomini nell'isolato | paura +40 su di lei, +15 a tutto l'isolato | rancore +20 a tutto l'isolato; sospetto +25. **Contraccolpo** se la coesione dell'isolato è ≥ 60: al posto della paura, sostegno +10 verso chi si oppone alla banda | [ispirata a: Hess e Martin 2006, la repressione che si ritorce contro chi la usa] |
| B6 | **Comprare il silenzio** | 40 crediti | sospetto −15 | nessuno | [inventata per il gioco] |
| B7 | **Fare un favore** a una persona | 20 crediti + 1 mezza giornata | rancore −15 su di lei, sostegno +5 | il denaro finisce; una persona alla volta | [ispirata a: Gambetta 1993, la protezione come servizio] |
| B8 | **Congedare** un uomo (pulsante «Congeda» accanto agli uomini, in alto) | niente: 0 crediti e 0 tempo | uomini liberi −1; dallo scatto di questa settimana non si paga il suo stipendio | non rende crediti; l'uomo non passa al rivale (diversamente da quello non pagato, V16). Un uomo in un isolato va prima ritirato (B2) | [inventata per il gioco] |

Il rancore dato una volta sola (B3: +10 e +3 ai conoscenti; B5: +20) si somma subito, poi scende verso il livello di fondo con lo stesso 10% a settimana (V20). [inventata per il gioco]

### 3.4 Scontro tra uomini

Quando uomini di due fazioni si contendono un isolato (presidio di entrambi, o intimidazione in un isolato protetto): vince la fazione con più uomini nell'isolato, con un tiro di dado che dà il 25% di possibilità a chi ne ha meno. Chi perde perde 1 uomo e ritira gli altri; tutte e due prendono sospetto +5 (V62); nell'isolato paura +10 di entrambe. [inventata per il gioco]

### 3.5 Mescolare le strade

Le due strade si possono usare insieme, ma si ostacolano: intimidire chi ti segue gli toglie sostegno (B3), e una punizione in un isolato coeso aiuta chi ti si oppone (B5). Si aiutano invece in un modo: la paura del rivale cala dove organizzi la difesa (A5), e con il pizzo paghi gli aiuti (A3). [inventata per il gioco] (T2, visione §2 "si possono mescolare")

---

## 4. Il rivale

Si sceglie a inizio partita, insieme alla durata: **la banda del mercato** o **un attivista rivale** (oppure "a caso"). [inventata per il gioco] (risposta di Tommaso, 21 dicembre). Dal passo «Un rivale vivo» (§10.11) c'è anche **l'imprenditore** (V176), e "a caso" può sceglierlo.

### 4.1 Regole comuni ai due rivali

| Regola | Segno |
|---|---|
| **Stesse regole del giocatore**: stesse azioni della sua strada, stesso tempo (10 mezze giornate a settimana; 8 o 12 per cambiare la difficoltà, impostazione della partita), stessi costi, stessa notorietà. Nessun vantaggio nascosto. La banda, che è frenata dal denaro più che dal tempo, con la difficoltà cambia anche la soglia per reclutare (V63) | [inventata per il gioco] (principio "ogni strada deve poter vincere") |
| Agisce **una volta per scatto**, all'inizio della settimana (V48), seguendo le sue priorità in ordine finché ha tempo. Usa solo le azioni, con i loro controlli: nessuna scorciatoia | [inventata per il gioco] |
| **Si fa leggere:** una settimana prima di allargarsi a un isolato, compare una voce ("Si dice che la banda punti all'isolato 6", "L'attivista rivale prepara un'assemblea nell'isolato 4") | [inventata per il gioco] (visione §5) |
| **Un rivale vivo** (§10.11, ogni regola con il suo interruttore): al posto di «si allarga» ha un **piano** che cambia se non funziona (V153–V155), un **temperamento** (V156), usa i **crediti** che avanzano (V157), la voce nomina **due isolati** possibili (V158); sabota e chiama rinforzi (V159–V163); si fa **spiare** (V164–V167) e **tratta**, anche tradendo (V168–V175); il pannello dice che cosa fa e le sue ultime mosse, che si vedono sulla mappa con il motivo in cronaca (V185–V186) | [inventata per il gioco] |
| **Il rivale esce di scena** se gli capita una sconfitta del §5.2 diversa dall'arresto (rivolta nel suo isolato di partenza, abbandonato). Per vincere ti restano comunque i 5 isolati per 4 settimane | [inventata per il gioco] |

### 4.2 La banda del mercato

| Regola | Segno |
|---|---|
| **Inizio:** tiene l'isolato del mercato (un angolo della griglia), 3 uomini, 60 crediti, pizzo attivo. Il giocatore parte dall'angolo opposto (isolato di casa) con 3 abitanti che lo seguono, 0 uomini, 100 crediti | [inventata per il gioco] |
| **Priorità, ogni settimana, in quest'ordine**, finché ha tempo: | [inventata per il gioco] |
| 1. *Si nasconde:* se il suo sospetto ≥ 60, per 4 settimane niente B3 e B5; usa B6 se può | |
| 2. *Spegne la rivolta:* se in un isolato che tiene almeno il 35% degli abitanti ha rancore verso di lei a 10 punti o meno dalla propria soglia, fa favori (B7) a chi è più vicino alla soglia e lì non intimidisce né punisce. Spostare altri uomini non serve: con V20 il fondo del presidio non dipende da quanti uomini ci sono | [inventata per il gioco] |
| 3. *Risponde:* se hai fatto un'assemblea o una difesa in un isolato vicino ai suoi, intimidisce chi ti segue di più lì; se hai preso un isolato confinante con i suoi, punizione esemplare lì | |
| 4. *Si allarga:* sceglie l'isolato confinante con i suoi con la **coesione più bassa**, ci manda uomini e intimidisce. Se tieni 5 isolati, al suo posto reagisce (§5.1, V64) | |
| 5. *Incassa e cresce:* pizzo dove tiene; recluta se ha più di 350 crediti (450 a difficoltà 8, 250 a difficoltà 12: V55, V63) | |
| **Se viene arrestato** il capo (sospetto 100): perde metà degli uomini e per 6 settimane fa solo la priorità 5. Non è eliminato (V52) | [inventata per il gioco] |

### 4.3 L'attivista rivale

| Regola | Segno |
|---|---|
| **Usa solo le azioni dell'attivista** (A1–A6), così resta riconoscibile. Quando le usa lui, "il rivale" nelle tabelle del §3 vuol dire te | [inventata per il gioco] |
| **Inizio:** parte dall'angolo opposto al tuo, con 4 abitanti che lo seguono, 100 crediti, 0 uomini | [inventata per il gioco] |
| **Idee in concorrenza:** quando il sostegno di un abitante verso un attivista sale, quello verso l'altro attivista scende di metà dell'aumento. Per le azioni e le scelte degli eventi scende di metà della **spinta** (dopo la testardaggine, prima del limite a 100), quindi anche su chi è già a 100 (V83). Chi ha ≥ 60 verso tutti e due segue chi ha almeno 15 punti in più, altrimenti è **diviso** (§1.4) | [inventata per il gioco] |
| **Priorità, ogni settimana, in quest'ordine**, finché ha tempo: | [inventata per il gioco] |
| 1. *Si difende:* se in un suo isolato i tuoi uomini fanno salire la paura, organizza la difesa (A5) lì | |
| 2. *Ti denuncia:* se il tuo sospetto ≥ 40 e ha un testimone, A6 contro di te | |
| 3. *Risponde:* se hai preso un isolato confinante con i suoi, assemblea (A2) in quell'isolato: è l'evento del §6 (V60). Se tieni 5 isolati, ogni settimana anche nel tuo isolato più debole (§5.1, V65) | |
| 4. *Si allarga:* sceglie l'isolato confinante con i suoi con la **coesione più alta** (dove l'attivista rende di più), assemblea e poi parla (A1) agli indecisi più socievoli; poi ai divisi, prima quelli dove il suo sostegno supera di più il tuo (V83) | |
| 5. *Cresce:* chiede ai suoi militanti di parlare ai vicini (A4); aiuta (A3) se ha più di 40 crediti: l'indeciso che lo sostiene di più, o se non ce ne sono il diviso più vicino a passare con lui (V83) | |

Con l'attivista rivale la partita cambia: contro di lui la banda è veloce ma lo aiuta (le tue punizioni in isolati coesi gli danno sostegno, B5), mentre una gara di sole assemblee premia chi sceglie meglio dove andare.

---

## 5. Come si vince e come si perde nel quartiere (questione 2)

### 5.1 Vittoria

| Regola | Segno |
|---|---|
| **Tieni 5 isolati su 9 per 4 settimane di fila.** Alla prima settimana con 5 isolati: pausa automatica, "Il quartiere sta per essere tuo"; il rivale lo sa e reagisce sul tuo isolato più debole (V64, V65) | [inventata per il gioco] (bozza: "ne servono 5") |
| Il finale racconta **come** hai vinto: "portavoce eletto dall'assemblea" (soprattutto seguaci), "padrone del quartiere" (soprattutto piegati), o misto. È lo stesso traguardo, con un racconto diverso | [inventata per il gioco] (visione §1) |
| **Alla fine della durata scelta** senza vincitore: vince chi tiene più isolati, se almeno 3; altrimenti sconfitta ("il quartiere si è dimenticato di te") | [inventata per il gioco] |

### 5.2 Sconfitta

| Sconfitta | Quando | Strada più esposta | Segno |
|---|---|---|---|
| **Battuto dal rivale** | il rivale tiene 5 isolati per 4 settimane | tutte | [inventata per il gioco] |
| **Arrestato** | il tuo sospetto arriva a 100. A 60 arriva una **retata** (evento, §6) come avviso | banda | [ispirata a: Nagin 2013 *(Kyoudou, FONTI_MULTE)*] |
| **Rovesciato da una rivolta** | rivolta nel tuo isolato di casa | banda | [ispirata a: Granovetter 1978, modelli a soglia delle sommosse] |
| **Abbandonato** | dalla settimana 8, per 4 settimane di fila nessuno ti segue né si piega a te | attivista | [inventata per il gioco] |

**Rivolta** (vale per te e per il rivale): ogni abitante ha una soglia di rivolta pari alla sua prudenza; in un isolato tenuto con la paura, se la quota di abitanti con rancore oltre la propria soglia supera il 50%, scoppia la rivolta. Effetto: la fazione perde l'isolato, ogni suo uomo lì è perso, la paura verso di lei va a 0, il rancore resta. [ispirata a: Granovetter 1978] La **bancarotta** riguarda la strada economica (non costruita in questo pezzo); qui il denaro che manca fa solo andar via gli uomini (§3.1).

---

## 6. Eventi con dilemma (pausa automatica)

Pochi, uno ogni 6–8 settimane, sempre con tre scelte con costo. [inventata per il gioco] (T5, T9)

| Evento | Scelte |
|---|---|
| **La banda chiede il pizzo a un negoziante** (bozza: Gino; solo con la banda rivale) | organizzare i vicini (= A5 nel suo isolato) · pagare tu (40 crediti: sostegno +20 su di lui, +5 nei conoscenti) · lasciar correre (paura del rivale +10 nell'isolato) |
| **L'attivista rivale convoca un'assemblea in un tuo isolato** (solo con l'attivista rivale: è la sua risposta, priorità 3; non è un evento a caso, V60) | andare e ribattere (2 mezze giornate: il suo effetto si dimezza) · screditarlo (1 mezza giornata: sostegno verso di lui −8 nell'isolato; 30% di essere scoperto: tuo sostegno −5 nell'isolato) · lasciar fare (la sua assemblea ha effetto pieno) |
| **Retata** (tuo sospetto ≥ 60) | far sparire gli uomini (presidi tolti per 2 settimane) · comprare il silenzio (B6 a prezzo doppio) · rischiare (50%: sospetto −20, oppure arresto di 1 uomo e sospetto +10) |
| **Chiude la fabbrica** (ricchezza −20 in 2 isolati) | aiutare le famiglie (60 crediti: sostegno +8 nei due isolati) · offrire lavoro agli uomini (recluti 2 uomini a metà prezzo) · non fare niente (sostegno verso di te −5 nei due isolati; il rivale lì guadagna paura più in fretta per 8 settimane) |

---

## 7. Perché nessuna mossa domina (controllo sulla carta)

| Mossa forte | Che cosa la frena |
|---|---|
| Parlare a tutti (A1) | lento; il rivale toglie seguaci con la paura più in fretta |
| Assemblee in serie (A2) | il rivale intimidisce chi partecipa; servono uomini o difesa |
| Comprare sostegno (A3) | il denaro finisce; senza pizzo l'entrata è 10 a settimana |
| Presidio e paura (B2, B3) | rancore → rivolta; sospetto → retata e arresto; costo degli uomini |
| Punizione esemplare (B5) | contraccolpo negli isolati coesi; sospetto +25 |
| Pizzo ovunque (B4) | rancore; e un isolato a pizzo resta perso se togli gli uomini |

Da verificare giocando: se una mossa resta sempre la migliore, va cambiata (CLAUDE.md).

---

## 8. Strade economica e religiosa (solo sulla carta, da costruire dopo)

Agganci già previsti in queste regole, per non dover rifare tutto:
- **Economica:** usa Denaro e "dipendenti" come terza posizione ("lavora per te"); la bancarotta diventa una sconfitta. [inventata per il gioco]
- **Religiosa:** usa una quarta grandezza per fazione ("fede"), che cresce piano e resiste alla paura; rischio di scisma. [inventata per il gioco]
- La regola del 60% (§2) e la posizione dell'abitante (§1.4) restano le stesse: ogni strada aggiunge solo un modo di "stare con te".

## 9. Risposte di Tommaso (21 dicembre)

1. **Rivale:** si può scegliere anche un attivista rivale → §4.3.
2. **Notorietà:** resta → §3.1.1.
3. **Durata:** impostabile a inizio partita → §1.1.
4. **"Non è a turni?"** Giusto: il gioco è in tempo reale con pausa (T5). "Turno" era una parola sbagliata; si dice **scatto**, cioè il passo con cui la simulazione calcola gli effetti sotto il tempo che scorre → §0, §1.1.

## 10. Valori del nucleo (passi 1, 2, 3 e 3b)

Grandezze che i paragrafi sopra non fissavano, approvate da Tommaso il 21 dicembre 2026. Nel codice stanno tutte in `ParametriSimulazione`; sono valori di partenza da provare giocando.

**Ordine dello scatto** (tutti reagiscono alle posizioni di inizio settimana): passaparola → contagio e calo del sostegno → calo della paura → presidio e pizzo → rancore verso il fondo → posizioni → rivolta → conquista e perdita degli isolati → +10 crediti di lavoro e i contributi (V66) e poi gli stipendi → sospetto −2 e ricarica del tempo → sconfitte, vittoria, fine della durata → retata o evento a caso (V42, V43) → turno del rivale, dopo la tua scelta se c'è un evento (V48). Le azioni e le scelte degli eventi avvengono tra uno scatto e l'altro. [inventata per il gioco]

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V1 | Tratti | media di due numeri a caso 0–100, limitata a 5–95: molti vicino a 50, pochi estremi | [inventata per il gioco] |
| V2 | Coesione e ricchezza iniziali | a caso tra 20 e 80, tutti i valori ugualmente probabili | [inventata per il gioco] |
| V3 | Conoscenti nell'isolato | 4 di base, più scorciatoie (probabilità 50% a testa) fino a un massimo di 6 | [ispirata a: Newman e Watts 1999, variante di Watts–Strogatz] |
| V4 | Conoscente in un isolato confinante | probabilità 15%, al massimo 1 a testa. Conseguenza voluta: il contagio non entra mai da solo in un isolato nuovo, i primi seguaci vanno conquistati con le azioni | [inventata per il gioco] |
| V5 | Partenza | isolato di casa in un angolo fisso, rivale in quello opposto | [inventata per il gioco] |
| V6 | Seguaci iniziali (3 tuoi, 4 dell'attivista rivale) | sostegno 70, vicini tra loro nella rete: i tuoi 3 si conoscono tutti | [inventata per il gioco] |
| V7 | Sostegno iniziale degli altri | 0–20 verso l'attivista del proprio isolato di partenza, 0 altrove | [inventata per il gioco] |
| V8 | Isolato del mercato | l'80% più prudente ha paura 65, gli altri 35; rancore 0; i 3 uomini sono lì | [inventata per il gioco] |
| V9 | Chi conosce una fazione all'inizio | tutto il suo isolato di partenza | [inventata per il gioco] |
| V10 | Contagio, con almeno 2 conoscenti che seguono | per ognuno 3 × (0,5 + sua socievolezza/100); il totale × (1 − 0,4 × testardaggine/100) × (0,5 + coesione/100), massimo +8 a scatto. Con valori medi: 2 conoscenti +4,8, 4 conoscenti +8 (il massimo). Il peso 0,4 della testardaggine è del passo 3 (T13) | [ispirata a: Centola e Macy 2007; Sampson e altri 1997] |
| V11 | Crescita della paura da presidio (B2) | 1,5 × uomini × (0,5 + prudenza/100) × (1,5 − coesione/100). Era 3 fino al passo 2 (T13) | [ispirata a: Sampson e altri 1997] |
| V12 | Chi è diviso | non diffonde sostegno né passaparola: la paura lo zittisce | [inventata per il gioco] |
| V13 | "Isolato tenuto con la paura" (§5.2) | isolato della fazione con più piegati che seguaci | [inventata per il gioco] |
| V14 | Durata della rivolta | effetti subito; poi per 4 settimane la fazione cacciata non può riprendere l'isolato né mandarci uomini | [inventata per il gioco] |
| V15 | Stipendi insufficienti | paga chi può; uno solo se ne va a settimana, prima tra i non assegnati, poi dall'isolato con più uomini | [inventata per il gioco] |
| V16 | "Se il rivale ha posto" (§3.1) | l'altra fazione ha già almeno un uomo e può pagarne un altro | [inventata per il gioco] |
| V17 | Abbandonato (§5.2) | le 4 settimane si contano dalla settimana 8: al più presto si perde alla 11 | [inventata per il gioco] |
| V18 | Rivale fuori scena (§4.1) | perde uomini e isolati; sostegno e paura verso di lui non contano più per le posizioni | [inventata per il gioco] |
| V19 | Parte del fondo del rancore dovuta al pizzo (B4) | 20 × (1 − ricchezza/200): ricchezza 20 → 18; 50 → 15; 80 → 12 | [ispirata a: Mello 2025 *(Kyoudou, FONTI_CONFISCA)*] per la direzione; numeri [inventata per il gioco] |
| V20 | Rancore che si assesta | ogni settimana si sposta del 10% verso il livello di fondo: 25 se l'isolato è presidiato dalla fazione e l'abitante si piega, più V19 se paga il pizzo, altrimenti 0. Con presidio e pizzo il fondo va da 37 (ricchezza 80) a 43 (ricchezza 20) | [inventata per il gioco] |
| V21 | Settimana registrata per un'azione o una scelta | quella in corso, la stessa dello scatto che la chiude | [inventata per il gioco] |
| V22 | Chi può agire | solo una fazione in scena e a partita in corso; mentre si aspetta la scelta di un evento, azioni rifiutate e niente scatto | [inventata per il gioco] |
| V23 | Testardaggine | riduce con lo stesso fattore (1 − 0,4 × testardaggine/100) ogni aumento di sostegno che nasce dal convincere: A1, A2, A4 e contagio. A3, B7, contraccolpo di B5 ed eventi restano pieni | [inventata per il gioco] |
| V24 | Idee in concorrenza (§4.3) | valgono per ogni aumento di sostegno, anche da azioni ed eventi | [inventata per il gioco] |
| V25 | "Conoscenti" (A3, B3, A4) | tutti i suoi conoscenti, anche quello fuori dall'isolato | [inventata per il gioco] |
| V26 | Tempo di A3 e B6 | A3 costa 20 crediti e 1 mezza giornata (senza tempo, con il denaro del pizzo sarebbe la mossa dominante); B6 non costa tempo | [inventata per il gioco] |
| V27 | A2, "socievolezza alta" | ≥ 65, circa un abitante su quattro | [inventata per il gioco] |
| V28 | A2 senza partecipanti | rifiutata, senza costi | [inventata per il gioco] |
| V29 | A4, i 3 vicini | i suoi conoscenti che non seguono la fazione, con il sostegno più alto verso di lei (a parità, id più basso); se sono meno di 3, quelli che ci sono; nessuno: rifiutata. La paura sul militante sale di 10 una volta sola, anche se più d'uno si piega al rivale | [inventata per il gioco] |
| V30 | A5, protezione | la settimana in corso e le 2 seguenti; blocca B3 e B5 dell'altra fazione | [inventata per il gioco] |
| V31 | A5 con scontro (l'altra fazione ha lì più uomini dei tuoi militanti) | penalità ai militanti; paura −15 e coesione +5 valgono lo stesso, la protezione no | [inventata per il gioco] |
| V32 | A6, testimone | lo sceglie chi denuncia; il nucleo controlla che vada bene | [inventata per il gioco] |
| V33 | A6, quante volte | sostituito da V61 (era: al massimo una denuncia a settimana per fazione) | [inventata per il gioco] |
| V34 | A6 scoperta (50%) | il testimone diventa "esposto" per la fazione denunciata; il nucleo non punisce da solo: lo farà il rivale (passo 3) con B5 e i suoi costi | [inventata per il gioco] |
| V35 | B2 | sposta uomini in qualunque momento, senza tempo: dai non assegnati, tra isolati, ai non assegnati. Rifiutata dove una rivolta lo vieta (V14) | [inventata per il gioco] |
| V36 | Quando scatta lo scontro (§3.4) | subito, appena B2 porta uomini dove ci sono quelli dell'altra fazione. Chi perde non può rimandarne lì per il resto della settimana | [inventata per il gioco] |
| V37 | Scontro a pari uomini | 50% a testa | [inventata per il gioco] |
| V38 | B3 o B5 in un isolato col pizzo dell'altra fazione, che ha uomini lì | prima lo scontro: se vinci l'azione va avanti, se perdi hai speso il tempo e basta | [inventata per il gioco] |
| V39 | B3 e B5, quanto vale la paura | i numeri della regola, senza prudenza né coesione | [inventata per il gioco] |
| V40 | B5, "tutto l'isolato" | paura +15 agli altri, rancore +20 a tutti (bersaglio compreso). Contraccolpo: niente paura, sostegno +10 a tutti gli abitanti dell'isolato verso l'altra fazione; rancore e sospetto restano | [inventata per il gioco] |
| V41 | Arresto | immediato quando un'azione o una scelta porta il sospetto a 100, o nello scatto se ci arriva con il presidio; vale per te e per il rivale (V52) | [inventata per il gioco] |
| V42 | Quando arriva un evento a caso | il primo dopo una settimana a caso tra la 6 e la 8, poi ogni 6–8 settimane; a caso tra quelli possibili, non lo stesso due volte di fila se ce n'è un altro; la fabbrica al massimo 2 volte a partita. Se nessuno è possibile, slitta allo scatto dopo | [inventata per il gioco] |
| V43 | Retata | alla fine dello scatto, se il tuo sospetto è ≥ 60; torna solo dopo che è sceso sotto 60. Ha la precedenza su un evento a caso, che slitta di uno scatto | [inventata per il gioco] |
| V44 | Scelte della retata | far sparire: tutti gli uomini tolti dagli isolati e niente B2 verso un isolato nella settimana in corso e nella seguente · comprare il silenzio: 80 crediti, sospetto −15 · rischiare: l'uomo arrestato si sceglie come in V15; senza uomini, solo sospetto +10 | [inventata per il gioco] |
| V45 | Pizzo al negoziante | solo con la banda rivale in scena. Negoziante a caso tra chi non le si piega, in un isolato confinante con uno suo (e non suo); se non c'è nessuno l'evento non arriva. "Organizzare i vicini" è A5 con il suo costo di 4 mezze giornate. "Lasciar correre": paura della banda +10 a tutto l'isolato | [inventata per il gioco] |
| V46 | Fabbrica | 2 isolati a caso, ricchezza −20 subito (non sotto 0). Lavoro: 2 uomini per 30 crediti in tutto, senza tempo · non fare niente: sostegno verso di te −5 nei due isolati e, per 8 settimane, la paura dal presidio del rivale lì cresce ×1,5 | [inventata per il gioco] |
| V47 | Scelte che costano | non disponibili se mancano tempo o denaro; le scelte gratuite ci sono sempre | [inventata per il gioco] |
| V48 | Quando agisce il rivale | all'inizio di ogni settimana: subito dopo lo scatto, o dopo la tua scelta se lo scatto ha aperto un evento. Risponde così "la settimana dopo" (A2) e la voce arriva una settimana prima. La prima settimana non agisce | [inventata per il gioco] |
| V49 | Voci (§4.1) | alla settimana *w* annuncia l'isolato su cui si allargherà (priorità 4) e ci va dalla *w*+1; finché resta sullo stesso isolato non serve un'altra voce. Se alla *w*+1 l'isolato non va più bene, ne sceglie un altro, lo annuncia e perde la settimana | [inventata per il gioco] |
| V50 | Limiti della priorità 4, a settimana | banda: al massimo 3 B3; attivista: un'A2 e al massimo 4 A1. Così resta tempo per la priorità 5 | [inventata per il gioco] |
| V51 | Banda, priorità 1 | se all'inizio del suo turno il sospetto è ≥ 60 si nasconde per 4 settimane, questa compresa (niente B3 e B5); compra B6 finché il sospetto è ≥ 60 e ha 40 crediti | [inventata per il gioco] |
| V52 | Arresto del rivale | subito, quando il sospetto tocca 100 (anche per una tua A6 o nello scatto): perde metà degli uomini arrotondata per eccesso, scelti come in V15; il sospetto torna a 0; per 6 settimane, questa compresa, solo priorità 5. Vale anche per l'attivista rivale | [inventata per il gioco] |
| V53 | Banda, priorità 3, in quest'ordine | a) testimone esposto (V34): B5 su di lui, una volta; b) assemblee tue della settimana passata dove ha uomini: B3 su al massimo 3 partecipanti, dal sostegno verso di te più alto; c) tue A2 o A5 della settimana passata in un isolato confinante: B3 su chi ti segue di più lì; d) isolato confinante preso da te nell'ultimo scatto: B5 lì su chi ti segue di più. Gli uomini mancanti li porta con B2 (prima i non assegnati, poi dall'isolato con più uomini, lasciandone 1 dove tiene); se non può, salta. Niente B3 e B5 dove spegne una rivolta (priorità 2) o dove hai organizzato la difesa | [inventata per il gioco] |
| V54 | Banda, priorità 4 | prima un uomo in ogni isolato che tiene; poi tutti gli altri (non assegnati e quelli in più negli isolati tenuti) sull'isolato annunciato: confinante, coesione più bassa, non chiuso da una rivolta; lì le B3 di V50, a chi non sta con lei, dalla prudenza più alta. Senza isolati, riparte dal proprio | [inventata per il gioco] |
| V55 | Banda, priorità 5 | B4 dove tiene senza pizzo; un uomo a settimana se ha più di 350 crediti a difficoltà 10 (era 50 fino al passo 3; per le altre difficoltà V63) | [inventata per il gioco] |
| V56 | Attivista, priorità 1 | A5 in un isolato suo dove hai almeno 1 uomo e che non sta già difendendo | [inventata per il gioco] |
| V57 | Attivista, priorità 2 | testimone: chi lo segue con paura di te < 50 e il sostegno più alto | [inventata per il gioco] |
| V58 | Attivista, priorità 4 | isolato annunciato: confinante, coesione più alta. A2 se vengono almeno 3 partecipanti e non è un tuo isolato; poi A1 agli indecisi (chi non sta con nessuno) più socievoli | [inventata per il gioco] |
| V59 | Attivista, priorità 5 | A3 una volta a settimana se ha più di 40 crediti, sull'indeciso dell'isolato annunciato con il sostegno più alto; poi A4 con i militanti finché ha tempo | [inventata per il gioco] |
| V60 | Evento "convoca un'assemblea in un tuo isolato" | è l'A2 della priorità 3 dell'attivista rivale: la paga lui, poi decidi tu. Ribattere (2 mezze giornate tue): l'assemblea vale metà · screditarlo (1 mezza giornata): assemblea piena, poi sostegno verso di lui −8 a tutto l'isolato; 30%: sei scoperto, sostegno verso di te −5 nell'isolato · lasciar fare: piena. Non conta nel ritmo degli eventi a caso (V42); se nella stessa settimana c'è già stato un evento, slitta di una settimana | [inventata per il gioco] |
| V61 | A6, quante volte (sostituisce V33) | al massimo una denuncia ogni 4 settimane per fazione, per te e per il rivale: chi denuncia alla settimana *w* può rifarlo dalla *w*+4. Senza questo limite la denuncia settimanale era una mossa dominante (l'attivista che denuncia vinceva 20 partite su 20 contro la banda) | [inventata per il gioco] |
| V62 | Sospetto di uno scontro (§3.4) | +5 a tutte e due le fazioni, moltiplicato per la notorietà (era +15 fino al passo 3). Conta solo tra due bande | [inventata per il gioco] |
| V63 | Difficoltà della banda rivale | soglia di V55: 450 crediti a difficoltà 8, 350 a 10, 250 a 12. Il tempo da solo non cambiava niente contro la banda, che non lo usa mai tutto | [inventata per il gioco] |
| V64 | Banda, reazione ai tuoi 5 isolati (§5.1) | finché tieni almeno 5 isolati, al posto della priorità 4: annuncia con una voce il tuo isolato più debole (la quota più bassa di chi sta con te; a parità l'id più basso), che resta lo stesso finché è tuo; dalla settimana dopo ci porta tutti gli uomini liberi (uno resta in ogni isolato suo) e ci fa B3 senza il limite di V50, a chi non sta con lei, dalla prudenza più alta. Valgono le altre regole (nascosta, difesa) | [inventata per il gioco] |
| V65 | Attivista, reazione ai tuoi 5 isolati (§5.1) | finché tieni almeno 5 isolati, ogni settimana, prima delle altre risposte della priorità 3: A2 nel tuo isolato più debole (come in V64), con l'evento di V60. Se non si può fare (per esempio c'è già stato un evento) non resta in sospeso: riprova la settimana dopo | [inventata per il gioco] |
| V66 | Contributi di chi ti segue (§3.1) | a ogni scatto, insieme al lavoro e prima degli stipendi, +5 crediti per ogni isolato che la fazione tiene dove chi la segue è più di chi si piega a lei (a pari numero, niente). Si conta la situazione a inizio scatto, come il pizzo: un isolato perso nello stesso scatto paga ancora quella volta, uno preso paga dallo scatto dopo. Vale con le stesse regole per te e per il rivale; la banda, che tiene con la paura, di norma non ne riceve. Con 5, un isolato che ti segue paga lo stipendio di un uomo. `CreditiContributo`, 0 la spegne (T31) | [inventata per il gioco] |
| V67 | Congedare un uomo (B8) | solo uomini liberi; 0 crediti e 0 tempo; il rivale non congeda mai. `CongedoPossibile`, falso la spegne (T31) | [inventata per il gioco] |

### 10.1 Quartiere vivo: qualità della vita, merito, parco e voce (T34)

Regole del gioco dal 26 dicembre 2026 (scelte da Tommaso dopo le misure, `Misure/quartiere-vivo/`). Tutte in `ParametriSimulazione`; cinque interruttori, accesi per difetto: `QualitaEMerito`, `PizzoImpoverisce`, `ParcoPossibile`, `ParcoDelRivale`, `VoceDelParco`. Con tutti e cinque spenti la partita è quella di prima (i test delle regole di prima li spengono in modo esplicito, con `Prova.RegoleDiPrima`).

**Nello scatto**, dopo presidio e pizzo: giudizio della gente (V73) → voce del parco (V81) → … → ricchezza e salute verso il fondo (V69, V71), poi l'ambiente dei parchi appena pronti (V70). Merito e isolati tenuti si leggono a inizio scatto.

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V68 | Qualità della vita di un isolato | media di ambiente, ricchezza e salute, da 0 a 100 (`QualitaEMerito`) | [inventata per il gioco] |
| V69 | Ricchezza | ogni settimana si sposta del 10% (`QuotaRicchezzaASettimana`) verso il suo fondo, che è la ricchezza iniziale (V2). La fabbrica (V46) toglie ricchezza ma non il fondo: risale da sola | [inventata per il gioco] |
| V70 | Ambiente | iniziale a caso tra 30 e 70 (`AmbienteMinimo`, `AmbienteMassimo`), con un generatore a parte ricavato dal seme; +25 con un parco pronto nell'isolato (`AmbienteParco`), +10 con almeno un parco pronto in un isolato confinante (`AmbienteParcoVicino`, conta una volta sola). Cambia subito quando il parco è pronto | [inventata per il gioco] |
| V71 | Salute | ogni settimana si sposta del 10% (`QuotaSaluteASettimana`) verso 15 + 0,4 × ambiente + 0,3 × ricchezza (`SaluteBase`, `SalutePerAmbiente`, `SalutePerRicchezza`) | [inventata per il gioco] |
| V72 | Merito di chi tiene l'isolato | qualità di oggi meno la qualità di quando l'ha preso (per gli isolati di partenza: quella dell'inizio). Negli isolati di nessuno non c'è | [ispirata a: Fiorina 1981, si giudica chi governa dai risultati] |
| V73 | Giudizio della gente | ogni settimana, a tutti gli abitanti di un isolato tenuto, sostegno verso chi lo tiene + merito × 0,1, entro ±2 (`MeritoPerSostegno`, `SostegnoMeritoMassimo`); il fondo del rancore verso di lui cambia di − merito × 0,5, entro ±10 e mai sotto 0 (`MeritoPerRancore`, `RancoreMeritoMassimo`). Gli aumenti seguono le idee in concorrenza (V24), non la testardaggine (V23) | [ispirata a: Fiorina 1981] per la direzione; numeri [inventata per il gioco] |
| V74 | Il pizzo impoverisce (`PizzoImpoverisce`) | nelle settimane in cui almeno una persona dell'isolato paga il pizzo, il fondo della ricchezza è più basso di 10 (`CaloRicchezzaPizzo`): qualità e merito di chi chiede il pizzo scendono piano | [ispirata a: Pinotti 2015] |
| V75 | Parco con i vicini (`ParcoPossibile`) | in un tuo isolato senza parco, con almeno 3 persone dell'isolato che ti seguono (`SeguaciParcoVicini`); 20 crediti e 2 mezze giornate (`CostoParcoVicini`, `TempoParcoVicini`; era 4 nelle misure, T34) | [inventata per il gioco] |
| V76 | Parco a pagamento | in un tuo isolato senza parco; 80 crediti e 1 mezza giornata (`CostoParcoPagato`, `TempoParcoPagato`) | [inventata per il gioco] |
| V77 | Cantiere | il parco è pronto dopo 3 scatti (`SettimaneParco`); niente cambia subito. Il parco resta all'isolato: se l'isolato passa di mano, lavora per chi lo tiene. Un isolato ha al massimo un parco (o un cantiere) | [inventata per il gioco] |
| V78 | Banda rivale e parco (`ParcoDelRivale`) | dopo i favori, il parco a pagamento nell'isolato dove sta spegnendo una rivolta, se lì non c'è e se ha i crediti; un cantiere alla volta | [inventata per il gioco] |
| V79 | Attivista rivale e parco | prima di allargarsi, il parco con i vicini in un suo isolato senza parco, dalla qualità più bassa (a pari qualità l'id più basso), se ha almeno 60 crediti (`CreditiParcoAttivistaRivale`); un cantiere alla volta | [inventata per il gioco] |
| V80 | Anteprima del parco | dice quando sarà pronto, dove potrà arrivare la voce e il merito di oggi con quello stimato con il parco pronto, a parità del resto (`MeritoStimatoConIlParco`: è una stima, nelle settimane del cantiere ricchezza e salute si muovono) | [inventata per il gioco] |
| V81 | La voce gira (`VoceDelParco`, variante A) | a ogni scatto, negli isolati che una fazione non tiene e che confinano con un suo isolato con il parco pronto e merito positivo: sostegno a tutti verso di lei pari al merito × 0,05, al massimo +1 (`MeritoPerVoceDelParco`, `SostegnoVoceDelParcoMassimo`). Conta solo il parco vicino migliore (a pari sostegno l'id più basso); un merito negativo non conta. Idee in concorrenza (V24), non testardaggine (V23) | [inventata per il gioco] |
| V82 | Dove arriva la voce (`DoveArrivaLaVoce`) | per ogni confinante: arriva (con il sostegno previsto a persona, prima delle idee in concorrenza e del limite a 100) oppure perché no: regola spenta, parco non pronto, isolato di nessuno, merito non positivo, vicino già suo, arriva già da un altro parco. `VociDelParco` tiene ogni voce arrivata, con la settimana e il sostegno arrivato davvero | [inventata per il gioco] |

### 10.2 Si segue chi convince di più (T36)

Regola del gioco dal 27 dicembre 2026, scelta da Tommaso dopo le misure (`Misure/divisi/`, era la variante D). Interruttore `SiSegueChiConvinceDiPiu`, acceso per difetto; i test delle regole di prima lo spengono con gli altri cinque. Vale solo contro l'attivista rivale.

| N. | Regola | Valore | Segno |
|---|---|---|---|
| V83 | Si segue chi convince di più | 1) per le azioni e le scelte degli eventi l'altro attivista perde metà della spinta (`QuotaIdeeInConcorrenza` 0,5, dopo la testardaggine e prima del limite a 100), non metà dell'aumento vero: Parlare su chi è già a 100 toglie comunque all'altro; contagio, merito e voce del parco restano come V24. 2) Chi ha sostegno ≥ `SogliaSegue` (60) verso tutti e due segue quello con almeno `DistanzaPerSeguire` (15) punti in più, altrimenti resta diviso; la paura non cambia. 3) Il rivale attivista parla (priorità 4) e aiuta (priorità 5) anche i divisi, dopo gli indecisi, prima quelli dove il suo sostegno supera di più il tuo (a parità l'id più basso). Misure su 300 semi, difficoltà 10: attivista contro attivista 36,7 → 28,0%, banda contro attivista 62,0 → 63,0%, partite con una contesa di almeno 10 settimane 38,7 → 7,0%, Parlare a vuoto 18 → 0%; contro la banda rivale nessun cambiamento | [inventata per il gioco] |

### 10.3 Costruire: lotti, servizi, mantenimento, quota e richieste (T39)

Regole del gioco dal 27 dicembre 2026 (parte 3, ramo `costruire`; misure in `Misure/costruire/`). Tutto in `ParametriSimulazione`; sei interruttori, accesi per difetto: `AmbulatorioPossibile`, `ClinicaPossibile`, `ScuolaPossibile`, `PoliziaPossibile`, `QuotaPossibile`, `RichiestePossibili`. Valgono per te e per i rivali. Con tutti e sei spenti la partita è quella della parte 2 (test `ImprontaParte2Tests`, impronte del commit a4b80fb); i test delle regole di prima li spengono con gli altri (`Prova.RegoleDiPrima`).

**Nello scatto:** all'inizio la quota scelta entra in vigore (V96); dopo il calo della paura, la polizia (V91); dopo la voce del parco, quota nessuna, discesa sopra il limite e scuola (V96, V97, V88); nel rancore il fondo della quota alta (V96); i contributi con la quota (V96); dopo la qualità: settimane aperte dell'ambulatorio, richieste (V98–V99), mantenimento (V95); dopo `Settimana++`, l'inaugurazione dell'ambulatorio (V89).

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V84 | Lotti | 2 per isolato (`LottiPerIsolato`); il parco ne occupa uno, ogni edificio uno; la clinica è l'ambulatorio ingrandito e non ne prende un altro. Un solo edificio per tipo in ogni isolato. L'edificio resta all'isolato: se l'isolato passa di mano, lavora (e si paga) per chi lo tiene | [inventata per il gioco] |
| V85 | Costruire | solo in un tuo isolato con un lotto libero. Con i vicini serve avere almeno 3 persone dell'isolato che ti seguono (`SeguaciEdificioVicini`); a pagamento no. Niente cambia subito: l'edificio è pronto dopo il suo numero di scatti, e apre la settimana in cui è pronto se il mantenimento è pagato | [inventata per il gioco] |
| V86 | Ambulatorio (`AmbulatorioPossibile`) | con i vicini 50 crediti e 6 mezze giornate, a pagamento 150 e 1; pronto dopo 4 scatti; aperto: fondo della salute +25 lì, +10 negli isolati confinanti (`SaluteAmbulatorio`, `SaluteAmbulatorioVicino`). Gli aiuti non si sommano: conta il più alto (anche tra ambulatorio e clinica); mantenimento 5 a settimana | [ispirata a: Bailey e Goodman-Bacon 2015, i centri di salute di comunità] |
| V87 | Clinica (`ClinicaPossibile`) | ingrandisce un ambulatorio che è stato aperto almeno 8 settimane in tutto (si contano solo le settimane aperte); con i vicini 40 crediti e 6 mezze giornate, a pagamento 120 e 1; pronta dopo 4 scatti, nel frattempo l'ambulatorio funziona e costa; aperta: fondo della salute +35 lì, +20 accanto; mantenimento 10 in tutto | [inventata per il gioco] |
| V88 | Scuola (`ScuolaPossibile`) | con i vicini 50 crediti e 6 mezze giornate, a pagamento 150 e 1; pronta dopo 6 scatti; aperta: coesione +1 a settimana fino a 80 (se è più alta non cambia); all'assemblea lì viene anche chi ha socievolezza almeno 50 (invece di 65; vale anche per il conto del rivale); mantenimento 5 | [ispirata a: Dee 2004, l'istruzione e la partecipazione civica] |
| V89 | Inaugurazione | quando un ambulatorio apre la prima volta, gli abitanti degli isolati confinanti conoscono chi tiene l'isolato | [inventata per il gioco] |
| V90 | Posto di polizia (`PoliziaPossibile`) | uno solo in tutto il quartiere, per tutte le fazioni insieme (anche in cantiere); 100 crediti e 1 mezza giornata, pronto dopo 2 scatti, mantenimento 5 | [ispirata a: SimCity] |
| V91 | Polizia aperta | paura −2 in più a settimana a tutti nell'isolato, verso tutte e due le parti, anche dove ci sono uomini (`CaloPauraPolizia`); intimidire, punizione esemplare e scontro lì danno sospetto come con un pallino di notorietà in più (`PalliniPolizia`) | [ispirata a: SimCity] |
| V92 | Chiudere e riaprire | gratis, 0 tempo; valgono dallo scatto dopo. Chiuso: niente effetto e niente mantenimento | [inventata per il gioco] |
| V93 | Demolire | 1 mezza giornata (`TempoDemolire`), anche il parco; libera il lotto subito, nessun rimborso; sostegno −3 verso di te a tutti nell'isolato (`CaloSostegnoDemolire`). Un cantiere demolito prima della fine che aveva esaudito una richiesta la rende ignorata (o promessa mancata) | [inventata per il gioco] |
| V94 | Anteprima | i costi e i requisiti dell'azione sono quelli di `PuoFare`; l'anteprima è l'esito della copia della partita, come per le altre azioni | [inventata per il gioco] |
| V95 | Mantenimento | a ogni scatto, dopo gli stipendi, per la settimana dopo: paga chi tiene l'isolato, prima gli edifici costruiti prima (in ordine di id). Se i crediti non bastano per uno, restano chiusi quello e tutti i successivi: chiude per primo l'ultimo costruito. Un edificio in un isolato di nessuno resta chiuso; la banda rivale non paga i servizi che conquista (il covo che si costruisce lei sì, dal 28 dicembre 2026: V190). Riapre da solo appena si può pagare. `PrevisioneCrediti` dice il mantenimento e quali edifici chiuderanno | [inventata per il gioco] |
| V96 | Quota per la cassa comune (`QuotaPossibile`) | sostituisce i 5 crediti fissi di V66 (chi contribuisce si decide come lì); si sceglie per isolato, gratis, vale dallo scatto e poi resta ferma 4 settimane (`SettimaneQuotaFerma`); torna normale quando l'isolato passa di mano. **Nessuna:** 0 crediti, sostegno +1 a settimana a tutti verso chi tiene l'isolato (idee in concorrenza). **Normale:** 5 crediti. **Alta:** 10 crediti; il sostegno verso chi tiene l'isolato non supera 80 (chi è sopra scende di 3 a settimana fino a 80); fondo del rancore +5; con merito almeno 10 il limite è 90 | [ispirata a: SimCity] |
| V97 | Limite del sostegno | vale per qualsiasi fonte di aumento (azioni, eventi, contagio, merito, voce, richieste): l'aumento si ferma al limite. Parlare e simili tra due attivisti tolgono comunque all'altro metà della spinta (V83). I cali (quota alta, richiesta ignorata, demolizione) toccano solo chi tiene l'isolato. I limiti non si sommano | [inventata per il gioco] |
| V98 | Richieste degli abitanti (`RichiestePossibili`) | dove contribuisci e tieni l'isolato da almeno 4 settimane; una sola richiesta aperta per fazione, almeno 4 settimane tra la chiusura di una e la successiva. Voci, solo se si possono fare davvero: ambulatorio con salute sotto 45; clinica con l'ambulatorio che si può ingrandire e salute sotto 45; parco con ambiente sotto 45; scuola con coesione sotto 45; polizia con paura media verso l'altra parte almeno 30; quota più bassa se è alta da 8 settimane. Si sceglie la voce più lontana dalla sua soglia, senza sorteggio (a parità l'isolato con l'id più basso e l'ordine delle voci); la quota solo se non manca altro. 8 settimane per rispondere; non ferma il gioco. Vale anche per l'attivista rivale (che la esaudisce quando può), non per la banda rivale | [inventata per il gioco] |
| V99 | Esito delle richieste | **esaudita** quando apri il cantiere o abbassi la quota: +8 a tutti lì e +4 a tutti nei confinanti non tuoi (idee in concorrenza); **ignorata** alla scadenza: −8 e coesione −5 lì, e per 8 settimane il limite di V97 (80, 90 con il merito); **promettere**: una volta sola, gratis, +4 settimane; promessa mancata: −16, coesione −10, limite per 16 settimane. Se perdi l'isolato la richiesta cade senza effetti | [inventata per il gioco] |
| V100 | Attivista rivale e servizi | prima esaudisce la sua richiesta (con i vicini se può, se no a pagamento); poi, un cantiere alla volta e solo se dopo aver pagato gli restano 40 crediti (`CreditiRestantiEdificioRivale`): l'ambulatorio nel suo isolato con la salute più bassa, la polizia dove la tua paura media è almeno 30 (`PauraPoliziaRivale`), la clinica, la scuola (coesione più bassa); quota sempre normale. La banda rivale non costruisce servizi e continua con parco e pizzo | [inventata per il gioco] |
| V101 | Scelta del lotto | costruire (parco compreso) si fa su un lotto preciso, scelto dal menu del lotto; un lotto occupato rifiuta («lotto occupato»). Senza lotto indicato (il rivale, le partite registrate prima) vale il primo libero, come prima. La clinica resta nel lotto dell'ambulatorio | [inventata per il gioco] |
| V102 | Quota abbassata su richiesta (`QuotaSuRichiestaSenzaPremio`) | abbassare la quota quando gli abitanti lo chiedono chiude la richiesta senza penalità ma **senza** il +8/+4 di V99; poi in quell'isolato la quota alta non si può rimettere per 8 settimane (`SettimaneQuotaAltaBloccata`, motivo «alta bloccata»). Il limite del sostegno con la quota alta (V96) ha numeri suoi, 80 e 90 con il merito (`LimiteSostegnoQuotaAlta`, `LimiteSostegnoQuotaAltaConMerito`), uguali a prima | [inventata per il gioco] |

### 10.4 Quartiere in fermento, parte 1: caselle, demolizioni, negozi e attività (T42)

Regole del gioco dal 27 dicembre 2026 (ramo `quartiere-in-fermento`; testo del passo in `docs/PASSO_QUARTIERE_IN_FERMENTO.md`, parte 1). Undici interruttori in `ParametriSimulazione`, accesi per difetto: `CaselleEPiccoli`, `DemolireConMacerie`, `NegoziIndipendenti`, `AttivitaPossibili`, `LavoraPerTe`, `SupermercatoSoffoca`, `Scioperi`, `Bancarotta`, `CoperturaPossibile`, `PrestitiPossibili` (più `QuotaSuRichiestaSenzaPremio` della parte 0). Con tutti spenti la partita è quella della parte 0 (test `ImprontaFermentoTests`). Ogni sorteggio nuovo (negozi iniziali e gestori) usa un generatore suo ricavato dal seme: gli altri sorteggi non cambiano. Valgono per te e per i rivali; il rivale non usa ancora le attività (parte 5).

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V103 | Caselle | il fondo dell'isolato ha 4 caselle in fila (`CasellePerIsolato`); i 2 lotti di prima sono 2 caselle ciascuno. Un edificio intero prende le 2 caselle di una metà, uno piccolo una. Senza casella indicata si riempie prima la metà già iniziata. Con la regola spenta restano i 2 lotti | [ispirata a: SimCity, zone di taglia diversa] |
| V104 | Edifici piccoli | parco, ambulatorio e scuola hanno la versione piccola; clinica e polizia no. Il piccolo costa la metà (`QuotaPiccolo`) di crediti, tempo, settimane e mantenimento, arrotondati per eccesso, e fa metà effetto (anche sui confinanti; la scuola piccola chiede socievolezza 57 invece di 50, `SocievolezzaAssembleaScuolaPiccola`). Un solo edificio per tipo, piccolo o intero. Esaudisce una richiesta a metà: +4 lì e +2 accanto (`SostegnoRichiestaPiccolo`, `…Vicini`). **Ampliare**: l'altra metà del costo e del tempo, se la casella accanto è libera; intanto il piccolo funziona. La clinica nasce solo da un ambulatorio intero | [inventata per il gioco] |
| V105 | Demolire | costa 10 crediti (`CostoDemolire`), 5 un piccolo, oltre alla mezza giornata e al sostegno −3 di prima. Lascia macerie: ambiente −2 a casella (`AmbienteMaceriePerCasella`) finché la casella resta vuota; spariscono all'inizio di un cantiere. Un negozio indipendente che chiude non lascia macerie; vendere un'attività nemmeno | [inventata per il gioco] |
| V106 | Negozi indipendenti | 3 all'inizio in isolati diversi (`NegoziIniziali`), ognuno con un gestore. Dove la qualità resta almeno **67** per 4 settimane apre una bancarella (una per isolato), dopo altre 4 diventa negozio se c'è una casella; dove resta sotto **40** per 4 settimane uno chiude; dove si paga il pizzo non ne aprono. Il testo del passo diceva 60/35 con l'indicazione di spostarle se ne nascevano più di 6: con 60/35 ne nascevano 10–14 a partita; con 67/40, su 300 semi, da 1,5 a 7,9 di media secondo il copione (`Misure/fermento/parte1_negozi_67_40.md`). Rende a chi tiene l'isolato 3 crediti a settimana, 6 con il pizzo | [ispirata a: SimCity] |
| V107 | Attività tue | commercio (bancarella → negozio → supermercato) e artigianato (bottega → laboratorio → officina), con costi, settimane, posti e resa della tabella 1b del passo; al massimo 2 per isolato, non negli isolati del rivale. Resa in proporzione ai posti occupati; il livello di prima funziona mentre si ingrandisce; si cresce dopo 4 e 5 settimane aperta. Comprare un indipendente: 60 crediti e 2 mezze giornate, il gestore lavora per te. Vendere: metà del costo dell'ultimo livello. L'officina toglie 10 all'ambiente. Crisi (commercio con ricchezza sotto 30, tutte nei due isolati della fabbrica chiusa): resa 0 e perdita 0/2/8 (commercio) o 0/2/6 (artigianato). Con la banda che tiene l'isolato un terzo della resa va a lei e non si cresce; con l'attivista rivale non si cresce | [inventata per il gioco] |
| V108 | Lavora per te | terza posizione: assumere (1 mezza giornata, stesso isolato, posto libero) o prendere un cliente (officina o supermercato, 3 crediti a settimana a testa, al massimo 4). Conta per il 60% e il 40% dell'isolato e per la vittoria, non per passaparola, militanti e quota; se segue anche te conta una volta; se segue o teme il rivale è diviso; chi lavora per te e si piega a te non paga il pizzo. Chi perde il posto: rancore +10. Licenziare è gratis. Se vinci soprattutto così, il finale lo racconta | [inventata per il gioco] |
| V109 | Il supermercato soffoca | nel suo isolato e nei confinanti bancarelle e negozi rendono la metà (`QuotaSoffocati`); gli indipendenti chiudono dopo 4 settimane se la qualità è sotto 60; dove uno chiude per questo: coesione −5 e sostegno verso il padrone −5 | [ispirata a: Jia 2008] |
| V110 | Sciopero | in un'attività con almeno 2 dipendenti, quando più di metà ha rancore verso il padrone oltre la propria prudenza: resa 0, nessuno conta. Si sceglie dalla scheda: pagare 10 crediti a testa; chiudere una settimana e ascoltarli (rancore −10); mandare un uomo (solo con un uomo libero: paura +15, rancore +20, sospetto +10). Dopo, 4 settimane di tregua. Lavorare porta il fondo del rancore a 10 in officina e a 15 al supermercato; ogni settimana di crisi +5 di rancore ai dipendenti | [ispirata a: Granovetter 1978] |
| V111 | Bancarotta | sconfitta: 4 settimane di fila (`SettimaneBancarotta`) senza pagare tutte le uscite fisse (stipendi, edifici, perdite delle attività, rate), solo con almeno un'attività o un prestito. Il bilancio lo avvisa dalla prima settimana | [inventata per il gioco] |
| V112 | Copertura | se qualcuno ti paga il pizzo da qualche parte (V234), ogni tua attività dà sospetto +1 a settimana. Una sola può essere la copertura: +4 crediti e un altro +1 di sospetto; con una retata o una denuncia contro di te chiude 4 settimane. Segnarla è gratis, si toglie dalla scheda | [inventata per il gioco] |
| V113 | Prestiti | uno per volta, non nelle ultime 12 settimane; 100 crediti subito. Banca (serve un isolato tuo): 12 rate da 10; dopo 2 rate saltate si prende la tua ultima attività, se non ne hai sostegno −5 nei tuoi isolati e niente più prestiti. Strozzino: 10 rate da 15; ogni rata saltata +5 sulle successive e sostegno −5 nell'isolato di casa; se il rivale è la banda le rate vanno a lei e ogni rata saltata dà paura di lei +10 lì. Le rate saltate restano dovute | [inventata per il gioco] |

### 10.5 Quartiere in fermento, parte 2: edifici nuovi, lavori e azioni (T43)

Regole del gioco dal 27 dicembre 2026 (testo del passo in `docs/PASSO_QUARTIERE_IN_FERMENTO.md`, parte 2). Dieci interruttori in `ParametriSimulazione`, accesi per difetto: `CentroSocialePossibile`, `CampoSportivoPossibile`, `MensaPossibile`, `CovoPossibile`, `IlluminarePossibile`, `FestaPossibile`, `VolantiniPossibili`, `CollaboratoriPossibili`, `FarIncontrarePossibile`, `PortareViaUnUomoPossibile`. Con tutti spenti la partita è quella della parte 1 (impronte identiche). Tre generatori nuovi ricavati dal seme (legami, feste, uomini). «Con i vicini» = almeno 3 persone che ti seguono nell'isolato. Il rivale non usa ancora le novità (parte 5).

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V114 | Centro sociale | con i vicini 40 crediti e 4 mezze giornate, pagato 120 e 1; pronto in 4 settimane, 5 crediti a settimana. Ogni 2 settimane un legame tra due persone che non si conoscono, una dell'isolato e una dell'isolato o di un confinante, al massimo 6; le assemblee lì danno +3 a chi viene. Piccolo: ogni 4 settimane, al massimo 3 | [inventata per il gioco] |
| V115 | Campo sportivo | 30 + 4, oppure 100 + 1; pronto in 3, 3 a settimana. All'apertura un legame con ogni confinante (piccolo: al massimo 2 isolati); ogni settimana +1 di sostegno a chi tiene l'isolato da chi ha socievolezza almeno 50 | [inventata per il gioco] |
| V116 | Mensa | 20 + 4, oppure 80 + 1; pronta in 2, 6 a settimana; solo dove la ricchezza è sotto 45 (resta aperta se risale). Fondo della salute +10 (si somma all'ambulatorio), fondo del rancore verso chi tiene l'isolato −10 (piccola: metà) | [inventata per il gioco] |
| V117 | Covo | solo pagato, 60 + 1, pronto in 2, 4 a settimana, solo in un isolato tuo con 2 tuoi uomini. Finché è aperto: paura di chi l'ha costruito +1 a settimana nei confinanti non suoi, sospetto +1 a settimana, denuncia contro di lui +10. Non dove c'è il posto di polizia. Vale anche per la banda rivale (V190) | [inventata per il gioco] |
| V118 | Illuminare e ripulire | in un isolato tuo, 15 crediti e 1 mezza giornata: sgombera le macerie, ambiente +10 per 6 settimane, paura di tutti −5 subito. Si rifà quando le luci si spengono | [inventata per il gioco] |
| V119 | Festa di quartiere | 40 crediti e 3 mezze giornate, dove almeno 3 persone stanno con te, una ogni 6 settimane per isolato. Vengono chi ti conosce e i suoi conoscenti dei confinanti con socievolezza almeno 50: sostegno +6 (per la testardaggine), coesione +5, 2 legami nuovi. Se la banda ha uomini lì, 50% che la rovini: metà effetto, 1 legame, paura +5. Con l'attivista rivale in scena chi viene dà +2 anche a lui | [inventata per il gioco] |
| V120 | Volantini | 10 crediti e 1 mezza giornata, un isolato, una volta ogni 3 settimane per isolato: sostegno +2 (per la testardaggine) a chi non sta con il rivale, mai oltre 40; chi ha socievolezza almeno 50 da allora ti conosce | [inventata per il gioco] |
| V121 | Collaboratore | una persona dell'isolato, tuo militante o che lavora per te: 1 mezza giornata, poi 5 crediti a settimana (se non li paghi salta la settimana). Al massimo 3, e uno ogni due isolati tuoi arrotondato per eccesso (almeno 1). Ordini: convincere (2 persone a settimana, metà effetto di un Parlare), difendere (paura del rivale −3 a settimana, l'intimidazione lì fa metà effetto), aiutare (ogni 2 settimane un aiuto da 20 crediti a chi è più vicino a seguirti, solo se ti restano almeno 40). Se smette di stare con te l'incarico finisce; cambiare ordine e revocare non costano | [inventata per il gioco] |
| V122 | Far incontrare | 1 mezza giornata, una volta a settimana: due persone che ti conoscono, almeno una sta con te, stesso isolato o confinanti, non si conoscono; nessuna delle due oltre 8 conoscenti. Diventano conoscenti | [inventata per il gioco] |
| V123 | Portare via un uomo | 30 crediti e 2 mezze giornate, una volta ogni 4 settimane, dove la banda rivale ha uomini e almeno una persona ti segue. 60%: la banda perde l'uomo, che passa con te se hai già avuto uomini, altrimenti lascia il quartiere. 40%: imboscata, perdi un uomo lì se ne hai, altrimenti paura +15 a chi ti segue lì | [inventata per il gioco] |

### 10.6 Quartiere in fermento, parte 3: le persone (T44)

Regole del gioco dal 27 dicembre 2026 (testo del passo in `docs/PASSO_QUARTIERE_IN_FERMENTO.md`, parte 3). Due interruttori in `ParametriSimulazione`, accesi per difetto: `CaratteriPossibili`, `IncertiPossibili`. Con tutti e due spenti le partite sono quelle della parte 2. I caratteri si sorteggiano con un generatore a parte ricavato dal seme (gli altri sorteggi non cambiano).

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V124 | Caratteri | al più uno per persona, anche per il rivale: 28% nessuno, poi altruista, ambizioso, brontolone, orgoglioso, festaiolo, riservato al 12% ciascuno. Parlare ×0,75 (ambizioso, festaiolo), ×0,5 (brontolone), ×1,25 (orgoglioso), ×1,5 (riservato); assemblee, feste e volantini ×1,5 (festaiolo), ×0,5 (riservato); aiuti e favori ×0,5 all'orgoglioso; l'orgoglioso intimidito: paura ×0,5, rancore ×2; l'altruista conoscente di chi riceve un aiuto: ×2, di chi riceve un favore: +2× il sostegno dei conoscenti dell'aiuto, di chi viene intimidito: rancore ×2; ambizioso assunto: sostegno +10, da collaboratore resa ×1,5; brontolone: merito, richieste esaudite e ignorate ×2 | [inventata per il gioco] |
| V125 | Perché non ti segue | nella scheda: com'è (tratti e carattere), intorno (uomini, conoscenti che seguono qualcuno, qualità), da perdere (negozio, lavoro, paura del rivale almeno metà soglia), con lei funziona (le due azioni possibili che le danno di più secondo l'anteprima). Per chi ti segue: le due cause più grandi di sostegno nelle ultime 8 settimane e che cosa potrebbe fartela perdere | [ispirata a: OpenSim, giudizio come indole × contesto × vincoli] |
| V126 | Incerti | chi teme il rivale almeno 50, con il rivale in scena, se nelle ultime 4 settimane non gli hai parlato né l'hai aiutato: appare piegato al rivale con un «?»; il sostegno verso di te si vede come un intervallo largo 30 che lo contiene, mai centrato (cambia ogni settimana); è fuori dai conti «con te» e «col rivale» di targhe, schede, cronaca e avvisi; nelle medie vale il centro dell'intervallo; l'anteprima non dice se cambia posizione. Solo quello che vedi: le regole usano il valore vero | [inventata per il gioco] |
| V127 | Opzione degli incerti | nel menu «Chi ha paura non dice che cosa pensa: sì/no», accesa e ricordata tra le sessioni; vale dalla partita che comincia | [inventata per il gioco] |

### 10.7 Quartiere in fermento, parte 4: situazioni, elezioni, storie (T45)

Regole del gioco dal 27 dicembre 2026 (testo del passo in `docs/PASSO_QUARTIERE_IN_FERMENTO.md`, parte 4). Interruttori in `ParametriSimulazione`, accesi per difetto: `EventiPiuFitti`, `InfluenzaPossibile`, `LottoContesoPossibile`, `NegoziantiPossibile`, `IncendioPossibile`, `BlackoutPossibile`, `PoliziottoPossibile`, `CorromperePossibile`, `ElezioniPossibili`, `StoriePossibili`. Con tutti spenti le partite sono quelle della parte 3. I sorteggi nuovi usano generatori propri ricavati dal seme (eventi, polizia, storie). Ogni momento ha almeno una scelta gratuita e possibile.

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V128 | Ritmo degli eventi | il primo come prima (6–8 settimane), poi uno ogni 4–6; al più uno a settimana (l'assemblea del rivale non apre il dilemma se c'è già stato un evento); nessuno nelle ultime 3 settimane. Mentre una storia è aperta, i suoi momenti prendono il posto degli eventi a caso | [inventata per il gioco] |
| V129 | Influenza | in un isolato con salute sotto 35 senza clinica vicina. Curare tutti: 40 crediti (20 con un ambulatorio lì), salute +15. Chiedere ai vicini: 3 mezze giornate, salute +8, coesione +3. Aspettare: salute −10 e, dopo 2 settimane, −10 negli isolati accanto con salute sotto 45 | [inventata per il gioco] |
| V130 | Lotto conteso | in un tuo isolato con mezzo isolato libero e una bancarella indipendente. Parco a metà prezzo (comincia subito): gestore −10 di sostegno a te. Negozio subito: gli altri abitanti −3. Non decidere: coesione −5 | [inventata per il gioco] |
| V131 | Negozianti contro il supermercato | quando ingrandisci a supermercato con negozi indipendenti lì o accanto. Andare avanti; accordo (rende il 25% in meno e non soffoca); comprare i loro negozi (60 crediti l'uno, diventano tuoi e chi li gestiva lavora per te) | [inventata per il gioco] |
| V132 | Incendio e Riparare | solo su edifici e attività tuoi nei tuoi isolati: chiusi finché non si riparano. Riparare costa il 40% del prezzo a pagamento (metà per un piccolo), senza tempo; con i vicini: 3 mezze giornate e 3 persone dell'isolato che ti seguono. Un edificio riparato più tardi riapre dalla settimana dopo, se pagato | [inventata per il gioco] |
| V133 | Blackout | due isolati accanto, 2 settimane: edifici e attività chiusi, ambiente −10, niente mantenimento. Squadra privata 30 crediti (luce subito); organizzare i vicini 2 mezze giornate, coesione +5 (il buio resta); aspettare: sostegno a te −3 nei due isolati | [inventata per il gioco] |
| V134 | Il poliziotto chiude un occhio | con la banda in scena e un posto di polizia aperto: per 2 settimane non frena la banda. Denunciare (serve un testimone valido): sospetto della banda +20; pagare di più 60 crediti; lasciar correre | [inventata per il gioco] |
| V135 | Corrompere il posto di polizia | con almeno 2 uomini (restano), 80 crediti e 1 mezza giornata, se c'è un posto aperto non già corrotto. Per 8 settimane non abbassa la paura di chi ha corrotto, non gli dà pallini di notorietà e alle elezioni chi si piega a lui non vota libero. Ogni settimana 10% di essere scoperti: sospetto +20 e il posto torna pulito. Dopo una pulizia resta protetto per un po' (V149) | [inventata per il gioco] |
| V136 | Elezioni | alla settimana metà della durata; 4 settimane prima comincia la campagna: feste, assemblee e volantini ×1,5 per tutti e due. Votano per una parte chi la segue, chi lavora per lei e chi si piega a lei (chi si piega nell'isolato di un posto di polizia aperto e non corrotto da quella parte vota libero); gli altri votano chi sostengono di più se arriva a 30, altrimenti non votano. Chi vince: 100 crediti e per 8 settimane edifici, parchi e ampliamenti a metà prezzo; a pari voti nessuno. Prima del voto la stima per isolato, con gli incerti a parte | [inventata per il gioco] |
| V137 | Storie | tre storie, una volta sola ciascuna, di tre momenti a 3–5 settimane l'uno dall'altro (tabella nel passo): il negoziante minacciato (con la banda), due famiglie in lite, chi cerca lavoro. Il terzo momento dipende dalle scelte di prima; le scelte restano nei ricordi della persona. Una storia si chiude prima se il negozio o la persona non ci sono più | [inventata per il gioco] |

### 10.8 Quartiere in fermento, parte 5: rivali ed equilibrio (T46)

Regole del gioco dal 27 dicembre 2026 (testo del passo in `docs/PASSO_QUARTIERE_IN_FERMENTO.md`, parte 5). Interruttori in `ParametriSimulazione`, accesi per difetto: `UominiLegatiAgliIsolati`, `ReazioneForte`, `RivaleUsaLeNovita`. Con tutti spenti le partite sono quelle della parte 4. Nessun sorteggio nuovo. Misure in `Misure/fermento/parte5_*.md`.

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V138 | Uomini legati agli isolati | sostituisce la soglia di crediti di V55 e V63 (che resta solo con la regola spenta). Per tutti e due: al massimo 3 uomini, più 3 per ogni isolato tenuto (2 dove c'è un campo sportivo, 3 in più con un covo). Reclutare oltre il limite è rifiutato («troppi uomini»); l'uomo che cambia fazione per gli stipendi non passa se l'altra è al limite. Chi è oltre il limite perché ha perso isolati perde un uomo a settimana, prima tra i liberi. La banda rivale recluta un uomo a settimana se è sotto il limite e dopo le restano gli stipendi di 4 settimane (8 con meno di 10 mezze giornate, 2 con più di 10) | [inventata per il gioco] |
| V139 | Reazione più forte | a 4 isolati del giocatore il rivale annuncia il suo isolato più debole (meno persone con lui); a 5 (gli isolati per vincere) ci mette tutto il tempo e i crediti, prima di ogni altra priorità tranne nascondersi e spegnere le rivolte. La banda recluta finché può, porta lì tutti gli uomini, fa una punizione a settimana; l'attivista fa assemblea, poi festa o volantini, poi Parlare finché ha tempo. Stesse regole e costi del giocatore. Il pannello del rivale e la cronaca lo dicono | [inventata per il gioco] |
| V140 | L'attivista rivale usa le novità | dopo ambulatorio e scuola: centro sociale dove la coesione è più bassa, poi mensa dove la salute è più bassa; volantini nell'isolato annunciato dopo l'assemblea; porta via un tuo uomo se ne hai e gli restano 60 crediti; festa nel suo isolato con meno gente con lui; un collaboratore (Convincere) da 3 isolati; ripara le sue cose. Non apre attività. Sindacato: la sua assemblea in un isolato dove hai dipendenti dà rancore verso di te +10 a tutti i partecipanti | [inventata per il gioco] |
| V141 | La banda rivale usa le novità | un covo (nessun cantiere aperto, crediti oltre la riserva degli edifici); una bancarella o una bottega nei suoi isolati, poi la copertura; un uomo dove hai fatto festa la settimana prima, se confina con lei (rovina le feste); corrompe il posto di polizia aperto nei suoi isolati o accanto; ripara le sue cose. Il pizzo sulle tue attività nei suoi isolati c'era già | [inventata per il gioco] |
| V142 | Posti di supermercato e officina | supermercato da 5 a 9 posti, officina da 4 a 3 (correzione della misura 5d: in un isolato stanno due officine ma un solo supermercato, e il solo artigianato vinceva sempre più del solo commercio) | [inventata per il gioco] |

### 10.9 Quartiere in fermento, parte 6: capire, seguire, riprendere (T47)

Regole dell'interfaccia dal 27 dicembre 2026 (testo del passo in `docs/PASSO_QUARTIERE_IN_FERMENTO.md`, parte 6). Nessuna regola del nucleo cambia, nessun sorteggio nuovo: le partite sono quelle della parte 5. Le regole senza fonte sono [inventata per il gioco].

| N. | Che cosa | Regola | Fonte |
|---|---|---|---|
| V143 | Obiettivi guidati | uno alla volta, in un riquadro in basso a sinistra sulla mappa, nell'ordine: parla con 3 persone, guarda la vista Influenze, un'assemblea (se non usi gli uomini) o presidiare (se li usi: hai uomini o ne hai reclutato uno), il primo isolato, costruisci qualcosa, apri il bilancio, apri un'attività (se le attività ci sono), assumi qualcuno (se hai un'attività), apri i grafici, tre isolati. Fino a 10 proposti per partita. Ognuno dice perché serve e dove cliccare, e illumina l'azione nella barra. Niente premi. «Salta» passa al seguente; «Basta obiettivi» li spegne, e il menu lo ricorda (si riaccendono da lì). Un obiettivo già raggiunto non si propone | [inventata per il gioco] |
| V144 | Avvisi | al più 5, in cima alla colonna di sinistra, in quest'ordine: crediti che non basteranno allo scatto (o uscite fisse non pagate), isolato tuo vicino alla perdita (meno di 10 punti sopra il 40%, con le persone come le vedi), richiesta a 2 settimane o meno dalla scadenza e non promessa, edificio o attività tua bruciata, attività tua pronta con un posto libero, edificio o parco tuo appena finito. Un clic porta all'isolato (i crediti aprono il bilancio). Spariscono quando il motivo non c'è più; «×» li chiude: crediti e pericolo tornano la settimana dopo se il motivo resta, gli altri non tornano. Niente che sia solo cronaca | [inventata per il gioco] |
| V145 | Grafici | quattro, settimana per settimana, tu e il rivale su un solo asse da 0: isolati tenuti (con il numero che serve), crediti, sostegno medio nel quartiere, persone con ciascuno (come le vedi: gli incerti nascosti non contano). Segnati con un numero gli eventi grossi e le elezioni. Si aprono dalla barra in alto (o F10) e dalla fine della partita; mentre sono aperti la partita è ferma. Alla fine, i tre momenti decisivi (i passaggi di mano che hanno deciso la partita) con la causa: quella che ha dato più sostegno verso chi ha preso l'isolato in quella settimana, quella prima e quella dopo | [inventata per il gioco] |
| V146 | Salvare e riprendere | salvataggio automatico a ogni azione, scelta e scatto, in un file suo (non in `Partite/`, anche con il registro spento); uno solo, l'ultima partita. «Salva ed esci» torna al menu; «Riprendi» nel menu dice la settimana e il seme, e riprende la stessa partita anche a metà settimana e con un evento aperto (fermata sull'evento). Una partita finita non si riprende. Si riprende con i parametri del file (T69: anche dopo un cambio di numeri; le regole nuove che il file non ha restano spente). Un file di un'altra versione (formato diverso, o un parametro nuovo o tolto che conta) o rovinato dà un messaggio, mai un errore. Provvisorio: rigioca le mosse (T47) | [inventata per il gioco] |
| V147 | Suoni e musica | generati dal codice: azione riuscita, azione rifiutata, isolato preso, isolato perso, cantiere finito (edificio o parco tuo), evento, avviso nuovo, crediti cresciuti allo scatto; un sottofondo leggero di 16 secondi che si ripete. Nel menu volume di effetti (0,7 all'inizio) e di musica (0,4) e muto, ricordati. Provvisorio: i nomi dei suoni sono separati da come sono fatti (T47) | [inventata per il gioco] |
| V148 | Guida per modo di giocare | tre pagine nuove nella guida: «Da attivista», «Con gli uomini», «Da imprenditore», con l'idea, come si comincia, le azioni e a che cosa stare attenti, con i numeri dei parametri | [inventata per il gioco] |

### 10.10 Polizia chiara (T50)

Regole dal 27 dicembre 2026, nate dalla partita `Partite/2026-12-27_18-18-02_seme821008.jsonl` (la banda ricorrompeva il posto la stessa settimana della denuncia). Interruttore in `ParametriSimulazione`, acceso per difetto: `PoliziaProtettaDopoLaPulizia`; spento, le partite sono quelle di prima (impronte uguali). Nessun sorteggio nuovo. Misure in `Misure/polizia-chiara/misure.md`.

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V149 | Posto ripulito, protetto | dopo la denuncia del poliziotto o la corruzione scoperta nessuno può corromperlo per 8 settimane (`SettimaneProtettaDenuncia`); dopo «Pagare di più» per 4 (`SettimaneProtettaPagando`); se la corruzione finisce da sola, niente protezione. Vale per te e per il rivale. Corrompere è rifiutato con il motivo «ripulito da poco» e la settimana da cui si può di nuovo | [inventata per il gioco] |
| V150 | Lo stato del posto si vede | «Pulito», «Protetto fino alla settimana N» oppure «Corrotto dalla banda fino alla settimana N: non frena la paura della banda», nella scheda dell'edificio, nella scheda dell'isolato, nella vista Paura e nel riquadro al passaggio. Corrotto: lampeggiante spento (riga nella legenda). Le scelte dell'evento dicono quanto resta protetto; il menu del lotto, prima di pagare, dice che la banda può corromperlo e che cosa puoi fare; la guida lo spiega dal tuo lato | [inventata per il gioco] |
| V151 | Il conto della paura | nella scheda dell'isolato (dove il rivale ha uomini o c'è il posto) e nella vista Paura: quanto cambierà la paura verso il rivale la settimana dopo, in media sulle persone, senza le azioni, con le voci (uomini, nessun uomo, posto di polizia, covo accanto, collaboratore che difende); calcolato dal nucleo come lo scatto (`Partita.ContoDellaPaura`). Se il limite 0–100 cambia il totale, lo dice | [inventata per il gioco] |
| V152 | Uomini del rivale, Difesa e militanti | dove il rivale ha uomini: la Difesa (anteprima e frase dopo) dice che ferma le intimidazioni, non la paura che portano gli uomini, e quanti ne restano; nella scheda i modi per mandarli via (Porta via un uomo, Denunciare) con il costo e, se spenti, il motivo; la riga «Militanti»: quanti su quelli che ti seguono e quanti ne servono per una Difesa (gli uomini del rivale lì). Nella scheda di chi ti segue: «Militante a sostegno 85: ora 72» | [inventata per il gioco] |
| — | Variante da misurare: uomini fermi | `UominiFermiSiSpostano`: misurata in T50 (uomini fermi dal 73–82% al 42–51%), **tolta dal codice** il 27 dicembre 2026 dopo la misura della parte 1 del rivale vivo, che la sostituisce (V153) | [inventata per il gioco] |

### 10.11 Un rivale vivo (passo in `docs/PASSO_RIVALE_VIVO.md`)

Regole dal 27 dicembre 2026. Ogni regola ha il suo interruttore in `ParametriSimulazione`, acceso per difetto; con tutti spenti le partite sono quelle di prima (impronte e misure di T50 identiche). Ogni estrazione nuova usa un generatore suo, derivato dal seme. Il rivale agisce solo con `PuoFare`/`Esegui`, legge solo lo stato pubblico e paga gli stessi costi. Misure in `Misure/rivale-vivo/` (solo in locale).

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V153 | Il piano del rivale (`PianoDelRivale`) | al posto di «si allarga» il rivale ha un piano: **prendere** un isolato di nessuno o **toglierti** uno tuo (confinanti con uno suo; senza isolati, quello di partenza), **difendere** uno suo in bilico (al massimo 2 persone sopra la soglia per perderlo, `MargineInBilico`, e tu ci sei con uomini o gente). Punteggio: peso × valore / (1 + gente che gli manca × difficoltà + tua difesa × peso della difesa); valore = 10 + 3 per attività + 3 per edificio + 2 per confinante non suo; difficoltà da 0,5 a 1,5 con la coesione (la banda preferisce la bassa, l'attivista l'alta, come prima); tua difesa = tuoi uomini + 3 con la Difesa attiva + 2 per un collaboratore che difende + (contro la banda) 2 per un posto di polizia aperto e non corrotto lì o accanto e 0,5 per militante. Difendere: peso × valore (doppio nell'isolato di casa) × persone che servono / 2. A parità l'id più basso. Comincia la settimana dopo la scelta, come la voce. Le priorità urgenti restano prima (nascondersi, rivolte, difendersi, reazione forte) | [inventata per il gioco] |
| V154 | Si accorge se non funziona | ogni 3 settimane (`SettimaneControlloPiano`) guarda la gente che gli manca, contata con le frazioni (chi non sta con nessuno conta per quanto gli manca alla soglia del sostegno o della paura, chi sta con te o è diviso conta 1): se non è calata di almeno 3 (`ProgressoMinimoPiano`; 2,5 fino alla parte 6, 3 dalla taratura della parte 7, V189), lascia l'isolato e non ci torna per 6 settimane (`SettimaneIsolatoLasciato`). Prima del controllo cambia solo per un isolato che vale 1,5 volte tanto (`FattoreCambioPiano`). Con 2,5 gli uomini fermi scendono sotto il 30% e gli incontri restano tra 20 e 80 (misura su 300 semi) | [inventata per il gioco] |
| V155 | Gli uomini non restano dove non servono | la banda porta sul piano gli uomini che ha negli isolati non suoi; senza piano, i liberi e gli sparsi vanno nel suo isolato più minacciato | [inventata per il gioco] |
| V156 | Il temperamento (`Temperamento`) | uno per partita dal seme, un terzo ciascuno: **prudente** (togliere ×0,7, difendere ×1,6, difesa ×1,5, controllo ogni 4 settimane, cambio a 2 volte), **impulsivo** (togliere ×1,4, difendere ×0,7, difesa ×0,6, ogni 2 settimane, cambio a 1,25), **calcolatore** (togliere ×1,2, difesa ×2, ogni 3, cambio a 1,5). Cambia solo pesi e pazienza (e, dalla parte 4, la parola data), non le risorse. Lo vedi nel pannello del rivale dopo la metà della partita (prima, spiando) | [inventata per il gioco] |
| V157 | I crediti che avanzano (`RivaleUsaICrediti`) | tolte le spese fisse di 4 settimane (`SettimaneCreditiDaTenere`: stipendi, mantenimento, uscite degli affari), il resto lo usa: la banda recluta uomini sotto il limite di V138 finché le restano costo e 4 stipendi; l'attivista fa una festa nell'isolato del piano (se non ci sono abbastanza persone con lui, nel suo con meno gente) e aiuta chi esita nell'isolato del piano | [inventata per il gioco] |
| V158 | Le voci doppie (`VociDoppie`) | la voce nomina due isolati possibili in ordine di id: quello vero e il secondo per punteggio (senza piano, il secondo per lo stesso criterio di prima). Se non ce n'è un altro credibile ne nomina uno e dice che è sicuro. Restano esatte le voci della reazione a 4 e 5 isolati. Quello vero non si vede da nessuna parte (frasi, tratteggio su tutti e due, cronaca, ordine dei nomi); lo scrive solo il registro della partita | [inventata per il gioco] |
| V159 | Sabotare (`Sabotare`) | 2 mezze giornate, almeno 2 uomini tuoi nell'isolato (restano tuoi), contro un edificio o un'attività dell'altro, pronta e non già fuori uso: resta chiusa finché non viene riparata, come dopo l'incendio (V132), e sulla mappa ha due assi rosse incrociate. Sospetto +15, +30 se nell'isolato o accanto c'è un posto di polizia aperto e non corrotto da chi sabota; paura di chi sabota +5 a chi abita lì. Impedito mentre l'altro ha la Difesa attiva in quell'isolato. Uno ogni 6 settimane per parte. Dalla barra (gruppo Uomini) sull'isolato prende l'attività di livello più alto dell'altro, poi gli edifici; dal menu del lotto quella cliccata | [inventata per il gioco] |
| V160 | Riparare ovunque (con `Sabotare`) | si ripara anche ciò che è sabotato. Un'attività la ripara chi la possiede; un edificio chi tiene l'isolato, o chi l'ha costruito se l'isolato non è di nessuno. Senza `Sabotare`, come prima: solo chi l'ha costruito | [inventata per il gioco] |
| V161 | Rinforzi (`Rinforzi`) | 80 crediti e 1 mezza giornata, solo se hai già avuto uomini: 3 uomini in più per 4 settimane (la settimana in cui arrivano e le 3 dopo), oltre il limite di V138, con lo stipendio normale; allo scatto della quarta se ne vanno, prima quelli liberi. Sospetto +10. Una volta ogni 8 settimane. Il pulsante è accanto a «Congeda» | [inventata per il gioco] |
| V162 | Strappare un dipendente (`StrappareDipendenti`) | Assumere vale anche per chi lavora come dipendente per l'altro nello stesso isolato, se hai un posto libero: costa 20 crediti in più e lascia il posto di prima senza rancore. Chi ha sostegno almeno 60 per il padrone di oggi rifiuta, e lo dice il motivo prima di pagare | [inventata per il gioco] |
| V163 | Il sindacato per tutti (`SindacatoPerTutti`) | l'assemblea di chiunque, dove l'altro ha dipendenti, dà rancore verso l'altro +10 a chi viene (V140 valeva solo per l'attivista rivale). Il rivale risolve gli scioperi delle sue attività: la banda manda un uomo se ne ha uno libero, altrimenti (e l'attivista) paga se i crediti liberi bastano, se no ascolta; finché lo sciopero dura i suoi dipendenti non contano per lui. La banda, se non è nascosta, sabota una tua struttura dove ha almeno 2 uomini (prima nell'isolato del piano, poi l'attività di livello più alto), se il sospetto dopo resta sotto 80 (`SospettoMassimoSabotaggioRivale`); chiama i rinforzi quando ha un piano per prendere o togliere, non può reclutare per il limite e i crediti liberi coprono costo e stipendi. L'attivista non sabota e non chiama rinforzi | [inventata per il gioco] |
| V164 | Ascoltare (`Ascoltare`) | 10 crediti e 1 mezza giornata (gruppo Persone della barra e menu della persona), solo per te. Il bersaglio ti segue o lavora per te e abita in un isolato del rivale, accanto a uno (strade della rete) o dove il rivale ha uomini. Diventa il tuo informatore per 4 settimane (`SettimaneInformatore`: quella in cui comincia e le 3 dopo). Uno alla volta, due se tieni almeno 3 isolati (`IsolatiPerDueInformatori`); non chi lo è già, non chi è stato scoperto da meno di 8 settimane | [inventata per il gioco] |
| V165 | Che cosa dice l'informatore | finché ne hai uno: il piano esatto del rivale (che cosa, quale isolato, da quale settimana colpisce e da quando ci pensa, quanti uomini ci ha), il temperamento anche prima di metà partita, i crediti. Sulla mappa una freccia arancio sopra l'isolato vero e un rombo blu sopra la testa dell'informatore (solo tu lo vedi). Senza informatore, un «?» sulla targa di tutti e due gli isolati della voce (con un isolato solo, niente «?»: è sicuro) | [inventata per il gioco] |
| V166 | L'informatore scoperto | a ogni scatto, prima degli stipendi, un tiro per ogni informatore in ordine di arrivo, con un generatore suo dal seme: 15% (`ProbabilitaInformatoreScoperto`), riservato 10%, festaiolo 20%. Se è scoperto: sostegno per te −8 a chi abita nel suo isolato, lui compreso; con la banda paura di lei +15 a lui; non si riusa per 8 settimane (`SettimaneInformatoreBruciato`); il rivale, se ha un piano, al suo turno lo cambia con il migliore degli altri (perché: «scoperto») | [inventata per il gioco] |
| V167 | Il rivale non spia | il rivale non usa Ascoltare: sa già tutto quello che è pubblico. Lo dice la guida | [inventata per il gioco] |
| V168 | Trattare (`Trattare`) | pulsante «Tratta» nel pannello del rivale, solo per te: 1 mezza giornata (`TempoProposta`) anche se rifiuta, una proposta ogni 4 settimane (`SettimaneTraProposte`). Tre proposte: tregua, scambio di isolati, lasciare un isolato. A tregua e scambio si aggiungono 0, 50, 100 o 200 crediti, dati o chiesti; chi li deve dare li deve avere | [inventata per il gioco] |
| V169 | La tregua | 6 settimane (`SettimaneTregua`: quella in cui si firma e le 5 dopo). Nessuno dei due agisce negli isolati tenuti dall'altro, tranne sulle proprie attività e sui propri dipendenti (anche il rivale: li toglie da quelli tra cui sceglie il piano); le azioni vietate sono spente con «Siete in tregua». Gli uomini negli isolati dell'altro tornano subito liberi. Negli isolati di nessuno si gareggia come prima; covi e attività continuano da soli, e la finestra lo dice prima di firmare. Finisce prima se uno dei due arriva a 5 isolati (`IsolatiFineTregua`); in tregua l'annuncio di V139 non parte prima di 5 | [inventata per il gioco] |
| V170 | Lo scambio | un mio isolato per uno suo, mai quelli di casa; ognuno confina con un altro isolato di chi lo riceve. Chi cede ritira gli uomini e perde 10 di sostegno e 10 di paura tra chi ci abita (`CaloScambio`); l'isolato ricevuto non si perde per mancanza di persone per 6 settimane (`SettimaneScambioProtetto`). Edifici e attività restano a chi li ha, come oggi | [inventata per il gioco] |
| V171 | Lasciare un isolato | lo paghi perché ritiri gli uomini da un isolato tuo o di nessuno e non ci torni per 8 settimane (`SettimaneLasciato`): 80 crediti (`CostoLasciare`), 40 in più ogni volta (`AumentoLasciare`). Solo dove ha uomini o dove la sua voce punta | [inventata per il gioco] |
| V172 | La risposta prevista | prima di proporre: «accetterà», «incerto (n%)» o «rifiuterà», con le due ragioni che pesano di più. Probabilità = 0,5 + somma dei pesi, tra 0 e 1, a passi del 5%. Tregua: +0,15 per ogni isolato in cui sei avanti; la sua voce −0,3 se nomina un tuo isolato, +0,25 se nomina uno suo; +0,2 ogni 50 crediti dati (−0,2 chiesti; −2 se non li ha); −0,25 per ogni tregua che hai rotto; prudente +0,2, impulsivo −0,2. Scambio: −0,1; la voce ±0,35 se nomina uno dei due isolati; crediti; −0,15 per tregua rotta; calcolatore +0,15, impulsivo −0,15. Lasciare: +0,1; +0,1 per isolato di vantaggio; −0,45 se la voce nomina l'isolato; +0,2 e +0,1 per ogni volta già pagato; −0,1 per uomo lì; prudente +0,15, impulsivo −0,2. Se è incerto si tira con un generatore suo dal seme: l'anteprima dà la probabilità e i due esiti. La voce, non il piano vero: la previsione non dice mai quale isolato vuole (correzione 1) | [inventata per il gioco] |
| V173 | La tregua proposta dal rivale | al massimo una ogni 8 settimane (`SettimaneTraProposteRivale`), solo se tieni più isolati di lui o se il suo piano è difendere; senza crediti. Evento con la pausa: accettare, chiedere 50 crediti in più (`CreditiInPiuChiesti`: se non li ha la scelta resta, spenta, con «Non ha 50 crediti»; interruttore `ChiedereSoloCreditiCheHa`, T69; spento: si chiede e, se non li ha, niente tregua), rifiutare. In «Tratta» lo stesso: una proposta che gli chiede crediti che non ha è spenta («non ha i crediti») | [inventata per il gioco] |
| V174 | Rompere la tregua | tu: un clic di conferma; sostegno −5 da chi ti segue (`CaloSostegnoTradimento`), per 12 settimane non accetta tregue (`SettimaneSenzaTregue`), e la promessa rotta pesa sulle risposte. Lui: evento con la pausa; sostegno −5 da chi lo segue, +5 per te negli isolati accanto ai suoi (`SostegnoTradimentoRivale`). Ogni settimana di tregua un tiro con il generatore suo: prudente 3%, impulsivo 20%, calcolatore 60% ma solo se un tuo isolato accanto ai suoi gli manca di una persona, senza temperamento 8%; la decisione arriva una settimana prima, e un informatore te la dice | [inventata per il gioco] |
| V175 | I limiti dell'accordo | niente tregue né scambi se uno dei due tiene almeno 4 isolati (`IsolatiMassimiTrattare`) o nelle ultime 8 settimane (`SettimaneFinaliSenzaTrattative`). Senza un rivale che agisce (partite di prova) il rivale non propone e non tradisce | [inventata per il gioco] |
| V176 | L'imprenditore rivale | terzo rivale nel menu («Imprenditore»; interruttore `RivaleImprenditore`). Vince come te da imprenditore: chi lavora per lui conta per lui (V108), con le regole delle attività (V107–V113), i contributi come l'attivista e nessun uomo. «A caso» lo sceglie 1 volta su 3 (`ImprenditoreACasoUnoSu`) con un generatore suo dal seme; spento, i semi danno il rivale di oggi | [inventata per il gioco] |
| V177 | Come comincia | come l'attivista rivale (4 seguaci in casa), più una bancarella aperta nel suo isolato di casa e 60 crediti in più (`DenaroInPiuImprenditore`) | [inventata per il gioco] |
| V178 | Le sue mosse | in ordine: mette in salvo i conti (prestito se è in rosso; dopo 2 settimane senza pagare vende l'attività più piccola senza dipendenti); risolve gli scioperi e ripara; risponde a V139 (assume, compra, strappa, festa pagata, parla); difende l'isolato in bilico (il suo con meno gente, se ha margine ≤ 1: assume e parla); assume dove ha posti; ingrandisce; nell'isolato del piano compra negozi indipendenti, apre un'attività, assume, strappa i tuoi dipendenti e parla; senza piano parla nel suo isolato più debole; poi aiuto e festa pagata. Tiene sempre 40 crediti di riserva (`CreditiRiservaImprenditore`). Niente assemblee, volantini, pizzo, strozzino, parco, richieste del quartiere; arrestato, assume soltanto | [inventata per il gioco] |
| V179 | Contro di lui | chi convince di più e le idee in concorrenza (V83, V24) valgono come con l'attivista rivale; chi ti segue e lavora per lui è diviso. Denunciare come con l'attivista rivale; Intimidire, pizzo e sabotaggi funzionano; non fa paura e non ha uomini (la vista Paura lo dice); niente +2 alla tua festa, niente festa rovinata; «Portare via un uomo» rifiutato. Sindacato e scioperi nelle sue attività con `SindacatoPerTutti`. Elezioni: fa campagna solo con la festa pagata (non fa assemblee né volantini) | [inventata per il gioco] |
| V180 | La sua bancarotta | dopo 4 settimane senza pagare (`SettimaneBancarotta`) perde l'ultima attività aperta, venduta a metà del prezzo di vendita (`QuotaVenditaBancarotta` 0,5); il conto riparte da 0; la partita non finisce | [inventata per il gioco] |
| V181 | L'offerta | evento solo contro l'imprenditore: offre a una tua militante un lavoro ben pagato nella sua attività più grande, in un posto in più creato per lei. Controfferta: 30 crediti, sostegno +10; Parlarle chiaro: mezza giornata, come due conversazioni; Lasciarla scegliere: va a lavorare per lui (resta tua ma è divisa). Gli altri eventi della banda restano solo per la banda | [inventata per il gioco] |
| V182 | L'opera del quartiere | una per parte e per partita, dalla metà della partita, tenendo almeno 3 isolati (`IsolatiPerOpera`), in un isolato tuo (interruttore `OperaDelQuartiere`). 250 crediti e 4 mezze giornate (`CostoOpera`, `TempoOpera`), 6 settimane di cantiere, 6 crediti a settimana (`MantenimentoOpera`), due caselle. Piazza: ambiente +10; poliambulatorio: salute +10 al suo fondo; mercato coperto: ricchezza +10 al suo fondo (`EffettoOpera`); lì e negli isolati confinanti, finché è aperta, una volta sola per tipo. Quando apre, sostegno +5 a chi tiene l'isolato da tutti quelli che ci abitano e nei confinanti (`SostegnoAperturaOpera`). Resta all'isolato come gli altri edifici: la paga e la tiene aperta chi lo tiene | [inventata per il gioco] |
| V183 | Il rivale e l'opera | l'attivista rivale e l'imprenditore la fanno se possono, con i crediti liberi (l'imprenditore tiene anche la sua riserva): nel loro isolato con più isolati loro accanto, il tipo che alza la cosa più bassa lì (ambiente, salute, ricchezza). La banda no: usa i crediti in uomini, rinforzi e corruzione | [inventata per il gioco] |
| V184 | I crediti spesi | a fine partita una riga per te e una per il rivale: crediti spesi per voce (uomini, edifici, attività, persone, spie e trattative, opera, eventi, altro), anche stipendi e mantenimenti, e crediti rimasti. Solo un conto: non cambia la partita | [inventata per il gioco] |
| V185 | Il pannello del rivale (dal 28 dicembre 2026 in breve: V192) | dice in ordine: chi è, uomini (o attività e dipendenti) e isolati; che cosa sta facendo, certo con un informatore (il piano esatto, «Vai all'isolato»), altrimenti la voce preceduta da «Forse»; le sue ultime 4 mosse riuscite (le uguali della stessa settimana e dello stesso isolato in una riga, senza prestiti e silenzio comprato), ognuna cliccabile per selezionare l'isolato; la tregua con le settimane che restano; il pulsante Tratta | [inventata per il gioco] |
| V186 | Le sue mosse si vedono (anche assemblee, feste, volantini e assunzioni: V191) | quando sposta uomini, intimidisce o punisce, sabota, apre (bancarella, bottega, cantiere, parco, opera), compra o ingrandisce, sulla mappa un anello arancio si allarga sull'isolato per 1,6 secondi (tempo vero, anche in pausa); gli uomini spostati lasciano una scia dall'isolato da cui vengono, che si assottiglia. Il nucleo segna per ogni sua mossa il passo del turno in cui l'ha fatta (`PercheMossa`: piano, difesa, risposta, reazione, conti, crescita, crediti) e da dove vengono gli uomini spostati; la cronaca lo scrive: «La banda ha spostato 2 uomini dall'isolato 7 all'isolato 4 (segue il suo piano).» Solo testo e grafica: la partita non cambia | [inventata per il gioco] |
| V187 | La barra in 16:10 | resta una fila di sole icone, tutte visibili: in 16:10 (pannello largo 1728) lo spazio tra i gruppi scende da 6 a 3 per lato e quello ai bordi da 14 a 8; le icone restano 52. Fila: 1714 | [inventata per il gioco] |
| V188 | Guida e obiettivi | tre pagine nuove della guida: «Il rivale», «Spiare e trattare», «Contro l'imprenditore» (numeri da Parametri, solo le regole accese); due obiettivi guidati nuovi, prima di «Tieni 3 isolati»: usa un informatore (con `Ascoltare`), proponi una tregua (con `Trattare`) | [inventata per il gioco] |
| V189 | La taratura dei rivali senza uomini | nel piano l'attivista rivale dà a «toglierti un isolato» peso 2,5 (`PesoTogliereAttivista`), l'imprenditore 0,25 (`PesoTogliereImprenditore`) con una settimana di pazienza in più (`PazienzaInPiuImprenditore`); per tutti il progresso minimo al controllo è 3 (`ProgressoMinimoPiano`). I pesi si moltiplicano con quelli del temperamento (V156). La banda resta com'era. Misura (300 semi, difficoltà 10, 52 settimane): i 12 incontri tra 20 e 80, gli 8 di prima a non più di 10 punti da tutto spento (T57) | [inventata per il gioco] |
| V190 | Il covo della banda rivale si apre (`CovoDellaBandaRivale`) | il covo che la banda rivale si costruisce si paga e si apre come il tuo (V117): paura nei confinanti, 3 uomini in più (V138), sospetto, e in tregua continua a fare paura. Gli altri edifici nei suoi isolati restano chiusi come prima (V95), anche un tuo covo che lei prende. Prima era un difetto: il covo restava chiuso e la banda spendeva 60 crediti per niente. Spento: impronte di prima. La cronaca dice «è pronto» solo per un edificio che apre; altrimenti «è pronto, ma resta chiuso» con il motivo | [inventata per il gioco] |
| V191 | Le mosse dell'attivista e dell'imprenditore si vedono | l'anello arancio di V186 anche per assemblee, feste, volantini e assunzioni (con i dipendenti strappati); sopra l'anello l'icona della mossa, la stessa della barra, che svanisce con lui; più mosse nello stesso isolato, icone una accanto all'altra. Parlare e aiutare restano senza segno: bastano gli archi. Solo grafica | [inventata per il gioco] |
| V192 | Il pannello del rivale in breve | chi è, uomini e isolati (con un informatore anche i suoi crediti); il temperamento in una parola, la spiegazione al passaggio; con un informatore che dice il piano, una riga cliccabile («Informatore: vuole prendere l'isolato 4 dalla settimana 7») al posto della voce e di «Vai all'isolato»; le ultime 4 mosse una riga ciascuna («8 · 3 intimiditi, isolato 4»), la frase intera e il motivo al passaggio | [inventata per il gioco] |
| V193 | Il risultato del voto | il banner e le targhe («votato 5-3») restano fino a 2 settimane dopo il voto (prima tutte le 8 dello sconto sugli edifici, che resta) | [inventata per il gioco] |
| V194 | Avvisi su dove si decide la partita | in cima agli avvisi, cliccabili (l'isolato), prima degli altri: «La banda ha 4 isolati: con un altro parte il conto. Può prendere il 2 o il 6.» quando al rivale manca un isolato (quelli non suoi, non chiusi, accanto a uno suo: mai solo quello del piano); «Isolato 5: la banda ne ha 6, gliene servono 9» quando chi vedi con lui (gli incerti non contano) è almeno metà del 60% dei residenti; «Isolato 6: 10 uomini della banda, e tu lì non hai nessuno né ci hai fatto niente da 2 settimane.» quando ha uomini in un isolato non suo dove non hai uomini né persone che vedi con te e non hai fatto azioni in questa settimana e nella precedente. Solo testo | [inventata per il gioco] |
| V195 | I segni della mappa si spiegano | la freccia dell'informatore è disegnata dall'interfaccia sopra l'isolato vero, uguale nelle 4 viste, con la scritta «la banda punta qui» (prima: un gambo e un cubo nel mondo); al passaggio del mouse freccia, rombo blu dell'informatore, icone delle mosse del rivale e richiesta dicono che cosa sono e che cosa puoi farci (clic: l'isolato o la persona); la richiesta sulla targa è l'icona dell'edificio chiesto (la stessa del menu di costruzione) con «8 sett.»; un'icona per tipo di mossa del rivale nello stesso isolato, con «×3» se sono di più; ogni targa ha una linea fino allo spigolo del suo isolato, del colore del suo bordo; passando su una targa o sul suo isolato la linea e il bordo della targa diventano gialli e l'isolato ha una cornice chiara (non con un'azione in mano, che ha già la sua); la voce senza informatore su un isolato solo non dice più «Forse»; la legenda ha freccia, rombo, anello, «?» e richiesta. Solo grafica | [inventata per il gioco] |
| V196 | Che cosa posso fare | nel pannello del rivale, sotto il piano o la voce, una riga che si apre con al massimo 3 mosse possibili adesso contro quello che il rivale sta facendo, ognuna con costo e perché presi dall'anteprima del nucleo (l'anteprima intera al passaggio); clic: l'azione in mano (la Tratta apre la finestra con la proposta, il posto di polizia seleziona l'isolato). Bersagli: l'isolato vero con un informatore, altrimenti tutti e due gli isolati della voce, senza dire quale. Candidati, solo se `PuoFare` li accetta e servono: Ascoltare (senza informatore), per isolato Difesa (solo se non sarebbe respinta), Porta via un uomo, Assemblea, Aiutare o Parlare con chi è più vicino a seguirti, posto di polizia; poi Denunciare e la Tratta (solo se non è un rifiuto certo) | [inventata per il gioco] |
| V197 | La Difesa respinta si conferma | quando l'anteprima dice che una Difesa sarà respinta, il primo clic non la fa: sopra l'isolato «Sarà respinta: 6 uomini contro 1 militante. Cala solo la paura. Clicca di nuovo per farla lo stesso.»; il secondo clic sullo stesso isolato, nella stessa settimana e senza altre azioni in mezzo, la fa. Vale dalla mappa e dalle schede. Le regole non cambiano | [inventata per il gioco] |
| V198 | La fine spiega perché | nella finestra finale, sopra il grafico: l'isolato che ha deciso (quello con cui chi ha vinto ha fatto partire l'ultimo conto, altrimenti l'ultimo che ha preso), la settimana e le tue azioni lì nelle 6 settimane fino a quella («Isolato 6, settimana 27: 0 azioni tue lì nelle 6 settimane prima che la banda lo prendesse»); una mossa che potevi fare e hai fatto al massimo una volta da quando il nucleo la accettava (Denunciare, Ascoltare, l'Assemblea nell'isolato decisivo: «Potevi denunciare la banda dalla settimana 19: l'hai fatto una volta sola»); vinta, le stesse righe in positivo. Il «Soprattutto» dei momenti decisivi conta il sostegno per chi segue e la paura per chi si piega (perdendo l'isolato: per chi non segue e non si piega più), nella settimana prima, in quella e in quella dopo. I pulsanti in fondo hanno la stessa altezza e 8 px tra loro | [inventata per il gioco] |
| V199 | Le Assemblee contro la paura (tolta il 29 dicembre 2026, T60) | mentre il rivale tiene `IsolatiPerVittoria` isolati, una tua Assemblea in un isolato che confina con uno tuo toglie anche paura del rivale a chi viene: `PauraToltaDallAssemblea` (10), non sotto zero, con causa Assemblea. Spenta: le partite e le impronte non cambiano; le partite registrate senza questi parametri si rigiocano | [inventata per il gioco] |

### 10.12 Quartieri diversi (T60–T65)

Regole dal 29 dicembre 2026. Ogni regola ha il suo interruttore in `ParametriSimulazione` ed è un valore di prova; con partenza «attivista», quartiere «misto» e le regole nuove spente le partite sono quelle di prima (impronte identiche). Ogni scelta a caso nuova usa un generatore suo, ricavato dal seme.

| N. | Che cosa | Valore | Segno |
|---|---|---|---|
| V200 | Uomini nuovi | le mosse del rivale dicono «1 uomo nuovo nel 5» quando gli uomini non vengono da un isolato | [inventata per il gioco] |
| V201 | L'avviso a un isolato dalla vittoria | al massimo due isolati a portata (`IsolatiNellAvviso`): prima quelli della voce o della freccia, poi quelli con suoi uomini, per id; poi «o un altro» se ce ne sono altri | [inventata per il gioco] |
| V202 | La denuncia da quando serviva | la mossa mancata «Denunciare» conta dalla prima settimana in cui sospetto del rivale + quello di una denuncia arrivava alla soglia: `SogliaNascondersi` (60) per la banda, `SospettoArresto` (100) per gli altri; la riga dice il sospetto di quella settimana | [inventata per il gioco] |
| V203 | Mosse che contro questo rivale non servono | se il rivale non ha uomini e nessuno ha paura di lui (sotto 1), l'anteprima di Difesa e posto di polizia dice «Contro l'imprenditore non serve: non ha uomini»; la Difesa chiede il secondo clic. Con previsione 0 anche la proposta della Tratta chiede il secondo clic. Nella tregua che propone il rivale, «Chiedere 50 crediti» dice con un informatore se li ha, senza «Non sai se li ha». Le regole non cambiano | [inventata per il gioco] |
| V204 | I clic nel registro | righe `clic` (pannello, riga, azione, isolato) ed `esitoClic` (fatta o no) per «Da guardare» e «Che cosa posso fare» (`docs/REGISTRO_PARTITE.md`) | [inventata per il gioco] |
| V205 | Affidare un isolato (`Affidare`) | dalla scheda di un tuo militante: mezza giornata (`TempoAffidare` 1), una volta; l'isolato è il suo o uno confinante. A ogni scatto, dopo i pagamenti, il militante parla con le `PersoneIncarico` (2) persone dell'isolato più vicine a seguirti (sostegno più alto, poi id) che non ti seguono: sostegno `SostegnoIncarico` (4; era 3 fino a T69) a testa (una Parlare: 12), ⅓ a chi è schierato col rivale, con carattere e testardaggine come Parlare (causa «un militante con un incarico», arco dal militante). Se seguono tutti, smette e lo dice. Distinto da «Chiedere a un militante» (A4), che resta | [inventata per il gioco] |
| V206 | Quanto costa e quanti | `CostoIncarico` 5 crediti a settimana, voce del bilancio; senza crediti quella settimana non parla (non conta per la bancarotta). Incarichi: 1, 2 con `IsolatiPerSecondoIncarico` (3) isolati tuoi, 3 con `IsolatiPerTerzoIncarico` (5). Si revoca con un clic gratis. I numeri del testo (3 persone, +5, 2 e 4 isolati) spostavano fino a 30 punti di vittorie (misure 5.1): corretti così. T69: con Parlare ripetuto acceso 3 persone a +5 e anche 2 a +4 lasciavano il copione «vario» oltre l'80% contro l'imprenditore; da solo, 2 a +4 sposta gli incontri al più di 4 punti (`Misure/parlare-e-affida`) | [inventata per il gioco] |
| V207 | Quando smette | sostegno del militante sotto `SostegnoMinimoIncarico` (70); si piega al rivale o lavora per lui; dove il rivale ha uomini prende paura `PauraIncarico` (4) a settimana. In tregua non parla negli isolati del rivale | [inventata per il gioco] |
| V208 | Il rivale e gli incarichi | l'attivista rivale e l'imprenditore affidano un incarico alla volta, l'isolato dove vanno; la banda no. L'offerta di lavoro dell'imprenditore sceglie prima chi ha un tuo incarico (stesso tiro di dado) | [inventata per il gioco] |
| V209 | Variante, spenta: Parlare ripetuto (`ParlareRipetuto`) | Parlare di nuovo con la stessa persona entro `SettimaneParlareRipetuto` (2) settimane rende `QuotaParlareRipetuto` (¾); vale per i due giocatori; le parlate dei militanti con un incarico e quelle delle scelte degli eventi non contano e non la fanno scattare. Il rivale, in ogni punto in cui sceglie a chi parlare, mette prima chi non ha sentito da poco, poi gli altri, ciascuno nell'ordine di prima. Con la regola accesa l'anteprima di Parlare dà il numero già ridotto e una riga («Le hai parlato da poco: rende …», «5 su 8 sentite da poco: con loro rende …», più «Puoi affidare l'isolato a un militante» se puoi). T69: provata accesa con Affida 2 a +4 e quota 0,5, 0,6, 0,75: il copione «vario» vince l'89%, l'88% e l'86% contro l'imprenditore (oltre l'80%): resta spenta | [inventata per il gioco] |
| V210 | Tipi di quartiere (`TipoQuartiere` nelle impostazioni) | misto, povero, benestante, molto unito, diviso, in crisi, a caso (lo decide il seme con un generatore suo). Coesione e ricchezza escono dalle stesse estrazioni con estremi diversi: povero ricchezza 10–45; benestante ricchezza 55–90, coesione 20–60; molto unito coesione 40–70 (T65, era 60–90); diviso coesione 20–50 (T65, era 10–40); in crisi ricchezza 20–50. Lo stesso seme dà la stessa mappa, le stesse persone e la stessa rete | [inventata per il gioco] |
| V211 | La mappa del diviso e dell'in crisi | con un generatore suo: il diviso perde il `QuotaConoscenzeTolteDiviso` (50%) delle conoscenze tra isolati; l'in crisi ha macerie su `MacerieCrisi` (2) caselle libere di un isolato a caso (non 0 né 8) e un negozio di partenza chiuso, che si riapre con «Riparare» (chi tiene l'isolato, o chiunque se non lo tiene nessuno; 40% del prezzo) | [inventata per il gioco] |
| V212 | Povero e benestante (`RegoleDeiQuartieri`) | povero: Aiutare e i favori rendono ×1,25 (`QuotaAiutoPovero`), anche ai conoscenti e sul rancore tolto dal favore; benestante: ×0,75 (`QuotaAiutoBenestante`), bancarella e bottega costano 35 (`CostoPiccolaAttivitaBenestante`) | [inventata per il gioco] |
| V213 | Molto unito | assemblee e feste ×1,25 (`QuotaRiunioniUnito`); intimidire lascia ×1,25 di rancore (`QuotaRancoreUnito`), anche ai conoscenti | [inventata per il gioco] |
| V214 | Diviso | nella voce tra persone (contagio) un conoscente di un altro isolato spinge il `QuotaVoceTraIsolati` (50%) | [inventata per il gioco] |
| V215 | In crisi | una situazione ogni 3–5 settimane (`IntervalloEventiMinimoCrisi`, `IntervalloEventiMassimoCrisi`); per `SettimaneMeritoCrisi` (8) settimane dopo una riparazione o una costruzione in un isolato, il suo merito, se positivo, conta ×2 (`QuotaMeritoCrisi`) per chi lo tiene | [inventata per il gioco] |
| V216 | Come si riconosce | nel menu la fila «Quartiere» con la regola sotto; la stessa riga nel pannello «Il quartiere», prima dell'obiettivo; nella guida, «Le basi». Aspetto: nel benestante le aiuole da qualità 55 (non 65), nel povero e in crisi i mucchi sotto 55 (non 45); il negozio chiuso ha le assi incrociate. Molto unito e diviso: solo la riga | [inventata per il gioco] |
| V217 | Chi sei (`TipoPartenza` nelle impostazioni) | attivista (come prima), negoziante, dalla strada, a caso (lo decide il seme con un generatore suo). Cambiano i tuoi seguaci, i crediti, gli uomini e il sospetto, con le stesse estrazioni: mappa e persone restano quelle del seme. Vale solo per te | [inventata per il gioco] |
| V218 | Negoziante | `SeguaciNegoziante` 1, `DenaroNegoziante` 110 crediti (T65, era 140) e una bancarella tua nell'isolato di partenza, come quella dell'imprenditore. Regola (`RegoleDellePartenze`): per `SettimaneAssembleaNegoziante` (12) settimane le tue assemblee rendono ×0,75 (`QuotaAssembleaNegoziante`) | [inventata per il gioco] |
| V219 | Dalla strada | `SeguaciDallaStrada` 2, `DenaroDallaStrada` 80 crediti (T65, era 60), `UominiDallaStrada` 2 uomini non assegnati (stipendio come gli altri), sospetto `SospettoDallaStrada` 10 (T65, era 15). Regola: Parlare con chi ha prudenza almeno `PrudenzaPrudenti` (60) rende ×0,75 (`QuotaParlarePrudenti`) | [inventata per il gioco] |
| V220 | Come si legge | fila «Chi sei» nel menu con la regola sotto; nel pannello «Il quartiere» la riga «Sei un negoziante…»; nella guida, «Le basi»; il primo obiettivo guidato è «Guarda il bilancio della tua bancarella» (negoziante) o «Metti un uomo a presidio nell'isolato 0» (dalla strada); la finestra finale dice «Eri un negoziante, in un quartiere povero». Registro e salvataggio scrivono la partenza; un file senza vale «attivista» | [inventata per il gioco] |
| V221 | Situazioni dei quartieri (`SituazioniDeiQuartieri`, con le situazioni della parte 4 accese) | otto situazioni nuove, solo del giocatore. Escono nei loro quartieri: sfratto (povero, in crisi), cassa comune (povero, molto unito), investitore (benestante), festa grande (molto unito), due piazze (diviso), fabbrica occupata (in crisi); nel misto escono tutte e sei con peso `PesoNelMisto` (½) rispetto alle altre. Il vecchio amico esce con la partenza «dalla strada», il fornitore con «negoziante» o con almeno `AttivitaFornitore` (2) attività, in qualunque quartiere. Una finestra a settimana, come prima; ogni scelta ha anteprima degli effetti e una riga nella cronaca | [inventata per il gioco] |
| V222 | Lo sfratto | una persona di un isolato con ricchezza sotto `RicchezzaSfratto` (50). Pagare l'affitto: −40 cr, lei +15, i suoi conoscenti +3. Presidio con i vicini: 2 tempo, coesione +5, lei +10, sospetto +5. Non fare niente (versione leggera): resta, ma il suo sostegno per te va a 0; coesione −3; i suoi conoscenti +5 di rancore verso di te | [inventata per il gioco] |
| V223 | La cassa comune | un isolato a caso. Metterci i crediti: −30 cr, tutti lì +3, coesione +3. Gestirla con una militante: 2 tempo, ci vuole una tua militante nell'isolato; i conoscenti della militante più convinta +5, coesione +3. Lasciarla al rivale: chi lì conosce il rivale, +5 per lui | [inventata per il gioco] |
| V224 | L'investitore | una casella libera (senza niente sopra né macerie). Vendergli la casella: +60 cr; la casella diventa un palazzo, che non si costruisce, si vede sulla mappa e toglie `AmbientePalazzo` (10) di ambiente per sempre. Rifiutare: niente. Far decidere un'assemblea: 2 tempo, coesione +5, chi ti conosce lì +4 | [inventata per il gioco] |
| V225 | La festa grande | un isolato a caso. Organizzarla tu: −40 cr, 3 tempo; le 5 persone lì che non ti seguono, le più vicine a te, +8; coesione +5. Dividerla con il rivale: −20 cr, 2 tempo; coesione +3 in tutti gli isolati; chi abita lì +4 per te e +4 per il rivale. Non andarci: le 3 persone lì più vicine al rivale, +6 per lui | [inventata per il gioco] |
| V226 | Le due piazze | due isolati che confinano, prima quello dove ti seguono di più. Mediare: 2 tempo, coesione +5 in tutti e due. Dare ragione a uno: 1 tempo; chi ti conosce nel primo +8, nel secondo −5. Lasciar fare: coesione −5 in tutti e due | [inventata per il gioco] |
| V227 | La fabbrica occupata | un isolato a caso; ci lavora chi ci abita. Stare con gli operai: 2 tempo, +10 a chi abita lì, sospetto +5. Trattare con il padrone: 1 tempo, −20 cr; ricchezza +5, +4 a chi abita lì. Restare fuori: ricchezza −10 | [inventata per il gioco] |
| V228 | Il vecchio amico | prenderlo con te: un uomo non assegnato in più (stipendio come gli altri), sospetto +10. Trovargli un lavoro: −30 cr, 1 tempo. Mandarlo via: `ProbabilitaAmicoParla` (50%) parla di te, sospetto +15 | [inventata per il gioco] |
| V229 | Il fornitore | non esce con un debito o un accordo in corso. A credito: +40 cr subito, −50 tra 6 settimane (nel bilancio, con la settimana); se quel giorno i crediti non bastano si paga quello che c'è e le tue attività non rendono per `SettimaneSenzaResa` (4) settimane. Pagare subito con lo sconto: −30 cr; ogni tua attività aperta +2 a settimana per 8 settimane. Cambiare fornitore: 1 tempo; 50% +1 a settimana per attività per 8 settimane, 50% −1 per 4 | [inventata per il gioco] |
| V230 | Senza ripetere (`SituazioniSenzaRipetere`) | tra le situazioni possibili si scelgono prima quelle mai uscite; poi solo quelle uscite da almeno `SettimaneSenzaRipetere` (12) settimane; se nessuna, la più vecchia, se è uscita da almeno `SettimaneRipetereComunque` (6). Vale anche per quelle di prima; restano fuori le storie, l'offerta dell'imprenditore e la retata | [inventata per il gioco] |
| V231 | Il poliziotto più raro (`PoliziottoPiuRaro`) | la finestra «Il poliziotto chiude un occhio» si apre al massimo ogni `SettimaneTraIPoliziotti` (10) settimane. Le altre volte: una riga nella cronaca e un avviso; il clic sull'avviso mette in mano l'azione nuova `DenunciareIlPoliziotto` (sul posto di polizia, `TempoDenunciareIlPoliziotto` 1 tempo, ci vuole un testimone), con lo stesso effetto della scelta della finestra | [inventata per il gioco] |
| V232 | Come si legge | testi delle otto situazioni con le loro scelte; nella cronaca la scelta fatta in ogni situazione («Lo sfratto: hai scelto «Pagare l'affitto»») e i fatti del fornitore e del vecchio amico; nel bilancio la riga «Fornitore» e sotto il debito con la sua settimana o le attività ferme; il palazzo sulla mappa e nella scheda della casella; nella guida, «Le basi». Con le situazioni della parte 4 spente, o le tre regole spente, le partite sono quelle di prima (test) | [inventata per il gioco] |

---

### 10.13 Il quartiere senza scadenza (T71, in prova)

Si sceglie all'inizio, «Senza scadenza» accanto alle durate (`Durata` 0 nelle impostazioni); 52 resta la proposta. Le regole qui sotto valgono **solo** in questa modalità: con una durata le partite sono identiche a prima. Ogni regola ha il suo interruttore in `ParametriSimulazione`; tutte [inventata per il gioco].

| N. | Che cosa | Valore |
|---|---|---|
| V221 | Vincere | tutti e 9 gli isolati per 4 settimane di fila: esito «quartiere conquistato». Con 5 isolati non si vince e non si perde più |
| V222 | Il rivale vince (`RivaleDomina`) | tutti e 9 per 4 settimane, o almeno `IsolatiDominio` (7) mentre tu non ne hai nessuno per `SettimaneDominio` (8) settimane di fila; un isolato tuo ferma il conto. Arresto, rivolta, abbandono e bancarotta restano |
| V223 | Il rivale lascia il quartiere (`RivaleLascia`) | senza isolati, oppure con `IsolatiDelRivaleCheLascia` (2) al massimo mentre tu ne hai almeno `IsolatiTuoiSeLascia` (6), per `SettimaneSenzaIsolatiPerLasciare` (4) settimane di fila. Un avviso lo dice prima |
| V224 | Gli ultimi isolati si uniscono (`IsolatiSiUniscono`) | rivale fuori e almeno `IsolatiPerUnione` (7) isolati tuoi: uno a settimana. Salgono solo le persone più vicine a te, quante ne servono per il 60%, `PuntiSopraLaSogliaUnione` (5) punti sopra la soglia, con la loro causa nella scheda |
| V225 | Traguardi (`Traguardi`), una volta sola | 3 isolati: `CreditiTraguardo` +60 crediti; 5: `SospettoTraguardo` sospetto −25, ogni punto che non hai vale `CreditiPerPuntoSospetto` (2) crediti; 7: +3 sostegno e −5 rancore a chi abita nei tuoi isolati |
| V226 | La gente si abitua (`LaGenteSiAbitua`) | il merito cala del 2% a settimana (`QuotaAbitudine`); una riga nella scheda dell'isolato |
| V227 | Il rivale si riorganizza (`RivaleSiRiorganizza`) | ogni `SettimaneTraRiorganizzazioni` (13) settimane, se ha meno isolati di te: `CreditiPerIsolatoDiDistacco` (15) crediti per isolato di distacco; mai da `IsolatiSenzaRiorganizzazione` (7) isolati tuoi in su. Avviso una settimana prima |
| V228 | Elezioni (`ElezioniRicorrenti`) | alla settimana `MetaSenzaScadenza` (26), poi ogni `SettimaneTraElezioni` (40); il premio dura fino al voto dopo |
| V229 | Ciò che era «metà partita» o «ultime settimane» | opera e temperamento del rivale: dalla settimana 26. Prestiti, situazioni, storie e lavori non si fermano mai |
| V230 | Trattare (`TrattarePiuALungo`) | fino a `IsolatiMassimiTrattareSenzaScadenza` (6) isolati; la tregua finisce a `IsolatiFineTreguaSenzaScadenza` (7) |
| V231 | Perché il quartiere si muova | il passaparola sposta al massimo `ContagioMassimoSenzaScadenza` 4 (8 con una durata); un incarico parla a `PersoneIncaricoSenzaScadenza` 6 persone (2 con una durata); assemblee del rivale nei tuoi isolati al massimo una ogni `SettimaneTraAssembleeDelRivale` (4) settimane |
| V232 | Come si legge | in alto «Settimana 34», senza totale; nel pannello nove caselle per te e nove per il rivale, i traguardi segnati a 3, 5 e 7; una stella e una bandiera di legno sulla mappa per 3 settimane; nei grafici solo voti, traguardi e il rivale che lascia; alla fine «Il quartiere è tuo» e «La città ti aspetta: arriverà presto». Nessun comando nuovo |

### 10.14 Sospetto, pizzo e paura che si capiscono (T72)

Dalla partita senza scadenza persa per arresto alla settimana 118. Tutte [inventata per il gioco].

| N. | Che cosa | Regola |
|---|---|---|
| V233 | Togliere il pizzo (`TogliereIlPizzo`) | in un isolato tuo dove lo chiedi: gratis, subito. Il rancore di chi pagava scende da solo. Se era l'ultimo pizzo finisce anche la copertura. Si può richiedere |
| V234 | Il pizzo che non rende non dà sospetto (`SospettoSoloSePagano`) | le attività danno il loro +1 solo nelle settimane in cui almeno una persona paga; prima bastava averlo chiesto. La copertura, che rende 4 crediti in ogni caso, dà sempre il suo +1. Vale anche per il rivale. Salvataggi e registri di prima tengono la regola di prima |
| V235 | L'avviso del sospetto | da 60 (`SogliaRetata`) in su, in cima a «Da guardare»: quanto sale, tra quante settimane arriva l'arresto se niente cambia, da dove viene, e sotto i pulsanti che servono (comprare il silenzio, togliere il pizzo, togliere la copertura). Chiuso, torna ogni 10 punti in più, e ogni settimana quando mancano al massimo 3 settimane. Lo stesso conto, sempre, passando sul sospetto in alto. Il conto segue l'ordine dello scatto (presidi, calo, attività, covo); non può sapere le scelte degli eventi |
| V236 | Chi è fermato dalla paura | ti sostiene almeno 60, teme il rivale almeno 50 e non sostiene lui: Parlare dice che non toglie la paura, e la scheda propone Difesa e Denuncia, o dice perché adesso no. Degli incerti non si dice niente |
| V237 | Le azioni dove servono | «Presidiare» senza uomini offre «Recluta un uomo»; la scheda di un tuo isolato ha la sezione «Collaboratore»: fino a 3 persone da nominare (prima chi ti sostiene di più), o gli ordini a quello che c'è, o il motivo |

### 10.15 Il rivale che reagisce (T73)

Dalla partita vinta alla settimana 78: da 5 isolati tuoi il rivale parlava ogni settimana nell'isolato 0, pieno di gente tua, senza difendere i suoi. Tutte [inventata per il gioco]. Un interruttore per rivale: `ReazioneMisurataAttivista`, `ReazioneMisurataImprenditore`, `ReazioneMisurataBanda`; spento, vale V139. Salvataggi e registri di prima tengono V139.

| N. | Che cosa | Regola |
|---|---|---|
| V238 | Non solo il tuo isolato | da 5 isolati tuoi l'attivista fa prima parco e cantieri, poi mette sul tuo isolato il tempo che resta. Imprenditore e banda ci mettono al massimo l'80% del tempo (`QuotaTempoReazione`), poi fanno il resto del turno |
| V239 | Prima casa sua | se un suo isolato, dove ci sei anche tu, ha al massimo 2 persone più della soglia sotto cui lo perde (`MargineInBilico`), comincia da lì. L'attivista: festa o volantini, fino a 4 Parlare, un cantiere (scuola, centro sociale o mensa). L'imprenditore: assume, apre se non ha niente, festa, Parlare |
| V240 | Colpisce dove può riuscire | il tuo isolato dove gli manca meno gente, contate anche le tue difese, prima tra quelli che confinano con lui; a parità chi ti sostiene meno rispetto a lui, poi l'id più basso |
| V241 | Cambia se non funziona | ogni 3 settimane (`SettimaneControlloPiano`) guarda se qualcuno ti ha lasciato lì; se no, lascia perdere quell'isolato per 6 (`SettimaneIsolatoLasciato`), anche per il suo piano |
| V242 | La banda | con un suo isolato in pericolo (basta che confini con uno tuo) ci richiama gli uomini e non va nel tuo. Punisce e intimidisce, nella reazione, solo se il sospetto dopo resta sotto 60 (`SogliaNascondersi`) |
| V243 | Che cosa si vede | una voce e una riga in cronaca quando sceglie un isolato, quando lo lascia perdere (con il motivo) e quando torna a difendere il suo; il pannello del rivale dice quale difende e quale colpisce |
| V244 | La Difesa che non serve (solo testo) | se il rivale non ha uomini e nessuno lo teme, il pulsante nella scheda dice «(non serve)», e l'avviso che alza solo la coesione. La regola della Difesa resta uguale |
