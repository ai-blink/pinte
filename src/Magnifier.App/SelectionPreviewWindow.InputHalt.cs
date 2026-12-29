using System.Windows;
using Magnifier.App.Localization;
using Magnifier.Core;

namespace Magnifier.App;

public partial class SelectionPreviewWindow
{
    private readonly PendingInputStart _pendingStart = new();
    private bool _inputSessionStarted;
    private int _startsInFlight;
    private RelayStatus? _haltStatus;

    private bool InputStartBlocked => _closed || !IsVisible || AuxiliaryTools.IsExpanded || _handToolEnabled ||
        _sourceEditing || _isResizing;

    private bool HasSourceFrame => _currentRegion is not null && _captureFailureReason is null;

    public async Task StartInputAsync()
    {
        if (!_pendingStart.TryBegin(InputStartBlocked, HasSourceFrame)) return;
        var revision = ++_inputRequestRevision;
        _startsInFlight++;
        UpdateInputHaltNotice();
        try
        {
            await ConfigureGeometryAsync();
            if (revision != _inputRequestRevision || !_pendingStart.TryBegin(InputStartBlocked, HasSourceFrame)) return;
            _inputSessionStarted = true;
            await _relay.StartAsync();
        }
        finally
        {
            _startsInFlight--;
            ApplyPendingRelayStatus(); // Judge the answer to this start, not the status before it.
            UpdateInputHaltNotice();
        }
    }

    private async Task StartPendingInputAsync()
    {
        try { await StartInputAsync(); }
        catch (Exception exception) { PublishInputStatus(string.Format(Loc.Instance["Lens_Status_ResumeFailed_Format"], RelayText.Describe(exception))); }
    }

    private void UpdateInputHaltNotice()
    {
        var otherMode = AuxiliaryTools.IsExpanded || _handToolEnabled || _sourceEditing || _isResizing || _isMoving
            || _externalInputSuspended || _externalInteractionLocked;
        if (!InputHaltPolicy.ShouldShow(_inputSessionStarted, _startsInFlight != 0 || _pendingStart.IsWaiting, otherMode, _relayStatus))
        {
            _haltStatus = null;
            InputHaltPanel.Visibility = Visibility.Collapsed;
            return;
        }
        // Keep the first reason: showing this row changes the layout, which reports its own pause.
        if (_haltStatus is null || _haltStatus.RetryingConnection != _relayStatus!.RetryingConnection)
        {
            _haltStatus = _relayStatus;
            UpdateInputHaltText();
        }
        InputHaltPanel.Visibility = Visibility.Visible;
    }

    private void UpdateInputHaltText()
    {
        if (_haltStatus is not { } status) return;
        InputHaltTitle.Text = Loc.Instance[status.RetryingConnection ? "Lens_InputHalted_Retrying" : "Lens_InputHalted_Title"];
        InputHaltReason.Text = RelayText.Format(status);
    }

    private async void ResumeInput_OnClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        await StartPendingInputAsync();
    }
}
