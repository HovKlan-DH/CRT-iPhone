using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CRT.Mobile.Data;

namespace CRT.Mobile.ViewModels;

// ###########################################################################################
// THE FEEDBACK SHEET, opened from Settings: an address to answer (optional) and the feedback,
// sent as the desktop CRT's Feedback tab sends it (FeedbackSender). A sheet that slides up over
// the app, with Cancel and Send at its top - as an iPhone writes a mail - since writing feedback
// is a task of its own, not a page further in. Once sent it thanks, and Done closes it.
//
// The address sent with is kept on the phone (PhoneSettings.FeedbackEmail) and written in the
// next time (owner request, 2026-12-11: "If the user puts an email address in the feedback, then
// do remember it"). It is kept when Send is pressed - one left empty then is forgotten - never
// on Cancel.
// ###########################################################################################
public sealed partial class FeedbackViewModel(INavigator navigator, FeedbackSender sender, PhoneSettings settings) : PageViewModel
{
    // Long enough for a slow line; the form is a few kilobytes.
    private static readonly TimeSpan SendTime = TimeSpan.FromSeconds(30);

    public override string Title => "Feedback";

    [ObservableProperty]
    public partial string Email { get; set; } = settings.FeedbackEmail;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FeedbackViewModel.SendCommand))]
    public partial string Text { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FeedbackViewModel.SendCommand))]
    public partial bool IsSending { get; private set; }

    [ObservableProperty]
    public partial bool IsSent { get; private set; }

    // Why the last send did not go; null when it did, or before one.
    [ObservableProperty]
    public partial string? SendProblem { get; private set; }

    private bool CanSend => !this.IsSending && !this.IsSent && this.Text.Trim().Length > 0;

    protected override Task LoadCoreAsync() => Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(FeedbackViewModel.CanSend))]
    private async Task Send()
    {
        this.IsSending = true;
        this.SendProblem = null;

        settings.FeedbackEmail = this.Email.Trim();
        settings.Save();

        try
        {
            // Given up after SendTime, or once the sheet is closed (Close).
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(this.Closing);
            stop.CancelAfter(FeedbackViewModel.SendTime);
            this.SendProblem = await sender.SendAsync(this.Email, this.Text, stop.Token);
            this.IsSent = this.SendProblem is null;
        }
        catch (OperationCanceledException) when (this.Closing.IsCancellationRequested)
        {
            // The sheet is closed: nobody is there to tell.
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            this.SendProblem = "Not sent - could not reach classic-repair-toolbox.dk. Check the connection, and try again.";
        }
        finally
        {
            this.IsSending = false;
        }
    }

    // Cancel, or Done once sent. Cancel while sending stops the send, as the sheet leaving
    // disposes this page - a stalled line held the sheet open, Cancel greyed out, for up to
    // SendTime (2026-12-11). A post that already reached the server is mailed all the same; that
    // cannot be told from here.
    [RelayCommand]
    private Task Close() => navigator.CloseSheetAsync(this);
}
