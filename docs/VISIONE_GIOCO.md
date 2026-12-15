# Taitō – pagina di visione (bozza, 15 dicembre 2026)

**Stato: bozza della CLI-progetto, da discutere con Tommaso.** Nome: **Taitō** (台頭, "emergere, prendere il sopravvento"; scelto il 15 dicembre al posto di *Ascesa*). Nasce dal progetto Kyoudou, che resta congelato come laboratorio.

## Decisioni prese (15 dicembre)
- **Nome:** Taitō.
- **Piattaforma:** Unity (Unity Personal); Godot come piano B open source.
- **Tempo:** reale con pausa, come SimCity. Velocità regolabile (pausa, 1×, 2×, 3×); pausa automatica sugli eventi importanti; sotto, la simulazione resta a scatti (un giorno o una settimana per scatto) e deterministica, la grafica si muove in modo continuo tra gli scatti.
- **Vista:** modelli 3D semplici (pochi poligoni) con **telecamera isometrica** (senza prospettiva): aspetto ordinato dei gestionali isometrici, rotazione di 90 gradi, luci e ombre, **zoom continuo** che segue la piramide (allontanandosi gli isolati sfumano in macchie di colore e i quartieri diventano nodi).
- **Strade:** quattro (attivista, banda, potere economico, potere religioso), progettate insieme; costruite per prime attivista e banda.
- **Bozza visiva approvata come direzione** (artefatto "Taitō – bozza del primo pezzo", 15 dicembre).
- **Repository:** https://github.com/tomazeyu/taito.git — progetto Unity in `C:\Users\tomma\source\unity\Taito`.

---

## 0. In una frase

Parti da attivista in un isolato e sali, scala dopo scala, fino all'egemonia sul mondo, scegliendo **come**: convincendo, costringendo, comprando o facendo credere.

---

## 1. Ruolo, obiettivo, scale

- **Chi sei:** una persona qualunque con un'ambizione. All'inizio non comandi niente: devi conquistare le persone, una rete alla volta.
- **Obiettivo:** l'egemonia. Ogni strada ha il suo modo di arrivarci (eletto, dittatore, padrone dell'economia, guida spirituale), e si possono mescolare.
- **Le scale:** isolato → quartiere → città → regione → paese → continente → mondo. Conquistata una scala, passi a quella sopra. Lì le unità che conquisti sono i "nodi" che hai sotto.
- **Si può perdere:** arrestato, rovesciato da una rivolta, in bancarotta, abbandonato dai seguaci, battuto da un rivale. Ogni strada ha i suoi rischi.

---

## 2. Le quattro strade

| Strada | Che cosa accumula | Come conquista un nodo | Punti di forza | Debolezze |
|---|---|---|---|---|
| **Attivista** (movimento) | sostenitori, fiducia | convincere, organizzare, far votare: il sostegno si diffonde da vicino a vicino | stabile, si regge da solo, legittimo | lento, fragile all'inizio, vulnerabile alla forza |
| **Banda** (coercizione) | uomini, paura, controllo | protezione, intimidazione, punizioni | veloce, funziona anche contro la volontà della gente | rancore, rischio di rivolta, costi di sorveglianza, nemici |
| **Potere economico** (mercato) | denaro, clienti, dipendenti | lavoro, favori, clientele, comprare appoggi | flessibile, si converte in altre risorse | dura finché ci sono soldi; lealtà comprata, non sentita |
| **Potere religioso** (fede) | fedeli, legittimità morale | comunità, riti, carità che sostituisce i servizi | molto stabile, appartenenza forte, resiste alle crisi | cresce piano, si scontra con chi non crede, rischio di scisma |

- **Le fedi sono inventate**, non quelle reali.
- **Si possono mescolare.** Un attivista con una cassa, un capo banda che fa carità: è lì che il gioco diventa interessante.
- **Principio fermo: ogni strada deve poter vincere**, in condizioni diverse (quartieri poveri o ricchi, coesi o divisi, in crisi o tranquilli). È il requisito di bilanciamento, ed è ciò che resta della tesi di Kyoudou.

---

## 3. La piramide delle reti

- **Alla base, gli abitanti.** Ognuno ha una personalità (caratteristiche di base → macro → direzioni, dalle idee raccolte in Kyoudou). Si influenzano tra loro: il sostegno, la paura, la fede si diffondono per imitazione e fiducia, come nel modello di Kyoudou.
- **Un piano sopra, il nodo.** Un quartiere è riassunto in pochi numeri che diventano la sua "personalità":
  - quanto sta con te, per ogni strada;
  - quanto è **diviso** (non solo la media);
  - quanto è **coeso** (fiducia interna);
  - ricchezza, salute, paura.

  I nodi si influenzano tra loro come fanno gli abitanti. Lo stesso schema si ripete a ogni piano.
- **La piramide funziona in due sensi.** I numeri salgono; leggi, crisi, bande e campagne scendono dai piani alti fino agli abitanti.
- **Dettaglio dove serve.** Abitanti veri solo dove il giocatore sta agendo; altrove il riassunto. Quando ci torni, il dettaglio si riapre coerente con il riassunto.
- **I piani alti si ricavano da quelli bassi.** Il laboratorio di Kyoudou misura come risponde un quartiere a un'azione: quanto, in quanto tempo, con quanto caso. Quelle curve diventano il comportamento del nodo.
- **Ogni scala ha qualcosa di suo**, sopra lo schema comune: tra città commercio e migrazioni, tra paesi alleanze e guerre.
- **Terminologia:** sono **reti di agenti**, non reti neurali nel senso tecnico.

