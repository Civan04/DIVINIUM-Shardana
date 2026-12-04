# Mari Ermi: tracce di vita passata

30 novembre 2026. Secondo pacchetto della scaletta approvata: cortili,
recinti, orti abbandonati e spazi di lavoro nella stessa scena di studio
`Assets/Scenes/Studies/TerritoryScaleStudy.unity`. Non sono introdotti
servizi attivi, interni, missioni, ricompense o nuovi punti di interesse.

## Disposizione

La pianta r12 e il montaggio r15 sono congelati: nessun edificio spostato,
nessuna modifica a case, mercato, casa comune, deposito o piazza centrale.
Gli otto spazi previsti ospitano ora 56 elementi:

- C1, corte della casa candidata: una botte e due tratti di muretto.
- C2, corte nord-ovest: cassetta, cordame e tre tratti di muretto.
- C3, corte orientale: due oggetti e undici tratti di muretto, con varchi.
- L1, lavoro dei pescatori: due telai con reti strappate, banco consumato,
  cassetta vuota, botte e cordame.
- L2, lavoro agricolo: banco, rastrelliera con zappa e vanga, cassetta e botte.
- O1 e O2, orti: vecchi solchi nel terreno, recinti incompleti e attrezzi.
  Nessuna coltivazione produttiva o pianta raccoglibile.
- R1, recinto dismesso: undici sezioni consumate o spezzate, nessun animale.

Nelle corti piu strette prevalgono le aperture. Quattordici posizioni
candidate sono omesse per rispettare accessi, vie, edifici o dettagli
precedenti: non vengono forzati modelli dentro i passaggi. I confini dei
lotti rimangono quelli della pianta, non nuovi limiti del mondo.

## Kit nativo

Dieci modelli `MariErmiCourtWall`, `CourtWallBroken`, `Fence`, `FenceBroken`,
`NetRack`, `WorkBench`, `FishingCrate`, `ToolRest`, `WeatheredBarrel` e
`RopeCoil` (tutti con prefisso `MariErmi`). Ogni modello ha un sorgente
Blockbench modificabile e un export OBJ/MTL in
`Assets/Art/Environment/Chapter01/MariErmi/`. Il manifest e
`VillageLifeKit.json`; prefab grafici nella sottocartella `MariErmi/Life`.

La palette approvata delle case e riutilizzata senza variazioni, cosi
come il materiale abbandonato gia presente. Nessuna nuova texture di
legno o pietra incoerente. Le reti hanno fili solidi, non piani trasparenti;
le aperture di cassette, recinti e botti sono costruite geometricamente.
Le parti rotte mantengono spessore e facce di chiusura.

Unita reali: reti alte circa 2,1 m, banchi da circa 1 m, recinti da circa
1 m e muretti bassi. Nessuna scala arbitraria delle istanze. I piedi sono
leggermente interrati sul terreno esistente; il cordame a terra usa un
raccordo separato di pochi millimetri per evitare l'effetto sospeso.
Nove mesh di collisione statiche condivise seguono la forma degli oggetti.
Il piccolo cordame a terra resta senza collisione per non intralciare.

## Suolo e dati

`VillageLife.json` conserva hash di pianta, montaggio e kit. Il generatore
esclude edifici, vie, piazza, accessi e oggetti precedenti, verificando
gli ingombri ruotati. Viene nascosto un solo ciuffo d'erba sotto i nuovi
dettagli, senza aumentare o ridisegnare la vegetazione.

`MariErmiUseMask.png`, RGBA lineare 640x544, descrive un rettangolo locale
di 160x136 m a 0,25 m/pixel. R indica terra degli orti, G i solchi
discontinui, B il calpestio di corti e spazi di lavoro. Il materiale salva
esplicitamente maschera e limiti metrici, anche dopo una riapertura della
scena. Nessuna nuova mesh di pavimento, nessuna modifica alle quote.
La maschera precedente dei sentieri rimane invariata e mantiene priorita.

## Verifiche

Evidenze durevoli, fuori dalla cache del browser:
`/home/ivan-pc/.local/share/divinium-verification/mari-ermi-life-20261130/evidence/`.

- `NativeRoundtrip.json`: dieci sorgenti riaperti ed esportati in
  Blockbench 5.2.2 con geometria identica.
- `LifeGeometry.json`: 55/55 controlli su facce chiuse e orientate, UV,
  palette, provenienza, lotti, altezze, varchi e assenza di sovrapposizioni.
- `AssemblyGeometry.json`, `PlanGeometry.json` e `NativeGeometry.json`:
  regressioni 33/33, 15/15 e 43/43 del montaggio e dei modelli precedenti.
- `UnityPlayModeFinal.log` e `LifePlayMode.json`: dieci modelli provati con
  confronto visibile/nascosto a tempo congelato, 339 campioni liberi sugli
  accessi e 246 sui percorsi. Ripetuti camminata principale, seguito di
  Jonah, passaggio nel mercato e quattro angoli della camera.
- Vecchio suolo degli orti verificato oscurando la sola maschera: 86.786
  pixel centrali differenti. Sono conservate le foto di controllo semplici
  senza modello, che possono mostrare soltanto terreno uniforme; le foto
  del mondo mantengono il controllo contro fotogrammi vuoti.
- `EditMode.xml`: 28/28 test Unity, compresi scala e varchi precedenti,
  prefab del nuovo kit, superfici chiuse, collisioni condivise con verso
  positivo, assenza di interazioni e persistenza della maschera del suolo.
- 75 catture in Play Mode, comprese le viste a 1920x1080, 3440x1440 e
  640x360. Nessuna superficie magenta o segnaposto shader persistente.
- `IntegrationIntegrity.json`: confronto con i 9.115 file iniziali,
  corrispondenza dei file trasferiti con la copia verificata e controllo
  dei nuovi GUID. Input geografici, modelli precedenti, palette, quote e
  pianta conservati; nessuna variazione imprevista.

Come nella fase r15, la scena si apre da
`DIVINIUM > Studies > Open 1 to 1 Territory Scale Study`; in Play Mode F3
mostra il villaggio, F2 la riva e F1 la vista regionale.

La copia Unity e isolata da preferenze e salvataggi dell'autore. Rimane
la nota eccezione dell'indice di ricerca dell'Editor all'avvio, distinta
dagli errori di gioco. Nessuna partita integrale della campagna o misura
di prestazioni su hardware differenti e certificata da questo pacchetto.

## Passi successivi

Vegetazione e nuovo cespuglio da concordare, maggiore densita di erbe e
boschi, spiagge, palette e nebbia progressiva restano separati. Seguono
verifiche della regia e integrazione narrativa, compresa la scelta della
casa. Nessuna nuova fontana, statua o cisterna nella piazza; nessun
collegamento pedonale alla riva narrativa. Campagna e Build Settings
non modificati. Nessun commit/push richiesto in questo passaggio.
