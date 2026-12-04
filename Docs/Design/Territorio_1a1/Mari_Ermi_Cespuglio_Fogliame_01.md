# Mari Ermi - primo prototipo a fogliame

1 dicembre 2026. Su richiesta dell'autore, un solo nuovo prototipo separato dal villaggio. Le forme `MariErmiCompactShrub`, `MariErmiSpreadingShrub` e il precedente `CoastalScrub` sono rifiutate, non alternative ancora da scegliere. I loro file storici non sono modificati e non sono distribuiti nel paesaggio.

## Forma e materiali

`MariErmiFoliageShrub` ha una base legnosa corta, sette ramificazioni principali che si aprono dal terreno e una chioma irregolare piu larga che alta. Non usa la mesh dell'albero ridotta in scala e non contiene un guscio opaco per simulare la chioma. L'ingombro geometrico e circa 2,12 x 1,81 metri, con cima a 1,30 metri dal suolo; alcuni bordi delle foglie scendono di pochi centimetri sotto il terreno per evitare un distacco netto alla base.

Il fogliame e costituito da 280 superfici leggermente incurvate, ritagliate dalla stessa `T_Leaf_01_Mask.png` degli alberi. I rami usano la stessa `T_Trunk_BaseColor.png`. Il prefab fa riferimento direttamente a `DressingLeaves.mat` e `DressingTrunk.mat`: colori, shader e texture esistenti non vengono modificati. La libreria e `mozankatip/StylizedTrees`, commit e licenza MIT gia registrati nella sua provenienza locale.

Lo shader condiviso elimina le facce posteriori: le nuove superfici fogliari hanno quindi facce frontali e posteriori esplicite, con UV coerenti. La trasparenza fra le foglie e voluta e ottenuta dalla maschera; non e una mancanza di superfici nei rami. Il legno e chiuso e controllato con lo stesso audit geometrico degli altri modelli. Il movimento usa `CoastalVegetationMotion`, compreso il rispetto della riduzione del movimento e della pausa, senza nuove modifiche ai sistemi condivisi.

Due sole parti di rendering, legno e foglie. Il modello nativo Blockbench e unico; i suoi due gruppi di materiale sono estratti in mesh Unity compatte, senza duplicare la geometria degli alberi. Le sorgenti restano modificabili in `.bbmodel`, con esportazione OBJ/MTL e verifica di riapertura nativa.

## Confronto

Scena: `Assets/Scenes/Studies/MariErmiFoliageShrubStudy.unity`.

Menu: `DIVINIUM > Studies > Open Mari Ermi Foliage Shrub Prototype`.

La scena mostra un unico cespuglio, Kaelo con la visuale e le proporzioni del prefab del giocatore ma senza comandi, e un albero della libreria normalizzato a dieci metri di altezza. La luce neutra serve a leggere struttura e materiali. Non sono aggiunti edifici, vegetazione al villaggio, interazioni, collisioni di gameplay o salvataggi.

Il modello e stato approvato dall'autore il 1 dicembre 2026. Il 2 dicembre sono approvate e montate 64 istanze secondo lo [studio r18](Mari_Ermi_Allestimento_18.md), senza modificare la geometria. `FoliageShrubPrototype.json` conserva gli hash dei cinque riferimenti condivisi, `approved: true` e `placedInVillage: true`. La generazione e in `Tools/Art/create-mari-ermi-foliage-shrub.cjs`; il montaggio della prova e in `MariErmiFoliageShrubStudy.cs`. Una nuova generazione con `--update-design` azzera l'approvazione; la sola riapertura conserva approvazione e stato di montaggio.

## Verifica

Il collaudo usa la copia Unity isolata, non il progetto principale. L'audio e temporaneamente disabilitato solo nella copia per evitare l'arresto nativo FMOD gia riscontrato, poi ripristinato a test terminati: non e un test audio.

Controlli su riapertura nativa, rami chiusi, materiali identici ai riferimenti, UV, numero delle facce fogliari e assenza del prototipo nella scena approvata. Acquisizioni a 640, 1920 e 3440 pixel, viste frontale/laterale/posteriore, confronto con l'albero e confronto dei pixel con fogliame disattivato.

Esito: 9/9 test Unity Edit Mode superati, compresi i cinque controlli di regressione del paesaggio r17. Passaggio Play Mode superato con otto immagini e confronto dei pixel del fogliame. Rapporti conclusivi: `EditMode.xml`, `UnityPlayModeFinal.log`, `FoliagePlayMode.json`, `NativeModel.json` e `IntegrationIntegrity.json`.

Evidenze del prototipo: `/home/ivan-pc/.local/share/divinium-verification/mari-ermi-foliage-shrub-20261201/evidence/`. Il controllo della distribuzione successiva e documentato nel [montaggio r18](Mari_Ermi_18_Montaggio.md). I rapporti nativi, Unity, le immagini e il confronto di integrita dei file sono conservati fuori dalla cache del browser.
