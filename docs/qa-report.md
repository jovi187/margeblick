# QA-Bericht – Margeblick MVP

Version 1.0 · 2026-12-25 · QA Agent
Gegenstand: `main` nach PR #12 (Commit `9d92f66`) · Durchführung auf Windows 11, .NET SDK 9.0.304, Node 24, Git Bash

## 1. Prüfumfang und Methode

Geprüft wurden:

1. Build und Unit-Tests (`dotnet build`, `dotnet test`).
2. Smoke-Tests der API und der statischen Auslieferung per `curl` gegen eine frische SQLite-Datenbank (End-to-End-Ablauf: Anlegen → Buchen → Ampelwechsel → Storno → Export → Reset).
3. Statische Prüfung von HTML, CSS und JavaScript.
4. Git- und Security-Scans (Lead-Dateien, Secrets, externe Ressourcen).
5. Prüfung der Ausschlussregeln an der lokalen Lead-Liste (`leads.md`) und den Entwürfen (`outreach-drafts.md`).

**Nicht geprüft (ehrliche Abgrenzung):** Die Oberfläche wurde **nicht in einem Browser gerendert oder gesichtet**. Es gibt keine Screenshots, keine Klick-Tests, keine Messung der Darstellung bei 360 px/768 px/Desktop und keine Prüfung der Druckansicht. Ebenso wurden keine E-Mails versendet oder getestet (Regel: kein Versand). Details unter Abschnitt 6.

## 2. Build und Unit-Tests

| Prüfung | Ergebnis |
| :--- | :--- |
| `dotnet build Margeblick.sln` | erfolgreich, **0 Warnungen, 0 Fehler** |
| `dotnet test Margeblick.sln` | **78 bestanden, 0 fehlgeschlagen, 0 übersprungen** (83 ms) |
| `node --check src/Margeblick.Api/wwwroot/js/app.js` | Syntax OK |

Zusammensetzung der Tests (`tests/Margeblick.Core.Tests`):

| Datei | Testmethoden | Inhalt |
| :--- | :--- | :--- |
| `MarginCalculatorTests.cs` | 18 (`[Fact]`/`[Theory]`) | Ampelgrenzen (80,0 Grün / 80,1 Gelb / 100,0 Gelb / 100,1 Rot), Rundung AwayFromZero, Marge € und %, Stundenabweichung, „Stunden über Plan“, Portfolio-Summen, Referenzbeispiel „Badsanierung Huber“ |
| `ValidationTests.cs` | 38 | Projekt- und Buchungsvalidierung (Pflichtfelder, Grenzen, Nachkommastellen, Komma/Punkt, verbotene Felder je Buchungsart) |
| `CsvExporterTests.cs` | 9 | Header, BOM, `;`, Dezimalkomma, CRLF, Quoting nach RFC 4180, Ampeltexte Grün/Gelb/Rot |

## 3. Smoke-Tests (End-to-End, `curl`)

Server: `MARGEBLICK_DB=data/qa.db dotnet run --project src/Margeblick.Api --no-build` auf `http://127.0.0.1:5080`.

### 3.1 Auslieferung und Landingpage

| Anfrage | Erwartet | Ergebnis |
| :--- | :--- | :--- |
| `GET /` | 200, `text/html`, Landingpage | 200, Titel „Margeblick – Sie sehen auf einen Blick, ob Ihr Auftrag Geld verdient“ |
| `GET /index.html` | 200 | 200 |
| `GET /app.html` | 200 | 200 |
| `GET /css/styles.css` | 200, `text/css` | 200 |
| `GET /js/app.js` | 200, `text/javascript` | 200 |
| `GET /api/health` | 200 `{"status":"ok"}` | 200 `{"status":"ok"}` |
| Landingpage-Inhalt | Preise 79 €, 109 €, 149 €, CTA, Hinweis „keine Zahlungsabwicklung“ | alle vorhanden |

### 3.2 Fachlicher Ablauf (frische DB)

Demo-Daten beim ersten Start: Altbausanierung Elektro **Rot 120,8 %** (−666,00 €), Badsanierung Huber **Gelb 85,2 %** (667,50 €), PV-Anlage Neubau Ost **Grün 53,1 %** (6.000,00 €); Summen: 3 Baustellen, Budget 20.500,00 €, Kosten 14.498,50 €, Marge 6.001,50 € (29,3 %).

Neue Baustelle „QA Testbaustelle“: Budget `"1000,50"` (Komma-Eingabe), 10 geplante Stunden, **ohne** Stundensatz → HTTP 201, Stundensatz **45,00 €/h** (Standard), Grün 0,0 %.

