![AI-assisted](https://img.shields.io/badge/%F0%9F%A4%96%20AI--assisted-KI--gest%C3%BCtzt-6e40c9?style=flat-square)

# Margeblick

**Die 10-Sekunden-Nachkalkulation für kleine Handwerksbetriebe in Österreich.**

> **KI-Hinweis:** Dieses Projekt wurde mit KI-Unterstützung erstellt und weiterentwickelt (KI-Coding-Agenten, u. a. Freebuff und GitHub Copilot). Code, Tests und Dokumentation sind KI-generiert und geprüft.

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

**Bewusst nicht im MVP:** Login/Rollen, Zahlungsabwicklung, E-Mail-Versand, OCR, Plantafel, Angebotsschreibung. Die App läuft als Einzelinstanz ohne Anmeldung.

## Tech-Stack

| Schicht | Technologie |
| :--- | :--- |
| Berechnungs-Kern | C# / .NET 9, Klassenbibliothek `Margeblick.Core` (keine Abhängigkeiten) |
| API | ASP.NET Core 9 Minimal API |
| Datenbank | SQLite über `Microsoft.Data.Sqlite` 9.0.23, schema-on-start, Demo-Seed |
| Tests | xUnit, 78 Unit-Tests für Kalkulation, Validierung und CSV |
| Frontend | HTML5, CSS (Custom Properties, mobile-first), Vanilla JavaScript – **keine** Frameworks, **keine** CDNs, **keine** Tracker |
| Werkzeuge | `gh` CLI, Git, Python nur für Prüfskripte |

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
│   │   └── Export/                 # CsvExporter (BOM, ;, Dezimalkomma, CRLF, RFC-4180-Quoting)
│   └── Margeblick.Api/
│       ├── Program.cs              # Minimal API, Static Files, JSON-Optionen
│       ├── Endpoints/              # ProjectEndpoints, EntryEndpoints, ExportEndpoints
│       ├── Services/ProjectReports.cs
│       ├── Data/                   # Database, SqliteRepository, DemoData
│       ├── Support/JsonFieldReader.cs
│       ├── Contracts/Responses.cs
│       └── wwwroot/                # index.html, app.html, css/, js/
├── tests/Margeblick.Core.Tests/    # 78 Unit-Tests (xUnit)
├── docs/
│   ├── requirements.md             # MVP-Spezifikation inkl. API, Datenmodell, Akzeptanzkriterien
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

Tests:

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

Das vollständige Datenmodell und alle Akzeptanzkriterien stehen in [`docs/requirements.md`](docs/requirements.md).

## Qualität & Tests

- **78 Unit-Tests, 0 Fehler** (`dotnet test`): Ampelgrenzen inkl. Rundung (80,0 / 80,1 / 100,0 / 100,1), Marge, Stundenabweichung, Portfolio-Summen, Validierung, CSV-Format.
- **End-to-End-Smoke-Tests** per `curl` gegen frische SQLite-Datenbank: Anlegen, Buchen, Ampelwechsel Grün → Gelb → Rot, Storno, CSV (BOM, CRLF, Dezimalkomma), Übersichts-CSV, Demo-Reset, Persistenz nach Neustart, 403 bei deaktivierter Demo, alle 400/404-Fälle.
- **Repo-Scans:** keine Secrets, keine externen Ressourcen in der Oberfläche, keine Lead-Daten in Repo oder Git-Historie.
- **Offen und ehrlich benannt:** Die Oberfläche wurde nicht in einem Browser gesichtet (kein Screenshot, keine Klick-Tests, keine Druckvorschau). Details und manuelle Prüfschritte: [`docs/qa-report.md`](docs/qa-report.md).

## Datenschutz-Hinweis

Lead-Recherche (`leads.md`) und Ansprachen (`outreach-drafts.md`) sind **lokale Dateien**, stehen in `.gitignore` und waren nie Teil dieses Repositories. Es wurden keine E-Mails versendet oder geplant. Das Repo enthält keine personenbezogenen Kontaktdaten Dritter.

## Dokumentation

| Datei | Inhalt |
| :--- | :--- |
| [`concept.md`](concept.md) | Name, Positionierung, Zielgruppe, Pricing, Marktbelege, Wettbewerb |
| [`docs/requirements.md`](docs/requirements.md) | MVP-Spezifikation: Rollen, Regeln, API, Datenmodell, Akzeptanzkriterien |
| [`docs/qa-report.md`](docs/qa-report.md) | QA-Prüfbericht mit Ergebnissen und offenen Punkten |
| [`status.md`](status.md) | Projektstatus und Abschluss-Übersicht |
| [`tracker.md`](tracker.md) | Fortschritt aller Schritte und Agenten |
| [`AGENTS.md`](AGENTS.md) | Verbindliche Arbeits- und Ausschlussregeln |
