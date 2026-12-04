# Mari Ermi - palizzata e lampione integri

1 dicembre 2026. I due modelli madre sono stati approvati dall'autore, come il cespuglio a fogliame; le loro geometrie restano invariate. Il 2 dicembre sono approvati anche danni e distribuzione dello [studio r18](Mari_Ermi_Allestimento_18.md), ora [montati nel villaggio](Mari_Ermi_18_Montaggio.md).

## Palizzata

`MariErmiPalisadeIntact`: campata modulare di circa 3,5 metri, con nove pali intermedi appuntiti e due montanti di estremita. Altezza fuori terra di circa 1,9-2,1 metri, traverse sul retro, chiodi e staffe. La lieve irregolarita delle altezze e voluta; non sono presenti rotture, pali mancanti o elementi crollati. Il piede entra nel terreno per 12 centimetri.

Le parti native sono separate e nominate per ricavare in seguito le versioni spezzate senza ridisegnare il modello. Nessuna collocazione perimetrale e nessuna nuova barriera di gameplay sono introdotte ora.

## Lampione

`MariErmiOilLanternPostIntact`: palo ottagonale in legno, alto circa 2,95 metri fuori terra, con piede e collari in ferro, braccio controventato, gancio e lanterna a olio sospesa. La lanterna ha cappello antipioggia, telaio, vetri, cerniera, chiusura, serbatoio e stoppino.

Il modello e spento: nessuna fiamma, nessun materiale emissivo e nessun componente Light nel prefab. `LightSocket` e un semplice riferimento geometrico per un'eventuale accensione successiva, non un sistema di attivazione gia implementato. I vetri hanno spessore e una trasparenza intenzionale; telaio e supporti sono invece chiusi e opachi.

Il materiale strutturale e quello gia usato per i dettagli del villaggio. La palette `MariErmiHousePalette.png` non cambia. Solo i vetri hanno un materiale dedicato URP, senza emissione e senza proiettare ombre opache.

## File e confronto

- Sorgenti nativi: `Assets/Art/Environment/Chapter01/MariErmi/Sources/`, `.bbmodel` modificabili e verificati dopo la riapertura in Blockbench.
- Esportazioni OBJ/MTL: cartella `Exports` nello stesso kit; prefab nella cartella `Proposals` dei prefab Mari Ermi.
- Manifesto: `VillageBoundaryProps.json`, con misure, palette e `placedInVillage: true`, `approved: true`, `brokenVariantsCreated: true`. Le quattro varianti sono registrate separatamente in `VillageBoundaryDamage.json`.
- Scena: `Assets/Scenes/Studies/MariErmiVillagePropsStudy.unity`.
- Menu: `DIVINIUM > Studies > Open Mari Ermi Palisade and Lantern`.

La scena di confronto rimane separata e non viene modificata dal montaggio r18. Il generatore con `--damage` produce solo i quattro nuovi modelli senza riscrivere gli integri. La sola riapertura conserva gli stati di approvazione e montaggio; `--update-design` li azzera quando cambia il design.

Generatore: `Tools/Art/create-mari-ermi-village-props.cjs`. Montaggio e acquisizioni: `MariErmiVillagePropsStudy.cs`. Controlli: `MariErmiVillagePropsTests.cs`.

## Collaudo

La verifica avviene nella copia Unity isolata, senza usare i salvataggi del progetto principale. L'audio e temporaneamente disabilitato solo nella copia per evitare il problema nativo FMOD gia noto, poi ripristinato a collaudo terminato; le impostazioni del progetto principale rimangono invariate.

Controlli su riapertura nativa, geometrie chiuse, palette originale, proporzioni, trasparenza limitata ai vetri, assenza di emissione e sorgenti luminose e separazione dalla scena di campagna. Acquisizioni a 640, 1920 e 3440 pixel, viste anteriori/posteriori, dettaglio della lanterna spenta e confronto dei pixel con ciascun modello temporaneamente nascosto.

Esito conclusivo: 13/13 test Edit Mode superati (quattro dei nuovi modelli, quattro del cespuglio e cinque del paesaggio), passaggio Play Mode superato con dieci acquisizioni, riapertura nativa verificata per entrambi i modelli. Rapporti: `NativeModels.json`, `EditMode.xml`, `UnityPlayModeFinal.log`, `PropsPlayMode.json` e `IntegrationIntegrity.json`.

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/mari-ermi-village-props-20261201/evidence/`, fuori dalla cache del browser. I rapporti nativi, Unity, le immagini e il confronto finale dei file sono conservati qui.
