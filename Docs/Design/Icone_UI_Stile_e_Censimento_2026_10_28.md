# Icone UI: censimento e prima tavola di stile

Data: 28 ottobre 2026. Ambito: famiglie richieste per Mappa, Inventario,
Party e combattimento. Il censimento iniziale sotto conserva la fotografia
precedente alla produzione; lo stato successivo e tracciato nell'ultima
sezione e nel relativo JSON. Nessuna modifica alle regole del combattimento.

## Decisioni e limiti

- I sei elementi restano Fuoco, Acqua, Terra, Aria, Philotes e Neikos.
- Il centro della tavola si chiama **Neutro**, con la precisazione
  **Non elementale**. Corrisponde a `CombatElement.None`, non a un settimo
  elemento nella matrice. Il codice e le etichette esistenti non cambiano qui.
- Non usare "Fisico" come sinonimo di una nuova risonanza: `DamageType.Physical`
  appartiene al vecchio asse dei danni, distinto da quello elementale corrente.
- Esagono e collegamenti sono una disposizione illustrativa, non frecce di
  efficacia o ricette. Metallo, elettricita e combinazioni restano idee per
  eventuali giochi futuri, non contenuti bloccati da sbloccare in questo gioco.
- Philotes indica vita/vitalita; Neikos decadimento/decomposizione naturale.
  Non rappresentano anime, bene/male o luce/oscurita.
- Nature: Umano, Angelico, Demoniaco e i tre ibridi reali Umano-Angelico,
  Umano-Demoniaco, Angelico-Demoniaco. Il costrutto artificiale descrive la
  struttura, non e una quarta natura biologica.
- Il segno **Non verificata** e distinto da Neutro. Le icone future devono
  rispettare gli stessi controlli di analisi/rivelazione delle etichette:
  in particolare nessuna anticipazione della natura di Jonah.

Riferimenti: `Assets/Scripts/Combat/CombatTypes.cs`, `CombatElements.cs`,
`CombatIdentityText.cs`; sezione "Migrazione nature/elementi approvata"
di [Combattimento_Flusso_Diretto_2026_10_25.md](Combattimento_Flusso_Diretto_2026_10_25.md).

## Censimento iniziale

Snapshot strutturato: [Icone_UI_Censimento_2026_10_28.json](Icone_UI_Censimento_2026_10_28.json).
Ripetibile con Python 3 e PyYAML, dalla radice del progetto:

```sh
python3 Tools/Art/census-ui-icons.py
```

Senza `--output` lo strumento stampa soltanto il risultato. Con
`--output percorso.json` scrive esclusivamente il report indicato.

| Famiglia | Riscontro nel checkout | Intervento successivo |
| --- | --- | --- |
| Elementi | Sei valori piu `None`; non trovata una libreria dedicata di sprite | Sei simboli piu Neutro |
| Nature | Identita attualmente testuale; rivelazione gia gestita | Sei simboli piu Non verificata; struttura separata |
| Consumabili | 14 definizioni, tutte nel catalogo, tutte senza icona | 14 miniature |
| Talismani | 17 definizioni, tutte nel catalogo, tutte senza icona | 17 miniature |
| Stati | 30 definizioni di catalogo, tutte con riferimento icona risolto | Conservare e confrontare con lo stile approvato |
| Condizioni UI | Altre 5 PNG: `barrier`, `charging`, `defending`, `dodging`, `modifier` | Conservare; non confonderle con 5 nuovi status di catalogo |
| Input | 127 voci del catalogo, tutte con sprite e GUID risolti | Riusare, non ridisegnare |
| Mappa | 5 asset area; 6 marker serializzati, tutti nel prototipo CheatRoom e senza icona | Simboli semantici condivisi, non un disegno per ogni marker |
| Giocatore sulla mappa | `Assets/Art/UI/Map/PlayerMapMarker.png` gia presente | Verificare coerenza e conservare se adatto |

I quattro asset mappa C1 hanno liste serializzate vuote: questo dato non e
un collaudo dei marker creati dai builder o a runtime. Il censimento non
certifica rendering, visibilita nella nebbia o corretta importazione dei
singoli subasset Sprite. Nessun GUID referenziato dal report risulta irrisolto.

