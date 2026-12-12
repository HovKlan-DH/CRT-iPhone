// ###########################################################################################
// THE IPHONE APP'S ICON PICTURE, made from the desktop CRT's own (Assets/CRT_icon.png, 256 px
// with a transparent background). The desktop has no copy larger than 256 px (its .icns holds
// the same), so it is enlarged 4x.
//
// It is the one layer of src/CRT.Mobile.iOS/AppIcon.icon, an Icon Composer icon: the monitor
// on nothing, 1024 x 1024, and icon.json beside it says what goes behind it. iOS 26 and later
// draw such an icon in every home-screen style - light, dark, clear (see-through, as the owner
// asked, 2026-12-11: "can't it be transparent, like the other icons?") and tinted - which a
// flat picture cannot do: it stays an opaque square, and iOS fills its transparent parts with
// black. The build makes the flat pictures older iOS versions want from the same icon.
//
// Run from the repository's folder, with the desktop CRT beside it:
//
//   swift tools/app-icon/make-icon.swift ../Classic-Repair-Toolbox/Assets/CRT_icon.png \
//       src/CRT.Mobile.iOS/AppIcon.icon/Assets/Monitor.png
//
// How it looks in each style, without a phone (ictool comes with Xcode):
//
//   "/Applications/Xcode.app/Contents/Applications/Icon Composer.app/Contents/Executables/ictool" \
//       src/CRT.Mobile.iOS/AppIcon.icon --export-image --output-file clear.png --platform iOS \
//       --rendition ClearLight --width 1024 --height 1024 --scale 1
//
// (renditions: Default, Dark, ClearLight, ClearDark, TintedLight, TintedDark)
// ###########################################################################################
import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

let arguments = CommandLine.arguments
guard arguments.count == 3 else {
    FileHandle.standardError.write("usage: make-icon.swift <CRT_icon.png> <Monitor.png to write>\n".data(using: .utf8)!)
    exit(2)
}

let size = 1024
// How much of the square the monitor fills: the rest is background, so iOS's rounded corners
// never cut into it.
let share = 0.86

guard let source = CGImageSourceCreateWithURL(URL(fileURLWithPath: arguments[1]) as CFURL, nil),
      let icon = CGImageSourceCreateImageAtIndex(source, 0, nil) else {
    FileHandle.standardError.write("cannot read \(arguments[1])\n".data(using: .utf8)!)
    exit(1)
}

let space = CGColorSpace(name: CGColorSpace.sRGB)!

guard let context = CGContext(
    data: nil, width: size, height: size, bitsPerComponent: 8, bytesPerRow: 0,
    space: space, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else {
    exit(1)
}

context.clear(CGRect(x: 0, y: 0, width: size, height: size))
context.interpolationQuality = .high
let side = Double(size) * share
let margin = (Double(size) - side) / 2
context.draw(icon, in: CGRect(x: margin, y: margin, width: side, height: side))

guard let made = context.makeImage(),
      let destination = CGImageDestinationCreateWithURL(
          URL(fileURLWithPath: arguments[2]) as CFURL, UTType.png.identifier as CFString, 1, nil) else {
    exit(1)
}

CGImageDestinationAddImage(destination, made, nil)
exit(CGImageDestinationFinalize(destination) ? 0 : 1)
