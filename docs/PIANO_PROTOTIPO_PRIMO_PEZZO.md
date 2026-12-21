# Taitō — Piano del prototipo del primo pezzo (per la CLI)

**Stato: approvato da Tommaso il 21 dicembre 2026 (T11). Non è un prompt: i prompt per la CLI si preparano uno per passo.**

Obiettivo: arrivare il prima possibile a una partita giocabile di attivista e banda contro il rivale, per giudicarla giocando (T7, T8). Ogni passo finisce con qualcosa che si prova e con un commit.

## Che cosa si copia da Kyoudou

Verificato sul repository all'etichetta `laboratorio-v1` (commit `e477816`). Nota in testa a ogni file: `// Da Kyoudou, commit e477816, <percorso>`.

| File di Kyoudou | Uso in Taitō | Come |
|---|---|---|
| `src/Kyoudou.Core/IRng.cs`, `Rng.cs` | generatore con seme (xoshiro256**) | copia quasi identica, cambia solo lo spazio dei nomi |
| `src/Kyoudou.Core/Rete.cs` | rete degli abitanti | **adattata**: Kyoudou mette gli isolati su un anello; qui servono 9 isolati su griglia 3×3 con legami tra isolati confinanti (regole §1.1). Si tiene l'idea Watts–Strogatz dentro l'isolato |
| `src/Kyoudou.Core/IsExternalInit.cs` | permette i `record` di C# 9 in Unity | copia identica |

**Non si copia:** `Simulazione.cs` (beni pubblici, settori, Fermi), `Parametri*`, `Kyoudou.Gioco`, `Kyoudou.Vista`: il modello del primo pezzo è diverso (sostegno, paura, rancore). Le idee sì (contagio, reputazione, costo del controllo), già citate nelle regole.

## Passi

1. **Nucleo della simulazione, senza grafica** (`Assets/Taito/Simulazione`, `.asmdef` con `noEngineReferences: true`).
   - Copie da Kyoudou (tabella sopra); rete a griglia.
   - Stato: quartiere, isolati (coesione, ricchezza), abitanti (tratti, sostegno/paura/rancore per fazione), fazioni (tempo, denaro, uomini, sospetto, notorietà); impostazioni di partita (seme, durata, tipo di rivale).
   - Scatto settimanale (il nucleo non sa nulla del tempo reale: avanza solo quando la grafica gli chiede uno scatto; le azioni del giocatore arrivano tra uno scatto e l'altro): diffusione del sostegno, paura e rancore, posizioni, conquista e perdita degli isolati, rivolta, stipendi.
   - Registro delle cause per abitante ("perché è cambiata").
   - Test EditMode: stesso seme → stessa partita; regola del 60/40; contagio con almeno 2 conoscenti; rivolta a soglia.
2. **Azioni e vittoria/sconfitta** nel nucleo: A1–A6, B1–B6, scontro, eventi, condizioni del §5. Test per ogni azione (costo scalato, effetto applicato, causa registrata) e per ogni sconfitta.
3. **I due rivali** nel nucleo (banda del mercato e attivista rivale), con le priorità del §4 e le voci annunciate. Test: il rivale non spende più del suo tempo; la banda si nasconde con sospetto ≥ 60; l'attivista rivale usa solo A1–A6.
   - **Prova senza grafica:** un test che gioca 52 settimane con copioni semplici (solo attivista, solo banda, misto, niente) contro ciascuno dei due rivali, su 20 semi e stampa chi vince e in quante settimane. Serve solo a vedere se qualche strada è impossibile o banale prima di disegnare. *Strumento di sviluppo, non metodo di verifica.*
4. **Mappa isometrica minima** (`Assets/Taito/Gioco`): telecamera ortografica, 9 isolati come blocchi colorati per fazione, abitanti come pedine, rotazione di 90 gradi, zoom. Tempo reale con pausa/1×/2×/3×: un orologio chiede uno scatto al nucleo ogni ~15 secondi a 1×, e la grafica interpola tra uno scatto e l'altro. Menu di partenza minimo: rivale, durata, seme.
5. **Interfaccia della bozza**, con UI Toolkit: barra in alto (tempo, denaro, uomini, sospetto, notorietà, settimana su durata), pannello "chi tiene il quartiere" e obiettivo, scheda dell'abitante con "perché è cambiata" e pulsanti delle azioni con il costo, pannello del rivale con la voce, eventi con pausa automatica. Fumetti di reazione immediata sopra le pedine.
6. **Prima prova di gioco** tua: 2–3 partite, poi una persona nuova (criterio T7). Le correzioni tornano qui come proposta.

## Scelte di Tommaso (21 dicembre)

1. **Ordine:** prima tutta la simulazione senza grafica (passi 1–3), poi la mappa e l'interfaccia.
2. **Interfaccia:** UI Toolkit (passo 5).
