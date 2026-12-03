# ViscaCamLink 1.0.0

[English](https://github.com/misorrek/ViscaCamLink/blob/v1.0.0/Docs/RELEASE-NOTES-1.0.0.md)

Mit ViscaCamLink 1.0.0 kommt die Voll-Version: Steuere mehrere Kameras, organisiere benannte Voreinstellungen und nutze eine kompakte Ansicht, anpassbare Hotkeys und Maussteuerung.

## Highlights

- **Kameraprofile**: Speichere mehrere Kameras und wechsle direkt im Hauptfenster zwischen ihnen. Verwalte sie in einem separaten Dialog, der die aktive Kamera sowie die Verbindungsdetails anzeigt.
- **Kompakte Ansicht**: Aktiviere diese Option, um die minimierte App durch ein kleines Fenster für Voreinstellungen, Kamerabewegung und Zoom zu ersetzen.
- **Voreinstellungen**: Organisiere benannte Voreinstellungen in Gruppen mit bis zu 255 Speicherplätzen pro Kamera. Wähle zwischen einer Numpad- oder Standardanordnung.
- **Eigene Hotkeys**: Lege Tastenkombinationen für Voreinstellungen, Kamerabewegung, Zoom, Kameraprofile und Voreinstellungsgruppen fest. Bestimme, ob sie auch funktionieren sollen, wenn eine andere Anwendung aktiv ist.
- **Maussteuerung**: Halte die mittlere Maustaste gedrückt und ziehe, um die Kamera zu schwenken oder zu neigen. Je weiter du dich von der Mitte entfernst, desto schneller bewegt sich die Kamera.
- **Designs**: Wähle zwischen einem hellen oder dunklen Design oder übernimm automatisch das Windows-App-Design.
- **Support**: In den Optionen findest du die täglichen Protokolle, kannst deren Detailgrad anpassen und die aktuelle App-Version prüfen. Wenn du ein Problem meldest, gib bitte die Versionsnummer an und füge eine Protokolldatei bei.

## Verbesserungen

- Position und Größe des Fensters werden gespeichert und beim nächsten Öffnen wiederhergestellt.
- Numpad-Hotkeys für Voreinstellungen funktionieren standardmäßig nur in ViscaCamLink. Aktiviere globale Hotkeys, wenn du sie auch in anderen Apps nutzen möchtest.
- Der Verbindungsstatus meldet, wenn eine Kamera nicht erreichbar ist, und aktualisiert sich bei der erneuten Verbindung.
- Der neue eigenständige Windows-Installer benötigt keine separate .NET-Installation.

## Fehlerbehebungen

- Kamerabewegung und Zoom werden gestoppt, wenn die App den Fokus verliert oder die Maustaste unerwartet losgelassen wird. Stoppbefehle haben Vorrang vor bereits wartenden Bewegungsbefehlen.
- Verbindungsversuche laufen jetzt nach einer festgelegten Zeit ab, statt auf den längeren Timeout des Betriebssystems zu warten.
- Bei erneuten Verbindungsversuchen und Kamerwechseln führen sich überschneidende Verbindungsversuche weder zu einem veralteten Verbindungsstatus noch zum Absturz der App.
- Beim Speichern von Voreinstellungen werden Kamerafehler gemeldet, statt fälschlich Erfolg anzuzeigen. Wenn eine Gruppe nicht hinzugefügt werden kann, wird nicht mehr zu einer anderen Gruppe gewechselt.
- Einstellungen und Hotkeys werden mit Sicherungskopien zuverlässiger gespeichert. Ungültige oder unvollständige gespeicherte Daten verhindern den App-Start nicht mehr.
- Gedrückt gehaltene Hotkeys werden freigegeben, wenn die App deaktiviert wird oder ihr Tastatur-Hook verloren geht.
- Ungültige VISCA-Antworten und Befehlsparameter werden zurückgewiesen, statt als gültige Kamerareaktionen behandelt zu werden.
- Wiederholte App-Starts öffnen keine mehreren Instanzen mehr.

## Update von 0.3.0

- 1.0.0 verwendet einen neuen Installer (`ViscaCamLink.App-win-Setup.exe`). Er installiert pro Benutzer ohne Administratorrechte unter `%LocalAppData%\ViscaCamLink.App\`. Version 0.3.0 bietet das Update automatisch an.
- Beim ersten Start werden Kamera-IP-Adresse und Port, Sichtbarkeit der Panels, Geschwindigkeiten und Sprache automatisch aus 0.3.0 übernommen.
- Ist die alte Version noch installiert, bietet die App einmalig deren Deinstallation an (dafür ist eine Administratorbestätigung erforderlich). Du kannst sie auch später unter Windows-Einstellungen → Apps entfernen. Alte portable Ordner bleiben unberührt und können selbst gelöscht werden.
- Speicherorte:
  - Einstellungen, Voreinstellungen und Hotkeys: `%AppData%\ViscaCamLink\` (bleiben bei Update und Deinstallation erhalten)
  - Protokolle: `%LocalAppData%\ViscaCamLink.App\logs\` (werden 14 Tage aufbewahrt)

## Voraussetzungen

- Windows 10 oder 11, x64
- Keine .NET-Installation erforderlich

## Bekannte Einschränkungen

- Ein Doppelklick auf einen Gruppen-Tab wechselt zuerst die Gruppe und startet dann das Umbenennen. Maximal 25 vollständige Gruppen plus eine 26. Gruppe mit 5 Voreinstellungen; viele Gruppen verteilen sich auf mehrere Tab-Zeilen.
- Escape kann nicht als Hotkey belegt werden. Nur die Voreinstellungen 0–9 der aktiven Gruppe können Hotkeys haben.
- Die Verbindungsprüfung sendet alle 5 Sekunden eine kleine Abfrage. Ein kurzer Ausfall zeigt vorübergehend einen Verbindungsfehler an, der sich von selbst wieder auflöst.
- Diagonale Bewegung mit Höchstgeschwindigkeit verläuft nicht exakt im 45°-Winkel (Schwenk- und Neige-Höchstgeschwindigkeit unterscheiden sich, wie bei echten Kameras).
- Nicht abgefangene Fehler werden protokolliert, aber die App schließt sich ohne Absturzdialog.
- Iris- und Fokussteuerung sind nicht Teil dieses Releases.
