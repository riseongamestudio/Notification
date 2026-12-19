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
- Odin Inspector 4.1 for editor authoring.

## Installation

Add `com.riseon.notification.cloud` 3.0.0 to the project manifest through the RiseOn registry. The package depends on the Core package and the Firebase packages listed above.

```json
{
  "dependencies": {
    "com.riseon.notification.cloud": "3.0.0"
  }
}
```\r\n\r\n<!-- riseon:self-install -->\r\n```json\r\n{"dependencies":{"com.riseon.notification.cloud":"3.0.0"}}\r\n```\r\n<!-- /riseon:self-install -->

## Overview

Cloud owns FCM registration, push-topic synchronization, payload authoring, and the runtime delivery session. The game owns its onboarding choices, foreground presentation, and navigation.

## Quick start

1. Open **RiseOn > Notification > Cloud**.
2. Create settings for the game and select the Firebase environment.
3. Apply the generated push catalog and verify the Android icon and iOS entitlements.
4. Add `NotificationCloudSdk.Boot` to the Bootstrap profile after Consent and Firebase initialization.
5. Set the saved locale before boot when the game already knows the player language.
6. Request notification permission from a player action with `NotificationSdk.RequestPermission()`.

Use `NotificationCloudSdk.SetEnabled` for per-type switches and `NotificationCloudSdk.RequestConsent` for content that requires explicit consent. Keep generated files under source control and regenerate them through the editor settings page.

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
git+ssh://git@github.com/riseongamestudio/Notification.git?path=/Cloud and ile:Cloud are supported for local development.