| Schritt | Erwartet | Ergebnis |
| :--- | :--- | :--- |
| 4 h Stunden (Lena) | 180,00 € Personal, Quote 18,0 %, Grün | Grün „Im Budget“, 18,0 %, Marge 820,50 € (82,0 %) |
| Material 630,50 € | Gesamtkosten 810,50 €, Quote 81,0 %, Gelb | Gelb „Budget fast verbraucht“, 81,0 %, Marge 190,00 € |
| + 4 h Stunden | 990,50 €, Quote 99,0 %, Gelb | Gelb, 99,0 %, Marge 10,00 € (1,0 %), 8,0 von 10 h |
| + 0,5 h Stunden | 1.013,00 €, Quote 101,2 %, Rot, Marge negativ | Rot „Über Budget“, 101,2 %, Marge −12,50 € (−1,2 %), 8,5 h |
| Buchung stornieren (`DELETE /api/entries/{id}`) | 204, Kennzahlen neu berechnet | 204; zweiter Aufruf 404; danach wieder Gelb 99,0 %, 8,0 h, Marge 10,00 € |
| Stunden über Plan (2 h auf 1 h geplant, Budget 100 €) | `overPlannedHours = true`, Gelb 90,0 % | Gelb 90,0 %, `overPlannedHours: true`, Abweichung +1,00 h |

### 3.3 Validierung und Fehlerfälle

| Fall | Erwartet | Ergebnis |
| :--- | :--- | :--- |
| `POST /api/projects` mit `{}` | 400 mit Feldfehlern | 400, `errors`: `name`, `budget`, `plannedHours` |
| Budget 0 | 400 | 400, „Angebots-Budget muss größer als 0 € sein.“ |
| Budget 10,123 (3 Nachkommastellen) | 400 | 400, „… darf höchstens 2 Nachkommastellen haben.“ |
| `GET /api/projects/999` | 404 | 404, „Baustelle 999 wurde nicht gefunden.“ |
| Stundenbuchung mit `hours: 25` | 400 | 400 |
| Stundenbuchung mit verbotenem Feld `amount` | 400 | 400 |
| Buchung auf unbekanntes Projekt | 404 | 404 |
| `GET /api/projects/999/export.csv` | 404 | 404 |

### 3.4 CSV-Export

| Prüfung | Ergebnis |
| :--- | :--- |
| Header `GET /api/projects/{id}/export.csv` | 200, `Content-Type: text/csv; charset=utf-8`, `Content-Disposition: attachment; filename=margeblick_qa-testbaustelle_2026-12-25.csv` |
| Kodierung | UTF-8-BOM vorhanden, Zeilenende CRLF |
| Datenzeile (Einzelprojekt) | `QA Testbaustelle;Testkunde;1000,50;10,00;45,00;8,00;360,00;630,50;990,50;10,00;10,00;1,0;Gelb;-2,00;2026-12-25` |
| `GET /api/export.csv` | 200, 5 Zeilen (Header + 4 Baustellen), Reihenfolge Rot, Gelb (QA), Gelb (Huber), Grün |
| Zeile „Ueberplan-Test“ | `…;10,00;10,00;10,0;Gelb;1,00;2026-12-25` |
| Spaltenkopf | exakt die 15 spezifizierten Spalten (siehe `docs/requirements.md` §6) |

### 3.5 Demo-Modus, Reset und Persistenz

| Prüfung | Ergebnis |
| :--- | :--- |
| `POST /api/demo/reset` (Demo aktiv) | 200; wieder 3 Demo-Baustellen (Rot 120,8 %, Gelb 85,2 %, Grün 53,1 %), Summen 3 / 20.500 € / 14.498,50 € / 6.001,50 € |
| Server-Neustart mit derselben DB (`qa.db`) | Daten weiterhin vorhanden (3 Demo-Baustellen nach Reset) → SQLite-Persistenz bestätigt |
| Demo deaktiviert (`MARGEBLICK_SEED_DEMO=0`, frische DB, Port 5081) | `GET /api/projects` → leere Liste, Summen 0 |
| `POST /api/demo/reset` bei deaktivierter Demo | **403**, „Demo-Reset ist nur im Demo-Modus erlaubt (MARGEBLICK_SEED_DEMO=0 ist gesetzt).“ |
| `POST /api/projects` bei deaktivierter Demo | 201 (Anlegen funktioniert ohne Demo-Daten) |

Die Smoke-Tests der Issues #3 und #4 (PR #9, PR #10) sind in den jeweiligen PR-Beschreibungen protokolliert und wurden hier nicht wiederholt, aber durch den Ablauf oben mit abgedeckt.

## 4. Statische Prüfung (HTML, CSS, JS)

