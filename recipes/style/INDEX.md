# 12 Style-Rezepte

Reihenfolge wie auf den Style-Knöpfen: erst Kids und Staunen, dann Beginner und Groove.
Alle Rezepte sind Sound Recipe v1, offline nutzbar, mit Erklärung und Undo-Snapshot beim Übernehmen.

| Rezept | Für | BPM | Lernfokus | Braucht | Datei |
|---|---|---|---|---|---|
| Regenbogen Hüpfen | kids | 118 | Tonleiter ohne falsche Töne, Oktav-Hüpfer | acidCore, drums, reverb | `regenbogen-huepfen.json` |
| Dino Stampfen | kids | 82 | Tief und schwer: Grundton, Sub, Pausen | acidCore, drums, reverb | `dino-stampfen.json` |
| Regen auf Blechdach | kids | 96 | Noise als Natursound, Tropfen als Töne | acidCore, drums, highVox, noise, reverb | `regen-auf-blechdach.json` |
| Wald am Morgen | kids | 92 | Zwei Stimmen: Bass plus Zwitschern | acidCore, drums, highVox, chords, noise, reverb | `wald-morgen.json` |
| Kirschblätter im Wind | kids | 72 | Langsam und weich: Attack, Release, Raum | acidCore, highVox, drums, chords, noise, chorus, delay, reverb | `cherry-blossom-wind.json` |
| Unterwasser | kids | 76 | Filter: dumpf gegen hell, Chorus | acidCore, drums, chorus, reverb | `unterwasser.json` |
| Weltraum Schweben | kids | 84 | Echo/Delay und lange Töne | acidCore, drums, highVox, delay, reverb | `weltraum-schweben.json` |
| Feuerwerk | kids | 124 | Accents als Ereignisse, sichere Lautstärke | acidCore, drums, noise, fmMetal, delay, reverb | `feuerwerk.json` |
| Roboter aus Eisen | beginner | 112 | Klangfarbe: FM-Metall, Resonanz, Drive | acidCore, drums, noise, fmMetal, delay, reverb | `robot-iron.json` |
| Nachtzug | beginner | 108 | Rhythmus-Muster: Rattern und Gleichmäßigkeit | acidCore, drums, noise, delay, reverb | `nachtzug.json` |
| Disco Funk | beginner | 116 | Swing und Offbeat-Groove | acidCore, drums, chords, chorus, reverb | `disco-funk.json` |
| Classic Acid | beginner | 132 | Accent, Slide, Resonanz | acidCore, drums, delay, reverb | `classic-acid.json` |

## Hinweise

- `requires` zeigt ehrlich, welche Bausteine die App noch braucht (z. B. `noise`, `fmMetal`, `highVox`, `delay`, `reverb`). Bis dahin Fallback plus Meldung.
- Kids-Rezepte deckeln die Master-Lautstärke auf -12 dB und sperren die Tonleiter.
- Jedes Rezept erklärt seine Änderungen und gibt drei „Probier als Nächstes“-Tipps.
