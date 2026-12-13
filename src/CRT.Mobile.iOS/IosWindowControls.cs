using UIKit;

namespace CRT.Mobile.iOS;

// ###########################################################################################
// How far the iPad's window controls reach in from the window's left edge beyond its safe area,
// in points (CRT.Mobile's Views/WindowControls.cs): UIKit's safe area adapted to the window's
// corners, less the plain safe area. iPadOS 26 and later; 0 before, and on an iPhone, which has
// no window controls. Asked on the UI thread, which on iOS is UIKit's main thread.
// ###########################################################################################
internal static class IosWindowControls
{
    public static double Width()
    {
        if (!OperatingSystem.IsIOSVersionAtLeast(26) || IosWindowControls.AppView() is not { } view)
            return 0;

        UIEdgeInsets adapted = view.GetEdgeInsets(UIViewLayoutRegion.CreateSafeAreaLayoutRegion(UIViewLayoutRegionAdaptivityAxis.Horizontal));
        return Math.Max(0, (double)(adapted.Left - view.SafeAreaInsets.Left));
    }

    // The view Avalonia draws the app in: its window's root view. The scene in front first, and only
    // windows at the normal level - a keyboard's window sits above the app's, with insets that are
    // not the app's (code review, 2026-12-13) - the key one when there is one.
    private static UIView? AppView()
    {
        UIWindow[] windows = UIApplication.SharedApplication.ConnectedScenes.ToArray()
            .OfType<UIWindowScene>()
            .OrderBy(scene => scene.ActivationState == UISceneActivationState.ForegroundActive ? 0 : 1)
            .SelectMany(scene => scene.Windows)
            .Where(window => !window.Hidden && window.WindowLevel == UIWindowLevel.Normal)
            .ToArray();
        UIWindow? window = windows.FirstOrDefault(w => w.IsKeyWindow) ?? windows.FirstOrDefault();

        return window?.RootViewController?.View ?? window;
    }
}
