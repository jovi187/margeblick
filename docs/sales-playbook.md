# Harvey-Modus – Sales-Ablauf für Margeblick

Stand: 2027-01-02 · Vorbild: Open-Source-Vertriebsagent **Harvey** (heute Sellbird), angepasst an `AGENTS.md`

Harvey findet Firmen, liest deren Websites, schreibt kurze Kalt-E-Mails, versendet sie und bearbeitet Antworten.
In Margeblick übernimmt der Agent die Recherche- und Schreibarbeit. **Versand, Follow-ups und Terminbuchung bleiben bei Jonas.**
Die harten Ausschluss-Regeln in `AGENTS.md` gelten unverändert.

## 1. Was der Agent übernimmt

| Schritt | Im Harvey-Modus | Hinweis |
| :--- | :--- | :--- |
| Firmen finden | per Websuche nach Suchprofil | nur öffentliche Quellen, keine bezahlten Dienste |
| Signale lesen | Impressum, Kontakt-, Team- und Leistungsseiten | nur belegte Angaben, keine Vermutungen als Tatsache |
| Entscheider finden | öffentlich genannte Inhaber/Geschäftsführer | keine privaten Daten |
| E-Mail prüfen | nur öffentlich genannte Adresse (Impressum/Kontakt) | nie raten, nie kaufen |
| Erstansprache schreiben | ein Entwurf, 4–5 Sätze, deutsch | `[WARTE AUF FREIGABE]` in `outreach-drafts.md` |
| Antwort einordnen | wenn Jonas die Antwort in den Chat kopiert | Einordnung + Antwortentwurf, nichts wird gesendet |
| Pipeline pflegen | Status in `sales-pipeline.md` | Datei ist lokal und gitignored |

## 2. Was der Agent nicht macht

- **Kein Versand, kein Postfach, kein Kalender:** Der Agent sendet keine E-Mails und liest kein Postfach.
- **Keine Follow-up-Sequenzen:** Harvey schreibt Serien aus mehreren Mails. Hier gibt es bewusst nur eine Erstansprache; nach einer Absage wird nicht nachgefasst.
- **Kein Hintergrundbetrieb:** Der Agent arbeitet nur, wenn Jonas den Chat öffnet. Er läuft nicht von selbst und erinnert nicht von sich aus.
- **Keine bezahlten Dienste:** keine KI-APIs, keine Lead-Datenbanken, kein Scraping hinter Login oder Bezahlschranke.
- **Keine Lead-Daten im Repo:** Kontaktdaten stehen nur in den lokalen, ignorierten Dateien; in Chat, Issues oder PRs nur IDs und Anzahl.
- **Keine erfundenen Fakten:** Jede Personalisierung stammt aus einer öffentlichen Quelle mit URL und Abrufdatum.

## 3. Trigger

| Jonas schreibt | Was passiert |
| :--- | :--- |
| `Harvey, neuer Batch` (optional mit Gewerk, Bundesland, Anzahl) | neuer Lead-Batch nach Abschnitt 4 |
| `Harvey, Antwort von MB-xx: …` | Antwort-Triage nach Abschnitt 5 |
| `Harvey, Status` | kurze Übersicht aus `sales-pipeline.md` (nur IDs, Status, Anzahl) |
| `Harvey, Entwurf MB-xx überarbeiten` | überarbeitet den Entwurf, Status bleibt `[WARTE AUF FREIGABE]` |

## 4. Ablauf: neuer Lead-Batch

1. **QR-Blacklist prüfen:** `../tulln-qr-projekt/kontakte.md` öffnen und abgleichen. Fehlt die Datei, wird das in `leads.md` Abschnitt 1 vermerkt (wie am 25.12.2026).
2. **Suchprofil:** Handwerksbetrieb in Österreich, 3–25 Mitarbeiter, Gewerke Installateur/SHK, Elektro, Dachdecker/Spengler, Maler, Garten-/Landschaftsbau. **Kein** Betrieb aus Niederösterreich (PLZ 2xxx/3xxx, besonders 34xx), kein Name Baumgartner, keine Gastronomie.
3. **Recherche:** 10–15 Haupt-Leads und bei Bedarf Reserve. Für jeden Lead Impressum/Kontakt/Team/Leistungen öffnen und E-Mail, Firma, PLZ/Ort, Bundesland, Ansprechperson, Größe (Selbstauskunft), Beleg-URL und eine konkrete Beobachtung als Gesprächsansatz notieren.
4. **Ausschlussprüfung:** PLZ/Bundesland, Name, Branche und QR-Blacklist für jeden Lead prüfen und das Ergebnis in `leads.md` Abschnitt 1 festhalten.
5. **Entwürfe:** je Lead genau eine Erstansprache in `outreach-drafts.md`: 4–5 Sätze, deutsch, konkreter Geld-Vorteil, eine klare Bitte (20-Minuten-Test), nur belegte öffentliche Angaben, keine Links oder Tracking, Status `[WARTE AUF FREIGABE]`.
6. **Pipeline:** `sales-pipeline.md` mit Status und nächstem Schritt aktualisieren.
7. **Regelprüfung:** `python scripts/check-sales-files.py` ausführen und das Ergebnis berichten.
8. **Bericht an Jonas:** Anzahl Leads, Gewerke, Bundesländer, Prüfergebnisse, offene Punkte – ohne E-Mail-Adressen im Chat. Kein Versand.

## 5. Ablauf: Antwort-Triage

Jonas kopiert eine Antwort in den Chat. Der Agent:

1. ordnet sie ein: **Interesse**, **Einwand**, **Absage**, **Auto-Antwort** oder **Opt-out**;
2. setzt bei **Absage/Opt-out** den Status in `sales-pipeline.md` auf `Gesperrt – nicht mehr kontaktieren` und schlägt keine weitere Nachricht vor;
3. schreibt bei **Interesse/Einwand** auf Wunsch einen kurzen Antwortentwurf (4–5 Sätze) mit `[WARTE AUF FREIGABE]` in `outreach-drafts.md`;
4. nennt keine festen Termine – Jonas bestätigt Termine selbst;
5. sendet nichts und plant keine Erinnerung oder Nachfrage.

## 6. Statuswerte in `sales-pipeline.md`

`Neu` → `Recherchiert` → `Entwurf` → `[WARTE AUF FREIGABE]` → `Freigegeben (Jonas)` → `Gesendet (Jonas)` → `Antwort` → `Pilot` / `Absage` / `Gesperrt – nicht mehr kontaktieren`

Nur Jonas entscheidet über `Freigegeben` und `Gesendet`; der Agent trägt es nur nach Ansage ein.

## 7. Datenschutz und Recht

- `leads.md`, `outreach-drafts.md` und `sales-pipeline.md` stehen in `.gitignore` und werden **nie** committet.
- `python scripts/check-sales-files.py` prüft, dass diese Dateien nicht von Git verfolgt werden und die wichtigsten Ausschlussregeln eingehalten sind.
- Unerbetene E-Mail-Werbung an Unternehmen ist in Österreich nach § 107 TKG 2021 nur eingeschränkt zulässig. Jonas prüft vor jedem Versand den passenden und zulässigen Weg (E-Mail, Telefon, Post).
- Diese Datei enthält keine personenbezogenen Daten.
