# AudioSynth Sound Recipe — Phase 1 Arbeitspakete

Stand: 2026-12-17, nach Q1–Q6 (D11–D16). Spec: `docs/specs/sound-recipe.md`
im Repo-Patch, Status ready für Phase 1 und 2.

Leitplanken aus den Entscheidungen:
- Noten als Offset zum Grundton (Q1)
- `recipes/` im Repo-Root, Git-Nachladen in AppData-Cache, eigene Rezepte in
  `%AppData%/AudioSynth/recipes/` (Q2/D11)
- Style-Leiste oben, immer sichtbar, einklappbar (Q3/D12)
- Rezepttexte Deutsch zuerst (Q4/D13)
- Kein eingebauter Text-KI-Anbieter, offenes JSON extern generieren und
  importieren (Q5/D14)
- Raum für Kreativität, KI vielleicht gar nicht notwendig (D15)
- MCP später (Q6/D16)

Reihenfolge ist so geschnitten, dass nach P1.5 schon etwas Spielbares da ist
und jedes Paket einzeln mergebar bleibt. Architektur-Rahmen:
`docs/architecture-frame.md`, umgesetzt als P1.0b vor dem Rezept-Code.
Erste Issues: P1.0 https://github.com/josy1024/audiosynth/issues/6,
P1.0b https://github.com/josy1024/audiosynth/issues/7.

---

## P1.0 Patch ins Repo übernehmen + CI-Validierung
Größe: S · hängt ab von: nichts

Drin:
- `docs/specs/sound-recipe.md`, `recipes/sound-recipe.schema.json`,
  `recipes/style/*.json` + INDEX aus dem Patch übernehmen
- ROADMAP-Abschnitt aus `ROADMAP-PROPOSAL.md` von Hand einfügen
- CI-Test oder Skript: jede Datei in `recipes/style/` validiert gegen das Schema

Nicht drin: App-Code, CHANGELOG (erst wenn Phase-1-Code landet)

Fertig wenn: Repo enthält Spec und 12 valide Rezepte, CI ist grün, ein
absichtlich kaputtes Rezept macht CI rot.

## P1.0b Architektur-Rahmen: State, Parameter-Register, Commands
Größe: M · hängt ab von: P1.0

Drin:
- `GrooveboxState` als einzige Wahrheit, getrennt von der Form, serialisierbar
  und versioniert; Preset = kompletter Zustand, Rezept = erklärter Patch,
  Session = Zustand plus Verlauf, Begriffe nie vermischt
- Parameter-Register mit stabilen Adressen (z. B. `bass.filter.cutoff`,
  `transport.bpm`), Bereich, Standard, Einheit, einfachem und technischem
  Namen, Capability und Sicherheits-Markierung; erst die Parameter, die
  Phase 1 braucht, lieber zehn Adressen sauber als hundert direkt verdrahtet
- Commands als einziger Änderungsweg mit Name, vorher/nachher und Quelle,
  Snapshot und Undo; Audio-Thread bekommt nur lock-freie Parameterwerte,
  nie Commands, JSON oder Dateizugriff
- Capability-Set der App als Grenze für den Resolver in P1.3
- Format-Versionierung und Golden Files ab dem ersten gespeicherten Rezept
- Schichtenregel: Abhängigkeiten nur nach innen, Engine kennt keine UI,
  kein JSON, kein Netz; kein Adapter schreibt direkt in die Engine

Nicht drin: kompletter GUI-Umbau, alle Parameter migrieren, Play-/Entdecken-
Ebenen, MIDI-Learn, KI/MCP-Adapter

Fertig wenn: ein Regler der bestehenden UI läuft über Register und Command,
Undo stellt ihn exakt wieder her, State lässt sich ohne Fenster testen und
speichern/laden, und P1.1 bis P1.5 können auf diesen Grenzen bauen.


## P1.1 Rezept-Modell, Laden, Validieren
Größe: M · hängt ab von: P1.0, P1.0b

Drin:
- `SoundRecipe`-Modell in C# passend zum Schema, partielle Abschnitte
  (fehlend = unverändert lassen)
