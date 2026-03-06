using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using MidiViewerMac.Models;
using MidiViewerMac.Services;

namespace MidiViewerMac;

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

    private void RefreshDevices_Click(object? sender, RoutedEventArgs e)
    {
        RefreshDeviceList(selectStoredDevice: true);
    }

    private void ClearList_Click(object? sender, RoutedEventArgs e)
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

    private void DeviceComboBox_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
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
        }
    }

    private void MidiInputServiceOnMessageReceived(object? sender, MidiMessageArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var record = new MidiMessageRecord
            {
                Timestamp = DateTime.Now,
                Channel = e.Channel,
                MessageType = e.MessageType,
                Status = e.Status,
                Data1 = e.Data1,
                Data2 = e.Data2,
                ValueText = $"{e.Data1} / {e.Data2}",
                HexCode = $"{e.Status:X2} {e.Data1:X2} {e.Data2:X2}"
            };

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
        Dispatcher.UIThread.Post(() =>
        {
            StatusTextBlock.Text = "MIDI-Fehler";
            DeviceStateTextBlock.Text = message;
        });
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

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        _activityResetTimer.Stop();
        _midiInputService.Dispose();
    }
}
