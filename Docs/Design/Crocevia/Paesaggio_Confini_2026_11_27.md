# Crocevia - paesaggio e confini

27 novembre 2026. Seguito dello studio percorribile, su richiesta
dell'autore di coprire i vuoti visibili oltre la zona giocabile.
Scena ancora separata dalla campagna, non crocevia definitivo.

## Intervento

- Continuazione del terreno per **720 m di gioco su ogni lato** della
  griglia fisica. L'estensione e visiva, senza collider, nuove uscite,
  luoghi o sblocchi. Resta oltre il far plane da 650 m anche con la
  camera esterna alla posizione del personaggio.
- Costa e stagni derivano dallo stesso GeoJSON e dalla stessa proiezione
  dello studio. Quote ancora autoriali, non rilievo DEM. La geografia
  del settore disponibile non e un rilievo dell'intera Sardegna.
- Bordo interno della continuazione con stessi vertici e normali del
  terreno percorribile; nessun doppio pavimento sopra l'area giocabile.
  La griglia fisica e gli ancoraggi A-F non cambiano.
- Acqua estesa fino a 2.500 m dal centro, suddivisa in celle da 25 m per
  non interpolare onde/foschia su un'unica enorme faccia. Stesso shader
  InteractiveStylizedWater; nessuna modifica all'acqua delle Vene.
- Foschia lineare fra 115 e 205 m per la profondita atmosferica. Non
  sostituisce la geometria esterna e non restringe il far plane.
- Materiale URP locale con pesi continui per sentiero, costa e chiazze
  di vegetazione asciutta. Eliminati gli stacchi a scalini dei tre
  precedenti sottomateriali, ridotta la ripetizione della texture.
  Tracce visive dei due percorsi proseguono oltre la zona fisica senza
  aggiungere collegamenti giocabili.
- 640 ciuffi in 40 mesh aggregate, 47 gruppi radi di alberi/macchia con
  LOD e 85 pietre costiere. Piante dai repository gia scelti; pietre dal
  modello FracturedStone/RubbleRock esistente, senza nuovi duplicati
  di sorgenti 3D. Dettagli esclusi dai sentieri e dagli spazi delle case;
  pietre basse decorative senza nuove interazioni o collisioni.

Non aggiunte montagne, falesie, muri di chiusura, abitanti o cause
narrative dell'abbandono. Numero delle case, modello finale di Atlantide,
regia d'arrivo e integrazione nella campagna restano i passi successivi.
Le licenze e le attribuzioni restano quelle documentate nello studio
precedente e in `Attribuzioni.md`.

## Prove

Il percorso fisico riva-case, ritorni e rami nord/sud e stato ripetuto
con input simulati. Controllo visivo separato in sei posizioni A-F,
quattro orientamenti per posizione e inclinazione massima: fixture di
inquadratura, non trenta nuove traversate o un nuovo playthrough C1.
Ulteriori tre viste a 2560x1080 per riva, crocevia e case.

Nel controllo delle case la posizione e davanti all'edificio, non nel
suo centro: la prima fixture era inadatta a giudicare il paesaggio ed
e stata corretta. Restano distinti verifica tecnica e approvazione
artistica; nessuna certificazione di prestazioni o controller fisico.

Evidenze in
`/home/ivan-pc/.local/share/divinium-verification/crocevia-landscape-20261127/evidence`.

Risultati finali: **470/470 EditMode**, zero skip (`FinalRegression.xml`),
con i 467 precedenti e tre nuovi casi su continuita, copertura oltre il
far plane e pesi/dettagli. Percorso fisico in `PlayMode.log`; viste sulla
geometria esterna finale in `HorizonViews.log`. Le 33 PNG finali sono in
`Images`; `PixelAudit.json` verifica dimensioni, immagini non uniformi e
assenza di pixel magenta da shader mancanti. Ispezionate anche le viste
di insieme, la riva, le case e l'ultrawide.

`CoreGeographyBefore.json` confrontato con la generazione finale:
griglia, quote percorribili, superfici, ancoraggi e percorsi invariati.
`CoreAssetsIntegrity.json`: 55 asset dello studio identici dopo l'ultimo
ampliamento, esclusa la mesh della continuazione. `Integration.json`:
53 file di scene Story, Mapping, Packages e ProjectSettings protetti
invariati; 141 file pertinenti uguali fra checkout e copia verificata,
nessun GUID duplicato rilevato. Materiali Lit ricalcolati dal builder
vengono normalizzati da Unity; confronto finale dopo la prova grafica.

Suite globale storica non rieseguita. Nei log rimangono il noto errore
nativo SearchDatabase, gestito soltanto dal collaudo isolato, e avvisi
JobTempAlloc: nessuna eccezione di gioco ignorata e nessuna certificazione
di memoria/prestazioni. Un primo avvio della regressione e stato
interrotto prima dei risultati; la riesecuzione finale e passata.
Nessun commit/push richiesto o eseguito.
