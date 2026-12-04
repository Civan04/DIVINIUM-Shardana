# Crocevia, riva e abitazioni - prima impostazione

Data: 27 novembre 2026.

Documento di progettazione, non pianta dimensionata o scena Unity approvata.
Le indicazioni seguenti distinguono le decisioni dell'autore dalla proposta
di disposizione da discutere prima dei modelli.

Seguito della prima impostazione: creato uno **studio Unity percorribile
separato dalla campagna**, descritto in
`Crocevia/Primo_Assetto_3D_2026_11_27.md`. Prova compressione 1:40,
camera semi-libera e sagome delle case; non ratifica dimensioni, numero
delle case o arte definitiva. Le indicazioni "nessuna costruzione" sotto
descrivono la fase iniziale precedente allo studio.

## Prima tavola di insieme

Disponibile il confronto in `Crocevia/Confronto_01.png`, con due viste
della stessa geografia. La proposta e in `Crocevia/Pianta_01.json` e
`Crocevia/Pianta_01.png`; il riferimento reale e in
`Crocevia/Territorio_Reale_01.geojson` e `Crocevia/Territorio_Reale_01.png`.
Fonti e limiti in `Crocevia/Attribuzioni.md`.

La nuova proposta A colloca l'arrivo sulla riva occidentale dello stagno
di Cabras. B e terreno aperto, C il crocevia irregolare, D le abitazioni
presso l'ancoraggio di Sa domu, E/F le direzioni verso Putzu Idu e Maimoni.
Tutti questi dettagli di disposizione restano **da approvare**.

Il confronto reale evidenzia circa 6,57 km in linea d'aria fra A e D.
La tavola non li spaccia per una piccola distanza reale: l'inclusione
nella stessa open zone richiede una compressione da dimensionare insieme.
Nessuna scala Unity o quota definita; sagome delle case e bocche ingrandite
per leggibilita. Numero delle case ancora non stabilito. Nessuna modifica
alla Mappa del mondo o a scene, modelli e progressione.

## Punto di partenza

Si prosegue con l'esterno. Lo scarico G delle Vene resta nella versione
attuale: funzionamento verificato, resa visiva non dichiarata definitiva.
Non sono previsti ulteriori ritocchi a G in questo passaggio.

## Vincoli confermati dall'autore

- Una zona esterna ampia e percorribile, ispirata alla geografia reale,
  non un semplice incrocio di corridoi.
- La zona comprende riva, vista di Atlantide, accessi ai percorsi verso
  Maimoni e Putzu Idu e gli esterni delle abitazioni di Sa domu.
- Le tre bocche R delle Vene conducono alla stessa riva.
- La riva e gia il punto panoramico: nessun ulteriore ramo dedicato al
  belvedere. La vista di Atlantide rimane raggiungibile in seguito.
- Arrivo all'alba con Kaelo e Jonah in acqua bassa; momento narrativo
  con Atlantide e comparsa del logo. Nessun nuovo nuoto giocabile.
- Atlantide deve essere un modello 3D riutilizzabile, non un fondale piatto.
- Atlantide sorge dentro lo stagno di Cabras, come confermato dall'autore;
  non sulla terraferma circostante o nel mare aperto.
- Piu abitazioni, tutte abbandonate. Numero e disposizione non ancora
  concordati. La casa viene scelta durante una scena narrativa,
  non attraverso una selezione del giocatore.
- L'interno di Sa domu rimane in una scena separata.
- La grafia geografica e **Mal di Ventre**, con parole separate.
  Non cambia il nome narrativo S'Abissu de Malu Entu.

La precedente descrizione di quattro bracci non impone una croce latina
rigida: la decisione successiva dell'autore richiede una open zone.

## Riferimento geografico obbligatorio

L'autore conferma che la pianta va costruita prendendo come riferimento
il territorio reale dove si collocano gli ambienti, non applicando soltanto
una veste sarda a una disposizione generica.

L'ancoraggio gia presente in `Cartografia/Sinis_Localita_Percorsi.json`
per Sa domu de Mari Ermi e longitudine 8.4023, latitudine 39.9678.
E un riferimento della cartografia di gioco, non l'identificazione di
una casa reale. La scelta di dettaglio dell'area giocabile resta aperta.

- Base disponibile: `Cartografia/Sinis_Base_Geografica.geojson`, con
  costa e zone umide. Il contorno dello stagno di Mari Ermi e esplicitamente
  schematico: non usarlo come rilievo preciso o fonte altimetrica.
