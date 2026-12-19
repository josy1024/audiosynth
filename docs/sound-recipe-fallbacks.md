# Fallbacks für fehlende Bausteine

Grundsatz: Ein Rezept wird nie still verstümmelt und nie ganz abgelehnt,
nur weil ein Baustein fehlt. Die App löst das Rezept gegen ihre Fähigkeiten
auf, zeigt die Ersetzungen in der Vorschau und spielt die beste verfügbare
Version. Das Original-Rezept bleibt unverändert gespeichert, damit es nach
einem App-Update automatisch voller klingt.

## Fähigkeits-Stufen

- `native`: Baustein vorhanden, Rezept klingt wie gedacht.
- `approx`: Ersatz klingt ähnlich, Identität bleibt erhalten.
- `reduced`: Schicht fehlt oder wird vereinfacht, Kern bleibt spielbar.
- `blocked`: Nur bei Sicherheit. Kann die App Kids-Lautstärke-Deckel oder
  Tonleiter-Sperre nicht garantieren, wird nicht angewendet. Alles andere
  ist nie blocked.

## Ablauf

1. App meldet ihre Fähigkeiten, z. B. `acidCore, drums, chords, chorus`.
2. Resolver vergleicht mit `requires` im Rezept.
3. Für jeden fehlenden Baustein erzeugt er ein effektives Rezept nach den
   Regeln unten, deterministisch und ohne Zufall ohne Seed.
4. Vorschau zeigt: Original-Erklärung plus Ersetzungen in einfacher Sprache,
   A/B gegen aktuellen Loop.
5. Übernahme mit Snapshot und Undo wie gehabt. Session merkt sich, welche
   Fallbacks aktiv waren, damit ein Update sie später ersetzen kann.

## Ersetzungsregeln

### reverb → approx *(bis Phase 2.1; seit #65 ist `reverb` nativ, der ROOM-Regler, kein Ersatz mehr)*
Chorus-Mix +0,15 (max. 0,5), Release der Stimmen ×1,5, Master −1 dB gegen
Matsch. Kids-Text: „Der Raum ist noch klein, der Sound bleibt näher bei dir.“
Beginner-Text: „Reverb fehlt, ersetzt durch Chorus und längere Release.“

### delay → approx (Pattern-Echo)
Noten werden als leisere Geister-Noten in freie Steps kopiert, nie über
bestehende Noten. Abstand: 1/16=1, 1/8=2, 3/16=3, 1/4=4, 3/8=6, 1/2=8 Steps.
Velocity = Original × Mix, bei Feedback über 0,4 ein zweites, noch leiseres
Echo. Accents werden bei Echos entfernt. Kein freier Step: Chorus wie bei
Reverb. Kids-Text: „Das Echo hüpft als leise Noten hinterher.“

### noise → approx je Typ
- `rain`: deterministisches Hat-Geister-Muster aus der Rezept-ID als Seed,
  Velocity skaliert mit `amount`. Tropfen bleiben hörbar.
- `metal`: Clap/Hat-Akzente auf den Accent-Steps des Basses, kurze helle
  Schläge statt Knistern.
- `wind` / `air`: Chorus an, sehr leise sparse Hats, Chords-Pad falls
  vorhanden. Bewegung (`movement`) entfällt, bis ein LFO da ist.
Kids-Text: „Wind und Regen machen wir vorerst mit leisen Trommel-Tropfen.“

### highVox → approx, sonst reduced *(bis #71; seit HIGH Vox D25 ist `highVox` nativ: Styles spielen ihre HIGH-Spur mit der Vox-Stimme)*
Stufe 1 (bevorzugt): HIGH-Spur spielt mit vorhandener Keys-/Pad-Stimme als
Sine oder Triangle, Harmonie und Vibrato aus, Vokal entfällt. Vögel, Tropfen
und Sterne bleiben da, nur weniger „singend“.
Stufe 2: HIGH-Spur stumm, Chords-Pad an bei −22 dB. Spur bleibt im Rezept
und in der Session erhalten, damit sie später aufwacht.
Kids-Text: „Die Sing-Stimme übt noch, die Töne plingen erst einmal.“