### Consumabili da illustrare

| ID | Nome corrente italiano | Icona assegnata |
| --- | --- | --- |
| `bronze_powder` | Polvere di bronzo | No |
| `clear_infusion` | Infuso Chiaro | No |
| `golden_sip` | Sorso Dorato | No |
| `linen_bandage` | Fascia di lino | No |
| `medicinal_poultice` | Impacco medicinale | No |
| `memory_fragment` | Frammento di Memoria | No |
| `preserved_breath` | Respiro Conservato | No |
| `purified_salt` | Sale Purificato | No |
| `resonant_fragment` | Frammento Risonante | No |
| `still_water` | Acqua ferma | No |
| `taut_cord` | Corda tesa | No |
| `three_villages_preparation` | Preparato dei Tre Villaggi | No |
| `vein_core` | Nucleo delle Vene | No |
| `waking_salts` | Sali del Risveglio | No |

### Talismani da illustrare

| ID | Nome corrente italiano | Icona assegnata |
| --- | --- | --- |
| `abyss_scale` | Scaglia dell'Abisso | No |
| `amber_thread` | Filo d'Ambra | No |
| `amber_vial` | Ampolla d'Ambra | No |
| `bare_stone` | Pietra Nuda | No |
| `broken_mask` | Maschera Infranta | No |
| `broken_seal` | Sigillo Spezzato | No |
| `bulkhead_stone` | Pietra di Paratia | No |
| `common_cup` | Coppa Comune | No |
| `current_ring` | Anello delle Correnti | No |
| `drivers_rope` | Corda del Guidatore | No |
| `open_knot` | Nodo Aperto | No |
| `pit_tooth` | Dente della Fossa | No |
| `resonant_stone` | Pietra Risonante | No |
| `salt_crystal` | Cristallo delle Saline | No |
| `salt_eye` | Occhio di Sale | No |
| `unbroken_thread` | Filo Intatto | No |
| `white_fragment` | Frammento Bianco | No |

### Fuori dal catalogo della borsa

- **Bronzo:** valuta, richiede un simbolo dedicato, non una trentaduesima
  definizione consumabile.
- **Piccolo peso inciso**, `gf01_inscribed_weight`: oggetto narrativo protetto
  trattato da `StoryObjectInspectionInteractable` e dallo stato esplorazione.
  Va censito per il futuro simbolo di obiettivo/ispezione, senza trasferirlo
  nella borsa vendibile o consumabile. Aspetto da concordare prima del disegno.
- Il tipo `KeyItemDefinition` esiste nel codice, ma non risultano definizioni
  di quella categoria tra i 31 oggetti del catalogo corrente. Non generare
  oggetti aggiuntivi soltanto per riempire la categoria.

### Simboli della mappa da preparare

| Simbolo | Forma proposta | Vincolo |
| --- | --- | --- |
| Negozio | Bancarella/tettoia, senza simboli monetari moderni | Non e una destinazione TP |
| Locanda | Letto semplice | Unico tipo di arrivo del futuro viaggio rapido |
| NPC | Busto generico entro un cerchio | Non rivela natura, ruolo segreto o identita ignota |
| Obiettivo di missione | Segno di richiamo semplice, distinguibile dal punto NPC | Solo se conosciuto e pertinente alla missione |
| Uscita/ingresso | Varco e freccia corta | Orientamento locale, non TP automatico |
| Luogo notevole | Piccola stele/landmark | Solo nei limiti di scoperta previsti |
| Citta | Insediamento stilizzato | Per la futura mappa del mondo |

Il campione di bancarella nella tavola e un'illustrazione di stile: il marker
minimappa richiedera una variante semplificata, non la stessa figura ridotta
automaticamente. Stati di selezione, disponibilita e quest possono riusare
cornici o piccoli badge; evitare un'icona diversa per ogni NPC o edificio.

