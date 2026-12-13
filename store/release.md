# Releasing on the App Store

The steps from Apple's approval mail to the app on the App Store, and what changes for each later version. The
texts and answers to type in are in `listing.md`; this file says where they go and how the app gets there.

Everything here uses the **paid team** - in Xcode and on the web it is the one *without* "(Personal Team)" after the
name. The free Personal Team keeps signing only the `.dev` app on your own iPhone (see CLAUDE.md).

## Once: before the first upload

1. **Sign in at <https://developer.apple.com/account>** and accept the agreement it shows, if any. Note the paid
   team's **Team ID** (Membership details) - ten letters and digits.
2. **Register the bundle id.** Certificates, Identifiers & Profiles > Identifiers > **+** > App IDs > App:
   - Description: `Classic Repair Toolbox`
   - Bundle ID: **Explicit**, `dk.classic-repair-toolbox.crt`
   - Capabilities: none (leave every box as it is)

   Continue, Register. The id is permanent and can never be used by another app.
3. **Make the distribution certificate.** Xcode > Settings > Accounts > your Apple ID > the paid team > **Manage
   Certificates** > **+** > **Apple Distribution**. It goes into the Mac's login keychain, with its private key.
   Check that it is there:

   ```sh
   security find-identity -v -p codesigning
   ```

   It shows `"Apple Distribution: <your name> (<Team ID>)"` - that whole text in quotes is the signing key below.
4. **Make the App Store profile.** Back on the web: Profiles > **+** > Distribution > **App Store Connect** > App
   ID `dk.classic-repair-toolbox.crt` > the Apple Distribution certificate > Profile Name `CRT App Store` >
   Generate > **Download**, and double-click the downloaded file to install it.
5. **Make the app's record.** <https://appstoreconnect.apple.com> > Apps > **+** > New App:
   - Platforms: iOS
   - Name: `Classic Repair Toolbox`
   - Primary Language: as `listing.md` says
   - Bundle ID: `dk.classic-repair-toolbox.crt` (in the list once step 2 is done)
   - SKU: `crt-iphone`
   - User Access: Full Access
6. **Answer the account's questions** (once for the whole account): Business > **Digital Services Act**:
   non-trader, as `listing.md` says. Until answered, the app is not offered in the EU. A free app needs no bank or
   tax details.

## Each upload

7. **Raise the build number.** `ApplicationVersion` in `src/CRT.Mobile.iOS/CRT.Mobile.iOS.csproj` (now `1`). Every
   upload needs a higher one than any build uploaded before - a rejected or never-released one too - also when the
   version (`1.0.0`) stays the same. The first upload can use `1`.
8. **Build the .ipa** with the real bundle id (the project's own, so no `ApplicationId` here), signed for the App
   Store:

   ```sh
   dotnet publish src/CRT.Mobile.iOS/CRT.Mobile.iOS.csproj -c Release -r ios-arm64 \
     -p:CodesignKey="Apple Distribution: <your name> (<Team ID>)" \
     -p:CodesignProvision="CRT App Store"
   ```

   The file is `src/CRT.Mobile.iOS/bin/Release/net10.0-ios/ios-arm64/publish/CRT.Mobile.iOS.ipa` (about 38 MB).
   Check that it is the real app, not the `.dev` one:

   ```sh
   rm -rf /tmp/crt-ipa && unzip -q src/CRT.Mobile.iOS/bin/Release/net10.0-ios/ios-arm64/publish/CRT.Mobile.iOS.ipa -d /tmp/crt-ipa
   codesign -dv /tmp/crt-ipa/Payload/CRT.Mobile.iOS.app 2>&1 | grep -E "^Identifier|TeamIdentifier"
   ```

   It must say `Identifier=dk.classic-repair-toolbox.crt` and the paid team's Team ID.
9. **Upload it with Transporter** (Apple's free app, from the Mac App Store): sign in with your Apple ID, drag the
   .ipa in, **Deliver**. Transporter checks the file first and names anything Apple refuses. App Store Connect then
   processes the build - from a few minutes to an hour - and mails you when it is done.
10. **Try it through TestFlight on your iPhone** before anyone else gets it. App Store Connect > the app >
    TestFlight > Internal Testing > **+** > a group (e.g. `Me`) with yourself in it, and the build added. Install
    the **TestFlight** app on the iPhone; the build shows there. Internal testers need no review from Apple. It is
    the exact file the App Store will hand out - the real bundle id, so it sits beside the `.dev` app - and, as a
    phone's Release build, it sends the usage statistics too.

## The first version's page, and the review

11. **Fill in App Store Connect from `listing.md`**, section by section:
    - **App Information**: subtitle, categories, content rights, age rating.
    - **Pricing and Availability**: Free, all countries and regions.
    - **App Privacy**: the privacy policy URL, then Get Started and the data types as `listing.md`'s table has
      them; Publish.
    - **The version (1.0.0)**: the screenshots from `screenshots/` in their numbered order (the 6.9" box; Apple
      scales them for smaller iPhones), promotional text, description, keywords, support and marketing URLs,
      copyright; **Build** > Add Build > the uploaded build; **App Review Information**: sign-in not needed, your
      contact details, the notes - and, once it has come, Commodore's permission under Attachment with the extra
      line in the notes; **Version Release**: manually.
12. **Submit**: Add for Review, then Submit to App Review. The status goes Waiting for Review, In Review (most
    reviews take a day or two), then **Pending Developer Release** - press **Release This Version**. Within a day the
    app shows in every country's App Store.

    **If Apple rejects it**, the reason comes as a message in App Store Connect (and a mail). Answer there when it
    is a misunderstanding; when something must change, fix it, raise the build number (step 7), upload again, pick
    the new build on the version page, and submit again.

## Each later version

- The new version in `Directory.Build.props` and as `CHANGELOG.md`'s newest entry (the tests fail otherwise), and
  the build number raised (step 7).
- Steps 8 - 10.
- App Store Connect > the app > **+** beside "iOS App" > the version number. Write **What's New in This Version**
  (the changelog's entry, in plain words), add the build, and submit (step 12). The screenshots and texts carry over;
  change them when a page they show has changed.

## Good to know

- The distribution certificate and the App Store profile last **a year**. When they run out, the app stays on the
  App Store - only a new upload needs new ones: make both again (steps 3 - 4).
- The certificate's private key exists only in this Mac's keychain. Losing it does no harm (a new certificate is
  made in step 3), but to build on another Mac, export it from Keychain Access (the certificate > Export, a `.p12`
  with a password).
