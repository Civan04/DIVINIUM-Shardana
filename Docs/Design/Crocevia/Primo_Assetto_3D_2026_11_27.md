# Crocevia - primo assetto percorribile

27 novembre 2026. Studio strutturale separato dalla campagna, da provare
e discutere con l'autore. Non e il crocevia definitivo.

Seguito: `Paesaggio_Confini_2026_11_27.md`, con paesaggio esterno,
sentieri sfumati e dettagli piu distribuiti. I conteggi e i risultati
qui sotto descrivono il primo assetto precedente a quella rifinitura.

## Apertura e controlli

Nel progetto Unity: **DIVINIUM > Studies > Open Crossroads Study**, poi Play.
Scena: `Assets/Scenes/Studies/Chapter01_CrossroadsStudy.unity`.
Non e inserita nella lista delle scene della build e non sostituisce
l'esterno esistente delle Vene.

Movimento con i comandi gia presenti. Rotazione manuale tenendo premuto
il tasto destro del mouse, oppure con lo stick destro. **C / pressione
dello stick destro** ricentra dietro al personaggio. L'orientamento non
cambia automaticamente quando Kaelo cambia direzione. Inclinazione
limitata; riutilizzati controllo delle occlusioni e seguimento esistenti.
Le inquadrature guidate prevalgono sulla rotazione libera e, all'uscita,
ritorna l'angolo scelto. Pausa, dialoghi, combattimento e ripristino
sospendono il controllo manuale.

Queste tre azioni camera risiedono nell'asset di input dello studio:
non sono ancora nuove voci dei pannelli di rebinding della campagna.
Il componente e opt-in; Celle, Arena e Vene non lo usano.

## Geografia e dimensioni di prova

- Posizioni orizzontali derivate dalla proposta `Pianta_01.json` e dalla
  geografia `Territorio_Reale_01.geojson`, con d3-geo 7.9.0.
- Nord = +Z; mare a ovest, Cabras a est. Atlantide resta nel suo
  ancoraggio narrativo dentro lo stagno di Cabras.
- Compressione uniforme **1:40**, scelta di studio modificabile, non
  una scala definitiva approvata. A-D misura circa 164 m nello studio
  contro circa 6,57 km reali in linea d'aria.
- Superficie campionata a 1 m, 44.330 vertici. Quote basse autoriali
  per provare la percorribilita: NON sono un rilievo altimetrico reale.
- Riva A, raccordo B, crocevia C, case D, direzioni E/F verso Putzu Idu
  e Maimoni. Le direzioni terminano nello studio senza caricare scene.
- Bordi dell'acqua e del settore protetti da collisioni invisibili.
  Sentieri, materiale del terreno e bordi campionati sono ancora di
  studio: richiedono raccordi e pittura prima della resa definitiva.

Non sono aggiunte strade moderne al mondo narrativo. I tre condotti R
non sono ancora modellati all'esterno: A prova soltanto riva e visuale.

## Casa e vegetazione

Riferimento ritrovato:
`/mnt/01DA36695086D2D0/Documenti/UNIVERSITÀ/DIVINIUM SHARDANA/Sa domu de Mari Ermi Background.jpg`.

Una casa sorgente in Blockbench 5.2.2: basamento in pietra, intonaco
consumato, legname e tetto di paglia parzialmente mancante. Il modello
e un primo studio di sagoma/materiali, non una riproduzione finale
delle pietre e delle superfici illustrate. Sorgente unico
`Assets/Art/Environment/Chapter01/Crossroads/Sources/CoastalHouse.bbmodel`,
51 elementi; esportazione OBJ riaperta e confrontata nel programma.
Tutte le facce hanno una texture; l'apertura del tetto e intenzionale.
Tre istanze indicative nell'area D: **numero e disposizione da approvare**,
nessuna nuova scelta narrativa o accesso agli interni.

Librerie richieste recuperate, con soli modelli/shader/texture pertinenti:

