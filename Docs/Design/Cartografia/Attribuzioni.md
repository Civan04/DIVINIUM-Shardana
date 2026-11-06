# Cartina del Sinis: fonti e modificabilita

Bozza del 29 ottobre 2026, aggiornata con maggiore varieta cromatica di mare, coste, pianure e rilievi, boschetti, rocce e canneti. Emblemi e nome approvato Sa domu de Milis conservati. Geografia e nove collegamenti invariati; non illustrazione definitiva.

## File

- `Sinis_Mappa.kra`: documento nativo Krita, 3200x1800, livelli separati.
- `Sinis_Mappa.png`: tavola completa per la revisione.
- `Sinis_Mappa_Anteprima.png`: stessa tavola a 1920x1080.
- `Sinis_Mappa_Territorio.png`: solo territorio, senza architettura grande di Atlantide, nomi, icone, percorsi, titolo o legenda.
- `Sinis_Mappa_Unity.png`: territorio con percorsi continui, senza nomi, marker, titolo, legenda o attribuzione impressa. Sorgente dell'artwork Unity `Assets/Art/UI/WorldMap/DiviniumShardanaWorld.png`; l'attribuzione geografica e nella pagina Crediti gia esistente.
- `Sinis_Atlantide_Marker.png`: marker circolare trasparente 128x128, con ali e aureola stilizzate del logo DIVINIUM; nessuna miniatura della citta.
- `Sinis_Demoniaco_Marker.png`: marker circolare trasparente 128x128 condiviso da Agartha e Malu Entu, con ali membranose e corna, nella stessa famiglia visiva di Atlantide.
- `Sinis_Emblema_Atlantide.png` e `Sinis_Emblema_Demoniaco.png`: soli emblemi, trasparenti 256x256, senza medaglione.
- `Sinis_Emblemi_Anteprima.png`: confronto degli emblemi e delle loro riduzioni a 32, 48 e 64 px.
- `Sinis_Casa_Marker.png` e `Sinis_Locanda_Marker.png`: medaglioni trasparenti 128x128 per i simboli delle case e delle locande, separati dalla cartina.
- `Sinis_Localita_Percorsi.json`: sorgente cartografica della migrazione Unity, con ancoraggi geografici, posizioni delle etichette e collegamenti approvati. Non certifica l'implementazione dei contenuti dei capitoli o la presenza di scene di arrivo.
- `Sinis_Base_Geografica.geojson`: geometrie geografiche derivate utilizzate nella bozza.
- `Verifica_Krita.json`: esito del salvataggio e della riapertura nativi, confronto della proiezione e conservazione dei livelli.
- `Sinis_Unity_Anteprima.png`, `Sinis_Unity_BassaRisoluzione.png`, `Sinis_Unity_Ultrawide.png`: catture Play Mode a 1920x1080, 640x480 e 2560x1080; localita abilitate da fixture per il confronto grafico, non scoperte naturalmente nella storia.
- `Sinis_Unity_SaDomu.png`: cattura nella vera scena Sa domu dopo viaggio e caricamento da disco; il salvataggio C1 di verifica riceve soltanto nella fixture lo sblocco C3 necessario a provare il viaggio.
- `Sinis_Unity_Destinazioni.png`: elenco fisso in basso a destra, largo quanto il controllo zoom in alto; nessuna icona o scorciatoia F. Localita mostrate tramite fixture di revisione.
- `Sinis_Unity_NuoveLocalita.png`: elenco scorso sulle localita nuove abilitate solo nella fixture; i loro nomi e simboli non compaiono prima della scoperta/rivelazione nella partita reale.

Ogni localita ha un livello indipendente comprendente simbolo, richiamo e nome. Atlantide, Agartha e Malu Entu usano medaglioni dello stesso diametro 108; gli altri luoghi hanno diametro 60. Tutte le icone usano oro/bronzo, senza distinguere le localita nuove con simboli bianchi. Sa domu e il campo di Milis condividono l'icona della casa; questa scelta non assegna automaticamente gli stessi servizi o viaggi rapidi. La vecchia illustrazione grande di Atlantide e conservata soltanto su un livello nascosto. Titolo, legenda e attribuzione sono su un livello di revisione separato. Le frecce di direzione sono predisposte ma nascoste: non indicano strade a senso unico.

