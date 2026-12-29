# Projektstatus – Margeblick

Stand: 2026-12-25 · CEO Agent · **Status: MVP abgeschlossen (Pilot-reif nach manueller Browser-Prüfung)**

## Kurzfassung

**Margeblick** ist ein B2B-Micro-SaaS-MVP für kleine österreichische Handwerksbetriebe (3–25 Mitarbeiter): Angebots-Budget und geplante Stunden pro Baustelle erfassen, Stunden und Material in 10 Sekunden mobil buchen und live auf einer Grün/Gelb/Rot-Ampel sehen, ob der Auftrag noch Gewinn macht.

- **Repository:** <https://github.com/jovi187/margeblick> (public)
- **Stack:** C#/.NET 9 Minimal API · SQLite · HTML/CSS/Vanilla JS · xUnit · 100 % Free-Tier, keine bezahlten Dienste, keine Domain, keine KI-APIs
- **Tests:** 78 Unit-Tests grün, Build 0 Warnungen · End-to-End-Smoke-Tests bestanden
- **Preise:** Basis 79 € · Team 109 € · Pro 149 € pro Betrieb/Monat netto · Pilot: erste 5 Betriebe 8 Wochen kostenlos, danach 50 % Rabatt auf das Jahresabo für 12 Monate

## Was fertig ist

