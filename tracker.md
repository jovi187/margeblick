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
| 5 | MVP-Entwicklung über Branches & PRs: Kalkulations-Kern + Unit-Tests, Baustellen-Anlage, 10-Sekunden-Erfassung, Live-Ampel/CSV/Druck, Landingpage/Pricing | Coding Agent | `/src`, `/tests`, PRs | 🔄 In Arbeit |
| 6 | QA: Berechnungslogik, API/UI-Smoke-Tests, Ausschluss-Regeln, Git-Historie/Security | QA Agent | `docs/qa-report.md` | ⏳ Offen |
| 7 | Resume-ready `README.md` (ohne Lead-Daten) | CEO + Coding Agent | `README.md` | ⏳ Offen |
| 8 | Individuelle Erstansprachen als Entwurf (max. 4–5 Sätze), keine E-Mails, keine Follow-ups | Sales Agent | `outreach-drafts.md` (lokal, `[WARTE AUF FREIGABE]`) | ⏳ Offen |
| 9 | Abschlussübersicht & Übergabe | CEO Agent | `status.md`, Abschlussbericht | ⏳ Offen |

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
- [x] Alle 14 E-Mails gegen die Impressum-/Kontaktseite verifiziert (Stichproben manuell nachgelesen)
- [x] `leads.md` lokal erstellt und durch `.gitignore` vom Repo ferngehalten

### 2026-12-25 · Schritt 4 – Requirements & Issues
- [x] MVP-Scope, Ampellogik, API, Datenmodell und Akzeptanzkriterien in `docs/requirements.md`
- [x] PR #1 gemergt (`8273d67`)
- [x] GitHub Issues angelegt: #2 Kalkulations-Kern, #3 Baustellen-Anlage, #4 10-Sekunden-Erfassung,
      #5 Live-Ampel/CSV/Druck, #6 Landingpage, #7 QA & README
- [x] Issue-Nummern in `docs/requirements.md` korrigiert (#2–#7)

### 2026-12-25 · Schritt 5 – MVP-Entwicklung
- [x] Issue #2 · Kalkulations-Kern + 78 Unit-Tests (Branch `feature/2-calculation-core`, PR #8): `Margeblick.Core` mit `MarginCalculator`, Validierung und `CsvExporter`; `dotnet test` grün
- [ ] Issue #3 · Baustellen-Anlage (Branch `feature/3-project-management`)
- [ ] Issue #4 · 10-Sekunden-Erfassung (Branch `feature/4-mobile-capture`)
- [ ] Issue #5 · Live-Ampel, CSV & Druck (Branch `feature/5-live-dashboard`)
- [ ] Issue #6 · Landingpage & Pricing (Branch `feature/6-landing-pricing`)

### Nächste Schritte
- [ ] QA-Bericht (`docs/qa-report.md`) und Issue #7 abschließen
- [ ] README, Status und Outreach-Entwürfe