Resta registrata la direzione dell'utente, non implementata da questo passaggio:
minimappa locale durante il gioco, Mappa del diario con scambio **Zona/Mondo**,
viaggio fra localita con arrivo soltanto alle locande. Separare scoperta,
autorizzazione al viaggio e alleanza che abilita le cure gratuite. Nessun TP
negozio-locanda nella stessa citta. Le icone non devono rivelare luoghi o NPC
non ancora conosciuti. Revisione del viaggio rapido e registrazione dinamica
degli NPC sono pacchetti successivi, non effetti della produzione grafica.

## Prima tavola e regole proposte

Tavola: [Icone_UI_Tavola_Stile_01.png](Concepts/Icone_UI_Tavola_Stile_01.png).
Generata con imagegen integrato e una revisione mirata del centro Neutro;
[prompt e revisione](Concepts/Icone_UI_Tavola_Stile_01.prompt.txt) conservati.
**Direzione approvata dall'autore il 28 ottobre 2026.** La tavola non contiene
tutti i simboli finali e non e un atlas da ritagliare e importare automaticamente.

- Due livelli dello stesso linguaggio: pittogrammi essenziali per stati,
  nature, elementi e marker; miniature piu descrittive per gli oggetti.
- Contorno pulito, pixel netti, pochi toni e silhouette riconoscibile senza
  dipendere soltanto dal colore. Nessuna scritta incorporata negli sprite.
- Target da validare: griglia 32x32 per simboli e marker; 64x64 per miniature
  oggetto. Eventuali varianti piccole disegnate e verificate a mano, non
  filtri morbidi o riduzione arbitraria. Canvas e centro ottico uniformi.
- Fondi trasparenti; import Point, compressione disattivata e scala intera
  quando possibile. Impostazioni da verificare nel contesto effettivo del Canvas.
- Base coerente con `DiviniumUiTheme`: avorio `#F3E8CE`, bronzo `#A9783C`,
  sfondi `#11182B`/`#263447`. Accenti diversi per elemento, non una sola tinta.
- Neutro: anello con punto centrale, non una pietra confondibile con Terra.
  Sconosciuto: punto interrogativo, non il simbolo Neutro.
- Philotes: germoglio; Neikos: fungo/micelio, non teschio o malvagita.
  Nature ibride: unione leggibile dei due segni, senza creare un nuovo elemento.
- Struttura artificiale e ruolo Attaccante/Tank/Support/Healer sono informazioni
  distinte. Non riutilizzare l'icona Neutro per entrambe. Le eventuali icone
  di ruolo sono facoltative e non bloccano la prima integrazione.
- Nessuna spirale ornamentale ripetuta su tutti i simboli. Nomi e spiegazioni
  restano testo localizzabile; suggerimento/focus accessibile anche senza mouse.

## Ordine di consegna e verifiche

1. Approvare/correggere questa direzione; scegliere segni leggibili anche in
   piccolo, in particolare Neutro, Terra, Philotes e Neikos.
2. Preparare gli sprite singoli di sei elementi, Neutro, nature, ignoto e primi
   marker C1; conservare gli asset di stato e input gia presenti.
3. Illustrare i 31 oggetti, Bronzo e l'eventuale simbolo narrativo del Peso,
   dopo lettura delle descrizioni normative pertinenti. Riutilizzare i campi
   `ItemDefinition.Icon` e `MapMarkerDefinition.icon` gia esistenti.
4. Integrare con controlli anti-spoiler, fallback distinti e stessa identita
   fra combattimento/Party e fra Inventario/Borsa/negozio/ricompense.
5. Verificare pixel reali a 24/32/64 px, fondi chiari e scuri, scala di grigi,
   testo lungo, piu status, 1v1/4v4, mouse/tastiera/controller, bassa risoluzione
   e ultrawide. Collaudare import e riferimenti in Unity prima di dichiarare
   il pacchetto integrato. Il simbolo neutro non deve alterare la matrice 6x6.

Verifiche del solo censimento iniziale: parsing dei cataloghi, conteggi, GUID,
ripetibilita e tavola. La produzione successiva ha le verifiche distinte sotto.

## Produzione e integrazione

Pacchetto del 28 ottobre 2026, dopo approvazione: **55 PNG singoli**, non
ritagli della tavola generata. Disegni originali su griglia intera, con lo
stesso metodo delle icone status in `CombatStatusIconsBuilder`.

