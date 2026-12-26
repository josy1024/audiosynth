# AudioSynth — Rahmenbedingungen und langfristige Architektur

Stand: 2026-12-17, von Josef als P1.0b in die Phase-1-Pakete eingebaut
(nicht streichbar), Issue https://github.com/josy1024/audiosynth/issues/7.
Entscheidungen Q1–Q6 / D11–D16 stehen in `docs/specs/sound-recipe.md`. Zweck: Phase 1 so bauen, dass Phase 2, Play-
Ebenen, Import, Git-Nachladen und eventuell KI/MCP später andocken, ohne
Umbau und ohne dass die App zur DAW oder zum KI-Feed wird.

Muster und ihr Einsatzbereich: [ArchitectualDesignPatterns.md](ArchitectualDesignPatterns.md).

Kernsatz: Spielen ist der Kern. Alles andere ist Adapter.

---

## 1. Schichten, von innen nach außen

```text
Audio-Engine (Echtzeit, WASAPI, DSP, Limiter)
        ^
GrooveboxState (ein Zustand, Patterns, Stimmen, Mixer, Transport)
        ^
Parameter-Register (jeder Regler adressierbar, mit Bereich und Einheit)
        ^
ParameterWriter (setzen, anwenden)           <--  Rezept-Resolver
        ^                                            ^
UI-Ebenen (Spielen / Entdecken / Groovebox)     Rezept-Bibliothek
        ^                                            ^
Eingaben (Maus, Touch, Tastatur, MIDI,          Quellen: mitgeliefert,
später Sprache/KI/MCP als Adapter)              AppData, Git-Cache, Import
```

Regeln:
- Abhängigkeiten zeigen nur nach innen. Engine kennt keine UI, kein JSON,
  kein Netz. UI kennt keine DSP-Details.
- Kein Adapter, auch kein späterer KI- oder MCP-Adapter, schreibt direkt in
  die Engine. Alles geht über Register, `ParameterWriter` und den Resolver.
- Jede Schicht ist ohne die äußeren testbar. Engine und State ohne Fenster,
  Resolver ohne Audio.

## 2. Ein Zustand, viele Oberflächen

- `GrooveboxState` ist die einzige Wahrheit. Style-Leiste, Play-Ebene,
  Entdecken-Missionen und volle Groovebox sind Sichten auf denselben
  Zustand, nie Kopien. Ebenenwechsel verliert nichts.
- Das ist die Voraussetzung für den v0.4-GUI-Schnitt (KeyPlayerForm in
  Panels plus GrooveboxState) und sollte vor oder mit P1.4 stehen, nicht
  danach.
- Zustand ist serialisierbar und versioniert: Preset ist kompletter
  Zustand, Rezept ist erklärter Patch, Session ist Zustand plus Verlauf.
  Diese drei Begriffe nie vermischen.

## 3. Parameter-Register als Herzstück

Jeder musikalische Parameter bekommt eine stabile Adresse, zum Beispiel
`bass.filter.cutoff`, `drums.hat.decay`, `transport.bpm`, mit:
- Bereich, Standardwert, Einheit (Hz, ms, dB, BPM oder 0–1)
- einfacher Name für Kids und technischer Name für Beginner
- Capability, zu der er gehört (siehe Punkt 5)
- Markierung, ob er sicherheitsrelevant ist (Master)

Warum das die wichtigste Rahmenentscheidung ist:
- Rezepte, Presets, Undo, Mutate, Missionen, später MIDI-Learn, Sprache,
  KI und MCP sprechen alle dieselben Adressen. Ein System statt fünf.
- UI-Regler binden an Adressen, nicht an Engine-Interna. GUI-Umbau wird
  billig, neue Ebene wird eine neue Sicht.
- Erklärung wird automatisch: geänderte Adressen plus einfache Namen
  ergeben die Änderungsliste in der Vorschau-Karte.
- Von Jambot übernommen: Agent ist nur ein weiterer Nutzer desselben
  adressierbaren Systems, mit sichtbaren Tool-Chips.

## 4. Werte schreiben, Snapshot, Undo

Stand 2026-12-24 (Issue 153): Der erste Plan war ein Command je Änderung mit
eigenem Undo. Gebaut wurde Undo über ganze Zustände, das Command-Undo ist raus.

