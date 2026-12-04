# Revisione 05: laguna adattata ad Atlantide

28 novembre 2026. PROPOSTA RIFIUTATA DALL'AUTORE, NON CORRENTE. Nessuna modifica Unity.

L'autore non approva la forma del bacino e richiede di ripartire dal contorno precedente dello stagno, concordando ogni modifica passo per passo. Nella r6 e quindi ripristinata la geografia originale: non vengono mantenuti l'allargamento automatico, il raccordo delle pozze o le sponde modellate intorno alle piattaforme. R e la citta da 8 km restano invariati. Il testo e le geometrie r5 sotto sono soltanto storico, non indicazioni esecutive.

## Vincoli conservati

La posizione R sotto il ponte da Maimoni e approvata dall'autore e rimane [8.4663331, 39.9368378]. Non cambiano i nove ancoraggi del catalogo, la larghezza urbana di 8 km, gli anelli A-B, i tre satelliti, i due assi perpendicolari e i quattro raccordi architettonici complessivi. Rimangono invariati anche i nove collegamenti della r4 e l'ellissi dalla riva al villaggio di Mari Ermi.

## Proposta per l'acqua

La forma pubblicata dello stagno di Cabras e conservata come riferimento, non sovrascritta. Nella proposta il bacino si amplia soprattutto intorno alle piattaforme settentrionali e orientali, raccordando le acque vicine effettivamente sovrapposte all'espansione. La sponda sud-occidentale presso R e l'approdo terrestre del ponte rimangono asciutti.

I parametri di studio in `Pianta_01.json` riservano almeno circa 450 m intorno alle piattaforme e una fascia d'acqua di circa 600 m lungo i tre raccordi interni; la chiusura morfologica di 650 m raccorda le insenature senza riscrivere il contorno originale dell'intero stagno. Sono valori di progettazione modificabili, non misure reali o profondita idrauliche.

Le quattro piattaforme piene sono sottratte dall'acqua superficiale. I ponti non vengono sottratti: l'acqua rimane connessa sotto gli impalcati. Il foro di D resta esclusivamente un'apertura del tetto e non diventa una quinta vasca. I piccoli stagni regionali non coinvolti, fra cui Sale 'e Porcus, Mistras e Is Benas, rimangono distinti: non si unificano tutte le zone umide del Sinis.

L'ingombro scelto richiede un adattamento importante, non un piccolo ritocco catastale: il bacino proposto, piattaforme comprese, occupa circa 54,23 km quadrati, contro i 20,12 del poligono originale di Cabras. L'acqua visibile attorno alle piattaforme e circa 27,40 km quadrati; l'espansione rispetto a Cabras e alle acque vicine assorbite e circa 31,32 km quadrati. Queste aree derivano dalla geometria semplificata di progetto e non costituiscono un modello ambientale o idraulico.

## Confronto visivo

- `Laguna adattata (proposta)`: citta invariata sul nuovo bacino continuo.
- `Citta e costa reale`: stessa citta sullo stagno pubblicato, con tratteggio delle porzioni urbane esterne all'acqua originale.
- `Solo geografia reale`: soltanto la base geografica, senza elementi di progetto.

Il confronto non sposta R, non crea un percorso riva-villaggio e non aggiunge nuove destinazioni.

## File e verifica

- `Laguna_Atlantide_Proposta.geojson`: estensione del bacino, acqua visibile e area di espansione; tutti i livelli sono esplicitamente fittizi.
- `Geografia_01.geojson`: base pubblicata selezionata, invariata rispetto alla r4.
- `Atlantide_8km_Croce.geojson`: struttura urbana invariata; il tratteggio resta disponibile come confronto con la costa originale.
- `Misure_01.json`: misure urbane conservate e nuove aree del bacino.

Evidenze durevoli: `/home/ivan-pc/.local/share/divinium-verification/territorio-laguna-20261128/evidence/`.

`GeometryChecks.json` verifica un unico corpo d'acqua connesso, nessuna sovrapposizione acqua-piattaforme, nove campioni bagnati sotto ciascun ponte interno, R non allagata, villaggio e altri ancoraggi terrestri asciutti, approccio di Maimoni asciutto e stagni regionali separati. I controlli planimetrici non sostituiscono futuri rilievi altimetrici o prove in Unity.

`BrowserChecks.json`: 90 casi superati su cinque viste, tre livelli, due temi e larghezze 320/736/1024 px; nessun testo fuori area o sovrapposto, nessun errore JavaScript. Verificate selezione, tastiera e ripristino dello stato; ispezionate le immagini della laguna nei due temi e del territorio completo. Hash delle tre fonti originali, misure urbane e tracciati invariati rispetto alla r4; 56 file Unity protetti invariati. `git diff --check` superato.
