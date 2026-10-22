# Kaelo - sprite correnti

Sostituzione del 19 ottobre 2026: set B da
`outputs/Kaelo/Proposte/Ripartenza_JRPG_2026_10_08`, inclusi i ritocchi ai sandali.
Le vecchie immagini sono sostituite; i GUID dei file gia collegati sono conservati.
Niente armi nell'overworld: il vecchio sprite con lancia non e piu presente.

228 frame originali, senza ridimensionamento: otto idle, 24 walk, 52 azioni e
144 pose narrative aggiuntive. Kneel e condiviso con le azioni, senza duplicarlo.
Tre frame walk riprodotti 1-2-3-2; corsa con la stessa animazione accelerata.
Tempi del profilo preesistente conservati: .72 s walk, .43 s run.

64x64, Point, 32 pixel/unita, pivot (32,4), nessuna mipmap/compressione/flip.
Il profilo `Assets/GameData/Characters/KaeloExplorationAnimations.asset` rimane
collegato al Player condiviso. Inspect/Pickup/Hurt/Kneel usano la posa significativa
dei nuovi fogli: il presenter esistente non riproduce ancora l'intera sequenza di
un'azione. Le pose narrative sono importate, non attivate arbitrariamente nella storia.

Dettagli, aggiornamento e verifiche in `../README.md` e `../SpriteImportManifest.json`.
