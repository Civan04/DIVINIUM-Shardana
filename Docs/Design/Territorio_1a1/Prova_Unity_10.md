# Prova volumetrica 1:1: Atlantide, riva e Mari Ermi

29 novembre 2026. Studio separato, non sostituzione della campagna.

## Ambito

L'autore ha chiesto di proseguire con la verifica delle proporzioni di Atlantide,
la disposizione del villaggio e una prima prova in Unity. Le cinque abitazioni,
H1 come candidata narrativa e la guglia da 2.400 m restano parametri di studio:
autorizzare la prova non li trasforma in scelte artistiche definitive.

Scena: `Assets/Scenes/Studies/TerritoryScaleStudy.unity`.
Menu Editor: `DIVINIUM/Studies/Open 1 to 1 Territory Scale Study`.
In Play Mode, F1 mostra il territorio regionale, F2 la riva, F3 il villaggio.
Nel villaggio sono riusati movimento, camera orbitabile e follower esistenti.
Questi tre tasti appartengono soltanto alla scena diagnostica: non sono nuovi
binding della campagna, ne teletrasporti nel gioco.

## Geografia e scala

Le coordinate WGS84 delle piante sono riproiettate in UTM 32N (EPSG:32632).
L'origine locale e l'ancoraggio invariato di Mari Ermi. Un'unita Unity equivale
a un metro; non e ripristinata la compressione 1:40 dello studio precedente.
Il bordo rettangolare regionale e visibile nella vista diagnostica F1 per
ispezionare il dataset, non e una visuale accessibile della campagna.

Il DSM pubblico Copernicus GLO-30 gia acquisito alimenta le piastrelle del
terreno. Il campione di riferimento -2,5 m e sottratto per riportare l'acqua
meridionale allo zero di progetto. Non e una batimetria e non e un DTM del
suolo nudo: comprende vegetazione e manufatti. Fondali, sponde e raccordi
delle fondazioni sono interventi autoriali esplicitamente separati dalle
altezze originali. Il dataset sorgente non e modificato.

Il terreno e suddiviso in piastrelle da 2.048 m, con campionamento piu fitto
vicino a riva, villaggio e contorni delle acque. I bordi a risoluzioni diverse
sono raccordati sugli stessi segmenti per evitare crepe. La risoluzione piu
fitta interpola il DSM: non aggiunge precisione topografica alla fonte.

Le impronte urbane, i quattro ponti e la rete d'acqua r8 rimangono quelli
approvati. B e un confine interno, non una piattaforma separata; D ha un
foro solo sul tetto. Nessun satellite penetra nel corpo principale. La lieve
differenza fra gli 8.000 m misurati nella proiezione della pianta e la misura
UTM non viene corretta deformando di nuovo la geografia.

L'acqua usa il materiale condiviso derivato da InteractiveStylizedWater, non
un altro asset. In questo studio le superfici idrauliche sono allo zero di
progetto: le pendenze e l'animazione dei cinque corsi non sono un sistema
idraulico definitivo. Restano conservati i profili di proposta r9.

## Tre viste

- Atlantide: piattaforme, due recinti concentrici, satelliti e nove guglie
  opache tridimensionali. Altezza principale iniziale 2.400 m sopra la
  piattaforma; il collaudo acquisisce anche un confronto a 1.200 m. Questi
  volumi non sostituiscono il modello artistico canonico esistente.
- Riva: R, i personaggi e la camera terrestre rimangono nei punti della
  pianta. La sponda e completamente libera da bocche o condotti. La prima
  interpretazione della r9 collocava erroneamente gli scarichi sulla riva;
  questa collocazione e stata corretta su indicazione esplicita dell'autore.
- Scarichi delle Vene: tre aperture da 3 x 6 m a interasse 8 m sul perimetro
  dell'anello piu esterno A di Atlantide, nel settore rivolto verso R.
  Sono al piede del plinto, vicino al livello dell'acqua, non sulla banchina
  superiore della citta. Tre cavita vere sono ricavate nella fascia bassa
  del volume, non architravi incollati davanti a una parete piena.
- Mari Ermi: cinque istanze a scala originale della casa esistente, porte
  orientate verso lo spazio comune, arrivo all'esterno e sentieri di studio.
  Tutte abbandonate. I diversi stati di rovina sono etichette progettuali:
  non sono state fabbricate cinque nuove varianti artistiche definitive.

