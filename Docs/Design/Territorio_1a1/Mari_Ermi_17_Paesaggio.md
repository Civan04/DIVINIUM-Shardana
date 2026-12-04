# Mari Ermi r17 - vegetazione e paesaggio

Avvio: 30 novembre 2026; completamento del collaudo: 1 dicembre 2026. Terzo pacchetto della scaletta approvata. Intervento nella scena di studio `Assets/Scenes/Studies/TerritoryScaleStudy.unity`, non nella campagna. La vista iniziale resta la riva isolata; F3 apre il villaggio percorribile e F1 la vista diagnostica regionale.

## Paesaggio

- 32.000 nuovi ciuffi d'erba, oltre ai 6.135 conservati dalla r16. Distribuzione irregolare fra case, bordi dei sentieri, fasce boschive e riva. Accessi, passaggi, area centrale e dettagli restano liberi. Gli edifici non vengono spostati per fare spazio alla vegetazione.
- 6.400 alberi adulti aggiunti esclusivamente nelle fasce boschive gia approvate: altezza 8,5-16 metri, distanza minima fra tronchi 3,8 metri, compresi quelli precedenti. Totale 9.384 alberi, senza simulare arbusti con alberi in miniatura. I tronchi nell'area percorribile hanno collisioni fisiche.
- Fasce sabbiose irregolari sulle rive delle tre patch locali, con transizione fra terreno asciutto e umido. Variazioni cromatiche del suolo, margini dei sentieri consumati e discontinui. Non cambiano quote, costa, specchi d'acqua o il disegno dei tracciati.
- Foschia lineare nella vista del villaggio: inizio a 180 metri, saturazione a 1.200. Sulla riva: 800-14.000 metri. La vista regionale diagnostica non usa foschia. Il materiale di studio di Atlantide limita l'attenuazione al 45%, preservando la sagoma della citta senza alterarne geometria o posizione.

## Rendering

Erba e alberi aggiunti usano istanze GPU di geometrie condivise. L'erba viene diradata gradualmente oltre 30 metri e non inviata al rendering oltre 135 metri; il campionamento e stabile nello spazio, non casuale a ogni fotogramma. Le chiome mantengono il movimento della libreria esistente e rispettano la riduzione del movimento. Non vengono duplicate migliaia di mesh o modificati gli importatori di terze parti.

La foschia e applicata allo shader locale del terreno. Per Atlantide viene usato uno shader URP lit specifico della prova volumetrica, con ombre e profondita; non vengono modificati pipeline, preferenze o salvataggi.

## Cespugli da scegliere

Il cespuglio basso multi-fusto rifiutato non e presente nella scena. Due alternative native Blockbench, con massa fogliare unica e senza tronchi esposti, restano nella scena separata `Assets/Scenes/Studies/MariErmiShrubProposals.unity`:

1. `MariErmiCompactShrub`: forma compatta, circa 1,9 m di larghezza e 0,88 m di altezza.
2. `MariErmiSpreadingShrub`: forma piu bassa e distesa, circa 2,4 m di larghezza e 0,64 m di altezza.

La capsula grigia nella scena e soltanto un riferimento di scala di 1,9 metri. Sorgenti `.bbmodel`, esportazioni OBJ/MTL e prefab sono separati dagli edifici approvati. `ShrubProposals.json` mantiene `approved: false` e `placedInVillage: false`: nessuna alternativa viene distribuita prima del confronto con l'autore. Le forme sono proposte artistiche, non identificazioni botaniche.

## Confini dell'intervento

Restano invariati byte per byte: pianta r12, `ScaleStudy.json`, `Dressing.json`, `VillageAssembly.json`, `VillageLife.json`, maschere dei sentieri e dei lavori, sorgenti e palette degli edifici e dettagli precedenti. Non cambiano case, corti, orti, percorsi, barriere, geografia, rete idraulica, asset delle Vene o campagna. Nessuna nuova interazione, ricompensa o missione.

`Landscape.json` conserva gli hash dei cinque input approvati e descrive solo le aggiunte e i nuovi pesi cromatici della sabbia. Generatore: `Tools/Art/prepare-mari-ermi-landscape.py`; controlli geometrici: `Tools/Art/test-mari-ermi-landscape.py`. Generazione nativa dei cespugli: `Tools/Art/create-mari-ermi-shrub-proposals.cjs`.

## Collaudo

Il collaudo usa una copia Unity isolata, fuori dalla cache del browser, con preferenze e identita applicativa separate. Controlli su input immutati, accessi e strade sgombri, ancoraggio al terreno, distanza dei tronchi, collisioni, rendering effettivo delle nuove istanze, foschia attiva e sagoma di Atlantide. Le acquisizioni comprendono 1920, 3440 e 640 pixel di larghezza; i confronti con vegetazione, foschia e citta temporaneamente disattivate verificano i pixel effettivamente renderizzati.

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/mari-ermi-landscape-20261130/evidence/`. I rapporti finali sono `EditMode.xml`, `UnityPlayModeLandscapeFinal.log`, `ShrubPlayModeFinal.log`, `LandscapeGeometry.json` e `IntegrationIntegrity.json`; `Transferred.json` elenca gli asset riportati nel progetto. Il comando con `-territory-landscape-only` ripete il pacchetto nuovo e le viste finali senza ripetere tutte le acquisizioni dei modelli precedenti. I checkpoint di attraversamento, corti e dettagli dei pacchetti r15-r16 risultano superati nel passaggio completo precedente; il suo ultimo controllo sulle bocche di scarico aveva rilevato l'occlusione ambientale mancante, corretta e riverificata nel passaggio mirato. I log dei tentativi precedenti sono conservati per diagnosi e non certificano da soli l'esito finale.

Test Unity Edit Mode: 33/33 superati. Controlli geometrici: 20/20 per il nuovo paesaggio, 33/33 per il montaggio, 55/55 per i dettagli e 15/15 per la pianta. Il materiale di Atlantide mantiene la partecipazione al ciclo luci Forward+ e all'occlusione ambientale URP anche nelle viste ravvicinate, oltre all'attenuazione limitata della foschia.

La sessione visiva conclusiva usa l'audio disabilitato solo nella copia isolata, dopo un arresto nativo FMOD dell'editor; l'impostazione della copia e ripristinata a collaudo terminato. Non e un collaudo audio e non comporta modifiche alle impostazioni audio del progetto principale. Il controllo dei fotogrammi attende la fine del placeholder azzurro di compilazione degli shader prima di verificare che l'immagine non sia vuota.
