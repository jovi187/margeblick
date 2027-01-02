# AGENTS.md – Margeblick (Arbeitstitel: BauKalkül)

Verbindliche Arbeitsanweisung für alle Agenten und künftigen Sessions in diesem Repository.
Diese Regeln gelten für Menschen und Agenten gleichermaßen.

## Produkt in einem Satz

**Margeblick** ist ein B2B-Micro-SaaS für kleine österreichische Handwerksbetriebe (3–25 Mitarbeiter):
Angebots-Budget und geplante Stunden pro Baustelle erfassen, Arbeitsstunden und Material mobil in
10 Sekunden buchen und live auf einer Grün/Gelb/Rot-Ampel sehen, ob der Auftrag noch Gewinn macht.

## Harte Ausschluss-Regeln (ABSOLUTE PFLICHT – niemals brechen!)

1. **Geografischer Ausschluss (Umgebung):** Niemals Betriebe aus **Michelhausen**, **Tulln an der Donau**
   oder den umliegenden Gemeinden im **Bezirk Tulln** recherchieren, kontaktieren oder als Lead aufnehmen.
   Verbotene PLZ (nicht abschließend): 3430, 3441, 3442, 3443, 3451, 3452, 3454, 3462.
   **Sicherheitsregel:** Keine Leads aus Niederösterreich / PLZ `34xx`. Leads ausschließlich aus anderen
   Regionen Österreichs (Oberösterreich, Steiermark, Salzburg, Tirol, Kärnten).
2. **QR-Projekt-Blacklist:** Vor JEDER Lead-Recherche `../tulln-qr-projekt/kontakte.md` abgleichen (falls
   vorhanden). Keine Firma, keine Domain und keine Person aus dieser Liste darf jemals in `leads.md` landen.
3. **Tabu-Namen:** Betriebe und Kontakte mit dem Namen **Baumgartner** sind komplett gesperrt. Sie werden
   niemals recherchiert, angeschrieben oder beantwortet.
4. **Branchen-Ausschluss:** Gasthäuser, Cafés, Hofläden, Heurige und Gastronomie sind tabu. Erlaubt sind
   nur Handwerksbetriebe (z. B. Installateure, Elektriker, Dachdecker, Maler, Landschaftsgärtner).
5. **Keine autonomen E-Mails / Follow-ups:** Es werden **niemals** E-Mails oder Follow-up-Mails automatisch
   versendet oder geplant. Alle Texte landen ausschließlich als Entwurf in `outreach-drafts.md` zur
   manuellen Freigabe durch Jonas. Jeder Entwurf trägt die Kennzeichnung `[WARTE AUF FREIGABE]`.

## Tech-, Tool- & Budget-Regeln

- **Kostenlos-Prinzip:** Nur Free-Tier-Hosting, kostenlose Datenbanken (SQLite für das MVP), keine bezahlten
  KI-APIs, keine Domain-Registrierung und keine Zahlungsabwicklung vor echtem Kundeninteresse.
- **Tech-Stack:** C# / .NET (Backend/API) + SQL/SQLite + HTML/CSS/JavaScript (sauberes, modernes,
  mobile-first Frontend). Python ist für Skripte/Exporte erlaubt.
- **GitHub & Copilot:** Arbeit über **GitHub Issues**, **Feature-Branches** und **Pull Requests** – kein
  direkter Push auf `main` (außer dem initialen Commit). GitHub Copilot oder integrierte Coding-Agents
  dürfen für Code-Generierung, Refactoring und Unit-Tests genutzt werden.
- **Datenschutz für Portfolio:** `leads.md` und `outreach-drafts.md` stehen zwingend in `.gitignore`.
  Fremde E-Mail-Adressen und Kontaktdaten dürfen **niemals** im öffentlichen Repo oder in der Git-Historie
  landen. Keine API-Keys oder Secrets committen.

## Agenten-Struktur (klare Trennung, keine Überschneidungen)

| Agent | Verantwortung | Output |
| :--- | :--- | :--- |
| **CEO Agent** | Legt Namen, Positionierung und Pricing fest, überwacht den Ablauf und erstellt die Abschluss-Übersicht. | `concept.md`, `status.md` |
| **Market Researcher Agent** | Führt alle Blacklist- & PLZ-Prüfungen durch, recherchiert 10–15 reale Handwerksbetriebe außerhalb von Michelhausen/Tulln/Bezirk Tulln (ohne Baumgartner, ohne Gastro) & deren Pain Points. | `leads.md` (nur lokal, in `.gitignore`!) |
| **Product Manager Agent** | Definiert den MVP-Scope (max. 3 Kernfunktionen), erstellt Spezifikationen und legt GitHub Issues als Aufgabenliste an. | GitHub Issues, `docs/requirements.md` |
| **Coding Agent (Freebuff / GitHub Copilot)** | Initialisiert das Repo, baut das MVP im Ordner `/src`, arbeitet Issue für Issue über Branches & PRs ab und ergänzt Unit-Tests für die Kalkulations-/Margenlogik. | GitHub Repo, `/src`, PRs, Unit-Tests |
| **QA Agent** | Testet das MVP und die Berechnungslogik, prüft Blacklist-/PLZ-Einhaltung und Security (keine Secrets/Lead-Daten im Git-Verlauf!). | `docs/qa-report.md` |
| **Sales Agent (nur Entwurf!)** | Schreibt individuelle, kurze Erstansprachen (max. 4–5 Sätze, klarer Geld-Vorteil, kein Marketing-Blabla) für die geprüften Leads, ordnet Antworten ein und führt die lokale Pipeline. Ablauf: `docs/sales-playbook.md` (Harvey-Modus). | `outreach-drafts.md` (in `.gitignore`!, `[WARTE AUF FREIGABE]`), `sales-pipeline.md` (lokal) |

