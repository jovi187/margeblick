# Margeblick – Konzept, Positionierung & Pricing

Stand: 2026-12-25 · CEO Agent · Arbeitstitel war „BauKalkül“

## 1. Marke

| Punkt | Festlegung |
| :--- | :--- |
| **Name** | **Margeblick** (Kunstwort aus „Marge“ + „Blick“) |
| **Claim** | „Sie sehen auf einen Blick, ob Ihr Auftrag Geld verdient.“ |
| **Kurzpositionierung** | Die 10-Sekunden-Nachkalkulation für kleine Handwerksbetriebe. Kein ERP, keine Excel-Pflege. |
| **Tonalität** | Österreichisch-deutsch, direkt, konkret in Euro und Stunden. Keine Marketingsprache, keine Anglizismen. |
| **Zielgruppe** | Handwerksbetriebe in Österreich mit 3–25 Mitarbeitern: Installateure, Elektriker, Dachdecker/Spengler, Maler, Landschaftsgärtner. |

**Namensprüfung (Websuche am 25.12.2026, keine Register- oder Markenamtabfrage):**
„Baupuls“ ist belegt (Baupuls GmbH, 6175 Kematen in Tirol; baupuls.de), „BauKlar“ ist belegt (bauklar.ai,
bauklar.app), „Bauwaage“ ist belegt (bauwaage.de, Abschlagsrechnungsprüfung). Für „Margeblick“ gab es
keinen Treffer; `margeblick.at` hat keinen DNS-Eintrag. Vor einer Investition sind Firmenbuch, ÖPA/EUIPO
und die Domainregistrierung zu prüfen.

## 2. Problem

Kleine Handwerksbetriebe wissen nach einem Auftrag oft nicht, ob sie daran verdient oder draufgezahlt
haben. Die Gründe:

- **Zettel statt Daten:** 42 % der Handwerksbetriebe dokumentieren die Baustelle analog auf Papier
  (HERO/Statista 2025, 300 Betriebe ab 2 Mitarbeitern, D/AT/CH).
- **Excel wird nicht gepflegt:** In Österreich nutzen Betriebe Excel für Kalkulation, Planung, Angebote,
  Rechnungen und Zeiterfassung; nur 14 % haben automatisierte Abläufe (WKO/ZAB, 2023, 27 Betriebe).
- **Stunden werden geschätzt:** 27 % der Unternehmen schätzen den Stundenaufwand nur über „Arbeiter × Tage“
  (ZAB Bauproduktivitäts-Check 2024/25).
- **Der Verlust fällt zu spät auf:** Nachkalkulation passiert Wochen später oder nie. Ein Rechenbeispiel aus
  der Fachliteratur: 6 Prozentpunkte mehr unproduktive Zeit kosten einen Kleinbetrieb rund 10.500 € im Jahr
  (jasic-online.de, Drittquelle).

Große ERP-Systeme sind für 3–25 Mitarbeiter zu teuer und zu kompliziert. Leichte Tools decken meist
Angebot, Rechnung und Zeiterfassung ab – die Nachkalkulation bleibt ein Nebenprodukt oder kostet extra
(z. B. plancraft erst ab Tarif „Pro“ für 109,90 €/Monat).

## 3. Lösung – MVP mit 3 Kernfunktionen

1. **Auftrags-/Baustellen-Anlage:** Chef legt Projektname, Angebots-Budget (z. B. 4.500 €), geplante
   Stunden und den internen Stundensatz an.
2. **10-Sekunden-Erfassung (mobile-first):** Mitarbeiter bucht Arbeitsstunden oder Materialkosten mit
   wenigen Tipps auf die Baustelle – ohne Tastatur im Standardfall.
3. **Live-Ampel & Nachkalkulation:** Dashboard zeigt verbrauchte Kosten gegen Budget als Grün/Gelb/Rot,
   dazu Marge in Euro und Prozent, Stunden gegen Plan, CSV-Export und Druckübersicht.

**Ampellogik:** Grün ≤ 80 % des Budgets verbraucht · Gelb > 80 % bis 100 % · Rot > 100 %.
Zusätzlicher Hinweis „Stunden über Plan“, wenn mehr Stunden gebucht sind als geplant.

**Bewusst nicht im MVP:** Login/Rollen, Zahlungsabwicklung, E-Mail-Versand, Angebotsschreibung, Plantafel,
Belegerfassung, Offline-Modus.

## 4. Positionierung & USP

- **Fokus statt Funktionsumfang:** Margeblick beantwortet genau eine Frage – verdient dieser Auftrag noch
  Geld? – und zwar während der Baustelle, nicht drei Wochen danach.
- **10 Sekunden pro Buchung:** Drei Tipps für eine Standardbuchung. Keine Einschulung, kein Lehrgang.
- **Preis pro Betrieb, nicht pro Nutzer:** Ein Fixpreis, den ein Chef ohne Nachdenken freigibt.
- **Kein Systemwechsel nötig:** Margeblick ersetzt weder Buchhaltung noch Angebotserstellung. Es läuft
  neben dem bestehenden Werkzeug und schließt die Lücke zwischen Angebot und Gewinn.

## 5. Monetarisierung & Pricing

Zielpreis: **79–149 € pro Monat und Betrieb** (netto, jährliche Abrechnung). Im MVP gibt es **keine
Zahlungsabwicklung**; die Preise stehen auf der Landingpage und dienen im Pilot als Verhandlungsbasis
(Rechnung durch Jonas, manuell).