- `ParameterWriter` schreibt Werte begrenzt in den Zustand und gibt sie an
  Engine und Regler weiter. Das Echo eines im Code gesetzten Reglers zählt nicht.
- `UndoHistory` merkt sich ganze Zustände (D24): Regler, Patterns, Schalter.
  Undo und Redo stellen exakt wieder her, egal wer geändert hat.
- A/B-Vorschau: `RecipeApplier` merkt den Stand davor, `SoundHold` hält den
  eigenen Klang, damit Autosave und Undo nie den Probeklang erwischen.
- Audio-Thread bekommt nur fertige, lock-freie Parameteränderungen,
  nie JSON, nie Dateizugriff.

## 5. Capabilities statt Versionsnummern im Rezept

- App meldet Fähigkeiten (`acidCore, drums, chorus, reverb, noise, delay,
  highVox, fmMetal, micLoop, midiIn` …), Rezept meldet `requires`.
- Resolver entscheidet native / approx / reduced / blocked und schreibt den
  Bericht. Neue DSP-Bausteine in Phase 2 entfernen Fallbacks, ohne dass
  ein Rezept angefasst wird.
- Gleiche Logik für Hardware: kein Mikro, kein MIDI-Gerät, anderes
  Audiogerät sind fehlende Capabilities mit ehrlicher Meldung, kein Absturz.

## 6. Dateiformate: offen, versioniert, migrierbar

- Rezept-JSON ist öffentliches Format mit Schema im Repo (D14). Jede
  Formatänderung erhöht `recipeVersion` und bekommt eine Migration oder
  einen klaren Ablehnungsgrund. Alte eigene Rezepte in AppData müssen
  App-Updates überleben.
- Preset- und Session-Format genauso versionieren, getrennt vom Rezept.
- Golden Files in Tests: die 12 Style-Rezepte plus Beispiel-Presets laden
  in jeder Version, CI wacht darüber.
- Rezept ist Daten, nie Code. Keine Pfade, keine Geräte, keine Konten,
  kein Löschen im Schema. Das ist die Sicherheitsgrenze für Import und
  Git-Nachladen.

## 7. Sicherheit und Vertrauen als Architektur, nicht als Dialog

- Scale Lock und die Sperre für unsichere Kids-Rezepte sitzen im Apply-Pfad,
  nicht in der UI. Manipuliertes Rezept scheitert am selben Tor. MASTER gehört
  dem Spieler (D17), einen Lautstärke-Deckel gibt es seit D43 nicht mehr.
- Quellen sind gekennzeichnet: Mitgeliefert / Heruntergeladen / Eigenes.
  Fremde Rezepte durchlaufen Validierung, Vorschau und Undo wie eigene.
- Kein Konto, kein Server, keine Telemetrie als Standard. Netz nur für
  explizites Git-Nachladen, später nur für ausdrücklich freigeschaltete
  Adapter. Offline ist der Normalfall, nicht der Notfall.
- Mic bleibt lokal. Aufnahme verlässt das Gerät nur als bewusster Export.

## 8. Echtzeit und Robustheit

- Audio-Thread: keine Allokationen im heißen Pfad, kein Lock auf UI,
  kein Datei- oder Netz-Zugriff, Parameter über lock-freie Übergabe.
- Der Limiter sitzt in der Engine, unterhalb jeder UI.
- Gerätewechsel und Absturz-Wiederherstellung sind Engine-Aufgaben mit
  klarem Zustand danach: Session wird autosave-gesichert und beim Start
  angeboten, nie still verworfen.
- Startzeit und erster Ton sind Produktmerkmale: Ziel erster Sound in
  wenigen Sekunden, erster eigener Loop unter einer Minute, auch auf
  schwacher Familien-Hardware.

## 9. UI-Rahmen

- Drei Ebenen, ein Zustand: Spielen, Entdecken, Groovebox. Style-Leiste
  oben ist die erste sichtbare Stufe davon (D12), kein Wegwerf-Code.
- Große Ziele, Touch und Maus gleichwertig, 150 % Skalierung, dunkles
  Theme, Tastatur für alles Wichtige, sichtbarer Fokus.
- Sprache der Oberfläche getrennt von Rezeptsprache (D13): UI-Texte in
  Ressourcen, Rezepttexte im Rezept, Fallback-Reihenfolge festgelegt.
