# Audio Ambientale E Ritiro Delle Musiche - r31

## Decisione Dell'Autore

Il 5 dicembre 2026 l'autore ha autorizzato ricerca, adattamento e integrazione
degli effetti ambientali per gli esterni e il rifugio, ma ha respinto le quattro
proposte musicali di riva, Mari Ermi, Sa domu e titoli di coda.

La verifica delle partiture conferma la critica: `build_chapter_one_finale.py`
usa la stessa sequenza `MELODIES` per tutti e quattro i brani, variando tempo,
registro, strumenti e accompagnamento. Rifugio e titoli condividono anche
`HARMONIES`. Non sono quattro composizioni indipendenti. Il tema delle Vene ha
frasi melodiche diverse, ma usa lo stesso banco sonoro, la griglia in 6/8 e
parte del vocabolario armonico. Non e' il medesimo file audio modificato.

Le quattro assegnazioni di scena sono rimosse e il relativo generatore di
pubblicazione rifiuta di esportarle come musica runtime. Spartiti e master
restano documenti storici con stato respinto, non nuove proposte approvate.
Le musiche precedentemente approvate non vengono cambiate. I quattro momenti
finali restano senza un nuovo tema musicale finche' non viene concordata una
direzione con l'autore; non si usa il tema delle Vene come rimpiazzo.

## Effetti Integrati

- Vento delle radure, continuo e discreto.
- Fruscio di foglie, con ingresso e uscita graduali vicino ai boschi.
- Richiami brevi di uccelli diurni, intervallati, non una traccia affollata.
- Acqua calma presso la laguna e il tratto costiero di Mari Ermi.
- Vento filtrato dalle imposte all'interno di Sa domu.

Nessuna folla, attivita' portuale o camino immaginario nel villaggio abbandonato.
Gli effetti sono instradati su SFX, con attenuazione durante i dialoghi,
rispetto di caricamenti/combattimenti e arresto durante i titoli di coda.
I nuovi ambienti continuano invece durante la regia della riva e del logo.
Passi e rumori dell'allestimento gia' approvati restano invariati.

Le fonti CC0 sono Thimras / OpenGameArt (vento), TRP / Freesound 573163
(acqua), Anya_Media / 523389 (foglie), otad / 266601 (uccelli).
Le tre fonti Freesound sono anteprime pubbliche HQ MP3, non master WAV;
non vengono descritte come registrazioni della Sardegna.
Autori e licenze sono aggiunti alle pagine di attribuzione gia' esistenti,
senza creare una seconda pagina delle licenze.

Provenienza, URL, estratti, filtri e hash sono in
`Audio/WorldEffects/ExteriorSources.json`. Il generatore riproducibile e'
`Tools/Audio/build_exterior_ambience.py`; i cinque file runtime sono in
`Assets/Audio/World/Exterior/`. I loop hanno raccordo incrociato e giunzione
degli estremi, senza normalizzazione ulteriore durante la riproduzione.

## Registrazione Precedente

Il video r30 contiene una traccia AAC e audio nella prima parte, ma una verifica
segmentata ha rilevato silenzio da 329,467 secondi fino alla fine (613,948).
Il precedente controllo globale del picco non certificava l'intero filmato.
La registrazione r30 non viene riscritta o presentata come corretta da questo
intervento. La causa esatta del silenzio storico non e' stata isolata tra
riproduzione del vecchio gioco e acquisizione del suo flusso.

La verifica r31 controlla separatamente PCM del listener e uscita audio
effettivamente acquisita, distinguendo riva, villaggio e casa. Non equivale
a un nuovo walkthrough integrale da una nuova partita.

## Verifiche Del 5 Dicembre

- 346/346 test EditMode mirati e cinque test Python superati.
- Prova GPU post-Vene fino al finale superata, inclusi ricaricamenti e retry
  di salvataggio; non e' una nuova partita integrale del capitolo.
- PCM del listener presente nelle tre fasi: 825 frame udibili sulla riva,
  2.678 nel villaggio e 1.974 nella casa. Le attese di caricamento non vengono
  conteggiate come silenzio di sorgenti che ancora non esistevano.
- Tre estratti di otto secondi acquisiti dall'uscita Pulse del solo processo
  Unity: medie -40,6 / -40,5 / -39,8 dBFS, nessun silenzio oltre un secondo
  negli estratti. Non e' un controllo fisico continuo di ogni transizione.
- Estratto di 24 secondi, ordine riva / villaggio / casa, senza normalizzazione
  del volume. Solo raccordi di 100 ms ai tagli; non e' una proposta musicale.
- Integrazione identica alla copia collaudata, nessun nuovo GUID duplicato,
  nessuna rimozione; Packages, ProjectSettings e proprietari persistenti
  delle scene conservati.

Il profilo isolato aveva ereditato un volume generale azzerato da prove
precedenti. Per la verifica PCM si usano volumi noti, ripristinando poi le
preferenze originali del profilo. Le preferenze reali dell'autore non sono
usate. Questo non identifica la causa del silenzio storico del video r30.

Evidenze: `~/.local/share/divinium-verification/ambient-r31-20261205/`,
in particolare `EditMode.xml`, `Preflight.json`, `AmbientPCM.json`,
`PhysicalAudio.json`, `PlayModeGpu.log`, `SemanticAudit.json` e
`IntegrationIntegrity.json`.

Build Linux separata in `Builds/Alpha_C1_R31_Linux/`: sei scene, zero errori,
quattro avvisi shader preesistenti. Il rapporto degli asset inclusi contiene
i cinque nuovi effetti e nessuna delle quattro musiche respinte. La r30
e il suo video restano intatti. Non viene registrato un nuovo gameplay
integrale: la prova sonora delle tre fasi e' eseguita nell'Editor nativo.
Avvio dello standalone per 20 secondi senza eccezioni e con audio del menu
presente; arresto intenzionale tramite timeout, non completamento del capitolo.