| Prüfung | Ergebnis |
| :--- | :--- |
| HTML-Tag-Balance `index.html` | 0 ungeschlossene Tags, 0 Fehler, 12 IDs |
| HTML-Tag-Balance `app.html` | 0 ungeschlossene Tags, 0 Fehler, 38 IDs |
| Im JS referenzierte IDs (`$('#…')`) | 32 referenziert, **alle in `app.html` vorhanden** |
| CSS-Klammern `styles.css` | 288 `{` / 288 `}` – ausgeglichen |
| DOM-XSS: `innerHTML`, `insertAdjacentHTML`, `document.write`, `eval` in `app.js` | **keine Treffer** (nur `textContent`/DOM-API) |
| SQL: parametrisierte Werte | 17 Parameter-Bindungen in `SqliteRepository.cs`; String-Interpolation nur für konstante Spaltenlisten, nie für Nutzereingaben |
| `node --check app.js` | Syntax OK |

## 5. Ausschlussregeln, Lead-Daten und Security

| Prüfung | Ergebnis |
| :--- | :--- |
| `git ls-files \| grep -iE "leads\|outreach\|\.db$\|secret\|\.env"` | **leer** – keine Lead-/Outreach-Dateien, keine DB, keine Secrets im Repo (Prüfstand: 38 versionierte Dateien) |
| `git log --all --stat -- leads.md outreach-drafts.md` | **leer** – beide Dateien waren nie in der Git-Historie |
| `.gitignore` | `leads.md`, `outreach-drafts.md`, `.env*`, `*.db`, `data/`, `bin/`, `obj/` ignoriert |
| Secrets-Scan (`api_key\|secret\|password\|token\|ghp_\|sk-` inkl. Zuweisung) | keine Treffer außer Regeltext in `AGENTS.md` |
| Externe URLs in `src/Margeblick.Api/wwwroot` | **keine**; `index.html` lädt kein Skript, `app.html` nur lokales `js/app.js` |
| `../tulln-qr-projekt/kontakte.md` | am 2026-12-25 erneut geprüft: **Datei existiert nicht** → Abgleich weiterhin nicht möglich, hier dokumentiert |
| Tabu-/Geo-Begriffe im Repo (`Baumgartner`, `Michelhausen`, `Tulln`) | nur in Regel- und Konzeptdokumenten (`AGENTS.md`, `concept.md`, `tracker.md`) – gewollt; **kein Betriebs-/Kontaktdatensatz** |
| `leads.md` (lokal): PLZ 34xx / Niederösterreich | nur in der Regelzeile; alle 15 Betriebe in OÖ, Steiermark, Salzburg, Tirol, Kärnten |
| `leads.md` (lokal): Tabu-Name / Gastronomie | nur in Prüfvermerken; kein Betrieb heißt Baumgartner, keine Gastronomie/Hofläden |
| `leads.md` (lokal): Umfang | 14 Haupt-Leads (MB-01 … MB-14) + 1 Reserve (MB-R1); 14 E-Mail-Adressen manuell gegen Impressum/Kontaktseite gelesen |
| `outreach-drafts.md` (lokal): Kennzeichnung | 29 Fundstellen `[WARTE AUF FREIGABE]` (14 Entwürfe + Regeln); kein Versand, kein Follow-up-Plan |
| E-Mail-Versand | **keine E-Mail versendet, keine Follow-up-Mail geplant oder terminiert** |

## 6. Offene Punkte (nicht geprüft, ehrlich)

1. **Keine Browser-Sichtprüfung.** Landingpage und App wurden nie in einem Browser dargestellt. Ungeprüft sind damit: Layout bei 360 px / 768 px / Desktop, Kontraste, Touch-Ziele, Fokusführung, das Erfassungs-Formular (Schnellwahl, Stepper, Toast), das Aufklappen der Detailansicht, die Stornieren-Rückfrage, `localStorage` und die **Druckansicht** (`@media print`, `app.html?print=1`).
   - Manueller Check: `dotnet run --project src/Margeblick.Api` → `http://127.0.0.1:5080/` (Landingpage) und `http://127.0.0.1:5080/app.html` (App), idealerweise auch in der Handy-Ansicht (DevTools, 360 px) und mit Druckvorschau.
2. **QR-Blacklist nicht abgleichbar**, weil `../tulln-qr-projekt/kontakte.md` fehlt. Sobald die Datei vorliegt, müssen die 15 Betriebe erneut abgeglichen werden.
3. **Zustellbarkeit der Lead-E-Mails** nicht getestet (bewusst kein Versand). Vor der Erstansprache muss Jonas die Adressen selbst prüfen und die Entwürfe freigeben.
4. **Kein Login, keine Zahlungsabwicklung, kein Hosting** – bewusst nicht Teil des MVP (`docs/requirements.md` §1).

## 7. Fazit

