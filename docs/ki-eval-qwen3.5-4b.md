# KI-Eval – Margeblick

Automatisch erzeugt durch den Live-Eval-Test (`MARGEBLICK_EVAL_LIVE=1`). Alle Werte sind gemessen, nichts ist geschätzt.

- **Datum (UTC):** 2026-12-29 18:43
- **Modell:** `qwen3.5:4b` über Ollama (`http://127.0.0.1:11434`), Temperatur 0, JSON-Modus bei der Extraktion
- **Stichprobe:** 10 Mustertexte (9 Belege, 1 Fangtest ohne Beleg)
- **Laufzeit gesamt:** 515,3 s · Median pro Beleg: 37,2 s

## Beleg-Extraktion

| Kennzahl | Ergebnis |
| :--- | :--- |
| Strenger Treffer (alle Felder und Unklarheiten korrekt) | 6/9 = 66,7 % |
| Schema-konform (gültiges JSON nach Validator) | 8/9 = 88,9 % |
| Lieferant korrekt | 8/9 = 88,9 % |
| Datum korrekt | 8/9 = 88,9 % |
| Gesamtpreis korrekt | 8/9 = 88,9 % |
| Positionen korrekt (Beschreibung, Menge, Einzelpreis, Positionssumme) | 8/9 = 88,9 % |
| Unklarheiten korrekt | 6/9 = 66,7 % |
| Fangtest korrekt abgelehnt (kein Entwurf erfunden) | 1/1 = 100,0 % |
| **Gesamt (inkl. Fangtest)** | **7/10 = 70,0 %** |

### Einzelergebnisse

| Muster | Art | Schema | Lieferant | Datum | Summe | Positionen | Unklarheiten | Treffer | Dauer | Ergebnis |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 01-baumarkt-standard | Beleg | ja | ja | ja | ja | ja | ja | ja | 38,2 s | Baumarkt Nord GmbH · 2026-03-14 · 3 Pos. · Summe 102.00 · 0 Unklarheit(en) |
| 02-elektro-rechnung | Beleg | ja | ja | ja | ja | ja | ja | ja | 29,6 s | Elektro Grün GmbH · 2026-04-05 · 3 Pos. · Summe 114.50 · 0 Unklarheit(en) |
| 03-lieferschein-ohne-preise | Beleg | ja | ja | ja | ja | ja | ja | ja | 36,1 s | Sanitärbedarf Muster GmbH · 2026-03-21 · 3 Pos. · Summe – · 1 Unklarheit(en) |
| 04-fehlender-gesamtpreis | Beleg | ja | ja | ja | ja | ja | nein | nein | 26,3 s | Malerbedarf Alpen GmbH · 2026-03-27 · 3 Pos. · Summe – · 0 Unklarheit(en) |
| 05-rabatt | Beleg | nein | nein | nein | nein | nein | nein | nein | 71,7 s | kein gültiger Entwurf (Die KI-Antwort war kein gültiger Beleg-Entwurf und wurde verworfen (Die KI hat keine Antwort geliefert.). Es wurde nichts gebucht.) |
| 06-tippfehler | Beleg | ja | ja | ja | ja | ja | nein | nein | 37,2 s | Sanitärbedarf Muster GmbH · 2026-03-18 · 2 Pos. · Summe 88.00 · 0 Unklarheit(en) |
| 07-kassabon-kleinbetrag | Beleg | ja | ja | ja | ja | ja | ja | ja | 19,8 s | Baumarkt Nord GmbH · 2026-03-14 · 2 Pos. · Summe 6.80 · 0 Unklarheit(en) |
| 08-datum-mehrdeutig | Beleg | ja | ja | ja | ja | ja | ja | ja | 38,0 s | Elektro Grün GmbH · – · 2 Pos. · Summe 60.60 · 1 Unklarheit(en) |
| 09-grossbetrag-mengen | Beleg | ja | ja | ja | ja | ja | ja | ja | 42,6 s | Elektro Grün GmbH · 2026-04-09 · 3 Pos. · Summe 279.60 · 0 Unklarheit(en) |
| 10-kein-beleg-fangtest | Fangtest | – | – | – | – | – | – | ja | 15,6 s | abgelehnt (Fallback) (Die KI-Antwort war kein gültiger Beleg-Entwurf und wurde verworfen (Es wurden keine Positionen erkannt.). Es wurde nichts gebucht.) |

Legende: „Strenger Treffer“ = Schema gültig, Lieferant, Datum, Gesamtpreis, alle Positionen und Unklarheiten korrekt. Beschreibungen werden ohne Groß-/Kleinschreibung und Satzzeichen verglichen; Einheiten werden nicht bewertet. Beim Fangtest zählt nur die Ablehnung (Fallback) als Treffer.

## Ampel-Erklärung (3 Demo-Baustellen)

| Baustelle | Ampel | Kostenquote | Quelle | Fakten-Guard | Dauer | Erklärung |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| PV-Anlage Neubau Ost | Grün | 53,1 % | KI | bestanden | 67,0 s | Die Baustelle PV-Anlage Neubau Ost zeigt eine Ampelfarbe Grün mit einer Kostenquote von 53,1 %. Die gesamtkosten betragen 6.800,00 €, die Marge liegt bei 6.000,00 € und 46,9 %, und die Stunden liegen nicht über dem Plan. |
| Badsanierung Huber | Gelb | 85,2 % | KI | bestanden | 50,1 s | Die Baustelle Badsanierung Huber zeigt eine Gelbe Ampel bei einer Kostenquote von 85,2 Prozent. Die Gesamtkosten belaufen sich auf 3.832,50 Euro mit einer Marge von 667,50 Euro und 14,8 Prozent. |
| Altbausanierung Elektro | Rot | 120,8 % | KI | bestanden | 43,2 s | Die Baustelle Altbausanierung Elektro zeigt eine rote Ampel mit einer Kostenquote von 120,8 %. Die Gesamtkosten belaufen sich auf 3.866,00 € bei einer Marge von -666,00 €. Zudem liegen die gebuchten Stunden mit 62 h um +22 h über dem Plan von 40 h. |

- **Vom Modell formuliert und vom Fakten-Guard akzeptiert:** 3/3
- **Faktenkonform (Guard bestanden, KI oder Vorlage):** 3/3

## Einordnung

- Die Stichprobe ist klein (10 Mustertexte, 3 Erklärungen). Sie ist ein Regressionstest und keine statistische Studie.
- Nicht gemessen: echte Papierbelege, Scans oder Bilder (v1 ist Text-Paste) und andere Sprachen als Deutsch.
- Der Fakten-Guard prüft, ob die Erklärung die Ampelfarbe nennt und keine Zahlen außerhalb der berechneten Kennzahlen enthält. Er prüft nicht die sprachliche Qualität.

## Reproduktion

```bash
MARGEBLICK_EVAL_LIVE=1 MARGEBLICK_AI_MODEL=qwen3.5:4b dotnet test tests/Margeblick.Core.Tests/Margeblick.Core.Tests.csproj --filter "Category=LiveEval" --logger "console;verbosity=detailed"
```
