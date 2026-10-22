# Celle - prova Blockbench

Due moduli originali per valutare il workflow e la direzione artistica, non arte
definitiva del capitolo. Creati ed esportati usando Blockbench 5.2.1 installato
sul computer, tramite API native in un profilo di prova separato.

## File e misure

- `Sources/CellsWall4.bbmodel`: parete 4 x 3 x 0.4 metri, 8 cubi modificabili.
- `Sources/CellsPortal4.bbmodel`: portale 4 x 3 x 0.5 metri, 13 cubi modificabili;
  luce libera centrale 2 x 2.4 metri, senza soglia sopra il pavimento.
- `Exports/*.obj` e `*.mtl`: esportazioni native triangolate. Il solo percorso
  `map_Kd` del materiale e adattato alla cartella texture condivisa.
- `Textures/CellsPalette.png`: atlas originale 256x256, pietra nella meta
  superiore e bronzo nella meta inferiore. Ogni sorgente contiene anche la
  texture incorporata, per poterlo aprire senza dipendenze esterne.
- `Assets/Prefabs/Environment/Chapter01/BlockbenchPilot`: prefab con materiale
  URP Lit, Point, senza mipmap/compressione; collider separati dalla mesh.
- `Assets/Scenes/Art/Chapter01_BlockbenchPreview.unity`: scena di confronto
  fuori dalla build, con Kaelo e Jonah. Nessun controller di gameplay aggiunto.

Griglia primaria 4m, secondaria 2m. Origine al centro della base, Y=0 al livello
del suolo; scala del prefab 1. Blockbench usa 16 unita per metro ed esporta con
`Model export scale = 16`. UV a 32 pixel per metro, come gli sprite overworld.
La pietra usa superfici continue e bordi a gradini; il bronzo e limitato agli
intarsi. Nessuna spirale decorativa, acqua o effetto realistico introdotto.

## Modifica e ritorno in Unity

1. Aprire un `.bbmodel` in Blockbench, formato Modello Libero / Generic Model.
2. Modificare cubi, gruppi `Carved stone` / `Bronze inlays` e UV, mantenendo
   misure e apertura se si vuole conservare il raccordo con i collider.
3. Salvare il sorgente. Esportare come Wavefront OBJ, con scala 16 e facce
   triangolate, nella cartella `Exports` mantenendo il nome originale.
4. Se si cambia la texture, esportare il PNG in `Textures/CellsPalette.png`;
   aggiornare anche la texture incorporata dell'altro sorgente se la palette
   deve restare condivisa. I prefab Unity usano questo PNG, non l'immagine
   incorporata nel `.bbmodel`.
5. Unity aggiorna le mesh nei prefab gia collegati. Verificare i collider
   nell'Inspector se si sono cambiate dimensioni o luce del portale.

Il comando `DIVINIUM > Art > Import Blockbench Cells Pilot` crea soltanto i
prefab/materiali/scena mancanti; non rigenera quelli gia modificati. Non usare
il builder completo C1 per questo lavoro. Il generatore iniziale in
`Tools/Art/create-c1-blockbench-pilot.cjs` rifiuta di sovrascrivere i sorgenti
esistenti senza `--replace-pilot`: non usarlo per aggiornare modelli artistici
modificati a mano.

## Verifiche

Il generatore riapre entrambi i sorgenti nel codec nativo Blockbench e confronta
la successiva esportazione con l'originale, inclusi UV e dimensione texture.
I test Unity dedicati controllano scala/pivot, triangoli, densita UV, materiali,
collider e separazione dalla build. Il runner Play Mode controlla il passaggio
di una CharacterController capsule centrale e ai bordi dell'apertura, ostacoli,
pavimento e screenshot in tre risoluzioni. Non sostituisce l'approvazione
artistica o una prova del gioco completo con periferiche hardware.
