# Quattro Musiche E Presenza Di Jonah - r32

## Aggiornamento Dopo L'Ascolto

Il 5 dicembre 2026 l'autore ha approvato tutte e quattro le registrazioni:
"si approvo tutte e quattro le canzoni". L'approvazione e' registrata in
`Audio/ChapterOneFinaleR2/Approval.json`. L'integrazione dei brani,
loop/raccordi e mix e' stata poi completata nel progetto Unity con la r33:
vedere `Musiche_Finali_33.md`. La prossima build resta un passaggio separato.
La r32 gia' distribuita non cambia; le sezioni seguenti documentano lo stato
alla sua produzione, quando l'approvazione all'ascolto era ancora aperta.

## Direzioni Approvate

Il 5 dicembre 2026 l'autore ha approvato le quattro definizioni narrative e
strumentali, quindi ha richiesto la creazione delle composizioni e la
correzione di Jonah durante il gioco libero nella casa.

I nuovi brani sono in `Audio/ChapterOneFinaleR2/`. Sono quattro composizioni
indipendenti, non riarrangiamenti della medesima frase o del tema delle Vene:

- Riva, **Al di la' delle mura**: 1:36, 4/4 a 64 BPM; corno, archi e velo
  corale senza parole. Sollievo e grandezza di Atlantide ancora minacciosa.
- Mari Ermi, **Le case e il vento**: 1:56, 6/4 a 72 BPM; flauto, arpa e
  fagotto rari. Tracce di vita passata e curiosita', non orrore.
- Sa domu, **Un posto per stanotte**: 1:15, 3/4 a 84 BPM; chitarra classica,
  violoncello e una risposta di viola. Calore e fiducia ancora fragile.
- Partenza e titoli, **La strada di domani**: 1:35, 4/4 a 108 BPM;
  clarinetto, archi, chitarra, basso e percussioni leggere. Il capitolo
  termina, il viaggio continua.

Nessun pianoforte, nessun motivo che riveli l'identita' di Jonah. Ogni
brano ha MIDI multitraccia modificabile, eventi in `Score.json`, master FLAC,
MP3 completo per l'ascolto e rapporto tecnico con gli hash. Il timbro proviene
dal banco FluidR3 GM MIT gia' installato; fonte e licenza sono documentate.
Le copie per l'ascolto derivano dai medesimi master senza un secondo guadagno.

Questi file **non sono ancora assegnati alle scene**: sono da approvare
all'ascolto. La durata del brano non forza la durata del dialogo o della
cutscene. Per la riva sono segnate le sezioni dialogo, avvicinamento, logo
e nero; raccordi adattivi e loop runtime saranno finalizzati dopo l'ascolto.
Le musiche precedentemente approvate restano invariate e le quattro proposte
precedenti restano respinte. La build r32 non contiene le nuove proposte.

## Jonah Nella Casa

La causa della scomparsa era visiva: esistevano attori per allestimento,
sera e mattino, ma nessuna presenza ordinaria attiva. Non era una perdita
del membro del party.

`ShelterCompanionPresence` mostra ora Jonah in piedi accanto al tavolo,
nella posizione fissa `(4.95, 0.015, 1.25)`, usando lo sprite idle esistente.
Un piccolo collider impedisce di attraversarlo; il passaggio resta libero.
Non viene creato un follower interno, un nuovo dialogo o un nuovo marker NPC.

La presenza si nasconde durante caricamenti, ripristino, slideshow,
allestimento e quando e' visibile un attore narrativo di Jonah. Ritorna
nel gioco libero e dopo un ricaricamento. Il party ne determina la
disponibilita'; la presentazione non scrive salvataggi, flag o ricompense.
All'esterno resta il sistema di seguito esistente.

## Verifiche

- 347/347 test EditMode mirati superati.
- Prova GPU post-Vene fino al ritorno al menu superata: presenza dopo
  scoperta e allestimento, esclusione durante la sera, presenza dopo il
  mattino e il ricaricamento, posizione ferma mentre Kaelo cammina.
- Catture reali controllate per piedi, tavolo, visibilita' e passaggio.
- Nove test Python superati: frasi melodiche indipendenti, MIDI con rilasci
  bilanciati e senza note sovrapposte sulla medesima chiave, master senza
  clipping, decodifica e corrispondenza del livello delle copie MP3;
  regressioni di musiche respinte e ambienti gia' integrati comprese.
- Integrazione identica alla copia collaudata, nessun nuovo GUID duplicato,
  nessuna rimozione; Packages e ProjectSettings preservati.
- Build Linux r32 riuscita: sei scene, zero errori e quattro avvisi shader
  preesistenti. Avvio normale per 20 secondi senza eccezioni, interrotto
  intenzionalmente tramite timeout; audio del menu presente. Non e' una
  nuova partita integrale del capitolo nello standalone.

Evidenze: `~/.local/share/divinium-verification/music-shelter-r32-20261205/`.
La build precedente e i suoi salvataggi non sono sovrascritti. Nessun commit
o push viene effettuato in questo pacchetto. L'approvazione musicale artistica
rimane all'autore, non viene dedotta dai test tecnici.
