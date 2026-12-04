# Revisione 04: croce urbana ed ellissi

28 novembre 2026. Progettazione in pianta, nessuna modifica Unity.

## Decisioni dell'autore

- Larghezza complessiva di Atlantide: 8 km, satelliti inclusi e ponte di accesso escluso.
- Arena D e ponte proveniente da Memoria de Maimoni sullo stesso asse, ai lati opposti del nucleo A-B.
- Magazzino proposto C e celle E sui lati opposti di un secondo asse, perpendicolare al primo.
- A e B concentrici; nessun satellite compenetra il corpo principale.
- Eliminazione del lungo raccordo percorribile dalla riva al crocevia.
- Riva come sequenza narrativa isolata, unica e non piu raggiungibile dopo la sua conclusione.
- Arrivo diretto nel villaggio abbandonato di Mari Ermi confermato dall'autore, non al crocevia.

## Pianta geografica

Il primo asse e ricavato dagli ancoraggi geografici invariati di Maimoni e Atlantide. L'approccio e il ponte sono rettilinei su quell'asse e raggiungono la porta sul perimetro del corpo principale; D si trova dalla parte opposta. Il secondo asse e costruito ortogonale al primo. Un solo ponte esterno verso Maimoni e tre raccordi radiali ai satelliti sostituiscono i quattro ponti esterni della r3: non vengono mantenute diramazioni che confonderebbero la croce richiesta.

La disposizione proposta occupa circa 8,00 x 8,00 km, con nucleo A-B di circa 4,94 km. I distacchi C-A ed E-A sono circa 457 m; quello D-A circa 1,53 km. Sono distanze di allestimento proposte, non ulteriori richieste dell'autore o misure ricavate dall'artwork. Non sono dedotte altezze dei modelli.

Le piattaforme oltre il perimetro reale dello stagno rimangono tratteggiate. Questa revisione non allarga o cancella acque reali: il loro adattamento resta un punto di progettazione da approvare. Gli altri otto tracciati del catalogo e i nove ancoraggi delle localita sono conservati.

## Riva e arrivo

La precedente riva proposta a [8.4790593, 39.9649021] ricadrebbe dentro la citta ampliata. Su richiesta dell'autore R viene posizionato piu in basso, sotto il ponte da Maimoni: [8.4663331, 39.9368378], sulla sponda reale sud-occidentale, esterna alle fondazioni. Questa posizione sostituisce anche la prima proposta r4 [8.4658854, 39.9497451], che era sopra il ponte. Non e uno scarico reale rilevato; l'inquadratura della sequenza resta da definire. I punti precedenti non sono secondi accessi.

Il flusso concordato e: Vene, sequenza unica sulla riva con panorama all'alba, dissolvenza nera ed ellissi narrativa, arrivo nel villaggio abbandonato. Non e un viaggio rapido utilizzabile dal giocatore e non apre una destinazione di teletrasporto. La schermata di caricamento non fa parte della proposta di transizione.

L'arrivo va collocato nello spazio esterno comune del villaggio, non dentro una casa gia scelta. La scelta narrativa dell'abitazione rimane successiva. L'ancoraggio cartografico del villaggio non e uno spawn fisico definitivo.

Il vecchio raccordo di circa 6,6 km e mantenuto soltanto in `retiredAlphaRoute`, per la storia del progetto: non e disegnato, non genera un inviluppo percorribile e non entra nella rete attiva. L'inviluppo dell'alfa comprende ora il villaggio, il breve collegamento locale e gli accessi chiusi ai percorsi futuri; non comprende R. Il modello di studio Unity precedente non viene cancellato o aggiornato da questo passaggio.

## Evidenze

I risultati correnti si trovano fuori dalla cache del browser: `/home/ivan-pc/.local/share/divinium-verification/territorio-8km-croce-20261128/evidence/`.

`GeometryChecks.json` controlla larghezza di 8 km, concentricita, satelliti separati, collinearita Maimoni-ponte-centro-D, collinearita C-centro-E, ortogonalita, singola apertura sul tetto D, punto R esterno alla citta e all'inviluppo percorribile, tracciato locale e assenza del vecchio raccordo nella rete attiva. Il controllo dei campioni cartografici non sostituisce terreno, quote o collisioni 3D.

`BrowserChecks.json` e le immagini registrano la verifica delle viste e delle interazioni. Le evidenze delle versioni r2/r3 non certificano questa revisione. `Atlantide_8km_Croce.geojson` e l'esportazione corrente; `Atlantide_6km.geojson` resta storico e non va usato come pianta attiva.

Verifica corrente: 60 casi browser superati, su cinque viste, due livelli, due temi e larghezze 320/736/1024 px; controllo di testo fuori area, sovrapposizioni, selezione, tastiera e ripristino dello stato. Ispezionate le immagini della croce, della vista generale e dell'ellissi; nessun errore JavaScript nei casi completati. I 56 file protetti di scene, mapping e impostazioni Unity sono invariati; `git diff --check` superato.

Rifinitura successiva di R sotto il ponte: `RivaSouthChecks.json`, 18 casi superati su tre viste, due temi e tre larghezze. Verificati il punto sul lato sud del ponte, la posizione del richiamo grafico, l'assenza di testo fuori area e l'invarianza della croce e del flusso narrativo. Ispezionata anche la nuova vista di dettaglio.