- JSON laden mit klaren Fehlermeldungen in einfacher Sprache
- Validierungsregeln: Strukturfehler ablehnen, Zahlenwerte clampen mit
  Warnung, Scale-Lock-Faltung mit Warnung
- Unit-Tests mit den 12 Style-Rezepten plus kaputten Varianten

Nicht drin: Anwenden auf den Zustand, UI

Fertig wenn: alle 12 Rezepte laden fehlerfrei, kaputte Dateien werden mit
verständlicher Meldung abgelehnt, Tests grün.

## P1.2 Rezept-Bibliothek: drei Quellen, eine Ansicht
Größe: M · hängt ab von: P1.1

Drin:
- Quellen nach D11: mitgeliefert (`recipes/`), eigene
  (`%AppData%/AudioSynth/recipes/`), Cache
  (`%AppData%/AudioSynth/recipes-cache/`, erst mal nur lesen)
- Merge bei gleicher `id`: Eigenes > Heruntergeladen > Mitgeliefert,
  Quelle wird mitgeführt (Mitgeliefert / Heruntergeladen / Eigenes)
- Kaputte oder ungültige Dateien überspringen mit Notiz, Rest läuft weiter
- Reihenfolge: Kids zuerst, dann Beginner, eigene danach

Nicht drin: Git-Download (P1.7), UI

Fertig wenn: Bibliothek liefert 12 mitgelieferte plus Test-Rezepte aus
AppData in richtiger Reihenfolge und mit Quelle, eine kaputte Datei bricht
nichts.

## P1.3 Resolver und Fallbacks
Größe: M · hängt ab von: P1.1

Drin:
- Capability-Set der App (`acidCore, noteLoop, micLoop, drums, chords,
  chorus` heute)
- Resolver erzeugt effektives Rezept plus Bericht: native / approx /
  reduced, blocked nur bei Sicherheit (Kids-Deckel, Scale Lock)
- Substitutionsregeln aus FALLBACKS.md: Reverb → Chorus + längeres Release,
  Delay → Pattern-Echo in freie Steps, Noise → Hat-/Clap-Ersatz,
  HIGH Vox → Pling-Stimme oder Pad, FM Metal → Square + Resonanz/Drive
- Berichtstexte zweistufig: einfach für Kids, technisch für Beginner
- Unit-Test je Substitutionsregel, Originalrezept bleibt unverändert

Nicht drin: neue DSP-Bausteine (Phase 2)

Fertig wenn: alle 12 Rezepte resolven ohne blocked, jede Substitution steht
im Bericht, Tests je Regel grün.

## P1.4 Apply-Pfad: Anwenden mit Vorschau-Zustand, Snapshot, Undo
Größe: L · hängt ab von: P1.3

Drin:
- Effektives Rezept über Commands auf den GrooveboxState anwenden (P1.0b),
  nicht direkt in Engine oder UI schreiben: Patterns, Stimmen, Mixer,
  Tempo, Tonart
- Snapshot vorher, Undo stellt exakt den vorigen Loop wieder her
- Start auf dem nächsten Takt, kein Knacken, kein Stopp
- Preserve-Regeln: Mic-Loop, Master-Lautstärke, Audiogerät, eigene Presets
  überleben jedes Apply, auch bei `replaceAll`
- Safety: Kids-Rezepte nie über −12 dB Master, nie aus der Tonleiter
- A/B-Zustand: Vorschau hörbar, ohne den echten Zustand zu verlieren

Nicht drin: Style-Leiste und Vorschau-Karte (P1.5)

Fertig wenn: per Test und von Hand, Rezept anwenden, A/B hörbar, Undo
exakt, Mic-Loop und Master überleben, Kids-Deckel hält auch bei
manipuliertem Rezept.

Meilenstein nach P1.4: Kern steht, nur die Oberfläche fehlt.

## P1.5 Style-Leiste und Vorschau-Karte
Größe: M · hängt ab von: P1.2, P1.4

Drin:
- Leiste oben, immer sichtbar, einklappbar (D12), große Knöpfe mit Name,
  Kids zuerst, dann Beginner, eigene Rezepte mit Quellen-Kennzeichen
