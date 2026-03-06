using System.Globalization;

namespace MidiViewerMac.Models;

public sealed class MidiMessageRecord
{
    public DateTime Timestamp { get; init; }
    public int Channel { get; init; }
    public string MessageType { get; init; } = string.Empty;
    public int Status { get; init; }
    public int Data1 { get; init; }
    public int Data2 { get; init; }
    public string HexCode { get; init; } = string.Empty;
    public string ValueText { get; init; } = string.Empty;

    public string TimeText => Timestamp.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
}