| Paket | Preis | Zielkunde | Leistung |
| :--- | :--- | :--- | :--- |
| **Basis** | **79 €/Monat** | 1–5 Mitarbeiter | Unbegrenzte Baustellen, Budget + geplante Stunden, 10-Sekunden-Erfassung (Stunden & Material), Live-Ampel & Marge, CSV-Export, Druckansicht, E-Mail-Support |
| **Team** (empfohlen) | **109 €/Monat** | bis 15 Mitarbeiter | Alles aus Basis + individuelle Ampel-Schwellen (geplant), Nachkalkulation je Mitarbeiter (geplant), Prioritäts-Support |
| **Pro** | **149 €/Monat** | bis 25 Mitarbeiter | Alles aus Team + Rollen & Rechte, Mitarbeiter sehen keine Marge (geplant), BMD-/DATEV-Export (geplant), API-Zugang (geplant) |

**Preisanker aus dem Wettbewerb (netto, Monat):** plancraft Business 59,90 € / Pro 109,90 € (Nachkalkulation
erst in Pro), ToolTime Team 149 € (bis 5 Mitarbeiter), HERO Select 69 € / OS 119 €, STREIT ca. 125 €
(Drittquelle), Craftboxx 15,99 €/Nutzer, Meisterwerk ab 59 €, Hawepro ab 49 €. Damit liegt Margeblick mit
79 € unter den Nachkalkulations-Tarifen der großen Anbieter und mit 149 € am oberen Rand für 25 Mitarbeiter.

**Pilotprogramm:** Die ersten 5 Betriebe testen 8 Wochen kostenlos. Danach 50 % Rabatt auf das Jahresabo
für 12 Monate, wenn sie eine kurze Rückmeldung geben.

## 6. Wettbewerb (Auszug)

| Anbieter | Fokus | Nachkalkulation / Ampel | Einstiegspreis netto |
| :--- | :--- | :--- | :--- |
| plancraft (DE) | Angebot, Aufmaß, Zeiterfassung, Rechnung | erst ab Tarif „Pro“ | 59,90 €/Monat (Business), 109,90 € (Pro) |
| ToolTime (DE) | Angebot, Rechnung, Planung, Zeiterfassung | keine Nachkalkulation | 79 € (Solo), 149 € (Team, bis 5 MA) |
| HERO (DE) | Komplett-ERP | Soll-Ist-Vergleich | 69 € (Select), 119 € (OS) |
| Craftboxx (DE) | Planung, Zeit, Doku | Soll-Ist-Stunden, Material | 15,99 €/Nutzer/Monat |
| STREIT (DE) | ERP für Elektro/SHK/Dach | Vor- und Nachkalkulation | auf Anfrage, ca. 125 € (Drittquelle) |
| Baunex (CH) | Offerte als Budget, Zeit/Material als Ist | Marge-Ampel Grün/Gelb/Rot | ab CHF 24/Benutzer/Monat |
| Hawepro (DE) | Nachkalkulation | Ampel in Projektdetails | ab 49 €/Monat |

**Marktlücke:** Es gibt Ampel-Tools (Baunex, Hawepro, timr) und es gibt ERP-Suiten mit Nachkalkulation.
Dazwischen fehlt ein österreichischer, radikal einfacher Einstieg für Betriebe mit 3–25 Mitarbeitern, die
weder ein ERP einführen noch Excel pflegen wollen.

## 7. Go-to-Market (erste 90 Tage)

1. **14 geprüfte Leads** aus Oberösterreich, Steiermark, Salzburg, Tirol und Kärnten (alle außerhalb des
   Bezirks Tulln, ohne den Namen Baumgartner, ohne Gastronomie). Leads und Ansprachen bleiben lokal.
2. **Manuelle Erstansprache durch Jonas** auf Basis der Entwürfe in `outreach-drafts.md` (max. 4–5 Sätze,
   konkreter Geld-Vorteil, eine klare Bitte: 20-Minuten-Test mit einer echten Baustelle).
3. **Pilotangebot:** 8 Wochen kostenlos, danach 50 % Rabatt für 12 Monate.
4. **Ziele:** aus 14 Leads 4 Antworten, 2 Demos, 1 Pilotkunde. Danach entscheidet Jonas über Domain,
   Hosting und Zahlungsabwicklung.

**Rechtlicher Hinweis zur Ansprache:** Unerbetene E-Mail-Werbung an Unternehmen ist in Österreich nach
§ 107 TKG 2021 nur eingeschränkt zulässig. Die Entwürfe sind daher reine Textvorschläge. Jonas prüft vor
jedem Versand, ob E-Mail, Telefon oder Post der passende und zulässige Weg ist.

## 8. Chancen & Risiken

| Risiko | Gegenmaßnahme |
| :--- | :--- |
| Mitarbeiter buchen nicht konsequent | 3 Tipps pro Buchung, große Schaltflächen, gemerkter Mitarbeitername |
| Preis wird mit 49-€-Tools verglichen | Verkauf über Nachkalkulation und Zeitersparnis, nicht über Funktionslisten |
| Etablierte Anbieter erweitern ihr Angebot | Fokus auf Österreich, Einfachheit und Preis pro Betrieb |
| Datenschutz (Mitarbeiterdaten) | MVP speichert lokal in SQLite; vor Produktivbetrieb EU-Hosting und DSGVO-Konzept |
| Kein Markenschutz geprüft | Vor Domainkauf und Außenauftritt Firmenbuch, ÖPA/EUIPO und Domain prüfen |

## 9. Nächste Schritte nach dem MVP

Pilotgespräche mit den 14 Leads → Login und Rollen → Zahlungsabwicklung → EU-Hosting → konfigurierbare
Ampelschwellen → Export nach BMD/RZL → Mobile-Optimierung mit echten Nutzern.
