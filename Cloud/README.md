# RiseOn Notification Cloud

## Contents

This package adds Firebase Cloud Messaging integration, push authoring, topic management, and runtime delivery on top of RiseOn Notification.

## Requirements

- Unity 6000.7.0f1 or newer.
- `com.riseon.notification` 5.0.0.
- `com.riseon.firebase` 8.0.5.
- `com.google.firebase.app` and `com.google.firebase.messaging` 13.17.0.
- `com.riseon.bootstrap` 6.0.2.
- `com.riseon.debug` 5.0.7.
- `com.unity.mobile.notifications` 2.5.0.
- `com.unity.modules.uielements` 1.0.0.
- `com.unity.nuget.newtonsoft-json` 3.2.1.
- Odin Inspector 4.1 for editor authoring.

## Installation

Add `com.riseon.notification.cloud` 3.0.10 to the project manifest through the RiseOn registry.

<!-- riseon:self-install -->
```json
{"dependencies":{"com.riseon.notification.cloud":"3.0.10"}}
```
<!-- /riseon:self-install -->

For a Git checkout, use `https://github.com/riseongamestudio/Notification.git?path=/Cloud`. For local development, use `file:Cloud` with the package folder as the path.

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

A type with explicit consent shows the built-in prompt. To show your own, in uGUI or UI Toolkit, derive from `PushConsentView`, put it on a prefab's root and select the prefab in the type's **Custom Consent View**:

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

Core 8.0.21 exposes the same project-owned Cloud setup through typed actions. They are offline and never contact Firebase, inspect credentials, send a push, or access a device:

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
