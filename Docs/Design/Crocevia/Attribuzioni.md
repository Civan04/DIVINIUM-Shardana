# Prima pianta del crocevia e confronto reale

27 novembre 2026. **Proposta 1, non approvata; nessuna scena costruita.**

## Cosa viene confrontato

La tavola mostra due viste dello stesso settore del Sinis, entrambe con
nord in alto e medesima proiezione Mercator. La prima sovrappone gli
inserimenti narrativi, la seconda conserva territorio e strade attuali.
Non si tratta di un'ortofoto, di una fotografia satellitare o di un
rilievo delle quote. Le strade moderne sono riferimenti di confronto,
non nuove strade della campagna.

- `Pianta_01.json`: ancoraggi, collegamenti e descrizioni della proposta.
- `Territorio_Reale_01.geojson`: geometrie reali derivate, pubblicate
  con l'attribuzione e gli obblighi ODbL dei dati OpenStreetMap.
- `Tools/Art/prepare-crossroads-reference.py`: estrazione ripetibile
  dai due documenti OSM, con metadati limitati alle informazioni cartografiche.

## Fonti

Base **OpenStreetMap contributors**, [copyright e licenza ODbL](https://www.openstreetmap.org/copyright).

Estratti API 0.6 consultati il 27 novembre 2026:

- [Settore Mari Ermi e terreno intermedio](https://api.openstreetmap.org/api/0.6/map?bbox=8.39,39.947,8.48,39.985).
- [Settore della riva occidentale di Cabras](https://api.openstreetmap.org/api/0.6/map?bbox=8.48,39.947,8.52,39.985).

Litorale e poligono principale dello stagno di Cabras derivano dal
GeoJSON cartografico locale del 29 ottobre 2026. Il riferimento geografico
globale e le attribuzioni precedenti restano in
`Docs/Design/Cartografia/Attribuzioni.md`.

Per Mari Ermi questa tavola usa il contorno OSM della zona umida,
[way 72445407](https://www.openstreetmap.org/way/72445407), non il piccolo
contorno schematico del precedente artwork. La differenza non modifica
automaticamente l'artwork o i marker della Mappa del mondo.

Riferimento ambientale primario:
[Spiaggia di Mari Ermi, Idese / Ministero della Cultura](https://idese.cultura.gov.it/place/spiaggia-di-mari-ermi/).
La descrizione documenta arenile, cordone dunale, zona umida e sabbia
quarzosa. Fotografie della pagina non scaricate o incorporate come
texture. Nessuna immagine della tavola e generata con AI.

## Scelte proposte, non fatti geografici

- **A:** arrivo sulla riva occidentale dello stagno di Cabras, con tre
  scarichi ravvicinati. E la nuova collocazione proposta, ancora da
  approvare. Non corrisponde a scarichi reali censiti.
- **B:** terreno aperto di raccordo. Nessun dislivello metrico stabilito.
- **C:** crocevia irregolare con collegamenti nord/sud e riva/case.
- **D:** abitazioni presso l'ancoraggio esistente di Sa domu de Mari Ermi,
  tutte abbandonate e con scelta narrativa della casa. Le tre sagome
  ingrandite sono simboliche: numero, forme, dimensioni e casa scelta
  restano da concordare; non sono edifici reali.
- **E/F:** direzioni verso Putzu Idu e Maimoni. Sentieri di progetto,
  non corrispondenze obbligatorie con strade attuali o nuovi sblocchi.
- Atlantide conserva il riferimento esistente **dentro lo stagno di
  Cabras**. Compare solo nella vista del gioco, non in quella reale.
  Il tratto tratteggiato indica la visuale, non un ponte o un percorso.

Tra gli ancoraggi proposti A e D ci sono circa **6,57 km in linea d'aria**
sulla Terra, calcolati con `d3.geoDistance`. Non e una distanza pedonale
misurata. Per includerli nella stessa open zone occorre comprimere le
distanze durante il dimensionamento di gioco: nessun rapporto di scala
o dimensione Unity definitivo viene approvato dalla tavola. La barra
chilometrica e riferita soltanto alla geografia reale.

La fascia verde indica un possibile ambito di attraversamento, non
un perimetro fisico, una delimitazione archeologica o una promessa che
ogni sua parte sia gia percorribile. I tracciati proposti sono stati
campionati contro i poligoni idrici del riferimento: non attraversano
gli specchi d'acqua o le zone umide cartografate. Non e una verifica
topografica delle pendenze, dei diritti di passaggio o della vegetazione
reale alla data della build.

## Verifica della tavola

Geometrie proiettate con `d3-geo`, non ridisegnate a mano. Prova nel
browser a 1000, 736 e 320 px, con selezione degli ambienti e cambio
di vista. Controllare le catture finali dopo ogni revisione.
Evidenze durevoli in
`~/.local/share/divinium-verification/crocevia-plan-20261127/evidence`.

Nessuna modifica a scene Unity, modelli, progressione, salvataggi,
cartografia globale o locazioni dei capitoli successivi.
