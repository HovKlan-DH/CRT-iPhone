using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CRT.Mobile.Data;

namespace CRT.Mobile.ViewModels;

// Where a tap takes the person using the app, and what it changes of the app - the MainView
// does it.
public interface INavigator
{
    // A page of this app, pushed on the navigation stack.
    Task OpenAsync(PageViewModel page);

    // A page as a sheet sliding up over the app, for a task of its own (Feedback) - and closed
    // again, back to the page under it.
    Task OpenSheetAsync(PageViewModel page);

    Task CloseSheetAsync(PageViewModel page);

    // A file on the phone (a datasheet), in the phone's own viewer, under `title`.
    Task OpenFileAsync(string path, string title);

    // A web page, in the phone's browser - http and https only (LinkItem).
    Task OpenLinkAsync(Uri link);

    // Puts what the Settings page chose (PhoneSettings) on the app at once: the theme, and what a
    // tap gives.
    void ApplySettings();
}

// ###########################################################################################
// WHAT EVERY PAGE HAS: a title, its loading, a problem with "Try again" when loading failed,
// and a notice when it shows the copy saved on the phone. LoadCommand runs once when the page
// is opened (MainView.OpenAsync), and again from "Try again".
//
// A page leaving the stack is disposed: whatever it is still loading is cancelled, and what it
// holds (pictures) let go.
// ###########################################################################################
public abstract partial class PageViewModel : ObservableObject, IDisposable
{
    public const string NoConnectionNotice = "No connection - showing what was saved on this phone.";

    // The server is there but answered with an error, or with something that is not the data -
    // the connection is not what to check (2026-12-11).
    public const string ServerFailingNotice = "classic-repair-toolbox.dk is not answering properly - showing what was saved on this phone.";

    // On mobile data with Settings' "Download updates over Wi-Fi only" (DataClient.UpdatesWait).
    public const string UpdatesWaitForWifiNotice = "On mobile data - showing what was saved on this phone. Updates wait for Wi-Fi, as Settings asks.";

    private readonly CancellationTokenSource closing = new();

    public abstract string Title { get; }

    // A smaller line over the title: the board a page is on - "Commodore 64 | 250407 (long
    // board)", as the lists named it (owner request, 2026-12-11: "two lines (board should be
    // smaller text)", the smaller one first, as it "comes prior to the other information"). Null
    // for a page that is on no board.
    public virtual string? Subtitle => null;

    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    public partial string? Problem { get; private set; }

    [ObservableProperty]
    public partial string? Notice { get; protected set; }

    // Cancelled when the page leaves the stack. The source is only cancelled, never disposed,
    // so a load finishing after that can still ask.
    protected CancellationToken Closing => this.closing.Token;

    protected abstract Task LoadCoreAsync();

    [RelayCommand]
    private Task LoadAsync() => this.RunAsync(this.LoadCoreAsync, showsLoading: true);

    // A load as LoadCommand runs one - a problem shown with "Try again" - and, unless told not to,
    // the loading shown while it runs. Not shown for a page that changes what it already shows
    // (the image viewer's next picture): the strip coming and going would shake the page.
    protected async Task RunAsync(Func<Task> load, bool showsLoading)
    {
        if (showsLoading)
            this.IsLoading = true;

        this.Problem = null;

        try
        {
            await load();
        }
        catch (OperationCanceledException) when (this.closing.IsCancellationRequested)
        {
            // The page was closed - nobody is looking.
        }
        catch (Exception e)
        {
            this.Problem = PageViewModel.ProblemWith(e);
        }
        finally
        {
            if (showsLoading)
                this.IsLoading = false;
        }
    }

    public void Dispose()
    {
        this.closing.Cancel();
        this.OnClosed();
        GC.SuppressFinalize(this);
    }

    // What the page lets go of when it leaves the stack.
    protected virtual void OnClosed()
    {
    }

    // What a page says over what it shows, read from where that came from.
    protected static string? NoticeFor(ReadFrom from) => from switch
    {
        ReadFrom.SavedCopyNoConnection => PageViewModel.NoConnectionNotice,
        ReadFrom.SavedCopyServerFailing => PageViewModel.ServerFailingNotice,
        ReadFrom.SavedCopyUpdatesWaitForWifi => PageViewModel.UpdatesWaitForWifiNotice,
        _ => null,
    };

    // What went wrong, as the person using the app meets it.
    internal static string ProblemWith(Exception e) => e switch
    {
        DataTooNewException => e.Message,

        // The server is there, and said no - the connection is not what to check (2026-12-11).
        HttpRequestException { StatusCode: { } status } =>
            $"classic-repair-toolbox.dk answered with an error ({(int)status}). Try again later.",
        HttpRequestException or TaskCanceledException =>
            "Could not reach classic-repair-toolbox.dk. Check the connection, and try again.",
        System.Text.Json.JsonException or InvalidDataException =>
            $"The data from classic-repair-toolbox.dk could not be read: {e.Message}",
        _ => $"Something went wrong: {e.Message}",
    };
}
