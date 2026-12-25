# Anforderungen – Margeblick MVP

Version 1.0 · 2026-12-25 · Product Manager Agent
Grundlage: `concept.md` · Regeln: `AGENTS.md`

## 1. Ziel und Scope

Das MVP beantwortet genau eine Frage: **Verdient dieser Auftrag noch Geld?**
Es umfasst maximal drei Kernfunktionen, dazu eine Landingpage mit Preistabelle:

| # | Kernfunktion | GitHub Issue |
| :--- | :--- | :--- |
| K1 | Auftrags-/Baustellen-Anlage | #3 |
| K2 | 10-Sekunden-Erfassung (mobile-first) | #4 |
| K3 | Live-Ampel & Nachkalkulation inkl. CSV-Export und Druckansicht | #5 |
| – | Landingpage mit Preistabelle (79–149 €/Monat) | #6 |

Berechnungsgrundlage (Kalkulations-Kern + Unit-Tests): Issue #2.
QA, Security und Dokumentation: Issue #7.

**Bewusst nicht im MVP:** Login, Rollen und Rechte, Multi-Tenant-Betriebe, Zahlungsabwicklung, E-Mail-Versand,
Angebotserstellung, Aufmaß, Plantafel, Belegerfassung per Foto, Offline-Modus, mitarbeiterspezifische
Stundensätze, konfigurierbare Ampelschwellen, Buchhaltungsexport.

## 2. Nutzerrollen (bewusste MVP-Vereinfachung)

| Rolle | Aufgaben im MVP | Zugriff |
| :--- | :--- | :--- |
| **Chef/Inhaber** | Baustelle anlegen, Dashboard lesen, exportieren, drucken, Fehlbuchungen stornieren | gesamte App |
| **Mitarbeiter** | Stunden oder Material auf eine Baustelle buchen | Erfassungsansicht |

Im MVP gibt es **keinen Login**. Die App läuft als Einzelinstanz pro Betrieb. Die Trennung der Rollen
ist als Roadmap-Punkt vorgemerkt und wird in der App offen als MVP-Einschränkung benannt.

## 3. Fachliche Definitionen

| Begriff | Definition |
| :--- | :--- |
| Angebots-Budget | Mit dem Kunden vereinbarte Auftragssumme in Euro (netto), > 0 |
| Geplante Stunden | Im Angebot einkalkulierte Arbeitsstunden, > 0 |
| Interner Stundensatz | Kostenverrechnungssatz des Betriebs (Lohn + Lohnnebenkosten + Gemeinkosten) in €/h, Vorschlag 45,00 |
| Stundenbuchung | Arbeitszeit eines Mitarbeiters auf einer Baustelle; Personalkosten = Stunden × Stundensatz |
| Materialbuchung | Material-Einkaufskosten (netto) auf einer Baustelle |
| Personalkosten | Summe aller Stundenbuchungen (Betrag beim Buchen mit dem aktuellen Satz der Baustelle fixiert) |
| Materialkosten | Summe aller Materialbuchungen |
| Gesamtkosten | Personalkosten + Materialkosten |
| Kostenquote | Gesamtkosten / Angebots-Budget |
| Marge (€) | Angebots-Budget − Gesamtkosten |
| Marge (%) | Marge (€) / Angebots-Budget × 100 |
| Ampel | **Grün:** Kostenquote ≤ 80 % · **Gelb:** > 80 % bis ≤ 100 % · **Rot:** > 100 %. Maßgeblich ist die auf 1 Nachkommastelle gerundete Kostenquote (80,0 % = Grün, 80,1 % = Gelb, 100,0 % = Gelb, 100,1 % = Rot) |
| Stunden über Plan | Hinweis, wenn gebuchte Stunden > geplante Stunden |
| Rundung | Geldbeträge: `decimal`, kaufmännisch auf 2 Nachkommastellen; Prozentwerte: 1 Nachkommastelle |

### 3.1 Referenzbeispiel

Baustelle „Badsanierung Huber“: Budget 4.500,00 €, geplante Stunden 60,0 h, Stundensatz 45,00 €/h.

| Buchung | Wirkung |
| :--- | :--- |
| 40,0 h (Mitarbeiter A) | Personalkosten 1.800,00 €, Quote 40,0 %, Marge 2.700,00 € (60,0 %), **Grün** |
| Material 1.650,00 € | Gesamtkosten 3.450,00 €, Quote 76,7 %, Marge 1.050,00 € (23,3 %), **Grün** |
| 8,5 h (Mitarbeiter B) | Personalkosten 2.182,50 €, Gesamtkosten 3.832,50 €, Quote 85,2 %, Marge 667,50 € (14,8 %), **Gelb** |