| Famiglia | Quantita | Dimensione | Stato |
| --- | --- | --- | --- |
| Elementi e Neutro | 7 | 32x32 | Catalogo e schede identita |
| Nature pure/ibride, ignoto, struttura artificiale | 8 | 32x32 | Catalogo, Party e ispezione combattimento |
| Negozio, locanda, NPC, missione, uscita, landmark, citta | 7 | 32x32 | Pronte per il successivo pacchetto mappa |
| Consumabili e Talismani | 31 | 64x64 | Referenziate da tutti i 31 oggetti esistenti |
| Bronzo e Peso inciso | 2 | 64x64 | Simboli nel catalogo, non nuovi oggetti vendibili |

- PNG: `Assets/Art/UI/GameIcons/Symbols/` e `Objects/`, nomi e GUID stabili,
  trasparenza binaria, Point, niente mipmap o compressione, FullRect e Clamp.
- Catalogo modificabile in Inspector: `Assets/Resources/UI/GameIconCatalog.asset`.
  `GameIconPixels.cs` conserva i disegni sorgenti, `GameIconsBuilder.Build`
  installa solo i riferimenti mancanti. Non sovrascrive PNG o scelte gia presenti.
  Le prove automatiche generano i fogli temporanei in `Temp/GameIcons`, non
  nella radice del progetto o in Assets.
- I campi `ItemDefinition.Icon` esistenti alimentano Inventario, negozio e
  ricompense; aggiunto lo slot nativo nel template Borsa del combattimento.
  Le altre azioni non conservano icone o rientri della precedente riga oggetto.
- Party e ispezione usano immagini serializzate nel prefab accanto alle
  etichette gia esistenti: stesso testo accessibile/localizzato, font, binding
  e logica di selezione. Nessuna costruzione della UI durante il gioco.
- Nature e icone condividono gli stessi vincoli di conoscenza delle etichette.
  Jonah resta ignoto prima della rivelazione; un vecchio save torna all'icona
  ignota. Il nemico non analizzato non rivela neppure l'elemento. Neutro non e
  il fallback per informazioni assenti.
- Bronzo e rappresentato da piccoli lingotti/frammenti come astrazione del
  valore di scambio, non da monete fisiche lasciate da ogni nemico. Il Peso
  rimane un oggetto narrativo protetto fuori dalla borsa.
- Il confronto nativo ha intercettato l'aggiunta automatica di due campi
  predefiniti nei vecchi Talismani. Il writer conserva il testo originale e
  cambia solo il riferimento `icon`: effetti, prezzi, cap, fonti e ID intatti.
- Nessun marker assegnato in base al vecchio flag TP: avrebbe fatto sembrare
  locande servizi diversi. Registrazione NPC, mappa Zona/Mondo e arrivi alle
  sole locande rimangono al prossimo pacchetto, senza attivazioni implicite.

Anteprime dei PNG reali, con etichette (ingrandimento intero solo per revisione):
[simboli](Concepts/GameIcons_Symbols_Labelled.png) e
[oggetti](Concepts/GameIcons_Objects_Labelled.png).
Snapshot successivo: [Icone_UI_Integrazione_2026_10_28.json](Icone_UI_Integrazione_2026_10_28.json),
31 icone oggetto assegnate e 55 voci di catalogo senza GUID irrisolti.

Verifiche: compilazione Unity, **920/920 EditMode**, installazione idempotente,
55 immagini distinte e trasparenti, anti-spoiler/analisi, Borsa e reset dei
rientri. Play Mode Party con rivelazione/save precedente; combattimento base;
formazioni UI e Arena 3D da 1v1 a 4v4 con Borsa/ispezione e controlli di testo;
render Party/Inventario IT/EN a 640x480, 1920x1080, 2560x1080. PNG ispezionati
in tavola e nelle schermate effettive. Prove nel clone/profilo isolato, non
controller fisico, nuovo bilanciamento, nuova build o intero percorso C1.

Approvare artisticamente i singoli simboli resta distinto dalla direzione
approvata e dai controlli tecnici. Le 35 icone status e i 127 glyph input
precedenti non sono stati sostituiti. Nessun commit o push.
