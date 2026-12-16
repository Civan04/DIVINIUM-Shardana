# Ottimizzazione del territorio C1

Data: 16 dicembre 2026. Scena: `Chapter01_Territory` nel progetto principale.
Nessuna copia del progetto, nuova build o pubblicazione della release.

## Interventi

- Convertiti 2984 alberi con renderer individuali in istanze condivise;
  conservati trasformazioni, materiali e collisori originali.
- Raggruppamento distinto per geometria e materiale, senza confondere
  alberi, cespugli approvati e rocce che usano lo stesso componente runtime.
- LOD nativi su 497 asset del paesaggio, terreno, edifici e dettagli.
  Per le istanze, una mesh condivisa per ciascun livello mantiene gli
  attributi originali dei vertici e usa indici semplificati, senza box.
- Esclusione dei gruppi fuori inquadratura, margine per le ombre vicine,
  ombre e vento limitati per distanza. Nessuna disattivazione dei collisori.
- Erba completa nelle immediate vicinanze, densita progressiva fino a 110 m;
  esclusa dalla minimappa, che usa invece alberi a dettaglio ridotto.
- Viste vicina e lontana separate a 118/120 m; sincronizzazione dopo la
  telecamera di gioco e prima della selezione dei gruppi visibili.
  Orizzonte e modello di Atlantide conservati, distanza massima 150 km.
- Separati i layer di dettaglio del mondo e della mappa per mantenere
  compatibili le istanze con lo stack di telecamere URP del progetto.

## Confronto

Editor Play Mode, GTX 1050 Ti, OpenGLCore, 1280x720, camera fissa sul
villaggio, VSync disabilitato solo durante la misura, 60 campioni dopo
riscaldamento. Non sono FPS della build standalone o tempi GPU.

| Misura | Prima | Dopo |
| --- | ---: | ---: |
| Tempo mediano per fotogramma | 77,71 ms | 32,09 ms |
| Triangoli renderizzati, incluse le diverse viste | 44.345.190 | 15.499.379 |
| Batch | 3816 | 1279 |
| Componenti MeshRenderer | 22.207 | 1319 |
| Collisori | 9446 | 9446 |

Riduzione del tempo mediano: circa 59%; triangoli: circa 65%.
La riva passa da 17,59 a 19,19 ms: non viene dichiarato un miglioramento
temporale in quella vista. La memoria allocata misurata resta circa 0,87 GB;
non misura tutta la memoria del processo o della GPU. Nessuno streaming
di memoria introdotto senza evidenza di un problema di memoria.

Le 16.713 istanze finali comprendono anche cespugli e rocce, non soltanto
alberi. Il campo storico `trees` del report conta tutte queste istanze.

## Verifiche

46/46 test EditMode selezionati superati. Confrontati modelli, materiali,
matrici originali, geometria LOD0, indici semplificati e separazione dei layer.
Controllate immagini native del villaggio e di Atlantide, quattro rotazioni,
640x360 e 3440x1440. Prova con camera di gioco, collisioni e compagno attivi
dal vero punto di arrivo di Mari Ermi. Salvataggi di prova isolati e rimossi;
nessuna modifica ai salvataggi personali.

Scartati i primi tentativi con istanze invisibili o geometrie condivise
errate; i dati sopra provengono dalla scena corretta e verificata.
Report e immagini: `Logs/TerritoryPerformanceBefore*`,
`Logs/TerritoryPerformanceAfter*`, `Logs/TerritoryOptimizationTests.xml`.

Le correzioni di Sa domu e la build Linux sono registrate in
`SaDomu_R36_2026_12_16.md`. Il collaudo completo resta all'autore,
su sua richiesta.