## 4. Kernfunktion K1 – Auftrags-/Baustellen-Anlage (Issue #3)

**Eingaben**

| Feld | Pflicht | Regeln | Standard |
| :--- | :--- | :--- | :--- |
| Projektname | ja | 2–80 Zeichen, getrimmt | – |
| Kunde (optional) | nein | ≤ 80 Zeichen | leer |
| Angebots-Budget (€) | ja | > 0, ≤ 10.000.000, max. 2 Nachkommastellen | – |
| Geplante Stunden | ja | > 0, ≤ 100.000, max. 2 Nachkommastellen | – |
| Interner Stundensatz (€/h) | ja | > 0, ≤ 1.000, max. 2 Nachkommastellen | 45,00 |

**Akzeptanzkriterien**

- [ ] Formular „Neuer Auftrag“ ist auf 360 px Breite ohne horizontales Scrollen bedienbar.
- [ ] Ungültige Eingaben werden clientseitig und serverseitig abgelehnt; die API liefert HTTP 400 mit
      Feldfehlern in `errors` (Feldname → Meldung) und deutscher Meldung.
- [ ] Gültige Eingaben liefern HTTP 201 mit der angelegten Baustelle inkl. Kennzahlen.
- [ ] Die Baustelle erscheint sofort im Dashboard und bleibt nach einem Neustart des Servers erhalten (SQLite).
- [ ] Zahlen mit Komma (`4500,50`) und Punkt (`1234.5`) werden akzeptiert.

## 5. Kernfunktion K2 – 10-Sekunden-Erfassung (Issue #4)

**Ablauf (mobile-first, eine Ansicht „Erfassen“)**

1. Baustelle über große Karten wählen (zuletzt verwendete zuerst, gemerkt in `localStorage`).
2. Art wählen: **Stunden** oder **Material** (Standard: Stunden).
3. Mitarbeitername einmal eingeben – wird in `localStorage` gemerkt.
4. Stunden: Schnellwahl `1 h`, `2 h`, `4 h`, `8 h` oder Stepper `−0,5` / `+0,5`, optional Notiz.
   Material: Betrag in € eingeben, optional Notiz.
5. Auf **Buchen** tippen.

**Ziel:** Standardfall (Stunden, bekannter Mitarbeiter) in ≤ 4 Tipps nach dem Öffnen der Erfassung und in
unter 10 Sekunden – ohne Tastatur.

**API:** `POST /api/projects/{id}/entries`

| Feld | Time | Material |
| :--- | :--- | :--- |
| `kind` | `"Time"` | `"Material"` |
| `employee` | 2–60 Zeichen, Pflicht | 2–60 Zeichen, Pflicht |
| `hours` | > 0, ≤ 24, max. 2 Nachkommastellen, Pflicht | verboten |
| `amount` | verboten (Server rechnet) | > 0, ≤ 1.000.000, max. 2 Nachkommastellen, Pflicht |
| `note` | optional, ≤ 140 Zeichen | optional, ≤ 140 Zeichen |

**Regeln**

- Bei `Time` berechnet der Server `amount = hours × hourlyRate` der Baustelle und speichert den Betrag
  fix am Eintrag (spätere Satzänderungen ändern bestehende Buchungen nicht).
- Antwort HTTP 201 mit `entry` und den aktualisierten Kennzahlen der Baustelle (`project`).
- Unbekannte Baustelle → HTTP 404. Ungültige Eingaben → HTTP 400 mit `errors`.
- Nach dem Buchen erscheint ein Toast mit der neuen Ampel, z. B. „Gebucht: 4,0 h auf ‚Badsanierung Huber‘.
  Ampel: Gelb – 85,2 % vom Budget.“
- Fehlbuchung stornieren: `DELETE /api/entries/{id}` (Chef, in der Detailansicht) → HTTP 204; unbekannte
  ID → HTTP 404. Die Kennzahlen werden sofort neu berechnet.

## 6. Kernfunktion K3 – Live-Ampel & Nachkalkulation (Issue #5)

**Dashboard (Startansicht der App)**

