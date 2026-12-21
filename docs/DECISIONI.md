# Taitō — registro delle decisioni

Una riga per decisione. Le regole di gioco dicono se sono [ispirate a: fonte] o [inventate per il gioco].

| N. | Data | Decisione | Perché |
|---|---|---|---|
| T1 | 2026-12-15 | **Nasce Taitō** (台頭, "emergere, prendere il sopravvento"), gioco di ascesa al potere che cresce di scala. Il laboratorio Kyoudou si congela (etichetta `laboratorio-v1`) e non si modifica; da lì si copia ciò che serve, con nota sull'origine | Kyoudou era un buon simulatore ma un gioco poco comprensibile e poco avvincente |
| T2 | 2026-12-15 | **Ruolo e strade:** il giocatore parte da attivista in un isolato e punta all'egemonia; quattro strade (attivista, banda, potere economico, potere religioso), mescolabili; fedi inventate. **Ogni strada deve poter vincere** | Ruolo chiaro e posta crescente; varietà e rigiocabilità |
| T3 | 2026-12-15 | **Piramide di reti di agenti:** abitanti con personalità alla base; ogni piano (quartiere, città, …) è un nodo riassunto da pochi numeri (sostegno per strada, quanto è diviso, coesione, ricchezza, salute, paura); funziona nei due sensi; dettaglio solo dove agisce il giocatore; i piani alti calibrati sui risultati di Kyoudou | Scala fino al mondo senza simulare tutti; un solo meccanismo riusato |
| T4 | 2026-12-15 | **Piattaforma:** Unity 6000.3.25f1 con URP; Godot come piano B | Più qualità e gestibilità dell'interfaccia web; il nucleo C# di Kyoudou si riusa; esperienza già fatta con Unity |
| T5 | 2026-12-15 | **Tempo reale con pausa**, velocità regolabile, pausa automatica sugli eventi importanti; simulazione a scatti e deterministica sotto | Più avvincente; il nucleo resta rigiocabile e verificabile |
| T6 | 2026-12-15 | **Vista:** modelli 3D semplici con telecamera isometrica (ortografica), rotazione di 90 gradi, zoom continuo che segue la piramide | Ordine dei gestionali isometrici, profondità, passaggio naturale tra le scale |
| T7 | 2026-12-15 | **Primo pezzo:** isolato → quartiere; strade progettate tutte e quattro, costruite per prime attivista e banda; un rivale; 15–20 minuti; riuscito se una persona nuova lo capisce senza spiegazioni e vuole rigiocare | Provare presto e con poca spesa se il gioco diverte |
| T8 | 2026-12-15 | **Metodo:** si prova giocando; fonti come ispirazione, segnate; registro snello; simulazione separata dalla grafica e testata | Il metodo di Kyoudou era giusto per un laboratorio, troppo lento per un gioco |
| T9 | 2026-12-15 | **Bozza visiva approvata come direzione** (artefatto "Taitō – bozza del primo pezzo"): mappa isometrica colorata per strada, scheda dell'abitante con "perché è cambiata", azioni con costo, dilemma con pausa automatica | Rende visibili causa ed effetto, il problema principale di Kyoudou |
| T10 | 2026-12-21 | **Regole del primo pezzo approvate** (`docs/REGOLE_PRIMO_PEZZO.md`): conquista al 60% (persa sotto il 40%), vittoria con 5 isolati su 9 per 4 settimane, rivale a scelta tra banda del mercato e attivista rivale con le stesse regole del giocatore, notorietà, durata impostabile; tempo reale con pausa e simulazione a scatti settimanali | Risponde alle questioni 1–2 della visione |
| T11 | 2026-12-21 | **Piano del prototipo** (`docs/PIANO_PROTOTIPO_PRIMO_PEZZO.md`): prima tutta la simulazione senza grafica (passi 1–3), poi mappa e interfaccia; interfaccia in UI Toolkit | Scoprire presto se una strada è impossibile o banale |
