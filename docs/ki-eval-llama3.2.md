# KI-Eval – Margeblick

Automatisch erzeugt durch den Live-Eval-Test (`MARGEBLICK_EVAL_LIVE=1`). Alle Werte sind gemessen, nichts ist geschätzt.

- **Datum (UTC):** 2026-12-29 18:37
- **Modell:** `llama3.2:latest` über Ollama (`http://127.0.0.1:11434`), Temperatur 0, JSON-Modus bei der Extraktion
- **Stichprobe:** 10 Mustertexte (9 Belege, 1 Fangtest ohne Beleg)
- **Laufzeit gesamt:** 13,9 s · Median pro Beleg: 1,3 s

## Beleg-Extraktion

| Kennzahl | Ergebnis |
| :--- | :--- |
| Strenger Treffer (alle Felder und Unklarheiten korrekt) | 4/9 = 44,4 % |
| Schema-konform (gültiges JSON nach Validator) | 9/9 = 100,0 % |
| Lieferant korrekt | 9/9 = 100,0 % |
| Datum korrekt | 8/9 = 88,9 % |
| Gesamtpreis korrekt | 8/9 = 88,9 % |
| Positionen korrekt (Beschreibung, Menge, Einzelpreis, Positionssumme) | 7/9 = 77,8 % |
| Unklarheiten korrekt | 4/9 = 44,4 % |
| Fangtest korrekt abgelehnt (kein Entwurf erfunden) | 1/1 = 100,0 % |
| **Gesamt (inkl. Fangtest)** | **5/10 = 50,0 %** |

### Einzelergebnisse

| Muster | Art | Schema | Lieferant | Datum | Summe | Positionen | Unklarheiten | Treffer | Dauer | Ergebnis |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 01-baumarkt-standard | Beleg | ja | ja | ja | ja | ja | ja | ja | 1,5 s | Baumarkt Nord GmbH · 2026-03-14 · 3 Pos. · Summe 102.00 · 0 Unklarheit(en) |
| 02-elektro-rechnung | Beleg | ja | ja | ja | ja | ja | ja | ja | 1,3 s | Elektro Grün GmbH · 2026-04-05 · 3 Pos. · Summe 114.50 · 0 Unklarheit(en) |
| 03-lieferschein-ohne-preise | Beleg | ja | ja | ja | ja | ja | ja | ja | 1,2 s | Sanitärbedarf Muster GmbH · 2026-03-21 · 3 Pos. · Summe – · 1 Unklarheit(en) |
| 04-fehlender-gesamtpreis | Beleg | ja | ja | ja | ja | ja | nein | nein | 1,3 s | Malerbedarf Alpen GmbH · 2026-03-27 · 3 Pos. · Summe – · 0 Unklarheit(en) |
| 05-rabatt | Beleg | ja | ja | ja | ja | nein | nein | nein | 1,3 s | Werkzeug Handel Muster e.U. · 2026-04-02 · 3 Pos. · Summe 214.70 · 1 Unklarheit(en) |
| 06-tippfehler | Beleg | ja | ja | ja | ja | ja | nein | nein | 1,0 s | Sanitärbedarf Muster GmbH · 2026-03-18 · 2 Pos. · Summe 88.00 · 0 Unklarheit(en) |
| 07-kassabon-kleinbetrag | Beleg | ja | ja | ja | nein | nein | nein | nein | 1,0 s | Baumarkt Nord GmbH · 2026-03-14 · 2 Pos. · Summe 10.00 · 1 Unklarheit(en) |
| 08-datum-mehrdeutig | Beleg | ja | ja | nein | ja | ja | nein | nein | 1,0 s | Elektro Grün GmbH · 2026-03-04 · 2 Pos. · Summe 60.60 · 0 Unklarheit(en) |
| 09-grossbetrag-mengen | Beleg | ja | ja | ja | ja | ja | ja | ja | 1,3 s | Elektro Grün GmbH · 2026-04-09 · 3 Pos. · Summe 279.60 · 0 Unklarheit(en) |
| 10-kein-beleg-fangtest | Fangtest | – | – | – | – | – | – | ja | 0,4 s | abgelehnt (Fallback) (Die KI-Antwort war kein gültiger Beleg-Entwurf und wurde verworfen (Es wurden keine Positionen erkannt.). Es wurde nichts gebucht.) |

Legende: „Strenger Treffer“ = Schema gültig, Lieferant, Datum, Gesamtpreis, alle Positionen und Unklarheiten korrekt. Beschreibungen werden ohne Groß-/Kleinschreibung und Satzzeichen verglichen; Einheiten werden nicht bewertet. Beim Fangtest zählt nur die Ablehnung (Fallback) als Treffer.

## Ampel-Erklärung (3 Demo-Baustellen)

| Baustelle | Ampel | Kostenquote | Quelle | Fakten-Guard | Dauer | Erklärung |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| PV-Anlage Neubau Ost | Grün | 53,1 % | Vorlage (Die KI-Antwort nannte die Ampelfarbe „Grün“ nicht.) | bestanden | 0,8 s | Grün: Die Kostenquote liegt bei 53,1 % (6.800,00 € von 12.800,00 € Budget). Das liegt höchstens bei 80,0 % – der Auftrag ist im Budget. Marge: 6.000,00 € (46,9 %). Personalkosten 2.600,00 €, Materialkosten 4.200,00 €. Gebucht sind 50 h von 120 h. |
| Badsanierung Huber | Gelb | 85,2 % | KI | bestanden | 0,8 s | Die Ampelfarbe ist Gelb, da das Budget fast verbraucht ist. Die Kostenquote beträgt 85,2 %. Die wichtigsten Kosten- und Margenzahlen sind die Personalkosten von 2.182,50 €, die Materialkosten von 1.650,00 € und die Marge von 667,50 €. Es sind keine Stunden über dem Plan, da die gebuchten Stunden (48,5 h) nicht höher sind als die geplanten Stunden (60 h). |
| Altbausanierung Elektro | Rot | 120,8 % | KI | bestanden | 1,0 s | Die Ampelfarbe ist Rot, da die Baustelle über Budget liegt. Die Kostenquote beträgt 120,8 %. Die wichtigsten Kosten- und Margenzahlen sind die Personalkosten von 2.976,00 €, die Materialkosten von 890,00 € und die Gesamtkosten von 3.866,00 €. Die Marge beträgt -666,00 € und die Margequote liegt bei -20,8 %. Die geplante Anzahl an Stunden lag bei 40, aber die tatsächlich gebuchten Stunden betragen 62 Stunden, was eine Überplanung um 22 Stunden darstellt. |

- **Vom Modell formuliert und vom Fakten-Guard akzeptiert:** 2/3
- **Faktenkonform (Guard bestanden, KI oder Vorlage):** 3/3

## Einordnung

- Die Stichprobe ist klein (10 Mustertexte, 3 Erklärungen). Sie ist ein Regressionstest und keine statistische Studie.
- Nicht gemessen: echte Papierbelege, Scans oder Bilder (v1 ist Text-Paste) und andere Sprachen als Deutsch.
- Der Fakten-Guard prüft, ob die Erklärung die Ampelfarbe nennt und keine Zahlen außerhalb der berechneten Kennzahlen enthält. Er prüft nicht die sprachliche Qualität.

## Reproduktion

```bash
MARGEBLICK_EVAL_LIVE=1 MARGEBLICK_AI_MODEL=llama3.2:latest dotnet test tests/Margeblick.Core.Tests/Margeblick.Core.Tests.csproj --filter "Category=LiveEval" --logger "console;verbosity=detailed"
```