- Kopfzeile mit Gesamtübersicht: Anzahl Baustellen, Summe Budget, Summe Gesamtkosten, Summe Marge (€).
- Pro Baustelle eine Karte (mobil) bzw. eine Zeile (Desktop) mit:
  Ampellicht + Text („Im Budget“ / „Budget fast verbraucht“ / „Über Budget“), Projektname, Kunde (falls
  vorhanden), Budget, Gesamtkosten, Kostenquote in %, Fortschrittsbalken, Marge in € und %, gebuchte vs.
  geplante Stunden, Hinweis „Stunden über Plan“ falls zutreffend.
- Sortierung: Rot zuerst, dann Gelb, dann Grün; innerhalb gleicher Ampel neueste Baustelle zuerst.
- Buttons pro Karte: **Erfassen**, **Details**, **CSV**.
- „Aktualisieren“-Button und automatische Aktualisierung nach jeder Buchung. Die Zahlen kommen immer
  vom Server (eine Berechnungsquelle im Core).

**Detailansicht (aufklappbar oder eigene Ansicht)**

- Kennzahlen wie auf der Karte, zusätzlich Personalkosten und Materialkosten getrennt.
- Liste aller Buchungen (neueste zuerst): Datum/Uhrzeit, Mitarbeiter, Art, Stunden bzw. Betrag, Notiz,
  Button **Stornieren**.
- Button **Drucken** (öffnet die Druckansicht des Browsers) und **CSV**.

**CSV-Export**

- `GET /api/projects/{id}/export.csv` (eine Baustelle) und `GET /api/export.csv` (alle Baustellen).
- UTF-8 mit BOM, Trennzeichen `;`, Dezimalkomma, Zeilenende CRLF – öffnet sich in Excel (de-AT) korrekt.
- Spalten: `Baustelle;Kunde;Budget EUR;Geplante Stunden;Stundensatz EUR/h;Gebuchte Stunden;Personalkosten EUR;Materialkosten EUR;Gesamtkosten EUR;Restbudget EUR;Marge EUR;Marge Prozent;Ampel;Stundenabweichung h;Stand`
- Header: `Content-Type: text/csv; charset=utf-8`, `Content-Disposition: attachment; filename="margeblick_<slug>_<YYYY-MM-DD>.csv"`.
- Werte mit `;`, `"` oder Zeilenumbruch werden in Anführungszeichen gesetzt (RFC 4180).

**Druckansicht**

- Button **Drucken** ruft `window.print()` auf; `@media print` blendet Navigation, Buttons und Formulare
  aus und zeigt eine saubere Übersicht (Titel, Datum, Kennzahlen je Baustelle, optional Buchungsliste).
- Alternative direkte URL: `app.html?print=1` öffnet die App im Druckmodus.

## 7. Landingpage mit Preistabelle (Issue #6)

- `index.html` (öffentlich, ohne Login): Held mit Claim, Problem, 3 Kernfunktionen, Ampel-Erklärung,
  Preistabelle (Basis 79 €, Team 109 €, Pro 149 €; Preis pro Betrieb und Monat, netto; 14 Tage kostenlos;
  Zusatzfunktionen mit „geplant“ gekennzeichnet), FAQ-Hinweis „keine Zahlungsabwicklung im MVP“,
  Button „Live-Demo öffnen“ → `app.html`.
- Keine externen Skripte, Schriften oder Tracker; alles lokal.
- Responsiv von 360 px bis Desktop, semantisches HTML, gute Kontraste.

## 8. API-Übersicht

| Methode | Pfad | Zweck | Antwort |
| :--- | :--- | :--- | :--- |
| GET | `/api/health` | Lebenszeichen | 200 `{ "status": "ok" }` |
| GET | `/api/projects` | Alle Baustellen mit Kennzahlen (sortiert) | 200 `{ "projects": [...], "summary": {...} }` |
| POST | `/api/projects` | Baustelle anlegen | 201 Projekt · 400 Fehler |
| GET | `/api/projects/{id}` | Baustelle mit Kennzahlen und Buchungen | 200 · 404 |
| POST | `/api/projects/{id}/entries` | Stunden- oder Materialbuchung | 201 `{ entry, project }` · 400 · 404 |
| DELETE | `/api/entries/{id}` | Buchung stornieren | 204 · 404 |
| GET | `/api/projects/{id}/export.csv` | CSV einer Baustelle | 200 CSV · 404 |
| GET | `/api/export.csv` | CSV aller Baustellen | 200 CSV |
| POST | `/api/demo/reset` | Demo-Daten neu laden (nur wenn Demo-Modus aktiv) | 200 · 403 |

**Fehlerformat:** `{ "message": "…", "errors": { "feld": "Meldung" } }` (bei Validierungsfehlern).

