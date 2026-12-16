# DIVINIUM: SHARDANA

Gioco di ruolo narrativo in 2.5D, con personaggi in pixel art, ambienti 3D e
combattimenti a turni. Il mondo e i luoghi reinterpretano il Sinis e la
Sardegna in un'ambientazione fantasy originale.

La consegna universitaria comprende **il Capitolo I**, dal prologo alla
conclusione di Sa domu, alla partenza da Mari Ermi e ai titoli di coda.
Questo repository contiene il progetto Unity, non la campagna completa.

## Contenuti

- Prologo, celle e Arena della Concordia, con dialoghi e sequenze narrative.
- Le Vene: esplorazione, abilità ambientali di Kaelo e Jonah, meccanismi,
  bauli, incontri obbligatori e facoltativi e colonia dei Limarra.
- Riva e panorama di Atlantide, villaggio abbandonato di Mari Ermi e Sa domu.
- Combattimento a turni, party attivo e riserve, sostituzioni in battaglia,
  esperienza condivisa; livello 100 come tetto opzionale, non obbligo del C1.
- Diario, inventario, mappa/minimappa, negozi, salvataggi e recupero dopo la
  sconfitta. La presenza di dati dei capitoli futuri non li rende giocabili.
- Italiano e inglese, controlli configurabili e opzioni audio, video e
  accessibilità. Cursore del mouse di sistema.

Atlantide è un fondale tridimensionale: **non è esplorabile in questa alfa**.
I percorsi verso Salinas de Putzu Idu e Memòria de Maimoni conservano le
chiusure previste per il primo capitolo.

## Giocare

