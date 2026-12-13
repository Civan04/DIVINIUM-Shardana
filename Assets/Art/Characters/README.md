# Sprite dei personaggi - set corrente

## Integrazione del Capitolo I - 13 dicembre 2026

L'autore autorizza l'integrazione dei nuovi sprite per la consegna; il
Regolatore viene accettato per questa versione senza altri ritocchi artistici.
`ChapterOneSpriteManifest.json` aggiunge 192 PNG originali e 18 profili:
Caliel, Chamuel, due guardie, sei varianti dei cittadini, pastore e pecora
separati, Limarra, Frazigu, baule chiuso/aperto, Regolatore e Pulsatore.
Il totale runtime, incluso il cast precedente, è di 1592 fotogrammi.

Le guardie hanno idle e camminate a otto direzioni; gli altri nuovi soggetti
soltanto idle. Guardie e guerriero dell'Ordalia condividono lo stesso set.
Il pubblico usa le varianti dei cittadini. Le creature sono collegate sia
all'esplorazione sia ai ritratti e ai profili di combattimento; la trasformazione
del mimic non aggiunge o ripete ricompense e si riconcilia con il salvataggio.

Regolatore e Pulsatore usano celle native 96x96 e pivot (48,4); gli altri
64x64 e pivot (32,4). Tutti rimangono a 32 pixel/unità, senza riscalatura
dell'art. I manichini restano per gli strumenti di sviluppo e come fallback,
non come aspetto dei personaggi e nemici effettivi del Capitolo I.
Il prototipo di cursore di Kaelo è respinto e rimosso; il gioco conserva il
cursore di sistema. Ritratti illustrativi/VN preesistenti non ridisegnati.

Sincronizzazione: `python3 Tools/Art/sync-chapter-one-sprites.py --source
/percorso/outputs` controlla senza scrivere; `--apply --project /progetto/isolato`
copia le celle. `ChapterOneSpriteIntegration.Build` configura e collega il
pacchetto nella copia di verifica, prima del trasferimento controllato.
Le sezioni seguenti documentano lo stato precedente del 20 ottobre.

Aggiornamento del 20 ottobre 2026 autorizzato dall'autore: sostituiti tutti i vecchi
sprite overworld, mantenuti ambienti 3D, UI, loghi, fondali e ritratti VN prototipo
separati. I nuovi PNG sono copiati esattamente dai frame della cartella artistica,
non ridisegnati, tagliati o ricampionati in questa integrazione.

| Personaggio | Frame | Profilo e prefab |
|---|---:|---|
| Kaelo | 228 | Player esistente, profilo conservato |
| Jonah | 228 | JonahOverworld esistente, profilo conservato |
| Arua | 228 | AruaOverworld, nuovo profilo |
| Silar | 228 | SilarOverworld, nuovo profilo |
| Tiria | 228 | TiriaOverworld, nuovo profilo |
| Cleito | 228 | CleitoOverworld, profilo completato |
| Manichino comune B | 32 | MannequinOverworld, placeholder condiviso |

Idle e walk a otto direzioni per tutti e sei i personaggi; walk 1-2-3-2.
Cleito comprende ora anche azioni comuni e pose narrative, con i medesimi limiti
di riproduzione descritti sotto. Nessun cambio al roster o reclutamento.
Totale: 1400 frame; le anteprime non sono asset runtime.

## Placeholder mancanti

Il manichino comune B originale (`Manichino_B_Base_Completa_v02`) fornisce otto
idle e 24 celle walk. Profilo `MannequinExplorationAnimations`, stessa griglia,
scala e pivot del cast; nessuna ricolorazione, arma o animazione inventata.
Undici visuali sostituiscono i corpi geometrici mancanti nella CheatRoom,
nell'Arena e nelle Vene. Sono temporanei, anche per i nemici non umanoidi:
non stabiliscono il loro design CANON. Personaggi con sprite dedicati conservati.

I renderer geometrici sono spenti, non rimossi insieme ai collider; visuali
sotto gli stessi attori, con disponibilita/sconfitta gestite dalla logica
esistente. Terminali e barriere con dialoghi non diventano personaggi.
Cinque ritratti UI mancanti usano il fronte del rispettivo personaggio; dodici
ritratti dei nemici usano il manichino. Ritratti gia assegnati e immagini
emotive/VN separati restano invariati.

Il manifest `SpriteImportManifest.json` elenca percorso corrente, sorgente, ruolo,
direzione/fase e SHA-256. Le 72 copie Kneel dei cutscene pack sono omesse perche
identiche alle azioni comuni. Formato: 64x64, trasparenza binaria, 32 pixel/unita,
pivot ai piedi (32,4), filtro Point, senza mipmap/compressione. I vecchi GUID usati
da scene/prefab restano validi; e cambiata l'immagine, non il collegamento.

## Limiti attuali

Il presenter esistente riproduce locomozione e singole pose di azione. Per queste
ultime e assegnata la fase significativa: Interaction 03, Pickup 03, Hurt 02,
Kneel 03. Tutte le altre fasi/pose narrative sono importate e disponibili
nell'Inspector, non automaticamente inserite nei dialoghi o nelle cutscene.
Alcuni blocchi esterni sono ancora da revisionare artisticamente: integrazione
tecnica non significa dichiararli definitivi.

## Aggiornamento

1. Modificare gli stessi file nel workspace artistico, senza versioni parallele.
2. `python3 Tools/Art/sync-character-sprites.py --source /percorso/outputs` verifica senza scrivere.
3. Aggiungere `--apply` per sincronizzare, poi eseguire `DIVINIUM > Art > Configure Current Character Sprite Sets` in Unity.
4. Per nuovi placeholder: `DIVINIUM > Art > Apply Mannequin To Missing Character Visuals`, con scene salvate. Non rimpiazza gli sprite dedicati gia assegnati.
5. Eseguire `CurrentCharacterSpriteTests`, `KaeloSpriteTests`, `JonahSpriteTests`, `CharacterPlaceholderTests` e smoke Play Mode.

Il sincronizzatore preserva i file precedenti soltanto in un backup esterno di
verifica, non in Assets. Non ricrea il vecchio PlayerPrototype. Originali Krita
e PNG sorgenti non vengono modificati.

## Modelli 3D

Personaggi 2D in mondo 3D. Nessun modello 3D di personaggio in produzione; il
generatore del pilota Kaelo e stato rimosso. Per ogni modello ambientale nuovo:
un solo sorgente canonico `.bbmodel`, aggiornato nello stesso percorso. Anche
export, materiali e prefab mantengono nomi/GUID stabili. La cronologia e Git,
non una serie di copie v01/v02; niente duplicazione dei modelli esistenti.