- Klick startet Vorschau, Karte zeigt Titel, Zusammenfassung, Änderungen
  aus den Register-Adressen mit einfachen Namen, Substitutionen in
  einfacher Sprache, Probier-Tipps; Leiste bindet an Register und
  Commands, damit die spätere Play-Ebene dieselbe Bibliothek nutzt
- A/B-Umschalter, Übernehmen, Zurück; betroffene Regler markieren
- Leerer/eigener Start einen Klick entfernt (D15), kein Rezept-Zwang

Nicht drin: Play-/Entdecken-Ebenen, Missionen (später, gleiche Bibliothek)

Fertig wenn: Kind klickt, hört Vorschau in unter einer Sekunde, übernimmt
oder geht zurück, findet den Regler für schneller/tiefer/schärfer.

Meilenstein nach P1.5: Phase 1 spielbar und vorzeigbar.

## P1.6 JSON-Import und eigenes Rezept speichern
Größe: M · hängt ab von: P1.2, P1.5

Drin:
- Import per Datei, Einfügen von JSON-Text und Ablegen in AppData (D14)
- Import läuft durch dieselbe Validierung, Vorschau und Undo wie Style-Knöpfe
- Aktuellen Zustand als eigenes Rezept speichern (Titel plus Erklärung
  abfragen, Rest aus Zustand), landet in `%AppData%/AudioSynth/recipes/`
- Extern generierte Rezepte, zum Beispiel aus einem Chat, funktionieren
  ohne Codeänderung

Nicht drin: eingebaute Text-KI, MCP, Sprache (D14–D16)

Fertig wenn: ein extern erzeugtes Roboter-Rezept importiert, klingt, ist
editierbar; eigenes Rezept speichern, App neu starten, Rezept ist da.

## P1.7 Git-Nachladen der Rezept-Bibliothek
Größe: M · hängt ab von: P1.2

Drin:
- Expliziter Knopf „Neue Rezepte holen“ plus ruhiger Hinweis, wenn neue da
  sind, nie stiller Tausch mitten in der Session (D11)
- Raw-Dateien oder Release-Asset aus dem Git-Repo in den AppData-Cache,
  kein Git-Client am Zielrechner
- Validierung und Safety wie bei allen Quellen, kaputter Download wird
  übersprungen, mitgelieferte Bibliothek läuft offline weiter

Nicht drin: Community-Upload, Konto, Publish

Fertig wenn: neues Rezept im Repo erscheint nach Nachladen in der Leiste,
Offline-Start zeigt die mitgelieferten 12, kaputter Download ändert nichts.

## P1.8 Abschluss Phase 1: Test mit Kids, Doku, Changelog
Größe: S · hängt ab von: P1.5, P1.6, P1.7

Drin:
- Akzeptanz aus der Spec durchgehen: Vorschau unter einer Sekunde, A/B,
  nächster Takt, Undo exakt, Kids-Deckel, Substitutionen sichtbar,
  Preserve-Regeln
- Echter Test: Kind startet eigenen Loop in unter einer Minute und zeigt
  den Regler für schneller, tiefer, schärfer
- README-Positionierung anpassen (weg vom reinen Tongenerator, hin zu
  Draufklicken, Spielen, Verstehen)
- CHANGELOG-Eintrag unter `[Unreleased]`, Spec-Status auf Phase 1 done

Nicht drin: Phase-2-Bausteine (Reverb, Noise, Delay, HIGH, FM)

Fertig wenn: Akzeptanzliste abgehakt, Kids-Test bestanden oder ehrlich
notiert, was klemmt.

---

## Schnittlinien, falls es kleiner werden muss

- Kleinstes spielbares Phase 1: P1.0, P1.0b, P1.1 bis P1.5. P1.0b ist
  nicht streichbar, ohne Rahmen wird Phase 2 zum Umbau. Import, Git-Nachladen und
  Abschluss können folgen, ohne dass etwas weggeworfen wird.
- P1.7 kann jederzeit später kommen, Cache-Lesen in P1.2 hält die Tür offen.
- Phase 2 bleibt eigene Reihenfolge: Reverb, Noise-Lane, Delay,
  HIGH-Pling, FM-Metal. Jeder Baustein entfernt seinen Fallback und
  aktualisiert die Resolver-Tests aus P1.3.
