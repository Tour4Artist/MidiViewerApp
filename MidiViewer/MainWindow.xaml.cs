using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using MidiViewer.Models;
using MidiViewer.Services;
using NAudio.Midi;

namespace MidiViewer;

public partial class MainWindow : Window
{
    private const int MaxMessages = 1000;
    private static readonly SolidColorBrush IdleBrush = new(Color.FromRgb(211, 47, 47));
    private static readonly SolidColorBrush ActiveBrush = new(Color.FromRgb(144, 238, 144));

    private readonly ObservableCollection<MidiMessageRecord> _messages = new();
    private readonly MidiInputService _midiInputService = new();
    private readonly SettingsService _settingsService = new();
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _activityResetTimer;

    private bool _isInitializing;

    public MainWindow()
    {
        InitializeComponent();

        _settings = _settingsService.Load();
        MessagesDataGrid.ItemsSource = _messages;
        _activityResetTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _activityResetTimer.Tick += ActivityResetTimerOnTick;

        _midiInputService.MessageReceived += MidiInputServiceOnMessageReceived;
        _midiInputService.ErrorOccurred += MidiInputServiceOnErrorOccurred;

        Loaded += (_, _) => InitializeWindow();
        Closing += OnClosing;
    }

    private void InitializeWindow()
    {
        _isInitializing = true;
        try
        {
            RefreshDeviceList(selectStoredDevice: true);
            SetIdleState();
        }
        finally
        {
            _isInitializing = false;
        }

        // Open the stored device after initialization is complete
        if (DeviceComboBox.SelectedItem is MidiDeviceInfo selectedDevice)
        {
            try
            {
                _midiInputService.Open(selectedDevice);
                StatusTextBlock.Text = "Bereit";
                DeviceStateTextBlock.Text = $"Empfange MIDI-In von: {selectedDevice.Name}";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = "Fehler";
                DeviceStateTextBlock.Text = ex.Message;
            }
        }
    }

    private void RefreshDevices_Click(object sender, RoutedEventArgs e)
    {
        RefreshDeviceList(selectStoredDevice: true);
    }

    private void ClearList_Click(object sender, RoutedEventArgs e)
    {
        _messages.Clear();
        UpdateMessageCount();
    }

    private void RefreshDeviceList(bool selectStoredDevice)
    {
        var devices = _midiInputService.GetInputDevices();
        DeviceComboBox.ItemsSource = devices;

        if (devices.Count == 0)
        {
            DeviceComboBox.SelectedItem = null;
            StatusTextBlock.Text = "Kein MIDI-Interface gefunden";
            DeviceStateTextBlock.Text = "Bitte USB-MIDI-Interface anschließen und aktualisieren.";
            _midiInputService.Close();
            return;
        }

        MidiDeviceInfo? deviceToSelect = null;
        if (selectStoredDevice && !string.IsNullOrWhiteSpace(_settings.SelectedDeviceName))
        {
            deviceToSelect = devices.FirstOrDefault(d => string.Equals(
                d.Name,
                _settings.SelectedDeviceName,
                StringComparison.OrdinalIgnoreCase));
        }

        deviceToSelect ??= devices[0];
        DeviceComboBox.SelectedItem = deviceToSelect;
    }

    private void DeviceComboBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing)
        {
            return;
        }

        if (DeviceComboBox.SelectedItem is not MidiDeviceInfo selectedDevice)
        {
            _midiInputService.Close();
            StatusTextBlock.Text = "Kein Interface ausgewählt";
            DeviceStateTextBlock.Text = "Warte auf Auswahl";
            return;
        }

        try
        {
            _midiInputService.Open(selectedDevice);
            _settings.SelectedDeviceName = selectedDevice.Name;
            _settingsService.Save(_settings);
            StatusTextBlock.Text = "Bereit";
            DeviceStateTextBlock.Text = $"Empfange MIDI-In von: {selectedDevice.Name}";
            SetIdleState();
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = "Fehler";
            DeviceStateTextBlock.Text = ex.Message;
            MessageBox.Show(this, ex.Message, "MIDI Viewer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void MidiInputServiceOnMessageReceived(object? sender, MidiInMessageEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            var record = CreateRecord(e);
            _messages.Insert(0, record);

            while (_messages.Count > MaxMessages)
            {
                _messages.RemoveAt(_messages.Count - 1);
            }

            UpdateMessageCount();
            SetActiveState();
        });
    }

    private void MidiInputServiceOnErrorOccurred(object? sender, string message)
    {
        Dispatcher.Invoke(() =>
        {
            StatusTextBlock.Text = "MIDI-Fehler";
            DeviceStateTextBlock.Text = message;
        });
    }

    private static MidiMessageRecord CreateRecord(MidiInMessageEventArgs e)
    {
        var raw = unchecked((uint)e.RawMessage);
        var status = (int)(raw & 0xFF);
        var data1 = (int)((raw >> 8) & 0xFF);
        var data2 = (int)((raw >> 16) & 0xFF);
        var channel = ((status & 0x0F) + 1);
        var messageType = GetMessageType(status);
        var valueText = $"{data1} / {data2}";

        return new MidiMessageRecord
        {
            Timestamp = DateTime.Now,
            Channel = channel,
            MessageType = messageType,
            Status = status,
            Data1 = data1,
            Data2 = data2,
            ValueText = valueText,
            HexCode = $"{status:X2} {data1:X2} {data2:X2}"
        };
    }

    private static string GetMessageType(int status)
    {
        var highNibble = status & 0xF0;
        return highNibble switch
        {
            0x80 => "Note Off",
            0x90 => "Note On",
            0xA0 => "Aftertouch",
            0xB0 => "Control Change",
            0xC0 => "Program Change",
            0xD0 => "Channel Pressure",
            0xE0 => "Pitch Bend",
            0xF0 => "System",
            _ => "Unbekannt"
        };
    }

    private void SetActiveState()
    {
        ActivityBorder.Background = ActiveBrush;
        ActivityTextBlock.Text = "SIGNAL EMPFANGEN";
        StatusTextBlock.Text = "Aktiv";

        _activityResetTimer.Stop();
        _activityResetTimer.Start();
    }

    private void SetIdleState()
    {
        ActivityBorder.Background = IdleBrush;
        ActivityTextBlock.Text = "KEIN SIGNAL";
        if (DeviceComboBox.SelectedItem is not null)
        {
            StatusTextBlock.Text = "Bereit";
        }
    }

    private void ActivityResetTimerOnTick(object? sender, EventArgs e)
    {
        _activityResetTimer.Stop();
        SetIdleState();
    }

    private void UpdateMessageCount()
    {
        MessageCountTextBlock.Text = $"{_messages.Count} Einträge";
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _activityResetTimer.Stop();
        _midiInputService.Dispose();
    }
}
