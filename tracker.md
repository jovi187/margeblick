# Fortschritts-Tracker – Margeblick

Stand: 2026-12-25 · Verantwortlich für die Übersicht: CEO Agent

## Phasen-Übersicht

| # | Schritt | Agent | Output | Status |
| :--- | :--- | :--- | :--- | :--- |
| 0 | Bestandsaufnahme, Tools prüfen, QR-Blacklist abgleichen | CEO Agent | Notiz in `tracker.md` | ✅ Erledigt |
| 1 | GitHub-Repo & Grundstruktur (`AGENTS.md`, `tracker.md`, `.gitignore`, initialer Commit auf `main`) | Coding Agent | [GitHub Repo](https://github.com/jovi187/margeblick) | ✅ Erledigt |
| 2 | Name, Positionierung, Pricing, Marktbelege | CEO Agent | `concept.md` (PR #1) | ✅ Erledigt |
| 3 | Blacklist-/PLZ-Prüfung, Lead-Recherche (10–15 Betriebe), Pain Points | Market Researcher Agent | `leads.md` (lokal, `.gitignore` – 14 Leads + 1 Reserve, alle Quellen geprüft) | ✅ Erledigt |
| 4 | MVP-Scope, Spezifikation, GitHub Issues | Product Manager Agent | `docs/requirements.md` (PR #1), Issues #2–#7 | ✅ Erledigt |
| 5 | MVP-Entwicklung über Branches & PRs: Kalkulations-Kern + Unit-Tests, Baustellen-Anlage, 10-Sekunden-Erfassung, Live-Ampel/CSV/Druck, Landingpage/Pricing | Coding Agent | `/src`, `/tests`, PRs #8–#12 | ✅ Erledigt |
| 6 | QA: Berechnungslogik, API/UI-Smoke-Tests, Ausschluss-Regeln, Git-Historie/Security | QA Agent | `docs/qa-report.md` (PR #15) | ✅ Erledigt |
| 7 | Resume-ready `README.md` (ohne Lead-Daten) | CEO + Coding Agent | `README.md` (PR #15, KI-Badge/KI-Hinweis aus PR #14) | ✅ Erledigt |
| 8 | Individuelle Erstansprachen als Entwurf (max. 4–5 Sätze), keine E-Mails, keine Follow-ups | Sales Agent | `outreach-drafts.md` (lokal, `[WARTE AUF FREIGABE]`, 14 Entwürfe) | ✅ Erledigt |
| 9 | Abschlussübersicht & Übergabe | CEO Agent | `status.md`, Abschlussbericht | ✅ Erledigt |

## Detaillog

### 2026-12-25 · Schritt 0 – Bestandsaufnahme
- Arbeitsordner leer, Git und `gh` CLI vorhanden, eingeloggt als `jovi187` (Scopes: `repo`, `workflow`, `read:org`, `gist`).
- .NET SDK 9.0.304, Node 24, Python 3.14 vorhanden; NuGet erreichbar.
- **QR-Blacklist:** `../tulln-qr-projekt/kontakte.md` existiert nicht. Nachbarordner enthält kein `kontakte.md`.
  Ersatzweise keine weiteren Blacklist-Quellen auffindbar → Stand dokumentiert, bei späterer Verfügbarkeit erneut abgleichen.
- Markenprüfung: „Baupuls“ (Baupuls GmbH, Tirol + baupuls.de) und „BauKlar“ (bauklar.ai, bauklar.app) belegt;
  „Bauwaage“ belegt (bauwaage.de). **„Margeblick“** ohne Treffer, `margeblick.at` ohne DNS-Eintrag → gewählt.

### 2026-12-25 · Schritt 1 – Repo & Grundstruktur
- [x] `.gitignore` (inkl. `leads.md`, `outreach-drafts.md`, Secrets, Build-Ordner, SQLite-Daten)
- [x] `AGENTS.md` mit allen Regeln & Agenten-Struktur
- [x] `tracker.md`
- [x] Ordner `/docs`, `/src`, `/tests`
- [x] GitHub-Repo `margeblick` angelegt, initialer Commit `83633e8` auf `main` gepusht

### 2026-12-25 · Schritt 2 – Konzept & Positionierung
- [x] Marktbelege gesammelt (HERO/Statista 2025, WKO/ZAB 2023, ZAB-Produktivitäts-Check, Wettbewerbspreise)
- [x] Name „Margeblick“ gewählt, Claim und Tonalität festgelegt
- [x] Pricing: Basis 79 €, Team 109 €, Pro 149 € pro Betrieb/Monat netto; Pilotprogramm definiert
- [x] `concept.md` erstellt (PR #1, Branch `docs/concept-requirements`)

### 2026-12-25 · Schritt 3 – Marktrecherche & Leads (lokal)
- [x] QR-Blacklist erneut geprüft (Datei weiterhin nicht vorhanden)
- [x] 14 Haupt-Leads + 1 Reserve recherchiert (OÖ 3, Steiermark 4, Salzburg 4, Kärnten 2, Tirol 1)
- [x] PLZ-Prüfung: kein Lead in 34xx/Niederösterreich; kein „Baumgartner“; keine Gastronomie
- [x] Alle 14 E-Mails gegen die Impressum-/Kontaktseite gelesen und abgeglichen
- [x] `leads.md` lokal erstellt und durch `.gitignore` vom Repo ferngehalten

### 2026-12-25 · Schritt 4 – Requirements & Issues
- [x] MVP-Scope, Ampellogik, API, Datenmodell und Akzeptanzkriterien in `docs/requirements.md`
- [x] PR #1 gemergt (`8273d67`)
- [x] GitHub Issues angelegt: #2 Kalkulations-Kern, #3 Baustellen-Anlage, #4 10-Sekunden-Erfassung,
      #5 Live-Ampel/CSV/Druck, #6 Landingpage, #7 QA & README
- [x] Issue-Nummern in `docs/requirements.md` korrigiert (#2–#7)

### 2026-12-25 · Schritt 5 – MVP-Entwicklung
- [x] **Issue #2 · Kalkulations-Kern + Unit-Tests** (Branch `feature/2-calculation-core`, PR #8 gemergt `c4e9442`):
      `Margeblick.Core` mit `MarginCalculator`, Validierung, `CsvExporter`; 78 Unit-Tests grün.
- [x] **Issue #3 · Baustellen-Anlage** (Branch `feature/3-project-management`, PR #9 gemergt `8e3477b`):
      Minimal API, SQLite-Repository (`Microsoft.Data.Sqlite` 9.0.23), Demo-Seed (Grün/Gelb/Rot), Formular „Neuer Auftrag“;
      Smoke-Tests per curl (health, Demo-Liste 120,8 / 85,2 / 53,1, Anlegen mit `"1000,50"` und Default-Satz 45,00, 400/404).
- [x] **Issue #4 · 10-Sekunden-Erfassung** (Branch `feature/4-mobile-capture`, PR #10 gemergt `06cf1d9`):
      `POST /api/projects/{id}/entries`, `DELETE /api/entries/{id}`, Erfassungsansicht mit Schnellwahl, Stepper,
      `localStorage` und Toast; Smoke-Tests: 4 h → Gelb 89,2 % (Referenzprojekt), Material, Rot, Storno zurück auf Gelb.
- [x] **Issue #5 · Live-Ampel, CSV & Druck** (Branch `feature/5-live-dashboard`, PR #11 gemergt `eefe252`):
      Dashboard-Karten mit Ampel/Fortschritt/Kennzahlen, Detailansicht mit Buchungsliste & Storno, Toolbar
      (Alle als CSV, Drucken, Aktualisieren, Demo zurücksetzen), Druck-CSS, `app.html?print=1`,
      `GET /api/projects/{id}/export.csv`, `GET /api/export.csv`, `POST /api/demo/reset`;
      Smoke-Tests: CSV exakt (BOM, `;`, Dezimalkomma, CRLF, Dateiname), Übersicht Rot → Gelb → Grün, 404, Reset 200.
- [x] **Issue #6 · Landingpage & Pricing** (Branch `feature/6-landing-pricing`, PR #12 gemergt `9d92f66`):
      `wwwroot/index.html` mit Held, Problem-Kennzahlen inkl. Quellen, 3-Schritte-Ablauf, Ampelerklärung,
      Preistabelle Basis 79 € / Team 109 € / Pro 149 € (Zusatzfunktionen „(geplant)“), Pilotbanner, FAQ, CTA;
      keine externen Ressourcen, kein Skript, keine Tracker; statische Prüfung (Tag-Balance, IDs, CSS-Klammern) OK.

### 2026-12-25 · Schritt 6–9 – QA, README, Outreach, Abschluss
- [x] **Issue #13 · KI-Kennzeichnung im README** (Branch `docs/ai-badge`, PR #14 gemergt `5be89d8`, parallel ergänzt):
      AI-assisted-Badge und KI-Hinweis im README; beim Merge von PR #15 in die neue README übernommen.
- [x] **Issue #7 · QA & README** (Branch `docs/7-qa-and-readme`, PR #15):
      - `dotnet build` 0 Warnungen / 0 Fehler; `dotnet test` 78/78 grün.
      - End-to-End-Smoke gegen frische DB (`qa.db`): `/` 200 (Landingpage mit 79/109/149 €), `/app.html` 200,
        Anlegen `1000,50` + Default-Satz 45,00 → 201; 4 h → Grün 18,0 %; Material 630,50 → Gelb 81,0 %;
        8 h → Gelb 99,0 %; 8,5 h → Rot 101,2 %, Marge −12,50 €; Storno → 204, zurück auf Gelb 99,0 %;
        Stunden über Plan → `overPlannedHours: true`; Validierung 400/404; CSV exakt inkl. BOM/CRLF/Dateiname;
        Übersicht 5 Zeilen Rot → Gelb → Grün; Demo-Reset 200; Persistenz nach Neustart; Demo aus → 403.
      - Scans: `git ls-files` ohne `leads`/`outreach`/DB/Secrets; `git log --all --stat -- leads.md outreach-drafts.md` leer;
        keine Secrets; keine externen URLs in `wwwroot`; kein `innerHTML` in `app.js`; SQL nur parametrisiert.
      - `leads.md`/`outreach-drafts.md` lokal geprüft: keine PLZ 34xx, kein NÖ, kein Baumgartner, keine Gastro;
        14 Haupt-Leads + 1 Reserve; 29× `[WARTE AUF FREIGABE]`; kein Versand, keine Follow-ups.
      - **Nicht geprüft und so dokumentiert:** Oberfläche nie im Browser gesichtet (kein Screenshot, keine Klick-Tests,
        keine Druckvorschau). QR-Blacklist-Datei weiterhin nicht vorhanden.
      - `docs/qa-report.md` und resume-ready `README.md` geschrieben.
- [x] **Schritt 8 · Outreach-Entwürfe** (lokal): `outreach-drafts.md` mit 14 individuellen deutschen Entwürfen
      (Anrede + 4 Sätze), `[WARTE AUF FREIGABE]`, rechtlicher Hinweis (§ 107 TKG 2021), kein Follow-up-Plan.
- [x] **Schritt 9 · Abschluss:** `status.md` erstellt, Tracker final aktualisiert.

## Offene Punkte (bewusst nicht Teil der Abgabe)

- [ ] Manueller Browser-Check von Landingpage, App, Erfassung und Druckansicht (siehe `docs/qa-report.md` §6).
- [ ] `leads.md` gegen `../tulln-qr-projekt/kontakte.md` abgleichen, sobald die Datei existiert.
- [ ] Lead-Entwürfe nur nach ausdrücklicher Freigabe durch Jonas manuell versenden (kein Versand durch Agenten).

## KI-Ausbau (Branch `feature/ki-ausbau`, 2026-12-29) – nicht committet

- [x] Branch `feature/ki-ausbau` von `main` (Commit `322a76b`); lokal geklont, Nachbarordner blieb unangetastet.
- [x] `.gitignore`-Fix: `data/` → `/data/` (der Quellordner `src/Margeblick.Api/Data/` war unter Windows mitignoriert und fehlte deshalb im Klon).
- [x] `Margeblick.Core/Ai`: `IAiProvider`, `OllamaAiProvider` (HttpClient, `/api/chat`, JSON-Modus, Timeout 180 s), `MockAiProvider`, Prompts, `ReceiptJsonValidator`, `ReceiptExtractionService`, `ReceiptBookingPlanner`, `TrafficLightExplainer` mit Fakten-Guard und deterministischem Fallback.
- [x] API: `POST /api/ai/receipts/extract` (nur Entwurf, kein DB-Schreibzugriff), `POST /api/ai/receipts/confirm` (atomare Materialbuchungen nach Bestätigung), `POST /api/projects/{id}/explain` (KI-Erklärung oder Vorlage).
- [x] Frontend: Ansicht „Beleg (KI)“ mit bearbeitbarem Entwurf, Prüfhinweisen und Bestätigung; Button „Ampel erklären (KI)“ in der Detailansicht; keine externen Ressourcen, kein `innerHTML`.
- [x] Tests: 92 neue Tests (Schema, Fallbacks, Timeout, Buchungsplanung, Human-in-the-Loop, Fakten-Guard, Eval-Scoring, Offline-Pipeline); gesamt **170/170 grün**.
- [x] 10 anonymisierte Mustertexte in `tests/Margeblick.Core.Tests/Evals/receipts/`.
- [x] Live-Eval `llama3.2:latest`: 4/9 strenge Beleg-Treffer (44,4 %), 9/9 schema-konform, Fangtest 1/1, 2/3 Erklärungen per KI, Fakten-Guard 3/3 → `docs/ki-eval-llama3.2.md`.
- [x] E2E per `curl`: Mock-Pfad, echter Ollama-Pfad, Fallback bei nicht erreichbarem Ollama (Extraktion 422, Erklärung 200 `fallback`), `app.html` 200.
- [x] Vergleichslauf `qwen3.5:4b`: 6/9 strenge Beleg-Treffer (66,7 %), 8/9 schema-konform, Fangtest 1/1, 3/3 Erklärungen per KI, Fakten-Guard 3/3; Median 37,2 s pro Beleg (gesamt 515,3 s) → `docs/ki-eval-qwen3.5-4b.md`.
- [ ] Browser-Sichtprüfung der neuen KI-Ansichten (offen, ehrlich benannt).
- [ ] Commit/PR erst nach Freigabe durch Jonas.
