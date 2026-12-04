# Mari Ermi: varianti abbandonate

30 novembre 2026. Approvati dall'autore i tre prototipi integri della fase
r13 e successivamente tutte e sette le derivazioni abbandonate di questa
fase. Le verifiche sotto documentano la produzione separata dei modelli;
il loro montaggio nella scena esterna e trattato nella [fase r15](Mari_Ermi_15_Montaggio.md).
Sorgenti integri, palette, materiali originali e pianta r12 restano invariati.

## Quattro stati delle case

- **Riparabile:** candidata H1. Circa il 97% della copertura originale
  conservato; danno limitato sul retro, ingresso libero da nuovi detriti.
  Nessuna scelta narrativa automatica o nuova interazione.
- **Lesionata:** H4, H6, H9, H12. Foro irregolare su una falda, una trave
  caduta, alcune tavole delle imposte mancanti e intonaco deteriorato.
- **Tetto ceduto:** H2, H5, H8, H11. Mancanza della campata centrale,
  colmo interrotto, travi cadute e residui di paglia; circa il 61% della
  copertura proiettata originale rimane. Pareti principali ancora in piedi.
- **Rudere:** H3, H7, H10. Nessuna copertura o infisso sospeso; murature
  basse con rotture inclinate, soglia, pavimento e piccoli accumuli di
  pietrame. Altezza massima fuori terra circa 1,67 m.

Le percentuali sono controlli geometrici delle varianti, non simulazioni
di stabilita strutturale. La disposizione rimane quella della pianta r12;
`AbandonedBuildings.json` associa i quindici edifici ai sette modelli.

## Edifici pubblici

- **Mercato:** parte anteriore dell'ultima campata senza copertura, un palo
  e una trave caduti, terzo banco crollato. Due banchi restano riconoscibili.
  I pezzi rimasti sono sostenuti dal telaio e i detriti restano nel lotto.
- **Casa comune:** cedimenti su una falda e su una porzione del portico,
  mantenendo portale e sostegni leggibili. Macerie e legno soprattutto
  nella parte posteriore, non davanti all'ingresso principale.
- **Deposito:** apertura irregolare nella falda unica, parti inferiori
  delle tavole del portone rovinate e piccoli detriti all'interno.

Tutti i pezzi di copertura hanno spessore e facce di chiusura: nessun taglio
ottenuto disattivando facce che dovrebbero rimanere opache. Le finestre delle
strutture ancora chiuse mantengono i fondi opachi. Il rudere invece e aperto,
con il pavimento e i detriti visibili.

## Materiali e allestimento

La texture approvata `MariErmiHousePalette.png` e condivisa senza modificarla.
Nuovo materiale `MariErmiAbandoned.mat`, con lieve attenuazione del colore
e minore lucentezza. Piccole superfici geometriche opache, distanziate dalla
parete senza coplanarita, rappresentano le zone d'intonaco deteriorato.

I detriti delle coperture comprendono legno e paglia, oltre a pochi
frammenti minerali; il rudere ha piu pietrame. Questi modelli non includono
ancora vegetazione fitta, nuovi cespugli, arredi di lavoro, effetti audio o
interazioni. Nessuna nuova specie vegetale approvata implicitamente e nessun
riuso del cespuglio precedentemente scartato.

## File e confronto

Nuovi sorgenti canonici ed export nella cartella
`Assets/Art/Environment/Chapter01/MariErmi/`:

- `MariErmiHouseRepairable`, `MariErmiHouseWeathered`.
- `MariErmiHouseCollapsedRoof`, `MariErmiHouseRuin`.
- `MariErmiMarketAbandoned`, `MariErmiCivicHouseAbandoned`.
- `MariErmiFishingStoreAbandoned`.

Ogni nome ha un sorgente `Sources/*.bbmodel` e un export `Exports/*.obj/.mtl`.
Il generatore riapre le varianti canoniche per le riesportazioni. L'opzione
`--update-design` ricompone esplicitamente dai modelli integri: non va usata
per riesportare successive modifiche artistiche fatte alle varianti.

Prefab grafici in `Assets/Prefabs/Environment/Chapter01/MariErmi/Abandoned/`.
Scena `Assets/Scenes/Studies/MariErmiAbandonedStudy.unity`, apribile da
`DIVINIUM > Studies > Open Mari Ermi Abandoned Buildings`. Prima fila:
riparabile, lesionata, tetto ceduto e rudere; seconda fila: mercato, casa
comune, deposito. Nessuna nuova scena nei Build Settings o campagna.

## Verifiche

Evidenze durevoli in
`/home/ivan-pc/.local/share/divinium-verification/mari-ermi-abandoned-20261130/evidence/`.

- Sette round-trip in Blockbench 5.2.2 superati.
- `NativeGeometry.json`: 43/43 controlli, facce chiuse/orientate, UV valide,
  palette opaca identica, sorgenti integri invariati, ingombri entro quelli
  originali, progressione dei danni e ingresso H1 libero da nuovi detriti.
- `PlanGeometry.json`: 15/15 controlli della pianta precedente superati,
  senza aggiornare il JSON o le posizioni.
- `UnityGeometry.json`: tutti i modelli importati con superfici assegnate;
  2.384, 2.420, 2.572 e 724 triangoli per le quattro case; 600 per il
  mercato, 3.200 per la casa comune e 1.816 per il deposito.
- `UnityReviewFinal.log` e `RenderedModels.json`: sette modelli visibili
  nel confronto di pixel acceso/spento, 30 catture comprese due viste
  d'insieme, fronti/retri e formato verticale 640x800; niente magenta.
- `IntactRegression.log`: ripetuta con esito positivo anche la prova dei
  tre prototipi integri usando i controlli condivisi; 13 catture separate,
  nessuna sostituzione delle scene o dei prefab integri nel checkout.
- `IntegrationIntegrity.json`: 67 file pertinenti identici alla copia
  collaudata. Dei 9.016 file preesistenti, 9.013 invariati; modifiche
  previste soltanto al verificatore condiviso e a due documenti di stato.
  Nessuna rimozione o variazione imprevista e nessun nuovo GUID duplicato.
  Sorgenti approvati, palette, materiale originale, pianta e mondo invariati.

I controlli di geometria, inquadratura e cattura sono condivisi con lo studio
dei prototipi integri, conservando il comportamento precedente. La copia
Unity e isolata; rimane l'eccezione nota dell'indice di ricerca dell'Editor
all'avvio, non del gameplay. Non rieseguita l'intera suite della campagna,
non svolta una partita completa o una misura di prestazioni hardware.
Nessun commit/push in questo passaggio.
