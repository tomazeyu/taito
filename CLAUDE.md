# Taitō — istruzioni per Claude Code

Gioco di ascesa al potere che cresce di scala (isolato → quartiere → città → … → mondo): il giocatore parte da attivista e sceglie come conquistare le persone (attivista, banda, potere economico, potere religioso).

## Fonte di verità
- `docs/VISIONE_GIOCO.md` — la visione del gioco.
- `docs/DECISIONI.md` — registro delle decisioni (righe T1, T2, …): una riga per decisione, con data e perché.
- Non implementare comportamenti in contrasto con questi due documenti: se serve cambiarli, proporre la modifica e attendere conferma.
- Origine: il laboratorio **Kyoudou** (https://github.com/tomazeyu/Kyoudou, etichetta `laboratorio-v1`), congelato: non si modifica. Si copia da lì solo ciò che serve, con una nota in testa al file copiato: `// Da Kyoudou, commit <hash>, <percorso>`.

## Principi del gioco
- **Ogni strada deve poter vincere**, in condizioni diverse. Nessuna mossa dominante: se un'azione è sempre la migliore, va cambiata.
- **Leggibilità:** ogni azione ha una reazione visibile subito; le cause di un cambiamento si possono spiegare al giocatore ("perché è cambiata").
- **Regole segnate:** nel registro ogni regola nuova dice se è [ispirata a: fonte] o [inventata per il gioco]. Nessuna pretesa di dimostrare.
- **Si prova giocando:** niente pre-registrazioni; un cambio si giudica giocando.

## Architettura
- **Simulazione separata dalla grafica.** Il nucleo (`Assets/Taito/Simulazione`, con il suo `.asmdef`) non dipende da `UnityEngine` (`noEngineReferences: true`): solo C#, testabile con test EditMode.
- **Simulazione deterministica:** generatore di numeri casuali proprio con seme; niente `UnityEngine.Random`, niente orologio reale, iterazione in ordine di id. La simulazione avanza a scatti; la grafica interpola tra uno scatto e l'altro.
- **Gioco e grafica** (`Assets/Taito/Gioco`): MonoBehaviour, scene, interfaccia, telecamera isometrica (proiezione ortografica).
- **Test** in `Assets/Taito/Tests` (EditMode per la simulazione).
- Identificativi solo ASCII; nomi di dominio in italiano (`Abitante`, `Isolato`, `Strada`, …).

## Unity
- Editor **6000.3.25f1**, URP 17.3.
- Non toccare `Library/`, `Temp/`, `Logs/`, `UserSettings/`.
- I file `.meta` vanno sempre nel repository; un asset si sposta o rinomina insieme al suo `.meta`.
- Le prove in Play le fa l'utente: dopo una modifica visibile, dire che cosa provare.

## Preferenze di lavoro dell'utente (Tommaso)
- Italiano; risposte concise ma complete, senza preamboli.
- Per modifiche ampie: prima il piano in punti, poi attendere conferma.
- Non inventare nomi di codice, campi o valori non presenti nei documenti: se mancano, chiedere.
- Distinguere sempre in modo esplicito workaround e soluzioni definitive.
- Non ripetere codice già mostrato: diff o riferimenti a file/metodo/riga.
- Spiegazioni semplici, con analogie concrete.

## Git
- Repository: https://github.com/tomazeyu/taito.git (ramo `main`).
- Messaggi di commit in italiano.
- Commit e push a fine lavoro o quando l'utente lo chiede; `git pull --rebase` prima di ogni push; in caso di conflitto fermarsi e dirlo.

## Conversazioni
- Il design del gioco si discute nel Progetto "Taitō" su claude.ai; i prompt arrivano da lì tramite l'utente. Questa CLI esegue.
