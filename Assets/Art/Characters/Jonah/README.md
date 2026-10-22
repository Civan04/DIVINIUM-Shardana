# Jonah - overworld

Set B corrente da `outputs/Jonah/Proposte/Ripartenza_JRPG_2026_10_09`, sostituito
il 19 ottobre 2026: 228 frame, inclusi idle, camminate, azioni e pose narrative.
Nessuna vecchia proposta v04/v06 o immagine del precedente pacchetto e rimasta attiva.
Le immagini sono copiate senza ritocchi; sorgenti Krita e tavole restano esterni.

- Celle 64x64, 32 pixel/unita, pivot ai piedi `(0.5, 4/64)` come Kaelo.
- Point, senza mipmap/compressione/flip. Mani libere, niente scudo o spada nell'overworld.
- Ciclo camminata 1-2-3-2, 0.64 secondi; corsa usa gli stessi frame accelerati.
- Profilo: `Assets/GameData/Characters/JonahExplorationAnimations.asset`.
- Prefab riutilizzabile: `Assets/Prefabs/Gameplay/JonahOverworld.prefab`.
- Nel C1 sostituisce solo le comparse esistenti: non introduce un follower permanente o abilita ambientali di Jonah.

Il presenter mantiene separati il carrier della regia e il billboard, per non annullare i movimenti dell'allestimento. Solo quelle comparse usano il tempo non scalato durante l'animazione della regia; il movimento normale di Kaelo conserva il suo motor e il tempo di gioco.

Inspect/Pickup/Hurt/Kneel hanno ora i frame principali assegnati. I restanti frame
e le pose narrative sono pronti da configurare, ma non sono una nuova regia automatica.
Vedere `../README.md` e il manifest per origine e hash di ogni file.
