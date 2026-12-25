# Fortschritts-Tracker – Margeblick

Stand: 2026-12-25 · Verantwortlich für die Übersicht: CEO Agent

## Phasen-Übersicht

| # | Schritt | Agent | Output | Status |
| :--- | :--- | :--- | :--- | :--- |
| 0 | Bestandsaufnahme, Tools prüfen, QR-Blacklist abgleichen | CEO Agent | Notiz in `tracker.md` | ✅ Erledigt |
| 1 | GitHub-Repo & Grundstruktur (`AGENTS.md`, `tracker.md`, `.gitignore`, initialer Commit auf `main`) | Coding Agent | GitHub Repo | 🔄 In Arbeit |
| 2 | Name, Positionierung, Pricing, Marktbelege | CEO Agent | `concept.md` | ⏳ Offen |
| 3 | Blacklist-/PLZ-Prüfung, Lead-Recherche (10–15 Betriebe), Pain Points | Market Researcher Agent | `leads.md` (lokal, `.gitignore`) | ⏳ Offen |
| 4 | MVP-Scope, Spezifikation, GitHub Issues | Product Manager Agent | `docs/requirements.md`, Issues | ⏳ Offen |
| 5 | MVP-Entwicklung über Branches & PRs: Kalkulations-Kern + Unit-Tests, Baustellen-Anlage, 10-Sekunden-Erfassung, Live-Ampel/CSV/Druck, Landingpage/Pricing | Coding Agent | `/src`, `/tests`, PRs | ⏳ Offen |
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
- [ ] GitHub-Repo `margeblick`, initialer Commit auf `main`, Push
