# Stile comune degli sprite overworld

## Fonte corrente - 20 ottobre 2026

Usare `outputs/LEGGIMI.md` nel workspace artistico e i pacchetti
`Ripartenza_JRPG_2026_10_*`, non i vecchi studi del 6-7 ottobre.
L'autore autorizza ora la loro integrazione nel progetto. La direzione resta
2.5D: personaggi 2D, ambienti low-poly 3D con texture pixel. Il pilota Kaelo 3D
non appartiene alla produzione.

## Regole del cast attuale

- Base anatomica B condivisa, 3.25 teste; cranio di 16 pixel e corpo anatomico
  in piedi di 52 pixel. Costume, palette, accessori e ombre rendono l'identita.
- Cella 64x64 e contatto Y=59. Pivot Unity (32,4), equivalente all'asse centrale
  x=31.5 della griglia dei pixel. 32 pixel/unita, nessuna riscalatura degli sprite.
- Alpha 0/255, filtro Point, niente compressione, mipmap o interpolazione.
- Cardinali fronte/retro/destra/sinistra; diagonali basso-destra/basso-sinistra/
  alto-destra/alto-sinistra. Le walk hanno tre fasi, sequenza 1-2-3-2.
- Anche Kaelo e a mani libere nel nuovo set. Jonah senza scudo/spada; Arua
  senza mazza/scudo; Silar senza bastone/filo; Tiria senza corda/bastone.
  Accessori effettivamente presenti restano nei lati disegnati, senza flip.
- Non allargare o schiacciare le immagini per simulare le corporature; non
  cambiare anatomia, colori o stati di gioco per adattarli a un vecchio sprite.
- Cleito usa ora il proprio set completo: otto idle, 24 celle walk, 52 azioni
  comuni e 144 pose narrative uniche. Nessun frame derivato artificialmente
  dalle altre viste o da un altro personaggio.
- Dove manca la grafica dedicata usare il manichino B condiviso, con gli stessi
  64x64, pivot e scala. Non duplicarlo per ciascun NPC, non adattare l'anatomia
  CANON dei nemici al placeholder e non sostituire i collider con quelli dell'art.

## Presentazione nel mondo 3D - 22 ottobre 2026

Materiale condiviso `Assets/Materials/Characters/WorldSprite.mat`: i pixel
originali ricevono luce e ombre dell'ambiente, con una soglia minima di
leggibilita. Nessun ridisegno dei PNG, normal map artificiale o volume 3D;
le ombre gia dipinte rimangono parte dello sprite. Alpha e pass di profondita
ritagliati evitano rettangoli opachi intorno al personaggio.

I personaggi restano verticali rispetto al terreno: il billboard segue solo
la rotazione orizzontale della camera. Non inclinare il corpo verso la grata
o gli altri ostacoli, oltre il collider. Per inquadrature che lo richiedono,
`Align To Camera Pitch` sul presenter riabilita l'allineamento completo;
non inclina il corpo fisico o l'ombra di contatto.

`CharacterGroundShadow` proietta un'ombra ellittica a gradini sul terreno;
quad e materiale sono separati dall'art, senza collider o nuove shadow map.
Dimensioni e mask si regolano sul componente, tinta/opacita nel materiale
`GroundShadow.mat`. Si nasconde sul vuoto, col personaggio nascosto o con
l'opzione Ombre disattivata; il billboard non deve inclinarla.

I corpi sono collider 3D sul carrier, separati dai trigger di interazione,
mai forme 2D derivate dai pixel. I doppi puramente registici non aggiungono
collisioni. Quando un NPC avvia una conversazione si usa la vista cardinale
piu vicina all'interlocutore; il movimento mantiene le otto direzioni.
La presentazione tecnica non rende definitivi i manichini delle guardie.

## Aggiornamenti e approvazione

Aggiornare gli stessi file e percorsi canonici, non moltiplicare le versioni.
Sorgenti Krita e tavole restano nel workspace artistico; il progetto contiene
solo celle runtime e manifest di provenienza. Le pose narrative importate non
implicano nuovi eventi o animazioni gia collegati alla storia. Verifica tecnica
e approvazione artistica sono distinte: conservare gli stati del registro esterno.

Per ogni futuro modello ambientale 3D mantenere un solo sorgente `.bbmodel` e
aggiornare gli stessi export/materiali/prefab. La cronologia e affidata a Git;
non creare copie v01/v02 dello stesso modello e non eliminare i modelli ambientali
gia collegati alle scene.