Le masse boschive erano gia presenti nelle piante precedenti e nella r9.
Sono riportate dalle geometrie VN/VS/VE gia ritagliate, senza ricrearle o
ridurle al confine percorribile. Alberi da 8 a 14 m, modelli del repository
gia selezionato, mesh condivise e culling per distanza. Rimangono liberi
case, sentieri e rami del bivio. Nessun bosco e presentato come censito
geograficamente. Le quinte e gli impedimenti finali della campagna richiedono
ancora l'allestimento, non sono certificati dalla sola prova di scala.

Per evitare sfarfallii dovuti all'intervallo da centimetri a decine di
chilometri, una camera URP distante disegna il paesaggio e una camera
sovrapposta disegna i primi 120 m. Sono sincronizzate e non aggiungono nuove
regie o una seconda AudioListener. La camera regionale usa un piano vicino
piu lontano; la camera del giocatore conserva la propria distanza ravvicinata.

## Isolamento e riproduzione

Nessuna nuova voce nei Build Settings, nessuna modifica alle scene narrative,
nessun salvataggio, nuova missione, negozio o dialogo. Nessuna passeggiata
riva-villaggio e nessun ritorno nella sequenza R. L'ellissi resta una decisione
di regia da integrare successivamente, non un evento concluso da questo studio.
La distanza tra gli scarichi urbani e R non e un tratto da percorrere in
questa prova: la sequenza di fuga in acqua non abilita il nuoto libero e
richiedera la propria regia, senza inventare un ponte o una strada fino alla riva.

Generatore dati: `Tools/Art/prepare-territory-unity-study.py`.
Argomenti: cartella con `N39_E008.tif` e `N40_E008.tif`, percorso di output
`Assets/Art/Environment/TerritoryStudy/ScaleStudy.json`.
Dipendenze GIS isolate: rasterio, numpy, shapely e mapbox-earcut. Nessuna
dipendenza installata nel progetto Unity. La triangolazione con fori usa
Earcut; trasformazione e campionamento usano GDAL/rasterio.

Montaggio: `TerritoryScaleStudyBuilder.BuildInIsolatedProject`, nella copia
Unity con companyName `Divinium Save Verification`. Controlli:
`Tools/Art/test-territory-unity-study.py`, `TerritoryScaleStudyTests` e
`TerritoryScaleStudyChecks.Run`.

Copernicus: produced using Copernicus WorldDEM-30, copyright DLR e.V.
2010-2014 e Airbus Defence and Space GmbH 2014-2018, fornito sotto COPERNICUS
da Unione Europea ed ESA, tutti i diritti riservati. Fonti, licenze e URL
completi restano in `Tre_Piante_09.md` e `Quote_09.json`; coste derivate da
OpenStreetMap contributors (ODbL) e Natural Earth (pubblico dominio).

Evidenze durevoli: `/home/ivan-pc/.local/share/divinium-verification/territorio-unity-20261129/evidence/`.

## Esito del collaudo

- 19/19 controlli GIS: impronte urbane identiche dopo riproiezione, corpi
  separati, tre scarichi sull'anello A e non sulla riva, passo di 8 m,
  posizioni di R/camera/personaggi conservate, case e percorsi liberi dai
  tronchi, bordi del terreno raccordati. Scarto massimo sui bordi misti
  inferiore a 1 mm; questo e un controllo numerico della mesh, non la
  precisione topografica del DSM.
- 14/14 EditMode: tre controlli dello studio e undici della camera open-zone.
  Verificate anche chiusura e orientamento di 31 volumi solidi della citta:
  piattaforme, recinti, cornici, ponti, guglie e coperture.
- Play Mode superato con undici catture: riva a 1920x1080, 3440x1440 e
  640x360, confronto delle guglie, territorio, villaggio, cammino, vista
  dall'alto della citta e dettaglio dei tre scarichi nel plinto. Controllati
  inquadratura, assenza di shader magenta, movimento all'arrivo e Jonah
  unico al seguito senza propri passi. Catture ispezionate direttamente.
- Il verificatore riprende esclusivamente dalla nota eccezione nativa
  dell'indice `UnityEditor.Search.SearchDatabase` che mette in pausa
  l'Editor isolato; le eccezioni di gioco fanno fallire il collaudo.
- 7.820 file preesistenti confrontati: unica modifica consentita nel gruppo
  protetto, l'indice documentale README. Nessuna differenza imprevista nelle
  scene della campagna o nei sistemi condivisi. 1.052 file della nuova
  prova confrontati con la copia testata, nessuna differenza di trasferimento.

Questi esiti non certificano una build finale, prestazioni dell'intero mondo,
controller fisici, scenografia definitiva, transizioni narrative o nuovi
contenuti dei capitoli successivi. Nessun commit/push eseguito.
