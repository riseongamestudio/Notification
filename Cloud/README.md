# RiseOn Notification Cloud

## Contents

This package adds Firebase Cloud Messaging integration, push authoring, topic management, and runtime delivery on top of RiseOn Notification.

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.notification` | Automatic, RiseOn registry | Local notifications and settings. Brings Unity Mobile Notifications |
| `com.riseon.firebase` | Automatic, RiseOn registry | Starts Firebase and brings it |
| `com.google.firebase.messaging` | Automatic, RiseOn registry | Push messages |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot steps and startup order |
| `com.riseon.platform` | Automatic, RiseOn registry | The device's dialog for the consent prompt |
| `com.riseon.debug` | Automatic, RiseOn registry | Developer commands |
| `com.unity.nuget.newtonsoft-json` | Automatic, Unity registry | JSON |

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon", "com.google.firebase"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.notification.cloud": "5.1.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Notification.git?path=/Cloud`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.notification.cloud": "file:D:/path/to/Notification/Cloud"`. Keep the registries above: the dependencies come from them.

## Overview

Cloud owns FCM registration, push-topic synchronization, payload authoring, and runtime delivery. The game owns onboarding choices, foreground presentation, and navigation.

## Quick start

1. Open **RiseOn > Notification > Cloud**.
2. Create settings for the game and select the Firebase environment.
3. Apply the generated push catalog and verify the Android icon and iOS entitlements.
4. Add `NotificationCloudSdk.Boot` to the Bootstrap profile after Consent and Firebase initialization.
5. Set the saved locale before boot when the game already knows the player language.
6. Request notification permission from a player action with `NotificationSdk.RequestPermissionAsync()`.

Use `NotificationCloudSdk.SetEnabled` for per-type switches and `NotificationCloudSdk.RequestConsentAsync` for content that requires explicit consent. Keep generated files under source control and regenerate them through the editor settings page.

## Consent prompt

A type with explicit consent asks in the device's own dialog, so the prompt looks like iOS or Android and follows light and dark mode. In the Editor it follows the active build target and the Editor's theme. To show your own, in uGUI or UI Toolkit, derive from `PushConsentView`, put it on a prefab's root and select the prefab in the type's **Custom Consent View**:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Notification.Cloud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MyConsentView : PushConsentView {
    [SerializeField] TMP_Text title, body;
    [SerializeField] Button accept, decline;

    public override async UniTask<bool?> ChooseAsync(PushConsentPrompt prompt, CancellationToken token) {
        title.text = prompt.Title;
        body.text = prompt.Body;
        return await UniTask.WhenAny(accept.OnClickAsync(token), decline.OnClickAsync(token)) == 0;
    }
}
```

The pack destroys the instance when the method returns. Return `null` when the player closes the prompt without a choice; the pack can then ask again.

## Headless authoring

Core exposes the same project-owned Cloud setup through typed actions. They are offline and never contact Firebase, inspect credentials, send a push, or access a device:

- `notification.cloud.settings.create` with `{}` creates the settings asset and metadata if absent.
- `notification.cloud.settings.validate` with `{}` validates the saved settings without writing.
- `notification.cloud.settings.preview` and `notification.cloud.settings.apply` with `{}` inspect or regenerate the owned `PushTypes.cs` from the saved settings.
- `notification.cloud.push.preview` with `{"target":"Android"}` or `{"target":"iOS"}` returns the owned platform setup changes without writing.
- `notification.cloud.push.apply` accepts the same target input and rechecks the revision, ownership and exact planned changes before applying. A second identical apply reports `noOp`.

Apply plans include before/after hashes where Unity can predict serialization, and always read back the files after execution. Stale revisions, changed inputs, foreign output paths, and invalid settings fail closed; iOS Unity serialization is reported with an empty predicted after-hash and verified by post-apply readback.

## Components

- Cloud settings and push catalog authoring.
- Firebase registration and topic synchronization.
- Android channel and launcher configuration.
- iOS notification response forwarding.
- Runtime locale, consent, and enabled-type state.

## Change log

See `CHANGELOG.md` for the release history.

## License

See `LICENSE.md`.