## Pflicht-Dateien

| Datei | Zweck | Versioniert? |
| :--- | :--- | :--- |
| `AGENTS.md` | Diese Regeln und Agenten-Struktur. | ja |
| `tracker.md` | Fortschritts-Tracker aller Aufgaben & Agenten-Schritte. | ja |
| `concept.md` | Name, Positionierung, Zielgruppe, Pricing. | ja |
| `status.md` | Aktueller Projektstatus und Abschluss-Übersicht. | ja |
| `docs/requirements.md` | MVP-Scope und Spezifikation. | ja |
| `docs/qa-report.md` | QA-, Security- und Blacklist-Prüfbericht. | ja |
| `README.md` | Resume-ready Projektbeschreibung (ohne private Lead-Daten). | ja |
| `leads.md` | Recherchierte Leads inkl. Kontaktdaten. | **nein – lokal, `.gitignore`** |
| `outreach-drafts.md` | Individuelle Erstansprachen als Entwurf. | **nein – lokal, `.gitignore`** |
| `sales-pipeline.md` | Lokale Statusliste der Leads im Harvey-Modus (ID, Status, nächster Schritt). | **nein – lokal, `.gitignore`** |

## Harvey-Modus (Sales-Ablauf)

Vertriebsablauf nach Vorbild des Open-Source-Agenten Harvey, angepasst an diese Regeln. Details: `docs/sales-playbook.md`.

- Der Agent recherchiert Leads, prüft die Ausschlussregeln, schreibt Erstansprachen als Entwurf und ordnet Antworten ein.
- Er sendet **nie** E-Mails, plant **keine** Follow-ups, greift auf kein Postfach zu und läuft nicht im Hintergrund.
- Status führt er in `sales-pipeline.md` (lokal, `.gitignore`). Regelprüfung: `python scripts/check-sales-files.py`.

## MVP-Scope (max. 3 Kernfunktionen)

1. **Auftrags-/Baustellen-Anlage:** Projektname, Angebots-Budget (z. B. 4.500 €), geplante Stunden und
   interner Stundensatz.
2. **10-Sekunden-Erfassung (mobile-first):** Mitarbeiter buchen Arbeitsstunden und Materialkosten mit
   möglichst wenigen Eingaben direkt auf eine Baustelle.
3. **Live-Ampel & Nachkalkulation:** Dashboard mit verbrauchten Kosten vs. Budget (Grün/Gelb/Rot), aktueller
   Marge sowie CSV-Export und Druckübersicht.

Nicht im MVP: Login/Rollen, echte Zahlungsabwicklung, E-Mail-Versand, OCR, Plantafel, Angebotsschreibung.

## Ampelfunktion (fachliche Definition)

- `Kostenquote = (Personalkosten + Materialkosten) / Angebots-Budget`
- **Grün:** Kostenquote ≤ 80 % · **Gelb:** > 80 % bis ≤ 100 % · **Rot:** > 100 %
- `Personalkosten = gebuchte Stunden × interner Stundensatz` (Satz wird beim Buchen als Betrag fixiert)
- `Marge (€) = Budget − Gesamtkosten` · `Marge (%) = Marge (€) / Budget × 100`
- Zusätzlicher Hinweis „Stunden über Plan“, wenn `gebuchte Stunden > geplante Stunden`.
- Geldbeträge: `decimal`, kaufmännisch auf 2 Nachkommastellen gerundet; Prozentwerte auf 1 Stelle.

## Arbeitsweise

- Jede Änderung nach dem initialen Commit läuft über einen Branch (`feature/…`, `docs/…`, `fix/…`) und
  einen Pull Request mit `Closes #<issue>`.
- Vor jedem Commit: `dotnet build` und `dotnet test` müssen grün sein.
- `leads.md`, `outreach-drafts.md` und `sales-pipeline.md` werden **niemals** gestaged oder committet. Vor jedem Push prüfen:
  `git status --short` und `git ls-files | grep -E "leads|outreach|sales-pipeline"` (muss leer sein); zusätzlich `python scripts/check-sales-files.py`.
- Keine Secrets, Tokens oder echten Kunden-/Lead-Daten in Issues, PRs, Commits oder Doku.

## Build, Test, Run

```bash
dotnet build Margeblick.sln -c Release
dotnet test tests/Margeblick.Core.Tests/Margeblick.Core.Tests.csproj
dotnet run --project src/Margeblick.Api
# App: http://localhost:5080  ·  Landing: http://localhost:5080/index.html
```
