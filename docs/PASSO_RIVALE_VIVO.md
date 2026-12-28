# Passo "Un rivale vivo"

Testo del passo come l'ha dato Tommaso il 27 dicembre 2026 (dopo T50). In fondo, la lista di che cosa è fatto.

---

Il prossimo passo è **un rivale vivo**: si muove, attacca, si fa spiare, tratta e tradisce. Arriva anche un terzo avversario, l'imprenditore, e i crediti della seconda metà della partita trovano un uso. L'equilibrio fine lo tariamo dopo, giocando: qui conta che funzioni, si capisca e si possa provare.

**Prima di tutto**
- Parti da `main` a `1ce8716` (T50, V152), ramo `rivale-vivo`.
- Salva questo testo in `docs/PASSO_RIVALE_VIVO.md`, rileggilo all'inizio di ogni parte e tieni lì la lista di che cosa è fatto.
- **Dammi il piano in punti e aspetta la mia conferma.** Nel piano voglio: le contraddizioni con il codice, le regole che cambieresti, l'elenco dei punti che oggi distinguono solo banda e attivista (`TipoRivale`, `BandaDelMercato`, `AttivistaRivale`) con che cosa farà ognuno con l'imprenditore, e quanto dureranno le misure. Poi vai fino in fondo da solo.

**Come lavorare**
- Parti da 0 a 7 in ordine. Ognuna ha regole nel nucleo, grafica, testi, guida e test, e finisce con commit e push. Due build: dopo la parte 4 e alla fine.
- Ogni voce ha un interruttore in `ParametriSimulazione`, acceso per difetto. Con tutti spenti le partite sono identiche a quelle di oggi (impronte). I numeri qui sotto sono valori di prova e stanno tutti lì.
- Le regole nuove sono tutte [inventata per il gioco]. Ogni sorteggio nuovo usa un generatore a parte ricavato dal seme.
- Ogni azione nuova ha costo, effetto e rischio scritti prima di usarla, il motivo quando è spenta e l'anteprima uguale all'esito. Dove c'è un sorteggio, l'anteprima dà la probabilità e i due esiti, mai il risultato già estratto.
- Il rivale agisce ancora solo con `PuoFare` ed `Esegui`, legge solo lo stato pubblico e paga gli stessi costi miei. Niente crediti, tempo o uomini regalati, salvo la partenza dell'imprenditore, scritta nella parte 5.
- Fermati prima della fine solo se una regola contraddice il codice in un modo che cambia il gioco, se una misura nota non torna con tutto spento, o se l'Editor di Taito è aperto. Per i dubbi piccoli scegli tu e segnalali alla fine.
- Non toccare le build esistenti né i file in `Partite/`. Non chiudere il gioco se lo sto usando, né processi Unity di altri progetti.

---

## Parte 0. Correzioni piccole

1. Nella vista Paura la legenda finisce sotto il riquadro dell'obiettivo. Anche il riquadro della persona può coprirlo. Nessuno dei tre deve coprire gli altri a 1280×720, 1600×900 e 1920×1080.
2. La variante `UominiFermiSiSpostano` resta spenta. Quando la parte 1 funziona, toglila dal codice: era una prova, la parte 1 è la soluzione definitiva.

## Parte 1. Il rivale sceglie dove andare

