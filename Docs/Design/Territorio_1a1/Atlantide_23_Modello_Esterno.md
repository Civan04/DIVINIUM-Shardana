# Atlantide r23 - modello esterno nativo

2 dicembre 2026. Dopo l'approvazione dello [storyboard e copione r22](Riva_SaDomu_22_Storyboard_Dialoghi.md), realizzata una nuova versione del modello esterno di Atlantide per la valutazione visiva dell'autore. **Il modello è verificato tecnicamente, non ancora approvato artisticamente o inserito nella campagna.** Non è la città futura già percorribile né un kit di interni completato.

## Riferimenti e struttura

Consultati gli artwork originali `Divinium Shardana Map.png` e `Divinium Shardana Main Menu Background.jpg` nella cartella autoriale del disco esterno. Le immagini non sono state modificate, ricalcate come piano in scena o sostituite. Sono ripresi pietra chiara, accenti bronzo contenuti, guglie sfaccettate verde-acqua, anelli concentrici, ponti su arcate e satelliti distinti.

La geometria geografica proviene dal `ScaleStudy.json` esistente: stessa origine, un metro per unità, stessi quattro plinti, anelli, assi e collegamenti. L'ingombro approvato resta circa 8 km fra i corpi della città, escluso il ponte di accesso; non viene riscalato per entrare nella preview. L'altezza dominante di 2.400 m conserva il riferimento volumetrico corrente, senza trasformarla in una nuova misura dedotta dall'artwork.

- Due recinti concentrici con cornici e arcate, più terrazze urbane con 180 corpi edilizi. Non è un'assegnazione definitiva degli interni o dei quartieri futuri.
- Nove guglie principali con sagoma esagonale irregolare e facce colorate, basamenti e lame secondarie ancorate; trenta cristalli periferici. Non sono i vecchi coni con un materiale diverso.
- C e E con coperture chiuse; D con un solo oculo sul tetto, bordo, nervature e conca interna a gradinate. Il pavimento dell'Arena resta pieno, non una vasca o un foro nell'acqua.
- Tre satelliti esterni al nucleo, senza compenetrazione con il corpo principale. I raccordi mantengono i tracciati della pianta.
- Ponti con pile, arcate e parapetti. Il piano ha un distacco verticale di 4 cm dalla quota del plinto, per evitare superfici esattamente coplanari nei punti di sovrapposizione delle impronte cartografiche.
- Plinto principale conservato nei tre livelli che lasciano le cavità delle bocche delle Vene. Nessuno scarico viene spostato sulla riva.

Le arcate scure delle facciate sono rientranze decorative opache, non facce senza texture o nuovi accessi giocabili. La palette è interamente opaca: l'aspetto dei cristalli viene dalle facce e dai colori, non da trasparenze che nascondono superfici mancanti.

## File riutilizzabili

- Sorgente nativa: `Assets/Art/Environment/Atlantis/City/Sources/AtlantisCity.bbmodel`.
- Export: `Assets/Art/Environment/Atlantis/City/Exports/AtlantisCity.obj` e relativo MTL.
- Palette: `Assets/Art/Environment/Atlantis/City/Textures/AtlantisCityPalette.png`.
- Prefab: `Assets/Prefabs/Environment/Atlantis/AtlantisCity.prefab`.
- Scena di valutazione: `Assets/Scenes/Studies/AtlantisCityReview.unity`.
- Apertura in Editor: **DIVINIUM > Studies > Open Atlantis City Review**.

Il prefab usa una mesh aggregata da circa 120.000 triangoli, con UV e normali provenienti dall'export nativo. La sorgente mantiene gruppi ed elementi modificabili in Blockbench. Il materiale locale usa la palette assegnata e una foschia distante controllata, senza cambiare shader, qualità o illuminazione globale delle scene di campagna. Le mipmap dell'atlante a campioni sono disabilitate per non mescolare tutti i colori in un'unica media grigia a distanza.

La scena di valutazione contiene acqua e luce di prova, con inquadrature di scala dalla posizione della riva: **non è la regia finale della riva**, non include il nuovo titolo e non sostituisce il paesaggio. Non contiene servizi di salvataggio, incontri o nuovi accessi, e non è inserita nei Build Settings.

I vecchi modelli rimangono dove sono ancora referenziati. Non viene sovrapposta una seconda Atlantide nella campagna; la sostituzione del vecchio gruppo avverrà nel pacchetto di integrazione dopo la verifica visiva dell'autore.

## Verifiche e limiti

Evidenze durevoli fuori dalla cache del browser:

`/home/ivan-pc/.local/share/divinium-verification/atlantis-definitive-20261202/evidence/`

- `NativeModel.json`: sorgente creata, esportata e riaperta con Blockbench 5.2.4. Scostamento massimo dell'export dopo riapertura circa un micrometro; topologia invariata.
- `Topology.json`: 6.438 componenti chiuse e orientate, 120.010 triangoli, nessuna UV fuori atlante o faccia senza texture, palette opaca, satelliti separati e fonte geografica invariata.
- `EditMode.xml`: 26 test mirati superati, inclusi i controlli del raccordo r21. Query geometriche distinte colpiscono il pavimento attraverso l'oculo di D, la copertura fra le nervature, le nervature stesse e le coperture chiuse di C/E. Il collider usato dalla prova viene eliminato e non viene aggiunto al prefab di fondale.
- `Visual.log` e `Images/`: nove viste renderizzate, riva a 640x360, 1920x1080 e 3440x1440, vista generale, dettaglio delle guglie, tre satelliti e lato opposto con luce diversa. Verifiche dei pixel per frame non vuoti e shader mancanti, più ispezione visiva.
- `Integration.json`: confronto con i 9.310 file della baseline. Scene e dialoghi di campagna, dati cartografici, vegetazione, vecchi modelli, impostazioni e pacchetti conservati; file nuovi confrontati con quelli collaudati e nessun nuovo GUID duplicato.

Il primo audit nativo ha rilevato un profilo non convesso nelle arcate del magazzino: corretto prima del risultato finale, con un controllo preventivo nel generatore. Dalle immagini il fondo dell'oculo risultava troppo simile al tetto: aggiunte profondità delle gradinate e una tonalità più scura del fondo. La prova della copertura distingue ora il tetto da una nervatura invece di confondere le loro quote.

Audio disabilitato solo nel progetto isolato per il problema nativo FMOD del collaudo grafico, poi ripristinato. Nessun ascolto audio, prova hardware, benchmark, approvazione artistica o percorso completo del capitolo dichiarati. Gli sprite presenti nella scena di valutazione sono riferimenti di scala esistenti, non nuovi asset prodotti in questo pacchetto.

## Seguito

Valutazione del modello esterno con l'autore; eventuali correzioni della forma; sostituzione dei volumi nella campagna senza doppioni; regia r22 della riva e del titolo grande; integrazione del copione approvato e raccordo di Sa domu. Il presente pacchetto non applica ancora le 51 battute r22 agli asset di dialogo runtime e non dichiara completato tutto il capitolo 1.
