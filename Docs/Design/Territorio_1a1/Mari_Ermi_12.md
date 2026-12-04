# Mari Ermi: villaggio e casa madre

Aggiornamento successivo: disposizione e casa approvate dall'autore.
Per i nuovi prototipi di mercato, casa comune e deposito vedere
`Mari_Ermi_13_Edifici.md`. Il testo sotto conserva lo stato della fase r12.

30 novembre 2026. Proposta da valutare con l'autore, non nuova disposizione
gia applicata al territorio Unity. La scena esterna r11 e la campagna
rimangono inalterate. La casa integra e mostrata in una prova separata.

## Decisioni recepite

- Villaggio principalmente di pescatori, con attivita agricole secondarie,
  legato alla storia di Mal di Ventre e abbandonato da molti anni.
- Piazza centrale circolare e vie a raggiera, con sviluppi irregolari,
  slarghi, vicoli, corti e tracce delle attivita precedenti.
- Un solo modello madre integro per le abitazioni; successivamente varianti
  di degrado e crollo con macerie coerenti. Nessuna casa nuova e occupata.
- Forma della casa precedente, intonaco chiaro senza blocchi in rilievo
  sulla parte alta della facciata, zoccolo grigio suddiviso in blocchi.
- Finestre opache con imposte, ferramenta della porta e timpani intonacati.
- Fontane, cisterne, monumenti e altre decorazioni comuni da discutere:
  il centro della piazza resta libero.

## Proposta spaziale

Il file `Mari_Ermi_12.json` usa lo stesso riferimento metrico UTM 32N dello
studio r10. Non modifica il punto di catalogo di Sa domu, la rete r8, la
citta o le bocche sull'anello A. E una composizione di finzione presso
l'ancoraggio esistente, non il rilievo di un villaggio storico reale.

Dodici abitazioni H1-H12; una casa comune CC, un piccolo mercato ME a
tettoia e un deposito della pesca DP. Piazza P di diametro proposto 22 m.
Il nucleo edificato occupa circa 110 x 90 m, senza dilatare artificialmente
le case; il riquadro della pianta e 152 x 130 m, con i margini vegetali.
Quantita e posizioni restano da approvare, non nuovi servizi funzionanti.

H1 e una candidata riparabile per la futura scelta narrativa, non una casa
gia assegnata automaticamente al gruppo. Le condizioni delle altre case
sono indicazioni per le varianti, non modelli di crollo gia realizzati.

C1-C3 sono cortili; L1 e lo spazio di lavoro dei pescatori, L2 quello
agricolo; O1-O2 sono orti abbandonati e R1 un recinto dismesso. Questi
poligoni indicano un uso del suolo, non muri chiusi o collider pieni:
eventuali recinzioni devono lasciare varchi sulle vie e sugli accessi.
Reti, attrezzi e tettoie sono proposte di allestimento, ancora da modellare
e valutare. Nessuna nuova interazione, missione, premio o sorgente audio.

VN/VS/VE mostrano margini boschivi piu fitti; macchia ed erba spontanea
occupano gli spazi non calpestati e i bordi dei lotti. Sono aree di progetto,
non nuove istanze nella scena. Il cespuglio `CoastalScrub` scartato non e
considerato approvato o riutilizzato nel nuovo prototipo.

## Sentieri consumati

Tracciati addolciti e larghezza variabile, terra battuta al centro, margini
interrotti da vegetazione e chiazze di terreno. Le tracce secondarie e gli
accessi alle porte sono piu deboli delle vie principali. Nessun cordolo
continuo e nessuna nuova mesh sovrapposta al terreno. Il materiale 3D del
territorio sara aggiornato insieme all'assemblaggio dopo la revisione
della pianta: non e cambiato in questa fase.

La via V1 raccorda l'arrivo esistente presso il villaggio e quindi il bivio;
gli altri rami sono interni al nucleo. Non viene aggiunto un percorso verso
la riva R della sequenza narrativa, che resta separata e non rigiocabile.

## Casa madre integra

Nuovo sorgente canonico `Assets/Art/Environment/Chapter01/MariErmi/Sources/MariErmiHouse.bbmodel`.
Derivato nelle forme dal precedente `CoastalHouse`, lasciato intatto per
non modificare le vecchie scene prima dell'approvazione. Un solo sorgente
per il nuovo kit, export OBJ/MTL e palette incorporata e separata.

Corpo 6 x 7 m, fondazione 6,1 x 7,1 m, copertura 6,8 x 7,8 m, altezza
massima 4,65 m. Tetto in paglia completo, cinque aperture con fondo opaco,
imposte di legno, davanzali e imbotti. Porta a tavole, cardini, piastra e
anello in ferro. Stessa tinta di intonaco su pareti e timpani; zoccolo a
blocchi grigi con allineamento dei corsi. Nessun arredo interno o vetro
trasparente che mostri il vuoto.

Prova apribile da `DIVINIUM > Studies > Open Mari Ermi Intact House`, scena
`Assets/Scenes/Studies/MariErmiHouseStudy.unity`, non nei Build Settings.
La luce neutra e il suolo della prova servono a leggere il modello: non
sostituiscono l'alba e il materiale del villaggio. Municipio, mercato,
deposito e varianti crollate non sono ancora stati modellati.

## Verifiche

Evidenze durevoli:
`/home/ivan-pc/.local/share/divinium-verification/mari-ermi-plan-20261130/evidence/`.

- `PlanGeometry.json`: 15/15 controlli, edifici e lotti separati, viabilita
  libera, accessi alle porte connessi, terra asciutta e origine invariata.
- `HouseNative.json`: round-trip in Blockbench 5.2.2 superato, 174 elementi;
  raccordo intonacato chiuso fino alla superficie inferiore del tetto.
- `HouseNativeAudit.json`: 8/8 controlli; facce native chiuse e orientate,
  UV assegnate e nei limiti, palette opaca, aperture e ferramenta presenti.
- `HouseSurfaces.json` e `HouseReviewFinal.log`: importazione Unity, 2.080
  triangoli chiusi e texturizzati, cinque catture a varie inquadrature e
  due rapporti di schermo, nessun materiale magenta.
- `PlanBrowser.json`: verifica del disegno e della selezione in sei casi,
  temi chiaro/scuro a 320, 736 e 1024 px, senza sovrapposizioni dei testi.

Rimane l'eccezione nota dell'indice Editor `UnityEditor.Search.SearchDatabase`
all'avvio della copia isolata, non del gameplay. Non rieseguita la suite
completa della campagna; nessun salvataggio, commit o push effettuato.

`IntegrationIntegrity.json` confronta i file preesistenti con l'istantanea
prima del lavoro: 8.904 invariati su 8.905, unico aggiornamento previsto
nell'indice README. Territorio, vecchia casa, altre scene e impostazioni
immutati; 22 file del prototipo confrontati con la copia Unity collaudata,
nessun GUID duplicato nuovo.
