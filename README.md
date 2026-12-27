# EVSE-WB Modbus Manager

Ein schlankes, natives Windows-Tool (C# / .NET WinForms) zum Auslesen und Konfigurieren von **EVSE-DIN / EVSE-WB** Ladecontrollern über Modbus RTU – entwickelt als moderne Windows-10/11-Alternative zur veralteten `EVSE_Control.exe` sowie für Nutzer von **openWB 2.x** (wo das frühere `evseconfig.php` nicht mehr existiert).

<img width="966" height="653" alt="grafik" src="https://github.com/user-attachments/assets/6b90177d-aeba-44a8-9723-62ae4d2882a3" />


## ✨ Funktionen

* **Live-Status & Steuerung (Register 1000–1007):**
  * Fahrzeug-Status im Klartext (*Bereit*, *Verbunden*, *Lädt*, *Fehler*)
  * Anzeige von aktuellem Ladestrom, PP-Kabel-Limit, Firmware-Revision, Hardware-Typ und Fehlercode
  * Optionales Live-Polling (Aktualisierung alle 2 Sekunden)
  * Direktes Setzen des Live-Soll-Ladestroms (Register `1000`)
* **Dauerhafte Konfiguration im EEPROM (Register 2000–2007):**
  * `[2000]` Notfall-Ladestrom nach Neustart (`0` oder `6–32 A`)
  * `[2007]` Maximaler hardcodierter Ladestrom (`0` = per PP-Widerstand, `6–32 A` = festes Limit)
  * `[2002]` Minimaler Ladestrom (`5–16 A`)
  * `[2001]` Modbus Slave-ID (`1–247`)
  * `[2003]` Analog-Eingang Modus (`0` = Modbus, `1` = Aktiv)
  * `[2004]` Konfigurations-Bits
* **Kompakt & ohne Zusatz-DLLs:** Eigenständige Modbus-RTU-Implementierung (Funktionscodes `0x03` und `0x10`) in einer einzigen `.exe`.

## 🚀 Schnellstart & Nutzung

1. **Herunterladen:** Lade die aktuelle `EvseManager.exe` (oder das `.zip`-Archiv) unter **[Releases](../../releases)** herunter.
2. **Anschließen:** Verbinde deinen USB-RS485-Adapter mit der EVSE (**A auf A**, **B auf B**) und stelle sicher, dass die EVSE mit 230 V versorgt wird. *(Falls die EVSE in einer openWB verbaut ist, einfach den bereits in der openWB verbauten USB-RS485-Adapter am Raspberry abstecken und über eine USB-Verlängerung am PC anschließen)*
3. **Starten:** Starte `EvseManager.exe` per Doppelklick.
   * *Hinweis:* Falls auf dem PC noch keine passende **.NET Desktop Runtime** installiert ist, öffnet Windows automatisch einen Dialog zum Nachinstallieren.
4. **Auslesen & Ändern:** Wähle deinen **COM-Port** und die **Slave-ID** (Standard: `1`), klicke auf **„Jetzt auslesen“**, passe bei Bedarf einen Wert an und klicke auf **„Speichern“**.

## 🛠️ Selbst kompilieren

Voraussetzung ist das installierte [.NET SDK](https://microsoft.com) (Windows):

```cmd
dotnet restore
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none
```

## ⚠️ Sicherheitshinweis

Die Nutzung erfolgt auf eigene Verantwortung. Arbeiten an geöffneten Wallboxen dürfen nur im spannungsfreien Zustand und durch qualifiziertes Fachpersonal durchgeführt werden. Stelle sicher, dass eingestellte Stromstärken (insbesondere in Register `2000` und `2007`) niemals die zulässige Belastbarkeit von Zuleitung, Absicherung, Schützen und Ladekabel überschreiten.
