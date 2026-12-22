# RiseOn Notification

## Contents

This package provides persistent local notification reminders and notification permission handling for Unity Android and iOS projects.

## Requirements

- Unity 6000.7.0f1 or newer.
- Odin Inspector 4.1 for editor authoring.
- `com.riseon.core` 8.0.21.
- `com.unity.mobile.notifications` 2.5.0.
- `com.unity.modules.uielements` 1.0.0.
- `com.riseon.bootstrap` 6.0.2.
- `com.riseon.debug` 5.0.7.
- `com.riseon.proposition` 4.0.4.
- `com.riseon.serialization` 5.0.0.

## Installation

Add `com.riseon.notification` 5.0.10 to the project manifest through the RiseOn registry.

<!-- riseon:self-install -->
```json
{"dependencies":{"com.riseon.notification":"5.0.10"}}
```
<!-- /riseon:self-install -->

For a Git checkout, use `https://github.com/riseongamestudio/Notification.git?path=/Core`. For local development, use `file:Core` with the package folder as the path.

## Headless Core actions

The package registers typed headless actions for project-owned authoring. They never open a modal, send a notification, request permission, call `NotificationSdk`, or access a device:

- `notification.settings.create` creates the authoring asset when absent and refuses occupied paths.
- `notification.catalog.validate` validates authoring and generated-member safety without writing.
- `notification.catalog.preview` returns the catalog/generated-code/checkpoint diff without writing.
- `notification.catalog.apply` rechecks revision, authoring state and outputs before invoking the official compiler. Current output is `noOp`; renames/removals fail closed and require the Project Settings refactor workflow.

Headless authoring requires Core 8.0.21. Apply runs only inside a Core mutation transaction, saves dirty project authoring assets, and reports disk readback for every planned write/deletion. Existing generated headers, hash, rows, source and assembly reference must prove ownership. Corrupt or unknown rows, duplicate identities/keys, assembly/namespace/output changes, and member renames/removals require the editor workflow. Preview includes authoring assets, catalog, changed generated files, metadata, snapshot and consumed refactor markers. Unknown Unity serialization hashes are empty strings until readback.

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
