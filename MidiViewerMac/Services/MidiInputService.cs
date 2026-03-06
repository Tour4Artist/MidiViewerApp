using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Multimedia;

namespace MidiViewerMac.Services;

public sealed class MidiMessageArgs : EventArgs
{
    public int Channel { get; init; }
    public int Status { get; init; }
    public int Data1 { get; init; }
    public int Data2 { get; init; }
    public string MessageType { get; init; } = string.Empty;
}

public sealed class MidiInputService : IDisposable
{
    private InputDevice? _inputDevice;

    public event EventHandler<MidiMessageArgs>? MessageReceived;
    public event EventHandler<string>? ErrorOccurred;

    public IReadOnlyList<MidiDeviceInfo> GetInputDevices()
    {
        try
        {
            var devices = InputDevice.GetAll().ToList();
            return devices
                .Select((d, i) => new MidiDeviceInfo
                {
                    DeviceIndex = i,
                    Name = d.Name
                })
                .ToList();
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Fehler beim Auflisten der MIDI-Geräte: {ex.Message}");
            return Array.Empty<MidiDeviceInfo>();
        }
    }

    public void Open(MidiDeviceInfo device)
    {
        Close();

        try
        {
            _inputDevice = InputDevice.GetByName(device.Name);
            _inputDevice.EventReceived += OnEventReceived;
            _inputDevice.StartEventsListening();
        }
        catch (Exception ex)
        {
            Close();
            throw new InvalidOperationException(
                $"Das MIDI-Interface '{device.Name}' konnte nicht geöffnet werden.", ex);
        }
    }

    public void Close()
    {
        if (_inputDevice is null)
        {
            return;
        }

        _inputDevice.EventReceived -= OnEventReceived;

        try
        {
            _inputDevice.StopEventsListening();
        }
        catch
        {
        }

        _inputDevice.Dispose();
        _inputDevice = null;
    }

    private void OnEventReceived(object? sender, MidiEventReceivedEventArgs e)
    {
        if (e.Event is not ChannelEvent channelEvent)
        {
            return;
        }

        int channel = channelEvent.Channel + 1;
        int status;
        int data1 = 0;
        int data2 = 0;
        string messageType;

        switch (channelEvent)
        {
            case NoteOnEvent noteOn:
                status = 0x90 + channelEvent.Channel;
                data1 = noteOn.NoteNumber;
                data2 = noteOn.Velocity;
                messageType = "Note On";
                break;
            case NoteOffEvent noteOff:
                status = 0x80 + channelEvent.Channel;
                data1 = noteOff.NoteNumber;
                data2 = noteOff.Velocity;
                messageType = "Note Off";
                break;
            case ControlChangeEvent cc:
                status = 0xB0 + channelEvent.Channel;
                data1 = (int)cc.ControlNumber;
                data2 = (int)cc.ControlValue;
                messageType = "Control Change";
                break;
            case ProgramChangeEvent pc:
                status = 0xC0 + channelEvent.Channel;
                data1 = (int)pc.ProgramNumber;
                data2 = 0;
                messageType = "Program Change";
                break;
            case ChannelAftertouchEvent cat:
                status = 0xD0 + channelEvent.Channel;
                data1 = (int)cat.AftertouchValue;
                data2 = 0;
                messageType = "Channel Pressure";
                break;
            case PitchBendEvent pb:
                status = 0xE0 + channelEvent.Channel;
                data1 = pb.PitchValue & 0x7F;
                data2 = (pb.PitchValue >> 7) & 0x7F;
                messageType = "Pitch Bend";
                break;
            case NoteAftertouchEvent nat:
                status = 0xA0 + channelEvent.Channel;
                data1 = nat.NoteNumber;
                data2 = nat.AftertouchValue;
                messageType = "Aftertouch";
                break;
            default:
                return;
        }

        MessageReceived?.Invoke(this, new MidiMessageArgs
        {
            Channel = channel,
            Status = status,
            Data1 = data1,
            Data2 = data2,
            MessageType = messageType
        });
    }

    public void Dispose()
    {
        Close();
        GC.SuppressFinalize(this);
    }
}
