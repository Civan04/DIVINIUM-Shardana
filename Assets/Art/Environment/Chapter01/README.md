# Kit ambientale modulare C1 - prima versione

Direzione autoriale del 6 ottobre 2026: personaggi overworld 2D pixel art 16 bit; ambienti 3D low poly con texture pixel coerenti. Realismo di acqua/VFX ancora da decidere. Questo kit non prende una decisione su acqua o effetti e non include un nuovo post-processing pixel globale.

20 prefab in `Assets/Prefabs/Environment/Chapter01`, modificabili in Inspector e Prefab Mode. Unita in metri: pavimenti/pareti principali su griglia 4m, elementi secondari 2m; pivot del prefab al livello del pavimento, scala root 1. Materiali URP Lit con sei texture originali 32x32, Point/Repeat, senza mipmap o compressione. UV delle superfici rigide a 32 pixel/metro, come i personaggi, evitando texture stirate sui moduli lunghi. Roccia con mesh a facce piatte.

| Ambito | Moduli |
| --- | --- |
| Celle/Vene | StoneFloor4, StoneFloor2, StoneWall4, StoneCorner4, StonePillar, StonePortal4 |
| Strutture di servizio | BronzeDoor2, BronzeRail4, StoneStairs4, ServiceBridge4, MembraneFrame2 |
| Sa Domu | WoodFloor4, WoodWall4, WoodRoof4, WoodPost, ClothCanopy4, WoodCrate, WoodBench |
| Costa/crolli | CoastalGround4, RubbleRock |

Portale: apertura 2m larga / 2.4m alta. Porta separata, nessuno script di apertura incorporato. Scale: quattro gradini da 0.25m, dislivello totale 1m. Collider su superfici solide; intarsi, telo e membrana sono decorativi. Il frame della membrana non simula acqua e non determina un ostacolo narrativo.

Anteprima: `Assets/Scenes/Art/Chapter01_ArtPreview.unity`, con Jonah e Kaelo alla stessa scala. La scena non e inclusa nella build e non contiene progressione/salvataggi. I prefab non sono stati automaticamente sostituiti alla geometria del C1: vestirne le stanze richiede mantenere gate, arrivi, collisioni dinamiche e visibilita della camera esistenti.

Menu Editor `DIVINIUM > Art > Create Chapter 1 Modular Kit`: crea solo asset mancanti, non sovrascrive prefab/materiali/texture/anteprima gia personalizzati. Non eseguire il builder completo del capitolo per usare questo kit. Versione iniziale da validare artisticamente, non ambienti definitivi o ricostruzione completa delle location.