Alle automatisiert prüfbaren Punkte sind bestanden: Build ohne Warnungen, 78 Unit-Tests grün, der vollständige End-to-End-Ablauf (Anlegen, Buchen, Ampel Grün → Gelb → Rot, Storno, CSV, Reset, Persistenz, Demo-aus-Fall 403) verhält sich wie spezifiziert, das Repo enthält keine Lead-Daten und keine Secrets.

**Einschränkung:** Die Oberfläche ist ungesehen. Vor einem Pilot mit echten Betrieben ist der manuelle Browser-Check aus Abschnitt 6 durchzuführen.

## 8. Nachtrag 2026-12-29 – KI-Ausbau (Branch `feature/ki-ausbau`, nicht committet)

Geprüft auf dem Klon von `main` (`322a76b`) mit .NET SDK 9.0.304, Ollama 0.40.26, Node 24:

| Prüfung | Ergebnis |
| :--- | :--- |
| `dotnet build Margeblick.sln -c Release` | 0 Warnungen, 0 Fehler |
| `dotnet test` | **170 bestanden, 0 fehlgeschlagen** (78 Kern + 92 KI/Eval) |
| `node --check src/Margeblick.Api/wwwroot/js/app.js` | Syntax OK |
| DOM-XSS: `innerHTML`, `insertAdjacentHTML`, `document.write`, `eval` in `app.js` | keine Treffer |
| Externe URLs in `wwwroot` | keine |
| Schema-Validierung | gültiges JSON → Entwurf; fehlende/ungültige Felder, unbekannte Felder, falsches Datum, zu viele Nachkommastellen, negative Mengen → abgelehnt |
| Fallback ohne Ollama (`OLLAMA_BASE_URL=http://127.0.0.1:9`) | `extract` → 422 „Das lokale KI-Modell ist nicht erreichbar …“, nichts gebucht; `explain` → 200, `source: "fallback"`, Text mit echten Kennzahlen (120,8 % / −666,00 €) |
| E2E Mock (`MARGEBLICK_AI_PROVIDER=mock`) | `extract` 200 ohne Buchung; `confirm` 201 (2 Materialbuchungen 49 € + 37 €, Rabattzeile −5 € übersprungen, Summe 86 €, Ampel Grün 8,6 %); leerer Entwurf 400; unbekannte Baustelle 404; `app.html` 200 |
| E2E echter Ollama (`llama3.2:latest`) | `POST /api/ai/receipts/extract` mit Muster 01 → 200, Entwurf 3 Positionen, Summe 102,00 €, `durationMs` ≈ 5,9 s (Modell geladen); `POST /api/ai/receipts/confirm` → 201, Buchungen in Detailansicht, Ampel neu berechnet |
| Live-Eval `llama3.2:latest` (10 Mustertexte + 3 Erklärungen) | 4/9 strenge Beleg-Treffer (44,4 %), 9/9 schema-konform, Lieferant 9/9, Datum 8/9, Summe 8/9, Positionen 7/9, Unklarheiten 4/9, Fangtest 1/1; Erklärungen 2/3 per KI akzeptiert, Fakten-Guard 3/3; Laufzeit 13,9 s → `docs/ki-eval-llama3.2.md` |
| Live-Eval `qwen3.5:4b` (Vergleichslauf) | 6/9 strenge Beleg-Treffer (66,7 %), 8/9 schema-konform (ein Rabattfall: leere Antwort → Fallback), Lieferant 8/9, Datum 8/9, Summe 8/9, Positionen 8/9, Unklarheiten 6/9, Fangtest 1/1; Erklärungen 3/3 per KI akzeptiert, Fakten-Guard 3/3; Laufzeit 515,3 s (Median 37,2 s/Beleg) → `docs/ki-eval-qwen3.5-4b.md` |
| `.gitignore` | `data/` → `/data/` korrigiert; `src/Margeblick.Api/Data/` ist jetzt versionierbar, `*.db` bleibt ignoriert |

**Nicht geprüft / ehrlich benannt:**

1. Die neue Ansicht „Beleg (KI)“, der Draft-Editor, der Button „Ampel erklären (KI)“ und die Quelle-Anzeige wurden **nicht im Browser** gesichtet (kein Screenshot, kein Klick-Test). Geprüft wurden nur HTTP-Antworten, `app.html`-Auslieferung (200) und JS-Syntax.
2. Die Eval-Stichprobe ist klein (10 Mustertexte, 3 Erklärungen) und kein Maß für echte Papierbelege, Scans oder andere Sprachen.
3. Der Fakten-Guard prüft Ampelfarbe, Länge und Zahlengrenzen, nicht die sprachliche Qualität.
4. Kein Commit, kein Push, kein PR – Branch `feature/ki-ausbau` bleibt lokal.
