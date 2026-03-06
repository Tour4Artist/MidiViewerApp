using NAudio.Midi;

namespace MidiViewer.Services;

public sealed class MidiInputService : IDisposable
{
    private MidiIn? _midiIn;

    public event EventHandler<MidiInMessageEventArgs>? MessageReceived;
    public event EventHandler<string>? ErrorOccurred;

    public IReadOnlyList<MidiDeviceInfo> GetInputDevices()
    {
        var devices = new List<MidiDeviceInfo>();
        for (var i = 0; i < MidiIn.NumberOfDevices; i++)
        {
            var info = MidiIn.DeviceInfo(i);
            devices.Add(new MidiDeviceInfo
            {
                DeviceIndex = i,
                Name = info.ProductName
            });
        }

        return devices;
    }

    public void Open(MidiDeviceInfo device)
    {
        Close();

        try
        {
            _midiIn = new MidiIn(device.DeviceIndex);
            _midiIn.MessageReceived += OnMessageReceived;
            _midiIn.ErrorReceived += OnErrorReceived;
            _midiIn.Start();
        }
        catch (Exception ex)
        {
            Close();
            throw new InvalidOperationException($"Das MIDI-Interface '{device.Name}' konnte nicht geöffnet werden.", ex);
        }
    }

    public void Close()
    {
        if (_midiIn is null)
        {
            return;
        }

        _midiIn.MessageReceived -= OnMessageReceived;
        _midiIn.ErrorReceived -= OnErrorReceived;

        try
        {
            _midiIn.Stop();
        }
        catch
        {
        }

        _midiIn.Dispose();
        _midiIn = null;
    }

    private void OnMessageReceived(object? sender, MidiInMessageEventArgs e)
    {
        MessageReceived?.Invoke(this, e);
    }

    private void OnErrorReceived(object? sender, MidiInMessageEventArgs e)
    {
        ErrorOccurred?.Invoke(this, $"MIDI-Fehler: 0x{e.RawMessage:X8}");
    }

    public void Dispose()
    {
        Close();
        GC.SuppressFinalize(this);
    }
}
