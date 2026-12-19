# RiseOn Notification

## Contents

This package provides persistent local notification reminders and notification permission handling for Unity Android and iOS projects.

## Requirements

- Unity 6000.7.0f1 or newer.
- Odin Inspector 4.1 for editor authoring.
- `com.unity.mobile.notifications` 2.5.0.
- `com.riseon.bootstrap` 6.0.2.
- `com.riseon.debug` 5.0.7.
- `com.riseon.proposition` 4.0.4.
- `com.riseon.serialization` 5.0.0.

## Installation

Add `com.riseon.notification` 5.0.0 to the project manifest through the RiseOn registry.

```json
{
  "dependencies": {
    "com.riseon.notification": "5.0.0"
  }
}
```\r\n\r\n<!-- riseon:self-install -->\r\n```json\r\n{"dependencies":{"com.riseon.notification":"5.0.0"}}\r\n```\r\n<!-- /riseon:self-install -->

## Overview

Notification owns local reminder scheduling, durable reminder state, permission requests, Android channels, and iOS notification callbacks. Editor mode uses a UI Toolkit simulation. Device builds use Unity Mobile Notifications.

## Quick start

1. Open **Project Settings > RiseOn > Notification**.
2. Create settings and define notification types, content, and rules.
3. Select the game assembly and apply definitions and generated code.
4. Configure the Android small icon and apply the local notification setup.
5. Add `NotificationSdk.Boot` to the Bootstrap profile after game state is loaded.
6. Request permission from a player action with `NotificationSdk.RequestPermission()`.

Rules must be deterministic and side-effect free. Target conditions read already-loaded game state and must not start asynchronous work. Keep generated catalogs and settings under source control.

## Components

- Notification settings and generated catalogs.
- Persistent reminder ledger and schedule resolution.
- Android channels, icons, and permission handling.
- iOS authorization and response callbacks.
- Editor permission simulation and validation.

## Change log

See `CHANGELOG.md` for the release history.

## License

See `LICENSE.md`.
git+ssh://git@github.com/riseongamestudio/Notification.git?path=/Core and ile:Core are supported for local development.

