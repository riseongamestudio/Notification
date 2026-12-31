# RiseOn Notification

## Contents

This package provides persistent local notification reminders and notification permission handling for Unity Android and iOS projects.

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.core` | Automatic, RiseOn registry | Settings pages and shared utilities |
| `com.riseon.platform` | Automatic, RiseOn registry | Opens the system's notification settings and knows when the player is back |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot steps and startup order |
| `com.riseon.debug` | Automatic, RiseOn registry | Developer commands |
| `com.riseon.proposition` | Automatic, RiseOn registry | Schedule conditions |
| `com.riseon.serialization` | Automatic, RiseOn registry | Serialized types in settings |
| `com.unity.mobile.notifications` | Automatic, Unity registry | Local notifications |
| `com.unity.modules.uielements` | Automatic, built into Unity | Debug views |

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.notification": "7.2.1"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Notification.git?path=/Core`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.notification": "file:D:/path/to/Notification/Core"`. Keep the registries above: the dependencies come from them.

## Headless Core actions

The package registers typed headless actions for project-owned authoring. They never open a modal, send a notification, request permission, call `NotificationSdk`, or access a device:

- `notification.settings.create` creates the authoring asset when absent and refuses occupied paths.
- `notification.catalog.validate` validates authoring and generated-member safety without writing.
- `notification.catalog.preview` returns the catalog/generated-code/checkpoint diff without writing.
- `notification.catalog.apply` rechecks revision, authoring state and outputs before invoking the official compiler. Current output is `noOp`; renames/removals fail closed and require the Project Settings refactor workflow.

Headless authoring requires `com.riseon.core`. Apply runs only inside a Core mutation transaction, saves dirty project authoring assets, and reports disk readback for every planned write/deletion. Existing generated headers, hash, rows, source and assembly reference must prove ownership. Corrupt or unknown rows, duplicate identities/keys, assembly/namespace/output changes, and member renames/removals require the editor workflow. Preview includes authoring assets, catalog, changed generated files, metadata, snapshot and consumed refactor markers. Unknown Unity serialization hashes are empty strings until readback.

## Overview

Notification owns local reminder scheduling, durable reminder state, permission requests, Android channels, and iOS notification callbacks. Editor mode uses a UI Toolkit simulation. Device builds use Unity Mobile Notifications.

## Quick start

1. Open **Project Settings > RiseOn > Notification**.
2. Create settings and define notification types, content, and rules.
3. Select the game assembly and apply definitions and generated code.
4. Configure the Android small icon and apply the local notification setup.
5. Add `NotificationSdk.Boot` to the Bootstrap profile after game state is loaded.
6. Request permission from a player action with `NotificationSdk.RequestPermissionAsync()`.

Rules must be deterministic and side-effect free. Target conditions read already-loaded game state and must not start asynchronous work. Keep generated catalogs and settings under source control.

```csharp
using RiseOn.Notification;
using UnityEngine;
using UnityEngine.UI;

public sealed class AllowNotifications : MonoBehaviour {
    [SerializeField] private Button allow;

    private void Start() => allow.onClick.AddListener(Ask);

    private async void Ask() {
        var state = await NotificationSdk.RequestPermissionAsync(destroyCancellationToken);
        Debug.Log(state);
    }
}
```

## Components

- Notification settings and generated catalogs.
- Persistent reminder ledger and schedule resolution.
- Android channels, icons, and permission handling.
- iOS authorization and response callbacks.
- Editor permission simulation and validation. **Editor permission** on the settings page stands in for the system's notification settings: change it in Play mode, and the game goes to the background and comes back as on a device.

## Change log

See `CHANGELOG.md` for the release history.

## License

See `LICENSE.md`.

In the Editor, Android notification settings open over the game; Show notifications updates the simulated permission through the normal resume path. Other OS notification options are not modeled. iOS settings still use the Editor settings page.
