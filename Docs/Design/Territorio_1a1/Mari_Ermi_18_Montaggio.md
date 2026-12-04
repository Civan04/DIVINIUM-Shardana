# Mari Ermi - montaggio dell'allestimento r18

2 dicembre 2026. L'autore approva lo studio di danni e distribuzione di palizzata, lampioni e cespugli. Il montaggio avviene nella scena esistente `Assets/Scenes/Studies/TerritoryScaleStudy.unity`, non in una seconda copia sovrapposta del villaggio e non ancora nella campagna narrativa.

## Elementi realizzati

- 114 campate: 61 integre, 33 con pali spezzati, 20 cedute. Le quattro posizioni PX restano vuote. Due varchi mantengono le aperture dello studio approvato.
- Dieci lampioni: sei integri spenti, due senza lanterna, due spezzati a terra. Nessuna fiamma, emissione o sorgente luminosa; nessuna accensione automatica del futuro rifugio.
- 64 cespugli del modello approvato nei dodici gruppi B01-B12, alla scala originale e senza nuove collisioni o interazioni.

I quattro nuovi sorgenti nativi sono `MariErmiPalisadeBroken`, `MariErmiPalisadeFallen`, `MariErmiOilLanternPostMissing` e `MariErmiOilLanternPostFallen`. Le fratture hanno superfici chiuse; pali e campate cadute sono appoggiati a terra verso l'esterno. Il lampione caduto mantiene un solo vetro; gli altri vetri mancanti sono un danno intenzionale, non superfici strutturali trasparenti.

Ogni modello ha sorgente `.bbmodel`, OBJ/MTL e prefab. I modelli madre, il cespuglio, la palette della casa e i materiali condivisi degli alberi restano identici. La sola riapertura dei generatori conserva approvazione e stato di montaggio; `--update-design` li azzera.

## Disposizione e limiti

`VillageFurnishing.json` traduce la pianta r18 in 188 istanze nominate e raggruppate; gli oggetti assenti non sono duplicati da mesh invisibili. Coordinate, varchi e raggruppamenti della pianta approvata sono conservati. I lampioni caduti orientano il loro asse longitudinale nella direzione di caduta prevista.

Le radici sono alla quota del terreno esistente. Collisioni statiche a scala positiva seguono la geometria dei sei modelli di palizzata/lampione. I cespugli restano attraversabili. Le collisioni dei nuovi dettagli non occupano strade, ingressi, piazza o corti di lavoro.

La vecchia palizzata non sostituisce i limiti tecnici del territorio e non aggiunge una nuova uscita della campagna. La fascia esterna tra palizzata e mare resta invariata, in attesa delle domande dell'autore. Non cambiano geografia, acqua, quote, case, sentieri, boschi, salvataggi o sistemi condivisi.

## Ricostruzione e verifica

- Nativi: `Tools/Art/create-mari-ermi-village-props.cjs EVIDENCE --damage`.
- Preparazione e integrita: `Tools/Art/integrate-mari-ermi-furnishing.cjs`.
- Montaggio: `TerritoryScaleStudyBuilder.InstallFurnishingInIsolatedProject`; aggiunge o sostituisce soltanto il gruppo r18. La ricostruzione completa del territorio comprende ora lo stesso allestimento.
- Apertura della scena: `DIVINIUM > Studies > Open 1 to 1 Territory Scale Study`, quindi F3 per la vista del villaggio gia esistente.

Le prove avvengono esclusivamente nella copia isolata, con identita separata e senza salvataggi della campagna. Audio temporaneamente disabilitato solo nella copia per il collaudo grafico, poi ripristinato; non e una verifica audio.

Quattro riaperture native superate; 27/27 controlli Unity Edit Mode superati, inclusi paesaggio, edifici e vita passata del villaggio. Il Play Mode controlla 188 istanze, 339 campioni degli accessi e 2644 dei sentieri liberi dai nuovi ostacoli, i due varchi, la camminata, Jonah al seguito senza passi duplicati e l'assenza di lampioni accesi o nuove interazioni.

Acquisizioni a 640, 1920 e 3440 pixel; dettagli anteriori/posteriori dei quattro danni e del cespuglio. I confronti con il rispettivo modello nascosto verificano la presenza reale nel rendering. Le immagini ravvicinate usano punti di ripresa relativi alla quota del terreno.

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/mari-ermi-furnishing-20261202/evidence/`. Rapporti: `NativeModels.json`, `EditMode.xml`, `FurnishingPlayMode.json`, `UnityPlayModeFinal.log`, `UnityViewsFinal.log` e `IntegrationIntegrity.json`. La prima acquisizione non conclusiva non viene usata come attestazione del Play Mode finale. Il confronto dei file protegge tutti gli elementi preesistenti fuori dal perimetro del pacchetto.