- Riferimento regionale consultato il 27 novembre 2026:
  [Mari Ermi, SardegnaTurismo](https://www.sardegnaturismo.it/it/esplora/mari-ermi).
  Spiaggia quarzosa, dune, vegetazione costiera e stagno retrostante sono
  elementi reali da usare per la sagoma e il carattere dell'ambiente.
- Per la verifica visiva di costa, rilievi e margini dello stagno usare
  fotografie e ortofoto consultabili nel
  [navigatore regionale SardegnaSIT FotoAeree](https://sitr2.geonue.com/navigatori/sardegnasitfotoaeree/).
  Il navigatore e stato individuato, ma non e ancora stato eseguito un
  rilievo locale delle quote. La sola consultazione non autorizza a
  incorporare le fotografie come texture del gioco.
- Conservare orientamento e rapporti geografici: mare a ovest,
  collegamento verso Putzu Idu a nord, verso Maimoni a sud. Costa e
  zona umida guidano il percorso; non spostarle per ottenere una croce.
- Distanze e dettaglio possono essere compressi per il gioco, dichiarando
  la scala illustrativa. Non inventare alte falesie, dislivelli o torrenti
  senza un riferimento locale. Scogliere di altri settori del Sinis non
  diventano automaticamente il modello di Mari Ermi.
- Case abbandonate, scarichi delle Vene e Atlantide sono inserimenti
  narrativi: non affermare che corrispondano a edifici o condotti reali.

### Vincolo del panorama

L'autore conferma che Atlantide sorge **dentro lo stagno di Cabras**.
Nel JSON cartografico il suo ancoraggio illustrativo e longitudine 8.501,
latitudine 39.967, approssimativamente a est di Sa domu. L'indicazione
precedente "verso l'entroterra" descriveva soltanto la direzione rispetto
alla costa: non colloca la citta sulla terraferma. E un inserimento
fittizio nello stagno reale, non un'affermazione archeologica.
La regia dell'alba deve rispettare questa relazione: distinguere lo
stagno di Cabras dal piccolo stagno di Mari Ermi e dal mare occidentale,
senza spostare la citta o ruotare la geografia per il logo.
Prima della pianta dimensionata verificare quale riva ospita l'arrivo,
le visuali disponibili verso la citta e le eventuali compressioni della
scena. Nessuna nuova scelta di riva o spostamento di Atlantide approvati
in questo documento.

## Proposta di disposizione da discutere

| Spazio | Collegamenti e funzione |
| --- | --- |
| Riva panoramica | Convergenza dei tre scarichi, arrivo narrativo e successivo ritorno libero al panorama. |
| Raccordo dalla riva | Un accesso breve e leggibile al terreno aperto, senza un quinto ramo panoramico. |
| Spazio aperto centrale | Collega riva, abitazioni e due percorsi, con terreno irregolare e sentieri riconoscibili, non corridoi murati. |
| Accesso settentrionale | Percorso verso Salinas de Putzu Idu, coerente con la cartografia approvata. |
| Accesso meridionale | Percorso verso Memòria de Maimoni, coerente con la cartografia approvata. |
| Nucleo di abitazioni | Piccolo gruppo arretrato rispetto al passaggio principale, collegato allo spazio centrale; accesso narrativo alla casa scelta. |

Per il nucleo propongo una disposizione irregolare intorno a uno spazio
comune, senza fissare ancora il numero di case o introdurre negozi,
abitanti, missioni o cause dell'abbandono non concordate. La leggibilita
dei collegamenti deve venire dal terreno e dai sentieri, non da nuove
barriere artificiali o cartelli di tutorial.

Questi sono rapporti funzionali, non coordinate: la posizione reciproca
di mare, scarichi, abitazioni e vista della citta richiede la prossima
pianta. Non dedurre l'orientamento del panorama dal solo elenco.

## Ordine del lavoro

1. Studiare il settore reale di Mari Ermi e concordare sagoma della zona,
   costa, stagno, dislivelli e posizione dei tre scarichi, dei sentieri e
   delle abitazioni su un'unica pianta con nord riconoscibile.
2. Concordare arrivo, scelta della casa e punti di vista, senza anticipare
   dialoghi definitivi o inventare le ragioni dell'abbandono.
3. Costruire e verificare gli ambienti 3D e il modello riutilizzabile di
   Atlantide, poi integrare narrazione e collegamenti alle scene.
4. Rifinire musica, effetti e interfaccia dove necessario. Sprite e busti
   mancanti restano un'integrazione successiva dell'autore.

Nessuna modifica a scene Unity, modelli, progressione o salvataggi in
questa prima impostazione.
