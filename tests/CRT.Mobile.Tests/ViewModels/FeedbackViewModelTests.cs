using CRT.Mobile.Data;
using CRT.Mobile.Tests.Shared;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Tests.ViewModels;

public sealed class FeedbackViewModelTests : IDisposable
{
    private readonly FeedbackServer server = new();
    private readonly RecordingNavigator navigator = new();
    private readonly TempFolder folder = new();

    public void Dispose() => this.folder.Dispose();

    private string SettingsFile => Path.Combine(this.folder.Path, "settings.json");

    // The address sent with is written in the next time, after the app has started again - and
    // one left empty is forgotten; a sheet cancelled keeps nothing.
    [Fact]
    public async Task The_address_sent_with_is_there_next_time()
    {
        using (var first = new FeedbackViewModel(this.navigator, this.server.Sender(), PhoneSettings.Load(this.SettingsFile)))
        {
            Assert.Equal(string.Empty, first.Email);
            first.Email = "  me@example.com ";
            first.Text = "Hello";
            await first.SendCommand.ExecuteAsync(null);
        }

        using (var next = new FeedbackViewModel(this.navigator, this.server.Sender(), PhoneSettings.Load(this.SettingsFile)))
        {
            Assert.Equal("me@example.com", next.Email);

            next.Email = "other@example.com";
            await next.CloseCommand.ExecuteAsync(null);
        }

        using (var cancelled = new FeedbackViewModel(this.navigator, this.server.Sender(), PhoneSettings.Load(this.SettingsFile)))
        {
            Assert.Equal("me@example.com", cancelled.Email);

            cancelled.Email = string.Empty;
            cancelled.Text = "Without an answer, please.";
            await cancelled.SendCommand.ExecuteAsync(null);
        }

        using var emptied = new FeedbackViewModel(this.navigator, this.server.Sender(), PhoneSettings.Load(this.SettingsFile));
        Assert.Equal(string.Empty, emptied.Email);
    }

    [Fact]
    public async Task Feedback_is_sent_once_there_is_text_and_Done_then_closes_the_sheet()
    {
        using var page = new FeedbackViewModel(this.navigator, this.server.Sender(), new PhoneSettings());
        Assert.False(page.SendCommand.CanExecute(null));

        page.Text = "   ";
        Assert.False(page.SendCommand.CanExecute(null));

        page.Email = "me@example.com";
        page.Text = "The C64 board list is great.";
        Assert.True(page.SendCommand.CanExecute(null));

        await page.SendCommand.ExecuteAsync(null);

        Assert.True(page.IsSent);
        Assert.Null(page.SendProblem);
        Assert.False(page.SendCommand.CanExecute(null));
        Assert.Equal("The C64 board list is great.", Assert.Single(this.server.Posts).Fields["feedback"]);

        await page.CloseCommand.ExecuteAsync(null);
        Assert.Same(page, Assert.Single(this.navigator.ClosedSheets));
    }

    // *** CANCEL WAS GREYED OUT WHILE SENDING (2026-12-11). *** On a stalled line the sheet could
    // not be left for up to 30 seconds. Cancel stays, and stops the send: the sheet leaving
    // disposes its page, as MainView does.
    [Fact]
    public async Task Cancel_while_the_feedback_is_being_sent_stops_the_send()
    {
        var page = new FeedbackViewModel(this.navigator, this.server.Sender(), new PhoneSettings()) { Text = "Hello" };
        this.server.Gate = new TaskCompletionSource();

        Task sending = page.SendCommand.ExecuteAsync(null);
        Assert.True(page.IsSending);
        Assert.True(page.CloseCommand.CanExecute(null));

        await page.CloseCommand.ExecuteAsync(null);
        Assert.Same(page, Assert.Single(this.navigator.ClosedSheets));
        page.Dispose();

        await sending.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        this.server.Gate.SetResult();
        Assert.False(page.IsSent);
        Assert.Empty(this.server.Posts);
    }

    [Fact]
    public async Task Feedback_not_sent_says_why_and_keeps_what_was_written_to_try_again()
    {
        using var page = new FeedbackViewModel(this.navigator, this.server.Sender(), new PhoneSettings()) { Text = "Hello" };
        this.server.Offline = true;

        await page.SendCommand.ExecuteAsync(null);

        Assert.False(page.IsSent);
        Assert.Contains("could not reach", page.SendProblem);
        Assert.Equal("Hello", page.Text);
        Assert.True(page.SendCommand.CanExecute(null));

        this.server.Offline = false;
        this.server.Status = System.Net.HttpStatusCode.TooManyRequests;
        this.server.Answer = string.Empty;
        await page.SendCommand.ExecuteAsync(null);
        Assert.Equal("Not sent - the server answered 429. Try again later.", page.SendProblem);

        this.server.Status = System.Net.HttpStatusCode.OK;
        this.server.Answer = "Success";
        await page.SendCommand.ExecuteAsync(null);
        Assert.True(page.IsSent);
        Assert.Null(page.SendProblem);
    }
}
