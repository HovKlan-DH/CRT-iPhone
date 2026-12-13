# CLAUDE.md

## What this is

The phone version of **Classic Repair Toolbox** (CRT): pick a hardware and a board, see its schematics, zoom in, tap a
component to see what it is. It shows the same data as the desktop CRT (`../Classic-Repair-Toolbox`, Avalonia/.NET
10), but shares no code with it - only the data it publishes. Built with Avalonia, so one shared project serves iOS
now and Android later. It is the project owner's first App Store app.

## Layout

- `src/CRT.Mobile/` - everything shared: `Data/` (reading the published data, the phone's copy of it), `Logic/`
  (pure rules, tested without UI), `KiCad/` (a board's KiCad files read, and the traces drawn over its pictures),
  `ViewModels/`, `Views/` (one page each), `Controls/ZoomImage.cs` (pinch, drag, tap), `Themes/` (the colours and
  the styles every page shares, which `App.axaml` and the tests' app both include). No iOS, Android or desktop
  API in here.
- `src/CRT.Mobile.iOS/` - the iPhone app: starts the shared project, and opens files in Quick Look and links in
  Safari for it (`IosOpener.cs`, set as `Views/PlatformOpener.Current` - Avalonia 12.2.1's own launcher shows no
  file on iOS), and tells it whether the phone is on mobile data (`IosNetwork.cs`, iOS's "expensive" network path,
  set as `Data/MobileData.InUse`). The home-screen name is in its `Info.plist`; the bundle id and build number in its `.csproj`; the
  version (`1.0.0`) in `Directory.Build.props`, which About and the feedback mail's subject show whole and
  the App Store gets only the numbers of (`1.0.0`, its `ApplicationDisplayVersion` - the App Store refuses a
  label). **The version must be `CHANGELOG.md`'s newest** (`ChangelogTests`): the repository's changelog, written by
  hand in the desktop CRT's form (the comment at its top shows it), embedded in the app and shown on About
  (`Logic/Changelog.cs` reads it, `Views/ChangelogLineTemplate.cs` draws it). The home-screen icon is **`AppIcon.icon`, an
  Icon Composer icon**: one layer, `Assets/Monitor.png` (the desktop CRT's `Assets/CRT_icon.png` on nothing, made by
  `swift tools/app-icon/make-icon.swift <in> <Monitor.png>`), and `icon.json`, the background behind it. iOS 26 and
  later draw it in every home-screen style - default, dark, clear (see-through, as the owner asked) and tinted -
  and the build flattens it for older iOS. A flat 1024-px picture cannot do that: it stays an opaque square, and
  iOS fills its transparent parts with black. Xcode's `ictool` draws it in each style without a phone (the
  script's header has the command).
- **Licensed GPL v3 with an app store permission** (`LICENSE`, owner's decision, 2026-12-11): the official
  GPL text, then a section 7 permission to pass the app on through an app store, in the desktop CRT's layout.
  Public on GitHub (`HovKlan-DH/CRT-iPhone`), its `README.md` only pointing to the desktop CRT's project page - the
  main page (owner request, 2026-12-13); `.gitignore` keeps `.claude/` and Apple signing files out. The
  app shows its licence and every shipped component's on About > Licences (`Logic/Licences.cs`, the texts in
  `src/CRT.Mobile/Licences/`, each copied from the component's own files, its header naming the version), and
  `THIRD-PARTY-NOTICES.md` lists them. **A package added or upgraded changes its text, `Licences.All` and that
  file with it** - SkiaSharp, HarfBuzzSharp and .NET too, which come with Avalonia and the SDK. `LicencesTests`
  fails for a package in `Directory.Packages.props` that is neither shown nor listed as not shipping.
- A tap's click and vibration are Avalonia's own (`PlatformFeedback`), which **iOS gives every Button by default**
  - `MainView` sets them from Settings on every button and schematic (`Logic/TapFeedback.cs`). A new tappable control
  that should click (not a Button) calls `PerformFeedback` and joins that style with the class `tappable`.
- `src/CRT.Mobile.Desktop/` - the phone app in a phone-sized window on the Mac, for trying a change in seconds.
  Never shipped.
- `store/` - the App Store listing: `listing.md`, every App Store Connect field ready to paste (its texts within
  Apple's limits); `release.md`, the steps from Apple's approval to the App Store and for each later version (the
  paid team's certificate and profile, the `dotnet publish` that makes the .ipa, Transporter, TestFlight - **every
  upload raises the build number**, `ApplicationVersion`); and `screenshots/`, 6.9" (1320 x 2868, the size Apple requires), in upload order. Taken with
  `CRT_START` in an iPhone 17 Pro Max simulator set to US English (`xcrun simctl spawn <udid> defaults write -g
  AppleLocale -string en_US`, then a reboot - the Mac's Danish clock showed "09.41"), its status bar fixed with
  `xcrun simctl status_bar <udid> override --time 9:41 --batteryState charged --batteryLevel 100`; a component's
  baseline thumbnails need about 30 s to load the first time. The schematics zoomed in with `zoom:`
  (`...|Top (replica)|U7|zoom:3@0.3544,0.5586` - below U7, so the picture's white margin above the board stays
  out - the pins with `...|Board layout|U7|#pins|zoom:3` in the dark theme and `"sheetShare":0.6`,
  `...|Bottom (replica)|net:~{RESET}|zoom:2.4@0.715,0.4`). Installing the app again moves its data folder, so ask
  `get_app_container` again before writing its `settings.json`. Retaken when a page they show changes, then made RGB
  without an alpha channel (`swift tools/store-screenshots/flatten.swift store/screenshots/*.png`).
- `tests/CRT.Mobile.Tests/` - xunit v3, like the desktop CRT's tests. A test that needs real controls runs them on
  Avalonia's headless platform through `Shared/UiTest.cs`, and `Shared/Touch.cs` puts real touches on the window
  (Avalonia's own touch device: hit testing, capture, gesture recognisers, tap counting), since the desktop preview's
  mouse never meets touch-only behaviour - such as NavigationPage's swipe-back, which takes any finger that moves
  sideways unless the control it lands on calls `PreventGestureRecognition()` (on the image viewer `MainView` turns
  it off), or the touch device counting a quick swipe after a tap as a double tap. Move a test's finger in small
  steps, as a hand does: a 20-pt jump got past the swipe-back that a phone's 2-pt steps meet. Tap a button with
  `Touch.Tap`: a button clicks only when the renderer finds it under the finger, and the headless platform draws
  nothing until asked. The headless platform "decodes" any bytes into a 1x1 bitmap, so a test wanting a picture to
  fail fails its download. The tests' app includes the real `Themes/`: with a page's `DynamicResource` colours
  missing, a touch on the image viewer's bar landed on the page behind it. The headless font is smaller than the
  phone's (a 14-pt line is 11 pt high), so text cut off by a too-small box shows only on the phone.
- A control in a page's `NavigationPage.TopCommandBar` (the gear, "Clear") sits in the navigation bar, outside the
  page, and does not inherit the page's DataContext - the page's code-behind hands it over. The bar is 48 pt with
  4 above and below (`NavigationPageTopBarMargin` in `Themes/Resources.axaml`), and a Button clips its text -
  "Clear" with 10 pt above and below was cut off on the phone when it had 32. **A tap on the bar beside its
  buttons goes back** (`MainView`), so a button there takes the bar's whole height and reaches its edge, as "Clear"
  does (`Height="48" Margin="0,-4,-8,-4"`): 30 pt high and 8 pt short of the edge, a finger just off it went back.
- **Every page's `Header` is its view model**, which `MainView.PageTitle` draws: the `Title`, and over it, smaller,
  the `Subtitle` - the board the page is on, as the lists named it (the board's own file names 9 of 14 boards
  otherwise: "250407" for "250407 (long board)"), passed down from the board page.
- A page further in is pushed (`INavigator.OpenAsync`); a task of its own - the feedback - is a **sheet** sliding up
  over the app (`OpenSheetAsync`, Avalonia's modal), as an iPhone writes a mail. A sheet has no navigation bar:
  its page draws its own top row (Cancel, title, Send).
- **On an iPad (iPadOS 26 and later) a window's top-left corner holds its window controls** (the three dots), which
  covered the back arrow, the first page's icon and the sheet's Cancel (found 2026-12-13). Their width is UIKit's
  horizontally adapted safe area minus the plain one (`src/CRT.Mobile.iOS/IosWindowControls.cs`, handed to the
  shared project as `Views/WindowControls.Width`; 66 pt on an iPad Air 11"), and an iPhone's is 0. `MainView` moves
  the navigation bar's row right by it (the row's margin: on iOS Avalonia sets the bar's own padding to the safe
  area) and gives a sheet's top row the resource `WindowControlsPadding`. A page drawing its own top row uses that
  resource too. Seen in the iPad Air 11-inch simulator, which opens the app in a window.

## The data is the desktop CRT's public API

The app reads `https://classic-repair-toolbox.dk/app-data-v4/Data/`: the main file, `<board id>/board.json`, and
every file under `Files/<ab>/<sha256>.<ext>`. `Data/DataTree.cs` mirrors the desktop CRT's
`src/CRT.Data/DataTreeLayout.cs`, and `Data/DataFiles.cs` reads only the fields of its `MainDocument` and
`BoardDocument` that a page shows - unknown fields are skipped, so the desktop side can add freely. A **higher
`formatVersion`** is refused with "update the app" (`DataTooNewException`), as the desktop CRT does - even when
the rest no longer reads as this format; a file without one (`{}`, an error's JSON) is not the data, and the saved
copy is shown instead.

- When the desktop CRT changes `DataTreeLayout`'s rules, a field this app reads, or a reading rule mirrored here
  (`HardwareGroups` = `MainFileListing.Rows`, `HighlightStyle` = `RectGeometry.ParseColorOrDefault`/
  `ParseOpacityOrDefault` with the Schematics tab's defaults, `ComponentContent` = the component popup's rules -
  `ComponentPopupContent`, `ComponentPaneEdits`, `ComponentVocabulary`, `ComponentImageQueries`, `BoardRegions.Of`,
  `ScopeMeasurementFiles`; its header lists which; and `KiCad/` = the desktop's raw KiCad reading and tracing -
  `KiCadRawFileScanner`, `KiCadRawProjectLoader`, `KiCadSExpressionTokens`, `KiCadNetNames`, `KiCadProjectLoader`'s
  net index with `KiCadSheetNetAliases`, `KiCadNetGraphBuilder` with `PolygonGeometry`, `KiCadFootprintMarks`' world
  bounds and calibration, `TraceColours`, the Schematics tab's view lookup and drawing; each file's header names
  which; `RegionColours` = `RegionColors.Of` with `RegionChoice.ColorsOf`/`OwnNumberOf`; `FeedbackSender` = the
  Feedback tab's form, `CRT.Data/FeedbackContract` - its address, field names and "Success" answer;
  `UsageContract`, `BoardViewOutbox` and `UsageReporter` = the launch check-in and board views - `CheckInContract`,
  `BoardViewContract`, `BoardViewRules`, `BoardViewOutbox`, `BoardViewReporter`, `Main.BoardViews`,
  `OnlineServices.DescribeMachine`, `OnlineServices.CheckIn` and `UserSettings`' check-in day and day number;
  `CacheCleanup` = the "Delete orphan and non-used files" rule, `DataManager.DeleteOrphanAndUnusedFilesAsync` with
  `CollectAllReferencedDataFiles`; `Logic/FileSizeWording` = `Handlers/Maintainer/FileSizeWording`), this app
  changes with it.
- **Usage statistics** (owner decision, 2026-12-11): the desktop CRT's launch check-in and its board views (a board
  page open 10 s, pages further in included), sent to the same server by `Data/UsageReporter.cs`, with a Settings
  switch that is on at first - Apple's guideline 5.1.1(ii) asks for a way to say no. **Only a phone's Release build
  sends** (`App.UsageServer`): the desktop preview and every Debug build, the simulator's too, never do, so the
  developer's own tries are not counted. The owner's own Release build on the iPhone (`.dev`) **does send**, on
  purpose: it is how the owner tests and checks the statistics (owner decision, 2026-12-12). Turned off, the views waiting in `board-views.json` are deleted. As the
  desktop CRT 4.1 (server 23.2.0 and 23.3.0, 2026-12-12) the server **keeps no IP address** - the country alone,
  from a list on the server - so the check-in goes **at most once a day** (the server's day, Danish time,
  `UsageContract.DayOf`) with a random **day number** kept in the settings only until answered. Unlike the desktop,
  it is also tried every 15 minutes while the app runs (2 after a try with no answer, and at once when turned back
  on), so a day that changed is checked in for: iOS keeps an app suspended for days (owner request, 2026-12-12). A
  settings file there but unreadable keeps statistics off that run, unless it plainly says they are on. About's Privacy text says what the server keeps of each - it
  changes with anything sent, and so do the iOS app's privacy manifest
  (`src/CRT.Mobile.iOS/Resources/PrivacyInfo.xcprivacy`, which App Store Connect requires; its header says how its
  API reasons were found), the website's privacy policy (`classic-repair-toolbox.dk/privacy/`, in the website's own
  repository; the App Store asks for it in the app too, so About's privacy note links to it) and the "App Privacy"
  answers in App Store Connect.
- **The colours are the desktop CRT's** (owner request, 2026-12-11: "follow the same theme coloring as within the CRT
  application for everything"): `Themes/Resources.axaml` names and values each brush as the desktop's
  `src/CRT.App/Main/App.axaml` does, light and dark, and `Themes/Styles.axaml` has its Fluent palette. A new page
  takes its colours from there, never a colour of its own; when the desktop changes one, this app changes with it.
- The component panel shows what the desktop's component window shows, except what needs the desktop: deep
  captures (a baseline with a recording and no picture), the pinout drawing, the KiCad net list (the traces are
  drawn on the picture instead), the IC tester, capturing. Its pictures and baselines are one strip swiped
  sideways, as the desktop's thumbnail row; a chip can have 64 baselines (about 3 MB), so a thumbnail loads only
  once the strip is scrolled near it (`ComponentPanel.WantThumbnails`).
- **KiCad traces on the phone** (`KiCad/PictureTraces.cs` has the whole rule): a picture with a KiCad view draws the
  chosen component's traces, and a tap on copper or a wire beside every component rectangle traces that net whole
  on every picture of the board until tapped again or cleared - the phone's own rule, as a finger has no hover.
  A rectangle wins over copper; a pour is never picked by a tap. The board's KiCad files (a PCB can be 45 MB) are
  fetched the first time a KiCad picture opens, after the picture itself. `ShippedKiCadTests` draws every component
  on every shipped KiCad picture and prints the times - on the Mac the first draw of a board's big ground net was
  1.5 s before `ZoneShape`'s edge grid, 70 ms after.
- The board list says each board's date (`revisionDate`, only in the board's own file), so it fetches every board's
  file behind the list, one by one - about 100 KB each as the phone downloads them, and on the phone when the
  board is opened. `DataClient` shares one download between two pages asking for the same board.
- **Only what a saved board still names is kept on the phone** (owner request, 2026-12-13: the desktop's cleanup,
  "always do this clean-up, so only files mapped are being kept"): `Data/CacheCleanup.cs` keeps the main file, the
  saved file of each board it lists, and the stored files those name, and deletes the rest - 20 s after the start
  and after a main or board file came in changed (`DataClient.CleanUpSoon`). It **fails closed** (a list that will
  not read deletes nothing) and keeps anything written in the 5 minutes before a run. Settings shows how much is
  held (`DataClient.SavedBytes`, the desktop's size wording). Nothing is in the app when it is installed: every
  file comes from the server as it is first opened.
- **"Download updates over Wi-Fi only"** (Settings, off at first; owner request, 2026-12-13): on mobile data a saved
  main or board file is shown as it is, the server not asked (`DataClient.UpdatesWait`, the notice
  `UpdatesWaitForWifiNotice` on the hardware list and the board page); what is not on the phone yet still downloads.
  The simulator is never on mobile data - only the iPhone with Wi-Fi off shows it.
- `DataFiles.cs`' properties have setters, **never `init`**: the compiled JSON reader sets a missing init-only
  property to null, and the desktop CRT leaves many fields out when empty.
- `ShippedDataTests` reads every board in `../Classic-Repair-Toolbox/Assets/Data` when that repository is beside
  this one, and is skipped when it is not.
- Keep the Avalonia packages (`Directory.Packages.props`) on the desktop CRT's version.

## Build, test, run

```sh
dotnet build CRT-Mobile.slnx
dotnet test tests/CRT.Mobile.Tests/CRT.Mobile.Tests.csproj
dotnet run --project src/CRT.Mobile.Desktop        # the desktop preview; mouse drag, wheel, click
```

iOS simulator (`xcrun simctl list devices available` for the ids):

```sh
dotnet build src/CRT.Mobile.iOS/CRT.Mobile.iOS.csproj
xcrun simctl boot <udid>
open /Applications/Xcode.app/Contents/Applications/DeviceHub.app   # the phone's screen on the Mac (Xcode 27 has no Simulator.app)
xcrun simctl install <udid> src/CRT.Mobile.iOS/bin/Debug/net10.0-ios/iossimulator-arm64/CRT.Mobile.iOS.app
xcrun simctl launch <udid> dk.classic-repair-toolbox.crt
xcrun simctl io <udid> screenshot shot.png
```

**Debug builds open a board straight away** when `CRT_START` is set (`Views/StartShortcut.cs`) - the way to reach a
page deep in the app in the simulator, where nothing can be tapped from the command line:

```sh
SIMCTL_CHILD_CRT_START="Commodore/C64/250407|Board layout|U7" xcrun simctl launch <udid> dk.classic-repair-toolbox.crt
CRT_START="Commodore/C64/250407|Board layout|U7" dotnet run --project src/CRT.Mobile.Desktop
```

A fourth part opens a pin's baseline (`...|U7|2`), one of the component's pictures (`...|U7|Pinout`) or one of its
files (`...|U7|Datasheet for 6510`), or scrolls the panel to its pins (`...|U7|#pins`).
A third part `net:<KiCad net name>` traces that net instead, as a tap on it would
(`"Commodore/C64/250407|Bottom (replica)|net:~{RESET}"`). A part `zoom:<times>` anywhere after the schematic zooms it,
once its picture has come, to that many times the whole picture, the chosen component in the middle - or, as
`zoom:<times>@<x>,<y>`, the point at those fractions of the picture's width and height
(`"Commodore/C64/250407|Board layout|U7|zoom:3"`). `CRT_START="Settings"` and `CRT_START="About"` open those
pages, `CRT_START="Feedback"` the feedback sheet, and a hardware's name its list of boards (`CRT_START="Commodore 64"`).
`CRT_START="About|Privacy"` unfolds About's privacy note, scrolled into view; `CRT_START="About|Licences"` its licences, and a third
part opens one's text (`"About|Licences|.NET"`).

**`CRT_LANDSCAPE` set turns a Debug build to landscape** a second after it starts (`AppDelegate`), as turning the phone
would - the simulator has no command for it: `SIMCTL_CHILD_CRT_LANDSCAPE=1 xcrun simctl launch ...`, with or without
`CRT_START`. Every page was checked in landscape on 2026-12-13 (the app allows it on the iPhone) and needed no change.

**The app runs on iOS 17 and later** (`SupportedOSPlatformVersion` and Info.plist's `MinimumOSVersion`, kept the
same), the oldest it was seen working on: every page in the simulators "CRT iPhone SE2 iOS 17.5" and "CRT iPhone Xs
iOS 18.2" on 2026-12-13. Xcode 27.2 downloads no simulator older than iOS 26 (`xcodebuild -downloadPlatform` says
"not available"); those two came as `.dmg` files from developer.apple.com/download/all, signed in (17.5 the oldest
there), installed with `xcrun simctl runtime add <dmg>`. iOS 15 and 16, where the iPhone 6s to X stop, could not be
tried, so they are left out. Lowering the minimum later needs such a try first.

The phone's copy of the data is in the app's `Library/Caches/CRT-Mobile` (`xcrun simctl get_app_container <udid>
dk.classic-repair-toolbox.crt data`); on the Mac preview, `~/Library/Caches/CRT-Mobile`. Delete it to start empty.
What the phone remembers (the component panel's height, the region chosen on each board - `boardRegions`, with
`region` the last chosen anywhere for a board never set - the Settings page's theme, click, vibration,
`updatesOnWifiOnly` and `sendUsage`, `feedbackEmail`, the address feedback was last sent with, and `lastCheckInDay`, with `checkInDayNumber`
until that day's check-in is answered) is `Library/Application Support/CRT-Mobile/settings.json` - on the Mac,
`~/Library/Application Support/CRT-Mobile/settings.json`. Writing one there (`{"theme":"Dark","sheetShare":0.9}`)
is how to see the dark theme or a tall component panel in the simulator. The board views not yet sent wait beside
it, in `board-views.json`. On iOS, .NET's `LocalApplicationData` is Documents, not Library (`App.AppFolder` has
why it is not used there).

Release builds treat every warning as an error, as in the desktop CRT.

**After editing `src/CRT.Mobile.iOS/Info.plist`, delete `src/CRT.Mobile.iOS/obj/<config>/net10.0-ios/<rid>/
AppManifest.plist`**: the iOS SDK rebuilds the compiled manifest only when its build settings change, never when
the file's content does, so the edit is silently left out (found 2026-12-11).

## On the developer's own iPhone

**Every change goes onto the iPhone when it is on a cable** (owner request, 2026-12-12: "every time you have made any
change, and my iPhone is connected with a cable, then you must update the phone with the new update"). Once a change
to anything built into the app (`src/`, `CHANGELOG.md`, the licence texts) is done - builds, tests green - and before
handing over: `xcrun devicectl list devices` for the iPhone (`Reality` physical, `State` connected), then `xcrun
devicectl device info details --device <id>` for `Transport Type: wired`. Wired: the Release build below, installed
and launched; a profile run out is renewed first (the `xcodebuild` line). Over Wi-Fi or not connected: skipped, and the
reply says so. A change only to tests or notes such as this file needs no install. The reply says it is on the phone.

Signed with the owner's free Apple ID ("Personal Team"), **under the bundle id `dk.classic-repair-toolbox.crt.dev`**,
never the real one: an id a free team registers may then be refused to the paid team, and the real id is permanent.
The real id is the iOS project's `ApplicationId` (not in Info.plist, where it would win), so the command line
can give the dev one.

Only Xcode can make the certificate and the provisioning profile, so `tools/xcode-signing/` is a tiny Xcode project
for the dev id, with the owner's team chosen in it (2026-12-11). **A free profile lasts 7 days**; after that the app
stops launching, and the profile is renewed, and the app rebuilt (it carries the profile inside), with:

```sh
xcrun devicectl list devices                     # the iPhone's id
xcodebuild -project tools/xcode-signing/CRTSigning.xcodeproj -scheme CRTSigning -destination 'id=<iphone>' -allowProvisioningUpdates build
dotnet build src/CRT.Mobile.iOS/CRT.Mobile.iOS.csproj -c Release -r ios-arm64 -p:ApplicationId=dk.classic-repair-toolbox.crt.dev
xcrun devicectl device install app --device <iphone> src/CRT.Mobile.iOS/bin/Release/net10.0-ios/ios-arm64/CRT.Mobile.iOS.app
xcrun devicectl device process launch --device <iphone> dk.classic-repair-toolbox.crt.dev
```

Release, not Debug, so pinching and dragging run at the speed people will get. The first signing asks for the
**Mac's login password** (the "login" keychain's) - answered with "Always Allow", it does not ask again. A first
install on a phone is refused until the developer is trusted there: Settings > General > VPN & Device Management.