Il master corrente contiene 27 livelli: i 23 originali sono conservati, con rilievi e vegetazione uniformi nascosti, e quattro livelli nuovi per fondali marini illustrativi, cromie terrestri, gruppi vegetali/rocce e lagune/canneti. Le fasce marine, le vegetazioni e i rilievi sono decorazioni cartografiche, non batimetria o censimenti reali, nuovi POI, percorsi o confini di bioma CANON. Il precedente KRA aveva tracciati non allineati all'ultima tavola esportata: i livelli dei percorsi e delle localita sono stati riallineati alla sorgente multilivello dell'export approvato, senza cambiare la rete in uso. Originale recuperabile nel backup esterno `~/.cache/divinium-verification/map-missions-before/Cartografia`.

## Provenienza geografica

Base derivata da **OpenStreetMap contributors**, disponibile con [Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/). [Attribuzione e condizioni](https://www.openstreetmap.org/copyright). La tavola di revisione conserva l'attribuzione visibile; in gioco il riconoscimento e i link a copyright/licenza sono nella sezione dei terzi della pagina Crediti gia esistente, in italiano e inglese. Nessuna nuova pagina delle impostazioni. Le [indicazioni OSM per videogiochi e simulazioni](https://osmfoundation.org/wiki/Attribution_Guidelines#Computer_games_and_simulations), consultate il 29 ottobre 2026, prevedono anche i crediti fra le collocazioni ammesse. Il GeoJSON allegato rende disponibili le geometrie derivate.

Estratti letti tramite API pubblica OSM 0.6 il 29 ottobre 2026: costa settentrionale e occidentale del Sinis, isola di Mal di Ventre, costa meridionale della penisola, stagni di Cabras, Mistras e Sale 'e Porcus, centri di Putzu Idu, S'Archittu, Donigala Fenughedu e localita Maimoni. Nessuna strada moderna, attivita commerciale o abitazione reale viene trasformata automaticamente in contenuto del gioco.

La continuazione schematica del Golfo di Oristano usa come controllo l'outline [Natural Earth 1:10m Land](https://github.com/nvkelso/natural-earth-vector/blob/master/geojson/ne_10m_land.geojson), distribuito in [pubblico dominio](https://www.naturalearthdata.com/about/terms-of-use/). Mari Ermi include un piccolo contorno schematico dello stagno; rilievi, macchia e pigmenti sono illustrativi, non un modello altimetrico.

Le quattro immagini del Sinis fornite dall'autore sono riferimenti di confronto, non sfondi incollati o tessere fotografiche. Non sono state riprodotte etichette commerciali, loghi o la grafica delle mappe di riferimento.

## Finzione e localita approvate

Atlantide mantiene la stessa posizione nel settore dello Stagno di Cabras, ma il marker non contiene piu l'architettura della citta. Il nuovo emblema semplifica ali, gemma centrale e aureola del file autoriale `Divinium Shardana Symbol Logo.png`, senza riprodurre texture o riflessi minuti. La controparte demoniaca e una nuova proposta coordinata con ali membranose, corna e gemma centrale: identifica una cultura, non una contrapposizione morale buoni/cattivi. Entrambe le forme usano lo stesso oro e la stessa scala, senza generazione AI. L'artwork architettonico precedente e il logo originale non vengono modificati.

L'autore ha accettato S'Archittu, Milis, Agartha e Malu Entu come ampliamento: non sono piu indicate come localita soltanto proposte. Restano da consolidare nomi nuovi, personaggi e contenuti dei capitoli. Le denominazioni sono riprese dalla Rebirth Concept Bible IT v0.1: Piscadoris de S'Archittu, Sa Cita de is Corrus/Agartha, S'Abissu de Malu Entu. L'ancoraggio di Agartha rimane il punto di accesso presso Santa Cristina, non una citta sotterranea proiettata come villaggio esterno. Per Santa Cristina e usato il riferimento geografico [ISPRA](https://www.isprambiente.gov.it/it/attivita/museo/regioni/musei/pozzo-santa-cristina); la citta immaginaria non e un'affermazione archeologica sul sito reale.

I simboli delle citta demoniache devono comparire in gioco soltanto dopo la scoperta e la rivelazione della loro identita. Nella tavola di lavoro sono tutti visibili per consentire la revisione. L'emblema demoniaco aggiornato avvicina le ali alla gemma e usa corna piu piccole e ravvicinate. I marker Unity richiedono una rivelazione esplicita, ma l'evento narrativo dei capitoli futuri non viene inventato dalla cartografia.

Sa domu de Mari Ermi e un luogo fittizio presso lo stagno; non si dichiara di aver identificato un edificio reale. Il secondo rifugio prende il nome approvato **Sa domu de Milis**: l'ancoraggio fra Narbolia e Milis non e stato spostato e l'ID cartografico `campo_entroterra` resta stabile. Non coincide con il campo presso l'accesso ad Atlantide previsto per il ritorno finale. Quest'ultimo resta senza scena e con collocazione di dettaglio da decidere; il suo marker runtime e soltanto un riferimento provvisorio nello stesso settore di Atlantide, non un arrivo C5 pronto.

La rete cartografica comprende nove collegamenti. Restano le correzioni precedenti: rimossi Salinas-Cisternas e Sa domu-Atlantide, aggiunto Memoria de Maimoni-Atlantide. La nuova revisione sostituisce soltanto la traversata Piscadoris-Malu Entu con Sa domu-Malu Entu; gli otto percorsi terrestri mantengono esattamente le stesse coordinate e lo stesso disegno. Tutti i tracciati restano continui: bronzo per terra, azzurro per mare, senza tratteggi. La fuga sotterranea C1 non diventa una strada diretta di superficie. L'approvazione della rete non e un collaudo delle scene future e non decide da sola l'ordine dei capitoli: non vengono concessi sblocchi, alleanze, viaggi rapidi, abilita o nuovi capitoli dal disegno della carta.

## Integrazione Unity

La texture per Unity non incorpora nomi, icone, titolo SINIS, legenda, nomi degli stagni o didascalie della tavola di lavoro. Icone, nomi nei dettagli e comandi restano nell'interfaccia. La vista riempie lo spazio senza deformare la cartina; quando il formato richiede un ritaglio, si possono usare pan e zoom. La selezione con tastiera/controller porta in vista il marker selezionato. Zoom in alto a destra ed elenco destinazioni sempre visibile in basso a destra hanno la stessa larghezza. L'elenco non blocca il resto della cartina e non usa una scorciatoia F. Il riconoscimento geografico, compreso Natural Earth, e nei Crediti esistenti: non si ricrea un'etichetta sopra la mappa.

La migrazione `SinisWorldMapBuilder` conserva il percorso e il GUID dell'artwork esistente, i tre riferimenti CityDefinition, i cinque ID di viaggio, le condizioni e gli arrivi gia validati. Aggiunge cinque localita consultabili ma non teletrasportabili: Atlantide, S'Archittu, Sa domu de Milis, Agartha e Malu Entu. Dopo la scoperta sono presenti sia come marker sia nell'elenco Destinazioni, con nome completo, icona e selezione dei dettagli; non espongono il comando Viaggia e non diventano TP. Le quattro nuove localita future restano nascoste finche il rispettivo evento non concedera `world.location.<id>.revealed`; il flag rappresenta anche la rivelazione dell'identita della citta. Nessuno di questi eventi viene attivato automaticamente. Atlantide e riconoscibile nell'Arena dopo il dialogo della guardia e poi attraverso il Patto gia persistente. Il contatore e l'elenco usano lo stesso criterio di visibilita dei marker, non soltanto i punti di viaggio.

L'indicatore del giocatore usa il Transform corrente e le calibrazioni serializzate `areaPlacements` di `WorldMap.asset`. Celle, Arena e Sa domu hanno piccole regioni locali; Vene e sentiero esterno usano segmenti calibrati sul percorso e sulle diramazioni. La posizione torna indietro quando torna indietro Kaelo e viene ricostruita dalla posizione gia presente nel salvataggio, senza nuove percentuali di missione o nuovo schema save. Il tracciato sotterraneo non viene disegnato come nuova strada di superficie. Una zona priva di calibrazione, come la CheatRoom, non mostra un finto punto geografico. Le scene future richiederanno la propria calibrazione; non e un rilievo geografico di ambienti ancora inesistenti.

Stato di trasferimento, verifiche ed eventuali limiti della prova sono riportati nella sola `Docs/Production/Nota_Operativa.md`.

## Produzione

Composizione e tracciati assistiti da script, senza generazione AI dell'immagine. Sorgente multilivello OpenRaster importata e salvata con il programma Krita installato; riapertura separata in PNG e OpenRaster per controllare immagine, livelli e visibilita. Testo rasterizzato su livelli per localita; coordinate e stringhe restano anche nel JSON per le revisioni successive.
