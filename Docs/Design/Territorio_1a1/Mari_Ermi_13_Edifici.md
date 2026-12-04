# Mari Ermi: edifici pubblici e deposito

Approvazione successiva dell'autore: tutti e tre i prototipi integri sono
accettati. Per le derivazioni abbandonate vedere `Mari_Ermi_14_Abbandono.md`;
il testo seguente conserva la descrizione della fase r13.

30 novembre 2026. L'autore ha approvato la disposizione del villaggio r12,
la casa madre integra e la distinzione funzionale degli edifici. Questa
fase realizza tre prototipi integri da valutare, senza assemblare il nuovo
villaggio nel territorio o sostituire scene della campagna.

## Tre tipologie

- **ME, mercato:** tettoia aperta sui quattro lati, otto pali con plinti,
  travi e copertura in paglia a due falde; tre banchi vuoti. Nessun muro
  perimetrale o interno fittizio. Ingombro massimo 12,96 x 5,44 m nella
  previsione di 13 x 5,5 m; altezza fuori terra 3,49 m.
- **CC, casa comune:** corpo chiuso a un piano, portico frontale semplice,
  due sostegni, ingresso a doppia anta e sei finestre opache. Intonaco
  chiaro, zoccolo a blocchi grigi, timpani chiusi fino al tetto. Ingombro
  8,70 x 8,75 m nella previsione di 9 x 9 m; altezza fuori terra 5,24 m.
  Non un palazzo monumentale, una torre o un luogo di culto.
- **DP, deposito della pesca:** portone largo 2,70 m, ante rinforzate,
  due finestre alte e chiuse, tamponamenti superiori in legno e copertura
  a falda unica. Ingombro 7,80 x 7,80 m nella previsione di 8 x 8 m;
  altezza fuori terra 3,94 m. Attrezzi, reti e lavoro esterno rimangono
  una fase di allestimento successiva, non oggetti gia inseriti.

Stessa palette approvata `MariErmiHousePalette.png` e stesso materiale
Unity della casa. Nessuna copia alternativa della texture e nessuna
modifica al sorgente della casa madre. Il mercato e intenzionalmente
aperto; sono chiuse e texturizzate le singole parti che lo compongono.

## Sorgenti e prova

Cartella canonica `Assets/Art/Environment/Chapter01/MariErmi/`:

- `Sources/MariErmiMarket.bbmodel`, `Exports/MariErmiMarket.obj/.mtl`.
- `Sources/MariErmiCivicHouse.bbmodel`, `Exports/MariErmiCivicHouse.obj/.mtl`.
- `Sources/MariErmiFishingStore.bbmodel`, `Exports/MariErmiFishingStore.obj/.mtl`.
- `PublicBuildings.json`: ingombri, riferimento SHA-256 alla pianta e
  alla palette, conteggi e round-trip nativo.

Tre prefab grafici in `Assets/Prefabs/Environment/Chapter01/MariErmi/`, con
radice a scala positiva e geometria importata orientata come la casa.
Non sono ancora edifici interattivi: nessun negozio, missione, abitante,
nuovo interno o collider di gameplay aggiunto.

Scena `Assets/Scenes/Studies/MariErmiPublicBuildingsStudy.unity`, apribile
da `DIVINIUM > Studies > Open Mari Ermi Public Buildings`. Il confronto
mostra, da sinistra: casa approvata, mercato, casa comune, deposito.
Materiale del suolo e luce neutra sono quelli dello studio della casa;
non sostituiscono l'alba o il terreno dell'esterno. Scena non nei Build
Settings e non collegata alla campagna.

`Tools/Art/create-mari-ermi-public.cjs` riapre i sorgenti canonici esistenti
per esportarli. La ricomposizione da parametri richiede l'opzione esplicita
`--update-design`: non usarla per riesportare modifiche artistiche fatte
direttamente nel sorgente. Modelli integri ora; crolli, macerie, vegetazione
e invecchiamento saranno derivati dopo la valutazione dei prototipi.

## Verifiche

Evidenze fuori dalla cache browser:
`/home/ivan-pc/.local/share/divinium-verification/mari-ermi-public-20261130/evidence/`.

- Round-trip dei tre sorgenti in Blockbench 5.2.2 superato.
- `NativeGeometry.json`: 21/21 controlli, UV valide, palette opaca e
  identica a quella approvata, facce chiuse e rivolte all'esterno,
  ingombri compresi nei lotti e caratteristiche dei tre edifici presenti.
- Rerun del controllo della pianta r12: 15/15, nessuna modifica al JSON.
- `UnityGeometry.json`: mercato 600 triangoli/50 elementi nativi, casa
  comune 2.692/225, deposito 1.476/123. Componenti chiuse e materiali
  assegnati anche dopo l'importazione.
- `UnityReview.log`: prova conclusa, inquadrature desktop 1600x1000 e
  verticali 640x800 non tagliate; 13 immagini, inclusa comparazione a
  1920x1080 e tre immagini diagnostiche senza modello. Nessun magenta.
- Verifica tramite rendering acceso/spento: 189.687 pixel differenti per
  il mercato, 243.299 per la casa comune, 264.065 per il deposito.
- `IntegrationIntegrity.json`: 31 file del prototipo identici alla copia
  collaudata; 8.980 file preesistenti invariati su 8.982. Aggiornati soltanto
  due documenti di indice/stato; nessuna rimozione o variazione imprevista,
  nessun GUID nuovo duplicato. Casa, palette, materiale, pianta e scene
  precedenti conservati byte per byte.

La copia isolata Unity presenta ancora l'eccezione nota dell'indice Editor
`UnityEditor.Search.SearchDatabase` all'avvio: viene gestita soltanto quella,
non ignorate le eccezioni del gioco. Non rieseguita la suite completa della
campagna, non effettuate prove di gameplay o misure di prestazioni hardware.
Nessun commit/push in questo passaggio.
