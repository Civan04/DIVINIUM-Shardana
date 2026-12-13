# Revisione Dopo La Prova Dell'Autore - r30

## Casa

La preparazione non trascina più i letti: i due giacigli restano nelle loro
posizioni simmetriche. Tre gruppi di casse rendono leggibile il disordine
iniziale; il cambio d'allestimento avviene a schermo interamente nero.
Il montaggio usa esclusivamente suoni già presenti e approvati: contatto,
passi e legno. La musica del rifugio esiste già e continua durante il nero.

Finestre, letti, tavolo e lucerne condividono l'asse x=3. Corrette le finestre
nel sorgente Blockbench e disattivati i residui visivi del vecchio arredo,
compreso il segno d'acqua. Non rimangono oggetti narrativi sospesi sul tavolo.

La conversazione serale usa due attori ai lati opposti del tavolo e una
camera interna. Il corpo controllabile e il suo punto di salvataggio non
vengono spostati. Si usano le pose esistenti: non viene inventata una posa
seduta di Jonah, ancora da produrre insieme agli altri materiali 2D.

## Riva E Villaggio

I due personaggi sono collocati sulla sponda asciutta, fuori dai poligoni
d'acqua e orientati verso Atlantide. La camera preserva la lettura delle
figure sopra il pannello dei dialoghi. Dopo le battute, avvicinamento e
variazione della focale accompagnano la salita del logo nel mondo 3D,
con test di profondità dietro la città. Superate le guglie, il titolo si
stabilizza al centro; resta da solo sul nero per tre secondi e poi sfuma.

L'arrivo a Mari Ermi passa da due stacchi separati a un movimento continuo
dalla strada d'accesso verso il villaggio. Nessuna modifica ai dialoghi,
alle ricompense, alle condizioni di accesso o alla geografia concordata.

## Radure E Chiusure

Le radure della zona C1 ricevono gruppi irregolari di vegetazione già
approvata: 929 cespugli, 307 rocce, 96 alberi da 4-6 metri e 18.643 ciuffi
d'erba. Si conservano spazi aperti, passaggi e margini liberi lungo le vie.
Mesh e materiali sono condivisi in batch; pietre e tronchi hanno collisioni,
le chiome volumi dedicati alla camera. Nessun albero ridotto a cespuglio.

Il gregge di Salinas rimane il gate esistente. A Maimoni, 300 segmenti
collegati estendono il muro per circa 1,2 km, oltre la larghezza esplorabile
e dentro le fasce boschive; non una chiusura di pochi blocchi aggirabile.
I limiti fisici C1 restano presenti e non vengono aperti ambienti C2.

## Verifiche

Completate il 4 dicembre 2026 nella copia isolata:

- 343/343 test EditMode mirati superati.
- Prova GPU dalla riva ai titoli di coda superata: arrivo, preparazione
  interamente sotto nero, letti immobili, sera, notte, mattino, cammino
  effettivo fino al cancello, blocco fisico, partenza e ricaricamento finale.
- Verificati anche i tentativi falliti di salvataggio e il successivo retry,
  senza anticipare flag, premi o completamento.
- Acquisizioni a 1920x1080, 3440x1440 e 640x360; protagonisti della riva
  visibili sopra il dialogo, titolo leggibile anche nei formati ridotti.
- Integrazione controllata: sorgenti/scene corrispondenti alla copia
  verificata, nessun nuovo GUID duplicato, nessuna rimozione, impostazioni
  e pacchetti del progetto principale conservati.
- Build Linux r30 riuscita: sei scene, zero errori e quattro avvisi shader
  preesistenti. Avvio normale a 1280x720 senza eccezioni, interrotto
  intenzionalmente dopo 12 secondi, senza utilizzare salvataggi personali.

Evidenze in
`~/.local/share/divinium-verification/finale-feedback-20261204/evidence/`:
`EditMode.xml`, `Preflight.json`, `PlayModeGpu.log`, `SemanticAudit.json`,
`IntegrationIntegrity.json`, `StandaloneBuild.json`, `NativeSmoke.log`
e cartella `Images/`.

La prova mirata del 4 dicembre parte da una fixture post-Vene: non equivale
a una nuova partita integrale nello standalone r30. I test integrali della
r29 sono storici e non vengono presentati come risultati di quella prova.
L'approvazione artistica dei nuovi allestimenti e delle musiche finali
resta alla prova dell'autore; i materiali 2D ancora provvisori non cambiano.

La nuova build è in `Builds/Alpha_C1_R30_Linux/`; la r29 in
`Builds/Alpha_C1_Linux/` resta intatta. `BuildInfo.json` riporta la base Git
e dichiara esplicitamente le modifiche locali al momento della compilazione.
Questi sorgenti sono stati pubblicati il 5 dicembre nel commit `fd25fae`.
Le scene già concluse non vengono ripetute caricando salvataggi successivi:
per rivederle occorre uno slot precedente o una nuova partita.

## Gameplay Integrale Del 5 Dicembre

Successivamente è stata eseguita una vera nuova partita nello stesso binario
Linux r30, senza ricompilarlo: menu, Celle, Ordalia, percorso principale delle
Vene, riva e titolo, Mari Ermi, preparazione/sera/notte/mattino, cancello di
Maimoni, partenza verso Salinas, titoli e ritorno al menu. Esito nativo `PASS`,
nessuna eccezione nel log. Il completamento della missione del capitolo e la
ricevuta finale sono verificati sui salvataggi guadagnati dalla sessione.

Registrazione continua di 613,95 secondi, 1280x720 a 30 fps nominali,
H.264 e audio stereo AAC a 48 kHz. Decodifica completa senza errori;
audio misurato presente, picco -3,6 dBFS. Solo la finestra del gioco e il
suo flusso audio: nessun desktop, microfono o salvataggio personale.

Rettifica del 5 dicembre, dopo la segnalazione dell'autore: il picco globale
non dimostra la continuita' dell'audio. L'analisi segmentata ha rilevato
silenzio da 329,467 secondi alla fine del filmato. Il gameplay e' completo,
ma non la sua copertura sonora. Vedere `Audio_Ambientale_31.md` per il
successivo intervento, che non modifica questo video storico.

La guida è automatica (`--verify-chapter-one`): dialoghi avanzati rapidamente,
prime opzioni di risposta e percorso principale. Non è un'esplorazione al
100% di bauli e diramazioni facoltative. Non vengono iniettati esiti della
campagna, flag, ricompense o livelli; il filmato non è accelerato o montato.

Video locale: `Builds/Gameplay_R30/Gameplay_completo_R30.mp4` (158.280.928 byte).
SHA-256: `f66580e89a66b643290e213730aadae5256be98f43b15b1bd87b13ac7b38568d`.
Evidenze: `~/.local/share/divinium-verification/gameplay-r30-20261205-take4/`,
in particolare `StandaloneIntegral.txt`, `Player.log`, `Completed.json`,
`RecordingReport.json` e acquisizioni native. Video e salvataggi di collaudo
non sono aggiunti al repository.

Lo script `Tools/Verification/record_c1_gameplay.py` controlla gli hash della
build, usa nuovi percorsi senza sovrascrivere registrazioni, fissa solo le
preferenze del profilo isolato e controlla che la finestra non cambi dimensioni.
Su questa macchina l'indice Unity di 1280x720 è 14; altre macchine richiedono
di verificare il proprio elenco prima di passare `--resolution-index`.