- Barrierefreiheit früh mitdenken: Kontrast, keine reine Farb-Codierung
  für Spuren, Regler auch per Tastatur und Zahleneingabe.

## 10. Test- und Qualitätsrahmen

- Unit-Tests für State, Register, Resolver, Migrationen. Golden Files für
  Rezepte und Presets. CI validiert jedes Rezept im Repo.
- DSP-Tests mit festen Eingaben und Toleranzen, damit Phase-2-Bausteine
  den Klang nicht unbemerkt verändern.
- Akzeptanztests aus der Spec als Checkliste je Release, inklusive
  Kids-Test von Hand. Automatik ersetzt den nicht.
- Jede Spec hat Status (grilling / ready / done), Grill-Log mit
  Entscheidungen und offene Fragen. Entscheidungen stehen im Repo, nicht
  nur im Chat.

## 11. Repo- und Release-Rahmen

- `recipes/` im Root (D11), Specs in `docs/specs/`, Entscheidungen in den
  Specs, CHANGELOG je Release, Roadmap als einzige Reihenfolge-Wahrheit.
- Release-Artefakt enthält mitgelieferte Rezepte; Git-Nachladen ist
  Zusatz, nie Voraussetzung.
- Lizenz und Beitragsregeln klären, bevor Community-Rezepte kommen:
  wer darf Rezepte einreichen, welche Prüfung, welche Namensrechte.
  Bis dahin nur eigene und mitgelieferte Rezepte.
- **Quellordner (#96, josy 2026-12-20: "Keep namespaces"):** der Code liegt in
  `audiosynth/Audio/` (Klang, Stimmen, Mixer, Geräte, Mikrofon), `audiosynth/UI/`
  (Fenster, Knöpfe, Anzeigen) und `audiosynth/Core/` (Zustand, Register, Rezepte,
  Undo, fensterfreie Panel-Logik). Die Namespaces bleiben `audiosynth` und
  `audiosynth.Core`, egal in welchem Ordner eine Datei liegt: Verschieben ändert
  keinen Code.

## 12. Bewusste Nicht-Ziele als Rahmen

- Keine DAW: keine Piano Roll, keine Timeline, keine Spur-Automation.
- Kein KI-Zwang, kein Feed fertiger Ergebnisse, keine Punkte-Jagd (D15).
- Kein Konto, kein Cloud-Zwang, keine Werbung, keine Telemetrie.
- Kein Plugin-Host, keine fremden DSP-Plugins. Eigene Bausteine, ehrliche
  Capabilities.
- Plattform: Windows zuerst, aber Engine, State, Register und Resolver
  ohne WinForms-Abhängigkeit, damit ein späterer Port möglich bleibt,
  ohne ihn jetzt zu versprechen.

---

## Was davon jetzt entschieden werden muss, was später darf

Jetzt, vor P1.1/P1.4, weil es sonst Umbau kostet:
1. GrooveboxState als einzige Wahrheit, getrennt von der Form.
2. Parameter-Register mit stabilen Adressen als Bindung für UI und Rezepte.
3. Undo über ganze Zustände, Werte nur über `ParameterWriter` (siehe Punkt 4).
4. Capability-Set und Resolver-Grenze.
5. Format-Versionierung und Golden Files ab dem ersten gespeicherten Rezept.

Später, ohne Umbau möglich:
- Play- und Entdecken-Ebenen, Missionen
- MIDI-Eingang und MIDI-Learn über dieselben Adressen
- Capture & Share: WAV, Stems, MIDI-Export, Projektdatei
- Sprache, Text-KI, MCP als Adapter über Register und Rezept-JSON
- Community-Rezepte mit Prüfung, Publish/Remix mit Abstammung
- Weiterer Plattform-Port der UI

## Einordnung in die Arbeitspakete

- Neuer Rahmen-Schritt P1.0b vor P1.1: State, Register und Schreib-Grenze
  als dünne Schicht festlegen, auch wenn erst wenige Parameter darüber
  laufen. Lieber zehn Adressen sauber als hundert direkt verdrahtet.
- P1.4 Apply-Pfad schreibt über `ParameterWriter`, nicht direkt in den Zustand.
- P1.5 Style-Leiste bindet an Register und `ParameterWriter`, damit die spätere
  Play-Ebene dieselbe Bibliothek und denselben Zustand nutzt.