### fmMetal → approx
Waveform Square, Resonanz +0,15 (max. 0,95), Drive +0,2, Cutoff ×1,4,
Decay ×0,7. Klingt blechern-hart statt echt metallisch.
Kids-Text: „Eisen machen wir vorerst mit eckigen Tönen und viel Quietschen.“

### chorus → approx
Release ×1,2, Chords-Pad falls vorhanden. Kein Detune-Ersatz, ehrlich
reduced, wenn es die Identität trägt (z. B. Unterwasser ohne Chorus).

### chords → reduced
Akkord-Schicht entfällt. Optional Grundton und Quinte als leise Bass-Noten
in freie Steps, nur wenn die Basslinie sparse ist.

### drums ohne Velocity → approx
Velocity unter 0,25 = aus, darüber = an, über 0,8 = Accent bzw. lauter
Schlag, falls die Drum-Stimme das kann.

### acidCore fehlt (alte Version) → reduced
Noten und Gate spielen, Accent und Slide werden ignoriert und gemeldet.

### midiIn / micLoop → Eingang-Fallback
Computer-Tastatur statt MIDI-Keyboard, Pattern statt Mic-Loop. `preserve`
schützt einen vorhandenen Mic-Loop immer, auch ohne Mic-Fähigkeit.

## Stand heute gegen die 12 Style-Rezepte

Nativ vorhanden angenommen: `acidCore, noteLoop, micLoop, drums, chords, chorus`.
Fehlend: `reverb` in 12 von 12 Rezepten, `noise` 6, `delay` 6, `highVox` 4, `fmMetal` 2.

- Voll bis gut spielbar (nur Reverb-Ersatz): Dino Stampfen, Regenbogen
  Hüpfen, Disco Funk, Unterwasser
- Gut spielbar (Delay/Noise ersetzt): Classic Acid, Nachtzug
- Kern bleibt, Identität reduziert: Regen auf Blechdach, Wald am Morgen,
  Weltraum Schweben, Kirschblätter im Wind, Roboter aus Eisen, Feuerwerk

Kein Rezept ist blocked. Alle 12 sind heute schon klickbar und machen Spaß,
sie klingen nur noch nicht überall wie ihr Name.

## Baureihenfolge aus den Zahlen

1. Einfaches Ein-Regler-Reverb: hebt alle 12 Rezepte, auch wenn es erst
   später ein großes Hall-Gerät wird.
2. Noise-Spur mit Filter: hebt 6 Rezepte, trägt Regen, Wind, Metall, Luft.
   Ein Noise-Generator existiert im Code bereits als Wellenform.
3. Delay: hebt 6 Rezepte, Pattern-Echo überbrückt bis dahin gut.
4. HIGH-Spur erst als Sine-/Pling-Stimme, Formant-Vox danach: hebt 4
   Rezepte und ist kleiner als die volle Vox-Lane aus v0.4.1.
5. FM-Metall: nur 2 Rezepte, aber es ist die Identität vom Roboter.

## Resolver-Bericht (Beispiel)

```json
{
  "recipeId": "cherry-blossom-wind",
  "grade": "reduced",
  "substitutions": [
    {"capability": "highVox", "level": "approx", "rule": "high-sine", "messageKids": "Die Sing-Stimme übt noch, die Töne plingen erst einmal."},
    {"capability": "noise", "level": "approx", "rule": "wind-hats-chorus", "messageKids": "Wind machen wir vorerst mit leisen Tropfen."},
    {"capability": "delay", "level": "approx", "rule": "pattern-echo", "messageKids": "Das Echo hüpft als leise Noten hinterher."},
    {"capability": "reverb", "level": "approx", "rule": "chorus-release", "messageKids": "Der Raum ist noch klein."}
  ]
}
```

Der Bericht gehört zur Vorschau und Session, nicht ins Rezept. So bleibt das
Rezept die reine Absicht und die App ehrlich über ihre aktuelle Umsetzung.