**Il difetto.** Oggi il bersaglio è il confinante con la coesione più bassa (la più alta per l'attivista) e resta quello finché è valido, anche se non rende. Per questo la banda tiene uomini fermi 10 settimane o più nel 73–82% delle partite.

**1a. Il piano.** Al posto della priorità "si allarga", il rivale ha sempre un piano: che cosa vuole fare, in quale isolato, da quale settimana, e perché.
- I tipi di piano: **prendere** un isolato libero, **togliermi** un isolato, **difendere** un isolato suo in bilico, **colpire** una mia struttura (parte 2). Le priorità più urgenti di oggi restano prima: nascondersi, spegnere le rivolte, difendersi, reazione forte (V139).
- Dà un punteggio a ogni isolato possibile: quanta gente gli manca per tenerlo, quanto è facile convincerla o spaventarla, se è libero o mio, quanto lo difendo (uomini, Difese recenti, posto di polizia pulito, collaboratore che difende), che cosa ci guadagna (negozi, attività, edifici, posizione). A parità, l'id più basso.
- **Si accorge se non funziona.** Ogni 3 settimane controlla se la gente che gli manca è diminuita. Se no, lascia: per 6 settimane non torna lì e porta altrove gli uomini. Cambia prima solo se un altro isolato vale molto di più (una volta e mezza).
- Gli uomini non restano dove non servono. Se non c'è niente da prendere, stanno negli isolati suoi più minacciati.
- Vale per tutti i rivali, ognuno con i suoi pesi.

**1b. Il temperamento.** Uno per partita, dal seme: **prudente** (difende, cambia piano tardi, mantiene la parola), **impulsivo** (attacca presto, cambia spesso, tradisce volentieri), **calcolatore** (aspetta il momento, colpisce dove sono debole, tradisce solo se conviene). Cambia solo pesi, pazienza e parola data, non le risorse. All'inizio non lo conosco: si scopre spiando, oppure dopo la metà della partita.

**1c. I suoi crediti.** Tolti stipendi e spese fisse di 4 settimane, quello che resta lo usa: uomini, rinforzi, edifici, feste, riparazioni, secondo chi è. Nell'ultima partita la banda è rimasta con 200–580 crediti inutilizzati.

**1d. Le voci.** Oggi la voce (V49) mi dice sempre l'isolato esatto, quindi spiare non servirebbe. Da ora la voce nomina **due isolati possibili**, quello vero e un altro credibile, in ordine di id. Quello esatto lo so se spio (parte 3). Restano esatte le voci della reazione a 4 e 5 isolati. Controlla `Copioni.cs`, che usa l'ultima voce: deve scegliere tra i due come farei io, senza leggere quello vero.

## Parte 2. Mosse nuove, per me e per lui

1. **Sabotare** (barra, gruppo Uomini): 2 mezze giornate, almeno 2 uomini nell'isolato, contro un edificio o un'attività dell'altro. Resta chiuso finché non viene riparato, come dopo l'incendio (V132). Sospetto +15, +30 se lì o accanto c'è un posto di polizia pulito. Paura +5 a chi abita lì. La Difesa di quella settimana lo impedisce. Una volta ogni 6 settimane per parte.
2. **Rinforzi:** 80 crediti e 1 mezza giornata, solo se ho già avuto uomini. 3 uomini in più per 4 settimane, oltre il limite di V138, con lo stipendio normale, poi se ne vanno. Sospetto +10. Una volta ogni 8 settimane. Per me il pulsante sta accanto a "Congeda", non nella barra.
3. **Strappare un dipendente:** la stessa azione Assumere, su una persona che lavora per l'altro nello stesso isolato. Serve un posto libero, costa 20 crediti in più. Chi ha sostegno per il padrone di oggi almeno 60 rifiuta, e si vede prima di pagare.
4. **Il sindacato vale anche per me:** una mia assemblea dove il rivale ha dipendenti dà rancore +10 verso di lui a chi viene, come oggi fa lui con me (V140). Lo sciopero vale anche per le sue attività: sceglie lui come risolverlo, e finché dura nessuno conta per lui.
5. La banda usa Sabotare e Rinforzi. L'attivista no: contro di me usa assemblee, sindacato e feste. L'imprenditore strappa dipendenti.

## Parte 3. Scoprire i piani del rivale

**Ascoltare** (barra, gruppo Persone): 1 mezza giornata e 10 crediti, su una persona che mi segue o lavora per me e che abita in un isolato del rivale, accanto a uno suo, o dove lui ha uomini. Per 4 settimane è il mio **informatore**. Uno solo per volta, due se tengo almeno 3 isolati.
- **Che cosa so finché dura:** il piano esatto (che cosa, dove, da quando, con quanti uomini), il temperamento, i crediti, e se pensa di rompere una tregua.
- **Il rischio:** ogni settimana il 15% di essere scoperto, 10% se è riservato, 20% se è festaiolo. Se succede: sostegno −8 per me in quell'isolato, il rivale cambia piano, e con la banda paura +15 all'informatore, che non si può riusare per 8 settimane.
- Sulla mappa: senza informatore, un segno "?" sui due isolati possibili. Con l'informatore, una freccia che va all'isolato vero. Il segno sull'informatore lo vedo solo io.
- Il rivale non spia me: sa già tutto quello che è pubblico. Scrivilo nella guida.

## Parte 4. Trattare con il rivale

Pulsante **Tratta** nel pannello del rivale, non nella barra. Una proposta costa 1 mezza giornata, al massimo una ogni 4 settimane.

**4a. Che cosa posso proporre**
1. **Tregua di 6 settimane.** Nessuno dei due agisce negli isolati tenuti dall'altro, con nessuna azione, tranne che sulle proprie attività e sui propri dipendenti. Gli uomini lì tornano subito liberi. Negli isolati di nessuno si continua a gareggiare. Le azioni vietate sono spente con il motivo "siete in tregua".
2. **Scambio di isolati.** Uno mio per uno suo, mai l'isolato di casa, e ognuno deve confinare con un isolato di chi lo riceve. Chi cede ritira gli uomini e perde 10 di sostegno e di paura tra chi ci abita. Per 6 settimane l'isolato ricevuto non si perde per mancanza di gente: è il tempo per convincerla. Gli edifici restano a chi prende l'isolato, le attività seguono la regola di oggi.
3. **Lasciare un isolato.** Lo pago perché ritiri gli uomini e non torni per 8 settimane in un isolato mio o di nessuno. 80 crediti, 40 in più ogni volta che lo rifaccio.

A tregua e scambio si possono aggiungere 0, 50, 100 o 200 crediti, da una parte o dall'altra.

**4b. Come risponde.** Prima di proporre vedo "accetterà", "incerto" o "rifiuterà", con le due ragioni che pesano di più (chi è in vantaggio, il suo piano, i suoi crediti, le promesse che ho rotto, il temperamento). Se è incerto vedo la probabilità.
- Anche lui propone, al massimo una volta ogni 8 settimane, quando gli conviene: è un evento con pausa e le scelte accetta, rifiuta, chiedi 50 crediti in più.

**4c. Tradire.** Tutti e due possiamo rompere la tregua.
- Se la rompo io: un clic di conferma, sostegno −5 da chi mi segue, e per 12 settimane il rivale non accetta tregue.
- Se la rompe lui: evento con pausa, sostegno −5 da chi lo segue, +5 verso di me negli isolati accanto ai suoi. L'impulsivo lo fa spesso, il calcolatore solo se ci guadagna un isolato, il prudente quasi mai. Un informatore mi avverte una settimana prima.

**4d. Perché non diventi la mossa migliore.** Niente tregue né scambi se uno dei due tiene almeno 4 isolati, né nelle ultime 8 settimane. Una tregua finisce da sola se uno arriva a 5. Durante la tregua la reazione di V139 non parte prima di 5 isolati.

**Build 1 qui.**

## Parte 5. Il rivale imprenditore

Un terzo avversario nel menu iniziale: "Banda", "Attivista", "Imprenditore", "A caso". Anche "A caso" può sceglierlo, con un generatore a parte: con l'interruttore spento i semi danno il rivale di oggi.
- **Come vince:** compra negozi e assume la gente. Chi lavora per lui conta come oggi chi lavora per me (V108). Usa le stesse regole delle attività (V107–V113): costi, posti, scioperi, supermercato che soffoca, prestiti. Riceve i contributi come l'attivista. Non ha uomini.
- **Come comincia:** una bancarella aperta nel suo isolato e 60 crediti in più di quelli dell'attivista rivale. Se con un isolato solo non riesce a partire, dimmelo con la misura prima di alzare i numeri.
- **Le sue mosse, in ordine:** mette in salvo i conti; risolve scioperi e ripara; difende l'isolato in bilico; assume dove ha posti; ingrandisce; compra negozi indipendenti nell'isolato del piano; apre un'attività lì; strappa i miei dipendenti; parla, aiuta e fa una festa pagata per farsi conoscere.
- **Come lo si batte,** e la guida lo spiega: da attivista con assemblee, sindacato e scioperi; da banda con pizzo, paura e sabotaggi; da imprenditore con posti migliori, dipendenti strappati e il supermercato accanto ai suoi negozi.
- Chi mi segue ma lavora per lui è diviso, come dicono le regole. Tra me e lui, quando tutti e due hanno sostegno almeno 60, valgono "chi convince di più" e le idee in concorrenza (V83), come tra due attivisti.
- **Bancarotta:** dopo 4 settimane di conti non pagati perde l'ultima attività, venduta a metà. La partita non finisce.
- Eventi e storie: quelli con la banda restano solo con la banda. Un evento nuovo, **"L'offerta"**: propone a un mio militante un lavoro ben pagato. Controfferta 30 crediti (sostegno +10), parlarle chiaro con 1 mezza giornata (come due conversazioni), lasciarla scegliere.
- Nome, frasi, icona, targhe, bilancio, grafici, finale e registro hanno testi suoi. Il colore resta quello del rivale.

## Parte 6. I crediti nella seconda metà

Nell'ultima partita ne ho lasciati 603, in quella di ieri sera 415. Rinforzi, trattative e dipendenti strappati ne usano una parte. In più, dalla metà della partita:
- **L'opera del quartiere:** una sola per partita, tenendo almeno 3 isolati. 250 crediti, 6 settimane, 6 crediti a settimana, prende 2 caselle. Scelgo tra **piazza** (ambiente +10), **poliambulatorio** (salute +10) e **mercato coperto** (ricchezza +10), sempre lì e nei confinanti. Quando apre, sostegno +5 da tutti in quegli isolati. Se perdo l'isolato, l'opera resta a chi lo prende.
- Si costruisce dal menu delle caselle e sulla mappa si riconosce da lontano: è il segno più grande del quartiere.
- La costruisce anche il rivale attivista o imprenditore, se può. La banda usa i crediti in uomini, rinforzi e corruzione.
- Alla fine della partita, una riga: crediti spesi per voce e crediti rimasti, miei e suoi.

## Parte 7. Capire, provare, misurare

**Interfaccia**
- **Il pannello del rivale** dice, in ordine: chi è, uomini, isolati; che cosa sta facendo (certo o "forse"); le sue ultime 4 mosse, cliccabili; la tregua con le settimane che restano; il pulsante Tratta.
- **Le sue mosse si vedono:** quando sposta uomini, attacca, sabota, apre o compra, sulla mappa succede qualcosa di breve e la cronaca lo scrive con il motivo. Per spostarli oggi il nucleo non registra da dove vengono: aggiungilo.
- **La barra resta una fila di sole icone,** tutte visibili, senza "···". Si aggiungono solo Ascoltare e Sabotare. Se a 16:10 non ci stanno, stringi gli spazi e poi le icone, e dimmi la misura finale.
- Guida: pagine "Il rivale", "Spiare e trattare", "Contro l'imprenditore". Obiettivi guidati nuovi: usa un informatore, proponi una tregua.
- Il registro delle partite scrive piano, temperamento, proposte, risposte, tradimenti, informatori e sabotaggi.

**Misure** (300 semi, difficoltà 10, durata 52)
- I quattro copioni di oggi contro i tre rivali: 12 incontri, prima e dopo. Poi, contro ogni rivale, copioni che spiano, che chiedono sempre la tregua, che tradiscono sempre, che pagano sempre per far lasciare gli isolati, che sabotano, che fanno l'opera.
- **Obiettivo: ogni incontro tra 20 e 80,** e nessuna novità da sola sposta più di 10 punti rispetto allo stesso copione senza.
- **Il rivale è vivo se:** le partite con uomini fermi (la misura di T50) scendono sotto il 30%, gli isolati che passano di mano aumentano, e i suoi crediti a fine partita scendono. Dammi anche quante settimane di fila passano senza una sua mossa visibile.
- **Attenzione a banda contro banda:** con la variante di T50 il giocatore è sceso dal 26 al 10,7%. Può essere il mio copione a stare fermo, non il rivale troppo forte: prova prima a dare al copione della banda la stessa capacità di spostarsi. Se non basta, cambia in quest'ordine: pazienza del rivale, quanti uomini muove in una settimana, costo dei rinforzi. Non dargli né togliergli risorse di nascosto.
- Se un incontro resta fuori, tieni comunque tutto acceso, dimmi quale e che cosa hai provato.

**Chiusura**
- Test per ogni regola: anche tregua che finisce a 5 isolati, scambio e 6 settimane protette, tradimento, informatore scoperto, sabotaggio impedito, rivale in bancarotta, salva e riprendi a metà tregua, tutto spento uguale a prima.
- Schermate a 1280×720 e 1600×900, guardate da te: voce con due isolati, freccia dell'informatore, finestra Tratta nei tre casi, tregua in corso, tradimento, sabotaggio, rivale imprenditore a metà partita, le tre opere, barra completa.
- Aggiorna `docs/DECISIONI.md`, le regole (§4 e §10.11) e `docs/REGISTRO_PARTITE.md`. Commit in italiano, push, unione su `main` se i test passano, build nuova con `Gioca.bat` che la apre.
- Alla fine dimmi in poche righe: che cosa è fatto, la tabella dei 12 incontri, le scelte tue, che cosa è un workaround e quale sarebbe la soluzione definitiva.

---

## Stato dei lavori

| Parte | Stato | Commit |
|---|---|---|
| Piano | confermato il 27 dicembre 2026, con le correzioni qui sotto | – |
| 0. Correzioni piccole | fatta: 1 angoli in basso (`AngoliInBasso`); 2 variante T50 tolta dopo la misura della parte 1 | 3e9dc69 + parte 1 |
| 1. Il rivale sceglie dove andare | fatta (V153–V158, T51); da tarare nella parte 7: attivista rivale +22 punti col solo piano | vedi git |
| 2. Mosse nuove | fatta (V159–V163, T52): sabotare, rinforzi, strappare, sindacato per tutti, riparare ovunque | vedi git |
| 3. Scoprire i piani | fatta (V164–V167, T53): Ascoltare, informatore, «?» sulle targhe, freccia sull'isolato vero | vedi git |
| 4. Trattare (build 1) | fatta (V168–V175, T54): Tratta nel pannello del rivale, tregua, scambio, lasciare, previsione, tregua del rivale, tradimenti | vedi git |
| 5. Il rivale imprenditore | fatta (V176–V181, T55): terzo rivale, L'offerta, bancarotta, testi suoi; da tarare nella parte 7: imprenditore contro imprenditore 84% | vedi git |
| 6. I crediti nella seconda metà | fatta (V182–V184, T56): opera del quartiere, la fa anche il rivale (l'attivista rivale non arriva mai ai crediti), riga delle spese | vedi git |
| 7. Capire, provare, misurare (build finale) | fatta (V185–V189, T57): pannello del rivale, mosse visibili con il motivo, barra in 16:10, guida e obiettivi, registro, misure e taratura (attivista rivale e imprenditore) | vedi git |

## Piano confermato (27 dicembre 2026)

Confermato il piano con le regole cambiate: sabotaggio impedito mentre l'isolato è difeso; Riparare esteso (vedi correzione 3); tregua senza fermare gli effetti automatici (vedi correzione 4); imprenditore che parte come l'attivista rivale (4 seguaci) più bancarella aperta e 60 crediti; richieste del quartiere solo a te e all'attivista; reazione V139 dell'imprenditore con assunzioni, acquisti, festa pagata e Parlare; temperamento 1 su 3 da un generatore suo; "A caso" con l'imprenditore 1 su 3 da un generatore a parte.

### Correzioni di Tommaso al piano

1. **Voci.** Se di isolati credibili ce n'è uno solo, la voce ne nomina uno e dice che è certo. Quale dei due è quello vero non deve trapelare da nessuna parte: frasi, targhe, frecce, cronaca, anteprime, ordine dei nomi. Il registro della partita invece lo scrive.
2. **Variante di T50.** Toglila dopo che la parte 1 è misurata, non nella parte 0. La misura degli uomini fermi resta, serve per il confronto.
3. **Riparare ovunque.** Va bene per le attività: le ripara il proprietario. Un edificio lo ripara chi tiene l'isolato; se non lo tiene nessuno, chi l'ha costruito. La modifica vale solo con `Sabotare` acceso, altrimenti le impronte cambiano.
4. **Tregua.** Va bene che gli effetti automatici continuino, ma la finestra Tratta li elenca prima della firma, solo quelli che ci sono davvero in quel momento: "il suo covo continua a fare paura nell'isolato 4".
5. **Interruttori che mancano.** L'uso dei crediti del rivale (1c) ne ha uno suo, `RivaleUsaICrediti`. Il rivale che risolve gli scioperi sta sotto `SindacatoPerTutti`. "L'offerta" e la bancarotta del rivale stanno sotto `RivaleImprenditore`.
6. **Punti che mancano nella tabella dell'imprenditore.**
   - Denunciare: come oggi con l'attivista rivale.
   - Vista Paura e conto della paura: dicono che questo rivale non ha uomini e non fa paura, invece di restare vuoti.
   - Intimidire, pizzo e sabotaggi miei contro di lui funzionano: sono il modo in cui la banda lo batte.
   - Elezioni: fa campagna solo con la festa pagata.
7. **Misure.** Il "prima" esiste solo per 8 incontri: per i 4 contro l'imprenditore dai solo il risultato. Se un giro di taratura non migliora niente per 3 volte di fila, fermati lì, tieni i valori migliori e scrivimelo: lo tariamo giocando.