| Libreria | Revisione consultata | Licenza |
| --- | --- | --- |
| [InteractiveGrass](https://github.com/mozankatip/InteractiveGrass) | `a77cde9df2fcfb4bc2f7e8a405df201c4f73ea71` | CC0-1.0 |
| [StylizedTrees](https://github.com/mozankatip/StylizedTrees) | `58b417fdb348e1f5350901efa380a539dc8c2b3f` | MIT, Mert Ozan Katipoglu, 2023 |

Licenze complete e manifest con hash dei file sorgenti accanto agli
asset in `Assets/ThirdParty`. Nessuna scena dimostrativa, configurazione
Packages/ProjectSettings o script interactor della demo importato.
Lo studio usa 224 ciuffi in 14 mesh aggregate e sei gruppi radi di
alberi/arbusti con LOD, fuori dai sentieri. Movimento lieve, disattivato
con Riduci movimento; interazione erba tramite MaterialPropertyBlock,
senza creare istanze di materiale ogni fotogramma. Le specie e la
silhouette definitiva della macchia costiera restano da rifinire.
Nell'importazione Grass e esposta la sola proprieta `_InteractorPosition`
per consentire l'override per renderer; adattamento registrato nel manifest.
In Leaves corretto il test di profondita del target URP da Never a LEqual:
la configurazione sorgente impediva del tutto la comparsa delle chiome.

Acqua dalla libreria InteractiveStylizedWater gia presente, con
materiale locale; non cambiati shader o materiali delle Vene.
Atlantide e solo un ingombro volumetrico 3D, non il modello definitivo.

## Confini e prossimi passaggi

Lo studio non possiede sessione di salvataggio, uscite di campagna,
nuovi dialoghi, audio, missioni, negozi o sblocchi. La scena narrativa
di arrivo in acqua con Jonah/logo e la scelta della casa non sono
implementate in questa prova. Nessuna decisione nuova sul loro testo.

1. Provare scala, tempi a piedi, lettura dei sentieri e camera; concordare
   la disposizione prima di aggiungere dettagli fini.
2. Rifinire costa/terreno, case e vegetazione; costruire i tre sbocchi e
   il modello di Atlantide riutilizzabile con riferimento concordato.
3. Integrare arrivo, scena di scelta e collegamenti agli interni;
   raccordare input/impostazioni, mappa, save/load e transizioni.
4. Completare audio, licenze nelle pagine gia esistenti e collaudo del
   percorso di campagna. Non creare una nuova pagina delle licenze.

La geografia mantiene attribuzioni e limiti in `Attribuzioni.md`.
Non importate fotografie regionali o artwork esterni come texture.
Prestazioni, controller fisico e approvazione artistica restano
verifiche distinte dalle prove automatiche dello studio.

## Verifiche concluse

- **467/467 EditMode**, zero skip, inclusi dieci nuovi test di camera,
  isolamento della scena, geografia, collisioni a scala positiva,
  pesi dell'erba e profondita delle chiome. Le 457 regressioni gia
  pertinenti alle scene precedenti restano passate. Non e una nuova
  esecuzione della suite globale, che conserva il debito storico
  documentato nella nota operativa.
- Game View reale a 1920x1080: cammino fisico da riva a case, ritorno e
  due rami; mouse con/senza trascinamento, stick simulato, ricentramento,
  sospensione per pausa/regia, rientro dal profilo guidato e frame dello
  sprite al ruotare della camera. Posizione dell'interattore verificata
  nel MaterialPropertyBlock e chiome ispezionate dopo la correzione.
  Nessun avviso di BoxCollider specchiato nella prova finale: il corpo
  fisico delle case e separato dal ramo grafico OBJ a scala negativa.
- Casa: 51 elementi, 304 facce texturizzate, 604 triangoli esportati;
  nessuna texture mancante, degenerazione o normale invertita rilevata.
  Apertura del tetto intenzionale, non una superficie mancante.
- 53 file iniziali di scene Story, Mapping, Packages e ProjectSettings
  verificati invariati. 114 file pertinenti confrontati uguali fra
  checkout e copia di collaudo; nessun nuovo GUID duplicato rilevato.
- Evidenze durevoli in
  `/home/ivan-pc/.local/share/divinium-verification/crocevia-assembly-20261127/evidence`:
  `FinalRoute.log`, `FinalRegression2.xml/.log`, `HouseSurfaces.json`,
  `IntegrationIntegrity.json` e sette catture finali in `Images`.

Il primo controllo dell'erba aveva rilevato la proprieta non esposta;
corretto lo shader, non rimossa l'asserzione. Il successivo controllo
visivo ha individuato il depth test Never degli alberi, ora protetto
anche dal test. Un tentativo di regressione e stato terminato durante
il reload delle assembly, prima dei risultati; la riesecuzione finale
e quella indicata sopra. Rimane nei log il noto errore nativo di
indicizzazione SearchDatabase, gestito soltanto nel collaudo isolato;
nessuna eccezione del gioco ignorata. Nessun nuovo collaudo integrale
di salvataggi/campagna, ascolto audio, prestazioni o build su altro PC.
Nessun commit/push richiesto o eseguito.
