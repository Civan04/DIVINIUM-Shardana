# Atlantide r24 - studio della guglia principale

2 dicembre 2026. Dopo il confronto con l'artwork, l'autore ha approvato di iniziare la revisione dalla sola guglia dominante e dal suo basamento. Questa variante **non sostituisce ancora la città**, non equivale all'approvazione artistica del risultato e non modifica il copione r22.

## Forma e interpretazione

Il riferimento principale è `Divinium Shardana Main Menu Background.jpg`, confrontato anche con `Divinium Shardana Map.png`. Gli originali rimangono intatti. Non viene generata una nuova immagine al posto del modello.

- Fusto quasi parallelo, con spalla sfaccettata nell'area superiore e punta inclinata a lama. Abbandonata, per questa guglia, la progressiva rastremazione del modulo r23.
- Diramazione laterale sottile e ascendente, innestata nel fusto: non una seconda torre appoggiata nelle vicinanze.
- Piani avorio, verde-acqua e giada, con una palette opaca assegnata tramite UV. La forma mantiene profondità e facce posteriori: non è una sagoma piatta o un billboard.
- Raccordo architettonico basso e smussato, con due radici strutturali ancorate. **Il piede nell'artwork è parzialmente coperto:** il basamento è un'interpretazione contenuta, non una ricostruzione certa di dettagli invisibili.

L'altezza rimane il parametro di studio esistente di 2.400 m, non una nuova misura dedotta dall'immagine. La geometria locale va da quota 0 a 2.400; l'eventuale futuro montaggio sul plinto a quota 24 manterrebbe la cima assoluta a 2.424. Non cambiano l'ingombro urbano di 8 km, gli anelli, i satelliti, i ponti, la geografia o le altre guglie.

## Sorgenti e scena di confronto

- Sorgente: `Assets/Art/Environment/Atlantis/SpireStudy/Sources/AtlantisMainSpire.bbmodel`.
- Export OBJ/MTL e palette nella stessa cartella, sotto `Exports` e `Textures`.
- Prefab: `Assets/Prefabs/Environment/Atlantis/AtlantisMainSpire.prefab`.
- Confronto r23: `AtlantisPreviousSpire`, copia estratta senza alterare la sorgente della città. Conserva la quota locale inferiore originale di 102 m, perché il modulo precedente poggiava sulla struttura interna della città.
- Scena: `Assets/Scenes/Studies/AtlantisSpireStudy.unity`.
- Apertura: **DIVINIUM > Studies > Open Atlantis Spire Study**.

La scena mostra inizialmente solo il candidato. Il precedente è disattivato e può essere attivato al suo posto. Sono usate la stessa camera, la stessa scala e la stessa luce per il confronto frontale. Le altre viste controllano tre quarti, fianco, retro e basamento; una vista monocromatica con luce opposta verifica i volumi. La scena non contiene servizi di salvataggio, incontri o interazioni, e non è nei Build Settings.

Il candidato contiene sei solidi chiusi, con giunzioni strutturali sovrapposte, e 240 triangoli. Non è una mesh CSG unica né un interno percorribile. Il file nativo rimane modificabile per gruppi; il prefab aggrega le parti in una sola mesh.

## Verifiche

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/atlantis-spire-20261202/evidence/`.

- `NativeModel.json`: creazione, export e riapertura in Blockbench 5.2.4; scostamento massimo dopo riapertura inferiore a 0,0001 m.
- `Topology.json`: solidi chiusi e orientati, nessuna faccia degenerata o senza palette, UV valide, texture opache, sorgente della città r23 invariata.
- `EditMode.xml` e `TestSelection.json`: 30 test superati, nessuno saltato; selezione mirata della guglia, della città e del raccordo di campagna già collaudato. Non rappresentano l'intera suite del progetto.
- `Visual.log` e `Images`: dieci screenshot reali di Unity, confronto frontale condiviso, viste dei volumi e tre risoluzioni orizzontali. Controlli pixel per immagini non vuote, shader mancanti e taglio della cima; il dettaglio del basamento esclude intenzionalmente la cima. `Confronto_Guglia.png` affianca e ridimensiona soltanto le due catture frontali, senza ritoccare il modello o la luce.
- `Integration.json`: confronto con la baseline dei file di progetto e con gli asset verificati nella copia isolata; scene narrative, dialoghi, paesaggio, modelli precedenti, impostazioni e pacchetti conservati.

Un'esecuzione più ampia (`BroadEditMode.xml`) ha rilevato due test storici che richiedono un'unica `WorldStoryThreshold` nelle Vene: `ExteriorStagingIsSceneOwnedAndRewardNoticeIsDeferredUntilLogo` e `ThresholdIsSeparateFromDamWithUniqueSupportedExteriorArrivalAndNoReturnGap`. La scena ha ora le tre uscite concordate. Scena e test sono identici alla baseline precedente a questa revisione, anche nella copia isolata: non vengono corretti o nascosti modificando l'ambiente in questo pacchetto grafico. Restano da aggiornare nel relativo pacchetto di test delle uscite.

La prima illuminazione di prova era troppo spenta; corretta la direzione della luce frontale. La prima verifica del dettaglio del basamento applicava erroneamente la regola del modello intero: ora ammette il taglio intenzionale del fusto nella sola vista di dettaglio. Audio disabilitato solo durante il collaudo isolato, poi ripristinato. Nessuna prova audio o approvazione artistica dichiarata.

## Seguito

Valutare insieme questa forma; solo dopo estendere il linguaggio alle altre guglie e ai basamenti della città. Il montaggio completo, l'integrazione in campagna e la regia r22 della riva rimangono passaggi successivi.
