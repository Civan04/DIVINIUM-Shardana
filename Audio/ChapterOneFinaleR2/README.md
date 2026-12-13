# Quattro Composizioni Approvate

Le direzioni emotive e strumentali e, successivamente, tutte e quattro le
registrazioni sono approvate dall'autore il 5 dicembre 2026. I brani sono
integrati nelle scene di Unity con la revisione r33. La build r32 gia'
distribuita rimane invariata e non li contiene; la prossima build e il
collaudo integrale del capitolo sono passaggi separati.

| Contesto | Titolo | Identita' | Forma |
| --- | --- | --- | --- |
| Riva | Al di la' delle mura | Archi, corno e velo corale; sollievo e grandezza ancora minacciosa | 4/4, 64 BPM, 24 battute |
| Mari Ermi | Le case e il vento | Flauto, arpa e fagotto rari; curiosita' e vita passata, non orrore | 6/4, 72 BPM, 22 battute |
| Sa domu | Un posto per stanotte | Chitarra classica e violoncello; calore e fiducia fragile | 3/4, 84 BPM, 32 battute |
| Partenza e titoli | La strada di domani | Clarinetto, archi, chitarra, basso e percussioni leggere; il viaggio continua | 4/4, 108 BPM, 40 battute |

Ogni composizione ha melodie, armonie, ritmo e forma propri. Nessuna importa
le frasi dei quattro candidati respinti o la partitura delle Vene. Le riprese
interne a un brano sviluppano il suo tema, non quello degli altri contesti.
Il pianoforte non e' usato. Non ci sono richiami che rivelino l'identita'
nascosta di Jonah.

## File

Ogni sottocartella contiene un master MIDI multitraccia modificabile, gli
eventi della partitura in `Score.json`, un master FLAC stereo e un MP3 completo
per l'ascolto. `Render.json` registra durata, livelli, rilascio, hash e origine.
Il MP3 deriva direttamente dal FLAC: nessuna seconda normalizzazione o
trattamento diverso fra ascolto e master. Dopo il rilascio degli strumenti
restano sei secondi di coda; sfuma soltanto la fine della coda.

Si usa un banco strumentale piu' ampio rispetto ai precedenti otto timbri di
Furnace. La partitura rimane MIDI standard, non audio stampato senza sorgente.
`Sources.json` e `FluidR3-LICENSE.txt` documentano il banco MIT gia' installato;
non si duplicano i suoi 148 MB nel progetto. La licenza riguarda il banco,
non afferma che la composizione sia di Frank Wen.

## Riproduzione Del Render

Installare le dipendenze di `Tools/Audio/requirements-finale-r2.txt` in un
ambiente Python dedicato e disporre di libfluidsynth, FFmpeg e del SoundFont
con l'hash documentato. `Tools/Audio/build_finale_r2.py` crea le partiture e
i render senza modificare gli asset Unity; rifiuta di sovrascrivere i master.
`--render-existing` permette di renderizzare MIDI modificati in un editor,
senza rigenerarli. Gli output precedenti vanno conservati come revisioni
esplicite prima di un nuovo export.

## Integrazione Runtime r33

`Tools/Audio/export_finale_r2_runtime.py` deriva sei file da questi sorgenti
approvati e registra origine, hash, durata, livelli e raccordi in `Runtime.json`.
Non sovrascrive i master. Gli asset Unity sono in
`Assets/Audio/Music/ChapterOneFinaleR2/`, stereo PCM in streaming.

La riva ha quindici secondi introduttivi e una sezione dialogo di trenta
secondi ripetibile, programmata sull'orologio DSP. Quando inizia la regia
del titolo entra il segmento dell'apertura, non un nuovo brano. Nessuna
durata del dialogo o della cutscene viene forzata per seguire la musica.
Il dialogo usa le battute 4-12; la rivelazione parte dalla battuta 16.

Mari Ermi, Sa domu e titoli conservano le esecuzioni complete ai tempi
originali; le code di rilascio sono raccordate al ciclo successivo invece
di ripetere sei secondi di coda. Non vengono normalizzate note o sezioni.
Il tema di Sa domu entra dopo la preparazione, non nella casa in disordine.
I passaggi usano dissolvenze incrociate e il livello scende nei dialoghi.
Music e SFX restano controlli separati. La musica dei titoli non riparte
quando si carica il salvataggio di un capitolo gia' concluso.

Verificati 365 test EditMode mirati e undici test Python, inclusi i file
originali. La prova Editor con audio reale copre dialogo lungo e titolo,
villaggio, casa prima/dopo l'allestimento, titoli e salvataggio concluso;
loop in streaming e isolamento dei bus Music/SFX superati. Non e' una
nuova partita integrale del capitolo nello standalone.

I vecchi candidati restano respinti nella cartella storica. Nessun tema
precedentemente approvato viene cambiato.
