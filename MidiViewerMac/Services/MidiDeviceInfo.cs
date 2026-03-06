namespace MidiViewerMac.Services;

public sealed class MidiDeviceInfo
{
    public required int DeviceIndex { get; init; }
    public required string Name { get; init; }

    public override string ToString() => Name;
}
