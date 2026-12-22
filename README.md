# Teilnehmerliste

Druckt Anmeldelisten für Tischtennisturniere aus der XML-Datei mit den Turnierteilnehmern (TournamentPortal-Format von liga.nu).
Läuft ohne Installation auf Mac und Windows.

## Benutzung

1. Programm aus dem neuesten [Release](../../releases/latest) herunterladen.
2. XML-Datei auswählen. Oder „Von click-TT laden …“: Das Programm öffnet click-TT im Browser und erkennt die Datei, sobald sie im Ordner „Downloads“ gesichert ist.
3. Gewünschte Klassen anhaken und „Drucken (PDF öffnen)“ wählen.

Die Liste enthält je Spieler Kästchen für „Da“ und „Bezahlt“, Name, Verein, TTR-Wert und ein Feld für den Doppelpartner.
Gemeldete Doppelpartner sind eingetragen, die Warteliste steht am Ende der Klasse.

| Rechner | Datei |
|---|---|
| Windows 10/11, 64-Bit | `Teilnehmerliste-Windows.exe` |
| Mac mit Apple-Chip, ab macOS 14 | `Teilnehmerliste-Mac-AppleChip.zip` |
| Mac mit Intel, ab macOS 14 | `Teilnehmerliste-Mac-Intel.zip` |

Die Programme sind nicht signiert, deshalb erscheint beim ersten Start eine Warnung:

- **Windows:** „Weitere Informationen“ → „Trotzdem ausführen“
- **Mac:** Systemeinstellungen → Datenschutz & Sicherheit → „Dennoch öffnen“

## Datenschutz

Das Programm selbst arbeitet offline; die Anmeldung bei click-TT findet nur im Browser statt.
Von click-TT gesicherte Dateien bleiben im Ordner „Downloads“, bis sie dort gelöscht werden. Jeder Druck legt ein PDF mit den Namen im temporären Ordner des Rechners ab.
Turnierdateien enthalten personenbezogene Daten und gehören nicht in dieses Repository.

## Selbst bauen

Benötigt das .NET 10 SDK. `./pakete-bauen.sh` baut auf einem Mac alle Pakete in den Ordner `dist`.

## Lizenz

[MIT](LICENSE)