| Bereich | Ergebnis | Nachweis |
| :--- | :--- | :--- |
| Konzept & Positionierung | Name „Margeblick“ (Marktprüfung), Zielgruppe, Pain Points, Pricing, Marktbelege | `concept.md` (PR #1) |
| Anforderungen & Issues | MVP-Scope (3 Kernfunktionen), API, Datenmodell, Akzeptanzkriterien; Issues #2–#7 | `docs/requirements.md` (PR #1) |
| Kalkulations-Kern | Ampel, Marge, Stundenabweichung, Validierung, CSV-Export; 78 Unit-Tests | `src/Margeblick.Core`, `tests/` (PR #8, Issue #2) |
| Baustellen-Anlage | API + SQLite + Formular, Komma/Punkt-Eingaben, Standard-Stundensatz 45,00 € | PR #9, Issue #3 |
| 10-Sekunden-Erfassung | Stunden/Material mobil, Schnellwahl, Stepper, `localStorage`, Toast, Storno | PR #10, Issue #4 |
| Live-Ampel & Nachkalkulation | Dashboard, Detailansicht, CSV (Excel-de-AT), Druckansicht, Demo-Reset | PR #11, Issue #5 |
| Landingpage & Pricing | Held, Problem, Ablauf, Ampel, Preistabelle 79–149 €, FAQ, CTA; ohne Tracker/externe Ressourcen | PR #12, Issue #6 |
| QA & Security | Build, Tests, End-to-End-Smoke, Repo-Scans, Ausschlussregeln geprüft | `docs/qa-report.md` (PR #15, Issue #7) |
| README | Resume-ready Projektbeschreibung ohne Lead-Daten, inkl. KI-Badge und KI-Hinweis | `README.md` (PR #15, KI-Hinweis aus PR #14) |
| Lead-Recherche | 14 Haupt-Leads + 1 Reserve (OÖ, Steiermark, Salzburg, Tirol, Kärnten), E-Mails manuell verifiziert | `leads.md` (**lokal**, `.gitignore`) |
| Erstansprachen | 14 individuelle Entwürfe, `[WARTE AUF FREIGABE]`, kein Versand, keine Follow-ups | `outreach-drafts.md` (**lokal**, `.gitignore`) |

## Issue- und PR-Übersicht

| Issue | Titel | PR | Status |
| :--- | :--- | :--- | :--- |
| #2 | Kalkulations-Kern mit Unit-Tests | #8 | ✅ gemerged |
| #3 | Baustellen-Anlage: API, SQLite und Formular | #9 | ✅ gemerged |
| #4 | 10-Sekunden-Erfassung: Stunden und Material mobil buchen | #10 | ✅ gemerged |
| #5 | Live-Ampel, Nachkalkulation, CSV-Export und Druckansicht | #11 | ✅ gemerged |
| #6 | Landingpage mit Preistabelle (79–149 €/Monat) | #12 | ✅ gemerged |
| #7 | QA, Security, Ausschlussregeln, README | #15 | ✅ gemerged |
| #13 | KI-Kennzeichnung im README (AI-assisted Badge) | #14 | ✅ gemerged (parallel ergänzt) |
| – | Konzept, Requirements, Projektstruktur | #1 | ✅ gemerged |

## Geprüft (Kurzfassung)

- `dotnet build` 0 Warnungen / 0 Fehler; `dotnet test` 78/78 grün.
- End-to-End per `curl` gegen frische SQLite-DB: Anlegen → 4 h (Grün 18,0 %) → Material 630,50 € (Gelb 81,0 %) → 8 h (Gelb 99,0 %) → 8,5 h (Rot 101,2 %, Marge −12,50 €) → Storno (zurück auf Gelb 99,0 %).
- CSV: UTF-8-BOM, `;`, Dezimalkomma, CRLF, korrekte Dateinamen; Übersichts-CSV sortiert Rot → Gelb → Grün.
- Validierung 400 mit Feldfehlern, 404-Fälle, Demo-Reset 200, Demo deaktiviert 403, Persistenz über Server-Neustart.
- Git/Secret-Scans: `leads.md` und `outreach-drafts.md` nie im Repo oder in der Historie; keine Secrets; keine externen URLs in der Oberfläche.

## Offen / bewusst nicht geprüft

1. **Browser-Sichtprüfung der Oberfläche** (Landingpage, App, Erfassung, Druckansicht) – wurde nicht in einem Browser gerendert; manueller Check vor Pilot: `dotnet run --project src/Margeblick.Api` → `http://127.0.0.1:5080/` und `/app.html`.
2. **QR-Blacklist:** `../tulln-qr-projekt/kontakte.md` existiert weiterhin nicht; Abgleich der 15 Betriebe nachholen, sobald die Datei vorliegt.
3. **Lead-Outreach:** liegt als Entwurf bereit. Versand, Prüfung der Adressen und Freigabe liegen allein bei Jonas. Keine E-Mail versendet, keine Follow-ups geplant.
4. **Produktivbetrieb:** Login/Rollen, Hosting (EU), Zahlungsabwicklung und konfigurierbare Ampelschwellen sind Roadmap, nicht MVP.

## Nächste Schritte

- [ ] Manuellen Browser-Check durchführen (Landingpage + App bei 360 px, Erfassung, CSV-Download, Druckvorschau).
- [ ] `leads.md` gegen `../tulln-qr-projekt/kontakte.md` abgleichen, sobald vorhanden.
- [ ] Entwürfe in `outreach-drafts.md` prüfen und – nur nach ausdrücklicher Freigabe durch Jonas – manuell versenden.
- [ ] Bei echtem Pilotinteresse: Hosting und Anmeldung entscheiden (weiterhin Free-Tier-freundlich).

## Hinweise

- `leads.md` und `outreach-drafts.md` sind **lokale Dateien** und stehen in `.gitignore`. Sie sind nicht Teil des Repos und nicht Teil der Git-Historie.
- Das Repo enthält keine personenbezogenen Kontaktdaten Dritter und keine Secrets.

## KI-Ausbau (Stand 2026-12-29, Branch `feature/ki-ausbau`, nicht committet)

- Lokale, kostenlose KI über Ollama (`llama3.2:latest`), Anbieter austauschbar (`IAiProvider`, Mock für Offline-Betrieb).
- Beleg-Extraktion als strikt validierter JSON-Entwurf mit Human-in-the-Loop (Buchung nur nach Bestätigung, atomar).
- Faktenbasierte Ampel-Erklärung nur aus SQLite-Kennzahlen, mit Fakten-Guard und deterministischem Fallback.
- 170 Unit-Tests grün; Live-Eval `llama3.2:latest`: 4/9 strenge Beleg-Treffer (44,4 %), 9/9 schema-konform, Fangtest 1/1, Erklärungen 2/3 per KI, Fakten-Guard 3/3 (`docs/ki-eval-llama3.2.md`).
- Vergleichslauf `qwen3.5:4b`: 6/9 strenge Beleg-Treffer (66,7 %), 8/9 schema-konform, Fangtest 1/1, Erklärungen 3/3 per KI, Fakten-Guard 3/3, aber Median 37,2 s pro Beleg (`docs/ki-eval-qwen3.5-4b.md`). Standard bleibt `llama3.2:latest`.
- Offen: Browser-Sichtprüfung der KI-Ansichten, Commit/PR nach Freigabe durch Jonas.
