#!/usr/bin/env python3
"""Lokale Regelprüfung für den Harvey-Modus (Sales-Dateien).

Prüft die wichtigsten harten Regeln aus AGENTS.md für die lokalen, gitignorierten Dateien:
  leads.md, outreach-drafts.md, sales-pipeline.md

Aufruf:
  python scripts/check-sales-files.py

Das Skript ist eine Hilfe. Der manuelle Blick auf jeden Lead bleibt Pflicht.
"""
from __future__ import annotations

import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SENSITIVE_FILES = ("leads.md", "outreach-drafts.md", "sales-pipeline.md")
BLACKLIST = ROOT.parent / "tulln-qr-projekt" / "kontakte.md"

# Niederösterreich: PLZ 2xxx (ohne 20xx, dort stehen Jahreszahlen) und 3xxx.
# Nur "PLZ + Ort" oder "PLZ 1234" prüfen, damit Telefonnummern wie "+43 7727 3136" nicht anschlagen.
NOE_PLZ = (
    re.compile(r"(?<!\d)(?:2[1-9]\d{2}|3\d{3})\s+[A-ZÄÖÜ][A-Za-zÄÖÜäöüß.-]+"),
    re.compile(r"(?i)\bPLZ\s*:?\s*(?:2[1-9]\d{2}|3\d{3})(?!\d)"),
)
FORBIDDEN_NAME = re.compile(r"baumgartner", re.IGNORECASE)
GASTRO = re.compile(
    r"\b(?:gasthaus|gasthof|gasthäuser|gaststätte|café|cafe|kaffeehaus|hofladen|heurige[rn]?|heuriger"
    r"|restaurant|gastronomie|wirtshaus|pizzeria|imbiss)\b",
    re.IGNORECASE,
)
# Zeilen, die eine Regel erklären (z. B. "Kein Baumgartner", "PLZ 3430 ... ausgeschlossen"),
# sind keine Lead-Daten und werden von der Wortprüfung ausgenommen.
RULE_CONTEXT = re.compile(
    r"\b(?:kein|keine|keinen|keiner|nicht|niemals|tabu|gesperrt|ausgeschlossen|verboten|regel|regeln"
    r"|prüfprotokoll|hinweise)\b",
    re.IGNORECASE,
)
DRAFT_HEADING = re.compile(r"^##\s+.*\bMB-[A-Z0-9]+\b.*$", re.MULTILINE)
RECIPIENT_LINE = re.compile(r"^\s*-\s*\*\*An:\*\*\s*(.+)$", re.MULTILINE)
EMAIL = re.compile(r"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")
MARKER = "[WARTE AUF FREIGABE]"


def read(name: str) -> str | None:
    path = ROOT / name
    return path.read_text(encoding="utf-8") if path.is_file() else None


def is_tracked(name: str) -> bool | None:
    try:
        result = subprocess.run(
            ["git", "-C", str(ROOT), "ls-files", "--", name],
            capture_output=True,
            text=True,
            check=False,
        )
    except OSError:
        return None
    return bool(result.stdout.strip()) if result.returncode == 0 else None


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")

    errors: list[str] = []
    notes: list[str] = []

    print("Sales-Regelprüfung (Harvey-Modus)")
    print("=" * 40)

    for name in SENSITIVE_FILES:
        tracked = is_tracked(name)
        if tracked is None:
            notes.append("Git nicht verfügbar – Prüfung auf versionierte Lead-Dateien übersprungen.")
            break
        if tracked:
            errors.append(f"{name}: wird von Git verfolgt und muss aus dem Index entfernt werden!")

    files = {name: read(name) for name in SENSITIVE_FILES}
    present = [name for name, text in files.items() if text is not None]
    if not present:
        print("Keine lokalen Sales-Dateien gefunden (leads.md, outreach-drafts.md, sales-pipeline.md).")
        print("Hinweis: Diese Dateien sind lokal und werden nicht versioniert.")
        return 1 if errors else 0

    for name, text in files.items():
        if text is None:
            notes.append(f"{name} nicht vorhanden – übersprungen.")
            continue
        for number, line in enumerate(text.splitlines(), start=1):
            if RULE_CONTEXT.search(line):
                continue
            for match in FORBIDDEN_NAME.finditer(line):
                errors.append(f"{name}:{number}: Tabu-Name '{match.group(0)}' gefunden.")
            for match in GASTRO.finditer(line):
                errors.append(f"{name}:{number}: Gastro-Begriff '{match.group(0)}' gefunden.")
            for pattern in NOE_PLZ:
                for match in pattern.finditer(line):
                    plz = re.search(r"\d{4}", match.group(0)).group(0)
                    errors.append(f"{name}:{number}: PLZ '{plz}' liegt in Niederösterreich.")

    # Entwürfe: jede MB-Überschrift braucht die Freigabe-Kennzeichnung.
    drafts = files.get("outreach-drafts.md")
    if drafts is not None:
        for match in DRAFT_HEADING.finditer(drafts):
            heading = match.group(0)
            if MARKER not in heading:
                line_no = drafts.count("\n", 0, match.start()) + 1
                errors.append(f"outreach-drafts.md:{line_no}: Entwurf ohne Kennzeichnung {MARKER}.")

        leads = files.get("leads.md")
        if leads is not None:
            recipients = {m.group(1).strip() for m in RECIPIENT_LINE.finditer(drafts)}
            for recipient in sorted(recipients):
                email_match = EMAIL.search(recipient)
                if not email_match:
                    errors.append(f"outreach-drafts.md: Empfänger ohne E-Mail-Adresse: {recipient!r}")
                elif email_match.group(0) not in leads:
                    errors.append(
                        f"outreach-drafts.md: Empfänger {email_match.group(0)} steht nicht in leads.md."
                    )
            if recipients:
                notes.append(f"{len(recipients)} Empfänger gegen leads.md geprüft.")
        else:
            notes.append("leads.md fehlt – Empfängerabgleich übersprungen.")

    if BLACKLIST.is_file():
        notes.append(
            "QR-Blacklist vorhanden (../tulln-qr-projekt/kontakte.md) – vor jeder Recherche manuell abgleichen."
        )
    else:
        notes.append(
            "QR-Blacklist nicht vorhanden (../tulln-qr-projekt/kontakte.md) – Abwesenheit in leads.md vermerken."
        )

    for note in notes:
        print(f"  Hinweis: {note}")
    for error in errors:
        print(f"  FEHLER: {error}")

    print("-" * 40)
    if errors:
        print(f"Ergebnis: {len(errors)} Fehler gefunden.")
        return 1
    print(f"Ergebnis: OK – 0 Fehler ({len(present)} lokale Dateien geprüft).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
