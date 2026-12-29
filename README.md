![AI-assisted](https://img.shields.io/badge/%F0%9F%A4%96%20AI--assisted-KI--gest%C3%BCtzt-6e40c9?style=flat-square)

# Margeblick

**Die 10-Sekunden-Nachkalkulation für kleine Handwerksbetriebe in Österreich.**

> **KI-Hinweis:** Idee, Aufgabenstellung, Prompt-Steuerung und Prüfung: Jonas Jovanovic. Code, Tests und Dokumentation: KI-generiert (KI-Coding-Agenten, u. a. Freebuff und GitHub Copilot) und geprüft.

Margeblick beantwortet eine Frage: *Verdient dieser Auftrag noch Geld?* Angebots-Budget und geplante Stunden pro Baustelle anlegen, Arbeitsstunden und Material mobil in wenigen Sekunden buchen – und live auf einer Grün/Gelb/Rot-Ampel sehen, ob die Marge hält.

B2B-Micro-SaaS-MVP · C#/.NET 9 · SQLite · HTML/CSS/JavaScript ohne Frameworks · deutschsprachige Oberfläche

---

## Problem

Kleine Handwerksbetriebe (3–25 Mitarbeiter) führen ihre Nachkalkulation mit Zettel, Excel oder gar nicht. Große ERP-Systeme sind zu teuer und zu schwer. Der Chef erfährt oft erst nach der Schlussrechnung, dass ungeplante Stunden und Materialkosten die Marge aufgezehrt haben.

## Lösung

Drei Kernfunktionen, mehr nicht:

1. **Auftrags-/Baustellen-Anlage** – Projektname, Angebots-Budget, geplante Stunden, interner Stundensatz (Vorschlag 45,00 €/h).
2. **10-Sekunden-Erfassung (mobile-first)** – Baustelle wählen, Stunden (Schnellwahl 1/2/4/8 h oder Stepper) oder Material buchen; Mitarbeitername und letzte Baustelle werden im Browser gemerkt.
3. **Live-Ampel & Nachkalkulation** – Dashboard mit Kostenquote, Marge (€ und %), Stunden gegen Plan, Fortschrittsbalken, Warnung „Stunden über Plan“, Detailansicht mit Buchungsliste und Storno, **CSV-Export** (Excel-de-AT) und **Druckansicht**.

Dazu eine öffentliche **Landingpage** mit Preistabelle (Basis 79 €, Team 109 €, Pro 149 € pro Betrieb und Monat, netto) und Pilotprogramm.

**KI-Unterstützung (optional, lokal und kostenlos):** Beleg-Text einfügen → das lokale Modell (Ollama, Standard `llama3.2:latest`) erzeugt einen **strikt validierten Beleg-Entwurf** als JSON. Der Entwurf wird nur angezeigt und ist bearbeitbar; Materialbuchungen entstehen erst nach ausdrücklicher Bestätigung. Zusätzlich erklärt die App die Ampel in 2–3 Sätzen – ausschließlich auf Basis der echten Kennzahlen aus SQLite, mit deterministischem Fallback. Ohne Ollama läuft die App unverändert weiter: Die Erklärung nutzt dann die Vorlage, die Extraktion meldet einen klaren Fehler und bucht nichts.

**Bewusst nicht im MVP:** Login/Rollen, Zahlungsabwicklung, E-Mail-Versand, OCR (v1 nimmt Beleg-Text per Einfügen, keine Bilder oder Scans), Plantafel, Angebotsschreibung. Die App läuft als Einzelinstanz ohne Anmeldung.

## Tech-Stack

| Schicht | Technologie |
| :--- | :--- |
| Berechnungs-Kern | C# / .NET 9, Klassenbibliothek `Margeblick.Core` (keine Abhängigkeiten) |
| API | ASP.NET Core 9 Minimal API |
| Datenbank | SQLite über `Microsoft.Data.Sqlite` 9.0.23, schema-on-start, Demo-Seed |
| Tests | xUnit, 170 Unit-Tests (78 Kern + 92 für KI-Validierung, Buchungsplanung, Fakten-Guard und Eval-Scoring) |
| KI (optional, lokal) | `Margeblick.Core/Ai` – austauschbares `IAiProvider`-Interface; Ollama per `HttpClient` (`/api/chat`, Standard `llama3.2:latest`), Mock-Anbieter für Offline-Tests; **keine** Cloud, **keine** API-Keys, **keine** neuen NuGet-Pakete |
| Frontend | HTML5, CSS (Custom Properties, mobile-first), Vanilla JavaScript – **keine** Frameworks, **keine** CDNs, **keine** Tracker |
| Werkzeuge | `gh` CLI, Git, Python nur für Prüfskripte |

## KI-Workflow

- **Anbieter austauschbar:** `IAiProvider` (`CompleteAsync(AiPrompt)`) trennt Prompt, Modell und Fachlogik. `OllamaAiProvider` ruft das lokale Ollama unter `OLLAMA_BASE_URL` auf (Standard `http://127.0.0.1:11434`), `MockAiProvider` liefert feste Antworten für Tests und Offline-Demos.
- **Beleg-Extraktor:** Text-Paste → Prompt mit striktem Schema → JSON-Antwort → `ReceiptJsonValidator` (Pflichtfelder, keine unbekannten Felder, Typen, `YYYY-MM-DD`, höchstens 2 Nachkommastellen bei Preisen, Bereichsgrenzen, 1–50 Positionen). Ungültiges JSON, Timeout oder Modellfehler → **kein Entwurf**, sondern eine klare Fehlermeldung (Fallback); nichts wird gespeichert.
- **Human-in-the-Loop:** `POST /api/ai/receipts/extract` schreibt **nie** in die Datenbank. Der Entwurf erscheint bearbeitbar (Lieferant, Datum, Positionen, Mengen, Preise, Unklarheiten, Prüfhinweise). Erst „Als Material buchen“ sendet die bestätigten Zeilen an `POST /api/ai/receipts/confirm`; dort wird jede Zeile mit derselben `EntryValidator`-Logik wie normale Materialbuchungen geprüft und in **einer SQLite-Transaktion** gebucht. Rabattzeilen (negativ) werden nicht gebucht.
- **Faktenbasierte Ampel-Erklärung:** `POST /api/projects/{id}/explain` lädt Projekt und Buchungen aus SQLite, berechnet die Kennzahlen mit `MarginCalculator` und übergibt **nur diese Zahlen** an das Modell. Ein Guard prüft die Antwort: Ampelfarbe genannt, Länge begrenzt, **keine Zahl außerhalb der berechneten Kennzahlen** (80 und 100 als Schwellen erlaubt). Schlägt der Guard oder das Modell fehl, kommt eine deterministische Vorlage aus denselben Kennzahlen.
- **Tests & Evals:** 10 anonymisierte Mustertexte in `tests/Margeblick.Core.Tests/Evals/receipts/` (9 Belege inkl. Lieferschein ohne Preise, fehlende Gesamtsumme, Rabatt, Tippfehler, mehrdeutiges Datum; 1 Fangtest ohne Beleg). Deterministische Tests mit Fake-Anbieter laufen immer; der Live-Eval (`MARGEBLICK_EVAL_LIVE=1`) misst das echte lokale Modell und schreibt den Bericht nach `docs/ki-eval-<modell>.md`.

## Architektur in 4 Zeilen

- `Margeblick.Core/Ai` enthält Anbieter-Schnittstelle, Prompts, JSON-Validator, Beleg-Extraktor, Buchungsplaner und Ampel-Erklärung – ohne Datenbankzugriff.
- `Margeblick.Api` injiziert `IAiProvider` (Ollama oder Mock), ruft die Services auf und liefert drei neue Endpunkte unter `/api/ai/...` bzw. `/api/projects/{id}/explain`.
- SQLite bleibt einzige Datenquelle: Extraktion liest und schreibt nichts, Bestätigung bucht atomar über das bestehende Repository, die Erklärung nutzt frische `MarginCalculator`-Werte.
- Das Frontend (`app.html`, `js/app.js`, `css/styles.css`) zeigt Entwurf, Prüfhinweise und Erklärung nur per DOM-API an – kein `innerHTML`, keine externen Ressourcen.

## Architektur

```
┌─────────────────────────┐        ┌──────────────────────────┐
│  wwwroot/ (statisch)    │  HTTP  │  Margeblick.Api          │
│  index.html  Landing    │ ─────▶ │  Endpoints/  (Projekte,  │
│  app.html    App-SPA    │  JSON  │   Buchungen, Export)     │
│  css/styles.css         │  /CSV  │  Services/ProjectReports │
│  js/app.js              │        │  Data/SqliteRepository   │
└─────────────────────────┘        └───────────┬──────────────┘
                                               │ nutzt
                                   ┌───────────▼──────────────┐
                                   │  Margeblick.Core         │
                                   │  Calculation · Validation│
                                   │  Export/CsvExporter      │
                                   └───────────┬──────────────┘
                                               │ getestet durch
                                   ┌───────────▼──────────────┐
                                   │  Margeblick.Core.Tests   │
                                   └──────────────────────────┘
```

- **Eine Berechnungsquelle:** Alle Kennzahlen (Ampel, Marge, Stundenabweichung) kommen aus `Margeblick.Core` und werden für Liste, Detail, CSV und Druck identisch vom Server geliefert.
- **Zahlenformat:** Beträge als `decimal`, kaufmännisch auf 2 Nachkommastellen gerundet; Prozentwerte auf 1 Nachkommastelle. In SQLite als invariante Textwerte gespeichert, in der API als JSON-Zahlen.
- **SQL:** ausschließlich parametrisierte Werte; String-Interpolation nur für konstante Spaltenlisten.
- **Frontend-Sicherheit:** Nutzerdaten werden nur per `textContent`/DOM-API gerendert (kein `innerHTML`).

## Fachliche Regeln

| Begriff | Formel / Regel |
| :--- | :--- |
| Personalkosten | Summe der Buchungen `Stunden × Stundensatz` (Satz wird beim Buchen fixiert) |
| Gesamtkosten | Personalkosten + Materialkosten |
| Kostenquote | Gesamtkosten / Angebots-Budget |
| Marge (€) | Budget − Gesamtkosten |
| Marge (%) | Marge (€) / Budget × 100 |
| Ampel | **Grün** ≤ 80,0 % · **Gelb** > 80,0 % bis ≤ 100,0 % · **Rot** > 100,0 % (gerundete Kostenquote) |
| Stunden über Plan | Hinweis, wenn gebuchte Stunden > geplante Stunden |

Referenzbeispiel: Budget 4.500 €, 60 h geplant, 45 €/h. 40 h → 1.800 €, Grün (40,0 %). + Material 1.650 € → 3.450 €, Grün (76,7 %). + 8,5 h → 3.832,50 €, **Gelb 85,2 %**, Marge 667,50 € (14,8 %).

## Projektstruktur

```
Margeblick.sln
├── src/
│   ├── Margeblick.Core/            # Domäne ohne Infrastruktur
│   │   ├── Models/                 # Project, CostEntry, CostKind, TrafficLight
│   │   ├── Calculation/            # MarginCalculator, ProjectMetrics, PortfolioSummary
│   │   ├── Validation/             # ProjectValidator, EntryValidator, ValidationResult
│   │   ├── Export/                 # CsvExporter (BOM, ;, Dezimalkomma, CRLF, RFC-4180-Quoting)
│   │   └── Ai/                     # IAiProvider, Ollama/Mock, Prompts, ReceiptJsonValidator, ReceiptExtractionService, ReceiptBookingPlanner, TrafficLightExplainer
│   └── Margeblick.Api/
│       ├── Program.cs              # Minimal API, Static Files, JSON-Optionen
│       ├── Endpoints/              # ProjectEndpoints, EntryEndpoints, ExportEndpoints, AiEndpoints
│       ├── Services/ProjectReports.cs
│       ├── Data/                   # Database, SqliteRepository, DemoData
│       ├── Support/JsonFieldReader.cs
│       ├── Contracts/              # Responses.cs, AiContracts.cs
│       └── wwwroot/                # index.html, app.html, css/, js/
├── tests/Margeblick.Core.Tests/    # 170 Unit-Tests (xUnit), Evals/receipts/ mit 10 Mustertexten
├── docs/
│   ├── requirements.md             # MVP-Spezifikation inkl. API, Datenmodell, Akzeptanzkriterien
│   ├── ki-eval-llama3.2.md         # Gemessener Live-Eval-Bericht (llama3.2:latest)
│   ├── ki-eval-qwen3.5-4b.md       # Gemessener Live-Eval-Bericht (qwen3.5:4b, Vergleichslauf)
│   └── qa-report.md                # QA-, Security- und Ausschlussregel-Bericht
├── AGENTS.md                       # Arbeitsregeln und Agenten-Rollen
├── tracker.md                      # Fortschritt aller Schritte
├── concept.md                      # Name, Positionierung, Pricing, Marktbelege
└── status.md                       # Abschluss-Übersicht
```

## Schnellstart

Voraussetzung: .NET SDK 9 (getestet mit 9.0.304, Windows/macOS/Linux).

```bash
dotnet run --project src/Margeblick.Api
```

- Landingpage: <http://127.0.0.1:5080/>
- App (Demo-Dashboard): <http://127.0.0.1:5080/app.html>
- Health: <http://127.0.0.1:5080/api/health>

Beim ersten Start wird `data/margeblick.db` angelegt und mit drei Demo-Baustellen befüllt (Grün, Gelb, Rot).

| Umgebungsvariable | Wirkung | Standard |
| :--- | :--- | :--- |
| `MARGEBLICK_DB` | Pfad zur SQLite-Datei | `data/margeblick.db` (relativ zum Content-Root) |
| `MARGEBLICK_SEED_DEMO` | `0`/`false` deaktiviert Demo-Seed und Demo-Reset (Reset liefert dann 403) | Demo aktiv |
| `MARGEBLICK_AI_PROVIDER` | `ollama` (lokal) oder `mock` (Offline-Demo/Tests, fester Beispiel-Entwurf) | `ollama` |
| `MARGEBLICK_AI_MODEL` | Ollama-Modell für Extraktion und Erklärung | `llama3.2:latest` |
| `OLLAMA_BASE_URL` | Adresse des lokalen Ollama-Dienstes | `http://127.0.0.1:11434` |
| `MARGEBLICK_AI_TIMEOUT_SECONDS` | Timeout pro Modellaufruf in Sekunden (1–600) | `180` |

**KI lokal einrichten (kostenlos, kein API-Key):** Ollama installieren, Modell einmal laden, App starten:

```bash
ollama pull llama3.2        # ca. 2 GB, läuft auf CPU
dotnet run --project src/Margeblick.Api
```

Ohne Ollama bleibt die App voll nutzbar: Die Ampel-Erklärung fällt auf die deterministische Vorlage zurück, die Beleg-Extraktion meldet einen klaren Fehler (es wird nichts gebucht). Für eine Demo ohne Modell: `MARGEBLICK_AI_PROVIDER=mock`.

Tests (die 92 KI-Tests laufen ohne Ollama; der Live-Eval ist ohne `MARGEBLICK_EVAL_LIVE=1` ein No-Op):

```bash
dotnet test
```

## Demo-Ablauf (2 Minuten)

1. `http://127.0.0.1:5080/app.html` öffnen – Dashboard mit drei Demo-Baustellen, sortiert Rot → Gelb → Grün.
2. **Erfassen** auf „Badsanierung Huber“ (Gelb, 85,2 %): Mitarbeitername eingeben, `4 h` antippen, **Buchen** – die Karte springt auf Rot, der Toast nennt die neue Ampel.
3. **Details** öffnen: Buchungen prüfen, eine Buchung **Stornieren**, Ampel springt zurück.
4. **Neuer Auftrag** anlegen (z. B. Budget `4500,50`, 60 h, leerer Stundensatz → 45,00 €/h).
5. **Alle als CSV** herunterladen oder **Drucken** (auch direkt: `app.html?print=1`).
6. **Demo zurücksetzen** stellt die drei Beispiel-Baustellen wieder her.

### KI-Demo (Beleg + Ampel-Erklärung, ca. 1 Minute)

1. `app.html#beleg` öffnen, Baustelle „Badsanierung Huber“ und deinen Namen wählen.
2. Einen Beleg-Text einfügen (z. B. den Beispieltext aus dem Platzhalterfeld) und **Beleg auslesen (lokal, KI)** klicken – nach einigen Sekunden erscheint der bearbeitbare Entwurf mit Unklarheiten und Prüfhinweisen. In der Datenbank hat sich nichts geändert.
3. Werte prüfen oder ändern, z. B. eine Positionssumme korrigieren, dann **Als Material buchen** und die Rückfrage bestätigen. Die Buchungen erscheinen in der Detailansicht, die Ampel wird neu berechnet.
4. In der Detailansicht **Ampel erklären (KI)** klicken: Die Erklärung nutzt nur die echten Kennzahlen; die Quelle „KI-Erklärung“ oder „Vorlage“ wird angezeigt.

[PLATZHALTER: Demo-GIF]

## API-Überblick

| Methode | Pfad | Zweck |
| :--- | :--- | :--- |
| GET | `/api/health` | Lebenszeichen |
| GET | `/api/projects` | Alle Baustellen mit Kennzahlen (sortiert Rot → Gelb → Grün) + Summen |
| POST | `/api/projects` | Baustelle anlegen (201 · 400 mit `errors`) |
| GET | `/api/projects/{id}` | Baustelle mit Kennzahlen und Buchungen (200 · 404) |
| POST | `/api/projects/{id}/entries` | Stunden- oder Materialbuchung (201 `{ entry, project }` · 400 · 404) |
| DELETE | `/api/entries/{id}` | Buchung stornieren (204 · 404) |
| GET | `/api/projects/{id}/export.csv` | CSV einer Baustelle (`margeblick_<slug>_<datum>.csv`) |
| GET | `/api/export.csv` | CSV aller Baustellen (`margeblick_uebersicht_<datum>.csv`) |
| POST | `/api/demo/reset` | Demo-Baustellen neu anlegen (nur bei aktivem Demo-Modus, sonst 403) |
| POST | `/api/ai/receipts/extract` | Beleg-Text → geprüfter Entwurf (200) · 400 bei leerem/zu langem Text · 422 bei ungültiger oder fehlgeschlagener KI-Antwort (**kein** DB-Schreibzugriff) |
| POST | `/api/ai/receipts/confirm` | Bestätigte Entwurfszeilen als Materialbuchungen (201 `{ entries, project }` · 400 mit `errors` · 404) |
| POST | `/api/projects/{id}/explain` | Faktenbasierte Ampel-Erklärung (200 `{ explanation, source: "ai"\|"fallback", reason, facts }` · 404) |

Das vollständige Datenmodell und alle Akzeptanzkriterien stehen in [`docs/requirements.md`](docs/requirements.md).

## Qualität & Tests

- **170 Unit-Tests, 0 Fehler** (`dotnet test`): 78 Kern-Tests (Ampelgrenzen inkl. Rundung, Marge, Stundenabweichung, Portfolio-Summen, Validierung, CSV-Format) und 92 KI-Tests (strikte JSON-Validierung, Fallback bei ungültigem JSON und Timeout, Buchungsplanung, Human-in-the-Loop, Fakten-Guard, Eval-Scoring, Offline-Pipeline).
- **End-to-End-Smoke-Tests** per `curl` gegen frische SQLite-Datenbank: Anlegen, Buchen, Ampelwechsel Grün → Gelb → Rot, Storno, CSV (BOM, CRLF, Dezimalkomma), Übersichts-CSV, Demo-Reset, Persistenz nach Neustart, 403 bei deaktivierter Demo, alle 400/404-Fälle.
### Gemessene KI-Evals (lokal, Ollama)

Stichprobe: 10 Mustertexte (9 Belege, 1 Fangtest), Temperatur 0, JSON-Modus, gemessen am 2026-12-29. Die Berichte werden vom Live-Eval-Test erzeugt, nichts ist geschätzt.

| Modell | Strenger Beleg-Treffer | Schema-konform | Fangtest abgelehnt | KI-Erklärung akzeptiert | Fakten-Guard | Bericht |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `llama3.2:latest` | 4/9 (44,4 %) | 9/9 (100 %) | 1/1 | 2/3 | 3/3 | [`docs/ki-eval-llama3.2.md`](docs/ki-eval-llama3.2.md) |
| `qwen3.5:4b` | 6/9 (66,7 %) | 8/9 (88,9 %) | 1/1 | 3/3 | 3/3 | [`docs/ki-eval-qwen3.5-4b.md`](docs/ki-eval-qwen3.5-4b.md) |

- „Strenger Treffer“ verlangt gültiges Schema, korrekten Lieferanten, Datum, Gesamtpreis, alle Positionen (Beschreibung, Menge, Einzelpreis, Positionssumme) und korrekte Unklarheiten. Feldquoten `llama3.2`: Lieferant 9/9, Datum 8/9, Gesamtpreis 8/9, Positionen 7/9, Unklarheiten 4/9. Feldquoten `qwen3.5:4b`: Lieferant 8/9, Datum 8/9, Gesamtpreis 8/9, Positionen 8/9, Unklarheiten 6/9; ein Beleg (Rabattfall) lieferte eine leere Antwort und ging in den Fallback.
- **Tempo:** `llama3.2:latest` braucht im Median 1,3 s pro Beleg (gesamt 13,9 s), `qwen3.5:4b` 37,2 s pro Beleg (gesamt 515,3 s, auf CPU). `qwen3.5:4b` trifft öfter, `llama3.2:latest` ist für die Demo deutlich alltagstauglicher; Standard bleibt deshalb `llama3.2:latest`.
- Die Stichprobe ist klein und ein Regressionstest, keine statistische Studie. Nicht gemessen: echte Papierbelege, Scans/Bilder und andere Sprachen.
- **Offline-Pipeline-Test:** Mit vorgegebenen erwarteten JSON-Antworten (Fake-Anbieter) erreicht die Pipeline 10/10 – das prüft Loader, Service und Scorer, nicht die Modellqualität.
- **Repository-Fix:** Der Quellordner `src/Margeblick.Api/Data/` fehlte auf GitHub, weil die `.gitignore`-Regel `data/` unter Windows auch `Data/` traf. Die Regel ist jetzt auf `/data/` eingeschränkt; Laufzeit-Datenbanken bleiben über `*.db` ignoriert.

- **Repo-Scans:** keine Secrets, keine externen Ressourcen in der Oberfläche, keine Lead-Daten in Repo oder Git-Historie.
- **Offen und ehrlich benannt:** Die Oberfläche (inklusive des neuen KI-Bereichs „Beleg“ und „Ampel erklären“) wurde nicht in einem Browser gesichtet (kein Screenshot, keine Klick-Tests, keine Druckvorschau). Geprüft wurden API-Endpunkte per `curl` und die JS-Syntax per `node --check`. Details und manuelle Prüfschritte: [`docs/qa-report.md`](docs/qa-report.md).

## Datenschutz-Hinweis

Lead-Recherche (`leads.md`) und Ansprachen (`outreach-drafts.md`) sind **lokale Dateien**, stehen in `.gitignore` und waren nie Teil dieses Repositories. Es wurden keine E-Mails versendet oder geplant. Das Repo enthält keine personenbezogenen Kontaktdaten Dritter.

Die KI-Funktionen laufen ausschließlich über das lokale Ollama auf `127.0.0.1`; Beleg-Texte und Kennzahlen werden nie an einen Cloud-Dienst gesendet. Alle Muster-Belege in `tests/` und `docs/` sind frei erfunden (Musterfirmen, keine echten Personen, Adressen, E-Mails oder Telefonnummern).

## Dokumentation

| Datei | Inhalt |
| :--- | :--- |
| [`concept.md`](concept.md) | Name, Positionierung, Zielgruppe, Pricing, Marktbelege, Wettbewerb |
| [`docs/requirements.md`](docs/requirements.md) | MVP-Spezifikation: Rollen, Regeln, API, Datenmodell, Akzeptanzkriterien |
| [`docs/qa-report.md`](docs/qa-report.md) | QA-Prüfbericht mit Ergebnissen und offenen Punkten |
| [`docs/ki-eval-llama3.2.md`](docs/ki-eval-llama3.2.md) | Gemessener Live-Eval-Bericht für `llama3.2:latest` (Extraktion + Ampel-Erklärung) |
| [`docs/ki-eval-qwen3.5-4b.md`](docs/ki-eval-qwen3.5-4b.md) | Gemessener Live-Eval-Bericht für `qwen3.5:4b` (Vergleichslauf) |
| [`status.md`](status.md) | Projektstatus und Abschluss-Übersicht |
| [`tracker.md`](tracker.md) | Fortschritt aller Schritte und Agenten |
| [`AGENTS.md`](AGENTS.md) | Verbindliche Arbeits- und Ausschlussregeln |
