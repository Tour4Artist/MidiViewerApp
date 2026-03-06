# MIDI Viewer für Windows 10/11

Dieses Projekt ist eine schlanke WPF-Desktopanwendung im Stil eines MIDI-Monitors wie MIDIView.

## Umgesetzte Anforderungen

- Auswahl eines **USB-MIDI-Interfaces** im Hauptfenster
- Anzeige von **eingehenden MIDI-Nachrichten** (nur MIDI-In)
- Darstellung von:
  - MIDI-Kanal
  - Werte (`Data1`, `Data2`)
  - Nachrichtentyp
  - Hex-Code
- Großes **Statusfeld**:
  - **Rot**, wenn kein MIDI-Befehl ankommt
  - **Hellgrün für 2 Sekunden**, sobald ein MIDI-Befehl empfangen wurde
- Gewähltes MIDI-Interface wird unter `%LocalAppData%\MidiViewer\settings.json` gespeichert und beim nächsten Start automatisch wieder ausgewählt
- Ausgelegt für **Windows 10 und Windows 11**

## Technologie

- **C# / WPF / .NET 8 (Windows)**
- **NAudio** für MIDI-In

## Build in Visual Studio

1. Visual Studio 2022 öffnen
2. `MidiViewerApp.sln` laden
3. NuGet-Pakete wiederherstellen
4. Build-Konfiguration `Release` wählen
5. Projekt starten oder veröffentlichen

## Self-contained EXE veröffentlichen

Im Projektordner `MidiViewer`:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

Die erzeugte EXE liegt danach typischerweise unter:

```text
MidiViewer\bin\Release\net8.0-windows\win-x64\publish\MidiViewer.exe
```

## Hinweis zur Gerätekompatibilität

Die Anwendung verwendet die klassische Windows-MIDI-In-Schnittstelle über NAudio. Damit funktioniert sie mit sehr vielen Standard-USB-MIDI-Interfaces unter Windows 10/11. Eine absolute Garantie für **jedes** denkbare Interface kann ich seriös nicht geben, weil das letztlich auch vom jeweiligen Windows-Treiber des Herstellers abhängt.