**[Scarica il Capitolo I - Alpha 0.1.0](https://github.com/Civan04/DIVINIUM-Shardana/releases/tag/v0.1.0-alpha.1)**

La prerelease contiene due pacchetti separati per **Windows x86_64** e
**Linux x86_64**. Non serve installare Unity. macOS non è incluso.

| Sistema | Download | Avvio dopo l'estrazione |
| --- | --- | --- |
| Windows 64 bit | [Archivio ZIP](https://github.com/Civan04/DIVINIUM-Shardana/releases/download/v0.1.0-alpha.1/DIVINIUM_Shardana-0.1.0-alpha.1-windows-x86_64.zip) | `DIVINIUM_Shardana.exe` |
| Linux 64 bit | [Archivio tar.gz](https://github.com/Civan04/DIVINIUM-Shardana/releases/download/v0.1.0-alpha.1/DIVINIUM_Shardana-0.1.0-alpha.1-linux-x86_64.tar.gz) | `./DIVINIUM_Shardana.x86_64` |

Scaricare il pacchetto del proprio sistema dagli allegati della release,
non **Source code (zip/tar.gz)**. Estrarre tutta la cartella e conservare
insieme eseguibile, cartella `_Data` e librerie. Su Linux, se necessario:
`chmod +x DIVINIUM_Shardana.x86_64`.

Per controllare i download sono disponibili
[SHA256SUMS-Linux.txt](https://github.com/Civan04/DIVINIUM-Shardana/releases/download/v0.1.0-alpha.1/SHA256SUMS-Linux.txt)
e [SHA256SUMS-Windows.txt](https://github.com/Civan04/DIVINIUM-Shardana/releases/download/v0.1.0-alpha.1/SHA256SUMS-Windows.txt).
Su Linux: `sha256sum -c SHA256SUMS-Linux.txt`. Su Windows, PowerShell:
`Get-FileHash .\DIVINIUM_Shardana-0.1.0-alpha.1-windows-x86_64.zip -Algorithm SHA256`;
confrontare il risultato con il file dei checksum Windows.
Le [note della versione](Docs/Releases/v0.1.0-alpha.1.md) riportano contenuti,
prove e limiti noti. È un'alfa per valutazione e playtest, non una versione finale.

Le build e gli archivi restano esclusi dalla cronologia Git e sono distribuiti
come allegati delle release. Clonare il repository scarica i sorgenti, non
un eseguibile. Le build locali correnti sono in
`Builds/DIVINIUM_Shardana-0.1.0-alpha.1-linux-x86_64/`
e `Builds/DIVINIUM_Shardana-0.1.0-alpha.1-windows-x86_64/`.

Selezionare **Nuova partita** dal menu. Il capitolo termina con i titoli
e il ritorno al menu, senza aprire manualmente altre scene.

| Comando predefinito | Tastiera |
| --- | --- |
| Movimento | WASD o frecce |
| Corsa | Shift sinistro |
| Interazione | E |
| Ruota delle abilità | Q |
| Menu di gioco | Tab |
| Pausa | Esc |

Sono supportati anche mouse e gamepad. I binding correnti e i comandi dei
singoli pannelli sono nelle impostazioni e nelle indicazioni a schermo.

## Aprire il Progetto

1. Installare **Unity 6000.3.8f1** tramite Unity Hub; aggiungere il modulo
   Build Support della piattaforma per cui si vuole generare la build.
2. Clonare il repository e aprirne la cartella da Unity Hub.
3. Attendere l'importazione e il ripristino dei pacchetti definiti in
   `Packages/manifest.json` e `Packages/packages-lock.json`.
4. Aprire `Assets/Scenes/MainMenu.unity` e avviare Play.

Il repository usa **Git LFS** per immagini, modelli, font e audio. Installarlo
prima del clone e scaricare i contenuti LFS, non soltanto i file puntatore:

```bash
git lfs install
git clone https://github.com/Civan04/DIVINIUM-Shardana.git
cd DIVINIUM-Shardana
git lfs pull
```

I Build Settings contengono le sei scene di consegna: menu e cinque scene
del Capitolo I. `Studies`, `Art`, `CheatRoom` e le fixture sono strumenti
di sviluppo, non tappe della campagna.

## Struttura

| Cartella | Contenuto |
| --- | --- |
| `Assets/Scripts` | Sistemi runtime e logica di gioco |
| `Assets/Scenes/Story/Chapter01` | Scene del Capitolo I |
| `Assets/GameData` | Dati di personaggi e combattimenti |
| `Assets/Art/Characters` | Fotogrammi runtime e manifesti di provenienza |
| `Assets/Editor` | Strumenti Unity, importatori e test |
| `Assets/Localization` | Localizzazione |
| `Audio` | Sorgenti, partiture, approvazioni e provenienza audio |
| `Docs/Design` | Specifiche e rapporti di verifica |
| `Docs/Production/Nota_Operativa.md` | Stato corrente e storico |
| `Tools` | Importazione, generazione e verifica offline |

I sorgenti Krita sono nel workspace artistico separato. Gli importatori
copiano i PNG originali senza ridisegnarli o scalarli. I manifesti conservano
percorso sorgente e SHA-256; quel workspace non serve per eseguire il gioco.

## Verifiche e Limiti

I test EditMode si eseguono dalla finestra Unity Test Runner. Le verifiche
Play Mode e degli eseguibili sono descritte nei rapporti di produzione.
Le prove automatiche che ripristinano salvataggi richiedono un progetto e un
profilo isolati: non eseguirle sui salvataggi personali.

Il collaudo funzionale è documentato nel
[rapporto C1](Docs/Design/Territorio_1a1/Collaudo_Funzionale_34.md);
l'integrazione degli ultimi sprite e le verifiche di consegna nel
[rapporto r35](Docs/Design/Territorio_1a1/Integrazione_Sprite_35.md).
Le verifiche tecniche non sostituiscono l'approvazione artistica dell'autore
o una prova su altri computer e controller fisici. Il Regolatore è accettato
per questa consegna, con eventuali rifiniture rinviate.
Una chiusura isolata durante il collaudo non è stata riprodotta nelle prove
conclusive: la causa resta non identificata, non dichiarata risolta.
La revisione R37 include le correzioni successive alla prova dell'autore:
ottimizzazione dell'esterno, interazioni e sprite nelle Vene, transizioni e
diciture di Sa domu. I 99 test EditMode mirati sono superati. Resta un difetto
visivo noto: Jonah può apparire due volte durante la scena finale nella casa,
lasciato invariato su richiesta dell'autore.

## Crediti

Crediti e attribuzioni sono accessibili nel gioco dalle pagine già presenti
nel menu e nelle impostazioni. La build include anche la cartella `Licenses`.

Tra le risorse esterne: InteractiveStylizedWater e StylizedTrees (MIT),
InteractiveGrass (CC0), font Alegreya/Alegreya Sans SC (OFL), campioni FluidR3
ed effetti ambientali con le rispettive attribuzioni. Licenze e provenienza
sono conservate in `Assets/ThirdParty`, `Assets/Fonts` e `Audio`. La
documentazione descrive anche l'impiego di generazione assistita per alcuni
materiali di riferimento.

Le licenze delle risorse esterne restano distinte dai contenuti originali;
non viene concessa implicitamente una licenza generale su tutto il progetto.