**Projektobjekt (JSON):**

```json
{
  "id": 1,
  "name": "Badsanierung Huber",
  "customer": "Familie Huber",
  "budget": 4500.00,
  "plannedHours": 60.0,
  "hourlyRate": 45.00,
  "createdAt": "2026-12-25T10:00:00+00:00",
  "metrics": {
    "hoursLogged": 48.5,
    "hoursVariance": -11.5,
    "overPlannedHours": false,
    "laborCost": 2182.50,
    "materialCost": 1650.00,
    "totalCost": 3832.50,
    "remainingBudget": 667.50,
    "costRatioPercent": 85.2,
    "marginEuro": 667.50,
    "marginPercent": 14.8,
    "trafficLight": "Yellow",
    "trafficLabel": "Budget fast verbraucht"
  }
}
```

## 9. Datenmodell (SQLite)

```sql
CREATE TABLE IF NOT EXISTS projects (
  id            INTEGER PRIMARY KEY AUTOINCREMENT,
  name          TEXT NOT NULL,
  customer      TEXT NULL,
  budget        TEXT NOT NULL,        -- Dezimalzahl, InvariantCulture
  planned_hours TEXT NOT NULL,
  hourly_rate   TEXT NOT NULL,
  created_at    TEXT NOT NULL         -- ISO-8601
);

CREATE TABLE IF NOT EXISTS entries (
  id         INTEGER PRIMARY KEY AUTOINCREMENT,
  project_id INTEGER NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
  kind       TEXT NOT NULL CHECK (kind IN ('Time','Material')),
  employee   TEXT NOT NULL,
  hours      TEXT NULL,               -- nur bei kind = 'Time'
  amount     TEXT NOT NULL,           -- Euro, InvariantCulture
  note       TEXT NULL,
  created_at TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_entries_project ON entries(project_id);
```

- Datenbankdatei: `data/margeblick.db` (per Umgebungsvariable `MARGEBLICK_DB` überschreibbar, wird in
  `.gitignore` nicht versioniert).
- Demo-Daten: Ist die Datenbank leer und `MARGEBLICK_SEED_DEMO` nicht auf `0`/`false`, werden drei
  Demo-Baustellen (Grün, Gelb, Rot) angelegt.

## 10. Nicht-funktionale Anforderungen

- **Mobile-first:** Layout ab 360 px, Touch-Ziele ≥ 44 px, Kontraste WCAG AA, `aria-label` an der Ampel,
  `lang="de"`.
- **Sicherheit:** parametrisierte SQL-Abfragen, kein `innerHTML` mit Nutzerdaten, serverseitige Validierung,
  keine Secrets im Repo, keine Lead-Daten, keine externen Ressourcen.
- **Betrieb:** `dotnet run --project src/Margeblick.Api` startet App und Landingpage auf `http://localhost:5080`;
  keine bezahlten Dienste, keine Domain nötig.
- **Tests:** Unit-Tests (xUnit) für Ampelgrenzen, Marge, Stundenabweichung, Validierung und CSV-Format.
- **Sprache:** Oberfläche und Fehlermeldungen auf Deutsch, Beträge im Format `1.234,56 €` (de-AT).

## 11. Annahmen

- Interner Stundensatz = Kostenverrechnungssatz (nicht der dem Kunden verrechnete Preis).
- Materialkosten = Einkaufskosten netto; Belege werden im MVP nicht gespeichert.
- Ein Stundensatz je Baustelle; keine mitarbeiterspezifischen Sätze.
- Ampelschwellen fix 80 % / 100 %; konfigurierbare Schwellen sind Roadmap (Paket Team).

## 12. Issue-Mapping

| Issue | Titel | PR-Branch |
| :--- | :--- | :--- |
| #2 | Kalkulations-Kern mit Unit-Tests (Ampel, Marge, CSV) | `feature/2-calculation-core` |
| #3 | Baustellen-Anlage: API, SQLite und Formular | `feature/3-project-management` |
| #4 | 10-Sekunden-Erfassung: Stunden und Material mobil buchen | `feature/4-mobile-capture` |
| #5 | Live-Ampel, Nachkalkulation, CSV-Export und Druckansicht | `feature/5-live-dashboard` |
| #6 | Landingpage mit Preistabelle (79–149 €/Monat) | `feature/6-landing-pricing` |
| #7 | QA, Security- und Ausschlussregel-Prüfung und resume-ready README | `docs/7-qa-and-readme` |