---

## 4. Il ciclo di gioco

- **30 secondi:** scegli un'azione su una persona o un isolato (parlarle, minacciarla, assumerla, invitarla a un rito). **Vedi subito una reazione**: una frase, un'icona, un cambio di colore. Capisci perché.
- **Pochi minuti, una stagione:** pianifichi dove spendere tempo, denaro e uomini; arrivano eventi con dilemmi (una retata, una crisi, un rivale che ti sfida); guardi la mappa cambiare colore. Il gioco si mette in pausa da solo quando succede qualcosa di importante.
- **Una scala:** conquisti il quartiere, a modo tuo, contro i rivali. Poi il salto: lo zoom si allarga e il quartiere diventa un pezzo della città.
- **La partita:** dall'isolato al mondo, oppure una scala alla volta come capitoli.

**Rivali.** Servono altre fazioni, guidate dal computer, che salgono con le loro strade: un altro attivista, una banda rivale, un imprenditore, un culto. Senza rivali non c'è tensione. Lo stato esistente (sindaco, polizia, chiese, aziende) è un avversario o un alleato.

---

## 5. Leggibilità: regole per non ripetere gli errori di Kyoudou

1. **Ogni azione ha una reazione visibile subito**, anche piccola. Gli effetti statistici lenti si vedono accanto, non al posto.
2. **Le persone hanno un volto** e dicono che cosa pensano e perché ("ti seguo perché il mio vicino si fida di te").
3. **Pochi numeri**, e sempre con una spiegazione a un clic.
4. **Le cause si vedono**: da un'azione si può risalire a chi ha cambiato idea e perché.
5. **Niente mosse dominanti**: se un'azione è sempre la migliore, va cambiata.

---

## 6. Il primo pezzo (verticale)

- **Scala:** isolato → quartiere.
- **Strade:** tutte e quattro progettate sulla carta; **costruite per prime attivista e banda**, poi economica e religiosa nello stesso pezzo.
- **Un rivale** guidato dal computer.
- **Una mappa** del quartiere nella vista decisa, con gli abitanti visibili.
- **Durata:** 15–20 minuti a partita.
- **Criterio di riuscita:** una persona che non ha mai visto il gioco lo capisce senza spiegazioni e **vuole rigiocare**. Se no, si cambia prima di allargare.

---

## 7. Che cosa si prende dal laboratorio Kyoudou

Repository del laboratorio: https://github.com/tomazeyu/Kyoudou (etichetta `laboratorio-v1`).

**Si copia** (con una nota sul commit di origine; poi il codice del gioco cambia per conto suo):
- il generatore di numeri casuali con seme e la simulazione deterministica (utile per rigiocare e trovare errori);
- la rete degli abitanti, l'imitazione, fiducia e reputazione, l'accordo e le sanzioni tra vicini;
- la capacità di pagare e lo spiazzamento delle motivazioni;
- i risultati come calibrazione dei nodi: effetto delle leve, tempi, banda del caso;
- le idee su tratti e piramide delle caratteristiche (in Kyoudou: `PROPOSTA_TRATTI.md`, `TRATTI_ABITANTI.md`, `IDEE_ABITANTI.md`).

**Non si porta:** pre-registrazioni, controllo lungo, campagne di scenari, l'interfaccia web, la console.

---

## 8. Il metodo nuovo

- **Si prova giocando.** Un cambio si giudica da come si gioca, non da un esperimento pre-registrato.
- **Fonti come ispirazione, segnate:** ogni regola dice se è [ispirata a una fonte] o [inventata per il gioco]. Nessuna pretesa di dimostrare.
- **Un registro delle decisioni snello**: una riga per scelta, con il perché.
- **Determinismo** nel nucleo della simulazione, per rigiocare una partita uguale.
- **Unity** (Unity Personal, gratuito sotto i 200.000 dollari di ricavi); Godot come piano B open source.
- **Un `CLAUDE.md` nuovo e corto**, con queste regole.

---

## 9. Organizzazione

1. **Kyoudou si congela:** etichetta di versione nel repository e nota nel README; il suo Progetto su claude.ai resta consultabile.
2. **Repository nuovo** per Taitō, con il progetto Unity.
3. **Progetto nuovo su claude.ai**, con una conversazione di design e questa pagina come primo documento.
4. **Una CLI di Claude Code** nella cartella Unity per il codice; altre solo se servono.

---

## 10. Questioni aperte

1. **Che cosa vuol dire "conquistare" un nodo** per ogni strada (soglia di sostegno, di controllo, di fedeli)? E se strade diverse si dividono lo stesso nodo?
2. **Vittoria e sconfitta** a ogni scala, e alla fine.
3. **Tono:** quanto è serio, quanto ironico? Come si mostrano le conseguenze della strada criminale?
4. **Stile grafico** dentro la vista decisa (colori, quanto realistico o stilizzato).

---

## 11. Prossimi passi

1. Regole del primo pezzo: risposte concrete alle questioni 1–2, azioni delle due prime strade, il rivale.
2. Progetto Unity, repository, `CLAUDE.md` del gioco.
3. Prototipo in Unity del primo pezzo, con attivista e banda.
