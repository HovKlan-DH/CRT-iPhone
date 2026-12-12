#if DEBUG
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CRT.Mobile.ViewModels;

namespace CRT.Mobile.Views;

// ###########################################################################################
// A DEVELOPER'S SHORTCUT, IN DEBUG BUILDS ONLY: the environment variable CRT_START opens a
// board - and, when named, a schematic, a component on it, and one of its pins' baselines, its
// pictures or its files - at launch, the way a person would tap through to it:
//
//   CRT_START="Commodore/C64/250407|Board layout|U7" dotnet run --project src/CRT.Mobile.Desktop
//   CRT_START="Commodore/C64/250407|Board layout|U7|2" dotnet run --project src/CRT.Mobile.Desktop
//   CRT_START="Commodore/C64/250407|Board layout|U7|Pinout" dotnet run --project src/CRT.Mobile.Desktop
//   CRT_START="Commodore/C64/250407|Board layout|U7|Datasheet for 6510" dotnet run --project src/CRT.Mobile.Desktop
//
// A fourth part "#pins" opens the component's panel scrolled down to its pins:
//
//   CRT_START="Commodore/C64/250407|Board layout|U7|#pins" dotnet run --project src/CRT.Mobile.Desktop
//
// A third part "net:<name>" traces that KiCad net instead of choosing a component, as a tap on
// it would:
//
//   CRT_START="Commodore/C64/250407|Top (replica)|net:~{RESET}" dotnet run --project src/CRT.Mobile.Desktop
//
// "Settings" and "About" open those pages, "Feedback" the feedback sheet over Settings, and a
// hardware's name its list of boards:
//
//   CRT_START="About" dotnet run --project src/CRT.Mobile.Desktop
//   CRT_START="Commodore 64" dotnet run --project src/CRT.Mobile.Desktop
//
// "About|Privacy" unfolds About's privacy note, scrolled into view. "About|Licences" unfolds its licences, and a
// third part opens one's text:
//
//   CRT_START="About|Licences|SkiaSharp and HarfBuzzSharp" dotnet run --project src/CRT.Mobile.Desktop
//
// The iOS simulator passes on a variable prefixed SIMCTL_CHILD_, which is how a page deep in
// the app is reached there, where nothing can be tapped from the command line:
//
//   SIMCTL_CHILD_CRT_START="Commodore/C64/250407|Board layout|U7" \
//       xcrun simctl launch booted dk.classic-repair-toolbox.crt
// ###########################################################################################
internal static class StartShortcut
{
    public static async Task OpenAsync(HardwareListViewModel hardwareList, NavigationPage stack)
    {
        string[] parts = (Environment.GetEnvironmentVariable("CRT_START") ?? string.Empty).Split('|', StringSplitOptions.TrimEntries);
        string boardId = parts[0];

        if (boardId.Length == 0)
            return;

        if (boardId is "Settings" or "About" or "Feedback")
        {
            await hardwareList.OpenSettingsCommand.ExecuteAsync(null);

            if (stack.CurrentPage?.DataContext is not SettingsViewModel settings)
                return;

            if (boardId == "About")
            {
                await settings.OpenAboutCommand.ExecuteAsync(null);

                if (parts.Length > 1 && parts[1] == "Privacy" && stack.CurrentPage?.DataContext is AboutViewModel privacy)
                {
                    privacy.TogglePrivacyCommand.Execute(null);

                    // Scrolled into view once laid out: it opens below the phone's screen.
                    await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                    stack.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(text => text.Name == "PrivacyText")?.BringIntoView();
                }

                if (parts.Length > 1 && parts[1] == "Licences" && stack.CurrentPage?.DataContext is AboutViewModel about)
                {
                    about.ToggleLicencesCommand.Execute(null);

                    if (parts.Length > 2 && about.Licences.FirstOrDefault(l => l.Name == parts[2]) is { } licence)
                        await licence.OpenCommand.ExecuteAsync(null);
                }
            }
            else if (boardId == "Feedback")
                await settings.OpenFeedbackCommand.ExecuteAsync(null);

            return;
        }

        if (hardwareList.Hardware.FirstOrDefault(h => h.Name == boardId) is { } named)
        {
            await named.OpenCommand.ExecuteAsync(null);
            return;
        }

        if (hardwareList.Hardware.FirstOrDefault(h => h.Group.Boards.Any(b => b.BoardId == boardId)) is not { } hardware)
            return;

        await hardware.OpenCommand.ExecuteAsync(null);

        if (stack.CurrentPage?.DataContext is not BoardListViewModel boardList ||
            boardList.Boards.FirstOrDefault(b => b.Listing.BoardId == boardId) is not { } board)
            return;

        await board.OpenCommand.ExecuteAsync(null);

        if (parts.Length < 2 ||
            stack.CurrentPage?.DataContext is not BoardViewModel boardPage ||
            boardPage.Schematics.FirstOrDefault(s => s.Name == parts[1]) is not { } schematic)
            return;

        await schematic.OpenCommand.ExecuteAsync(null);

        if (parts.Length < 3 || stack.CurrentPage?.DataContext is not SchematicViewModel schematicPage)
            return;

        if (parts[2].StartsWith("net:", StringComparison.Ordinal))
        {
            schematicPage.Trace(parts[2]["net:".Length..]);
            return;
        }

        schematicPage.Select(parts[2]);

        if (parts.Length < 4 || schematicPage.Selected is not { } panel)
            return;

        if (parts[3] == "#pins")
        {
            // Once the panel is laid out.
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            stack.GetVisualDescendants().OfType<ComponentPanelView>().FirstOrDefault()?.ScrollToPins();
        }
        else if (panel.Pins.FirstOrDefault(p => p.Pin == parts[3] && p.HasImage) is { } pin)
            await pin.OpenCommand.ExecuteAsync(null);
        else if (panel.Gallery.FirstOrDefault(p => p.Name == parts[3]) is { } picture)
            await picture.OpenCommand.ExecuteAsync(null);
        else if (panel.Files.FirstOrDefault(f => f.Name == parts[3]) is { } file)
            await file.OpenCommand.ExecuteAsync(null);
    }
}
#endif
