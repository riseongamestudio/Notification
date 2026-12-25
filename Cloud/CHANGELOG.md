# Change log

## [5.1.0] - 2026-12-25

- The built-in consent prompt is now the device's own dialog, on Android and iOS alike. Before, it was one card drawn by the pack that looked the same on both. **Sorting order** now matters only to a Custom Consent View.

## [5.0.2] - 2026-12-25

- The popup for a failed start, when chosen in the step's settings, has its own words instead of a general message.
- Firebase and Unity Mobile Notifications now come only through `com.riseon.firebase` and `com.riseon.notification`, so their versions are set in one place.

## [5.0.1] - 2026-12-24

- Fixed: a game with RiseOn.Core 9 could get an older Notification pack that does not compile with it. This version needs RiseOn.Notification 7.1.0.

## [5.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. The default is to continue, as before.

## [4.0.0] - 2026-12-23

- **Breaking:** the consent "View prefab" is now **Custom Consent View** (`customConsentView`): a prefab with your own `PushConsentView`, whose `ChooseAsync` shows the prompt in any UI and returns the answer, like the custom views of Consent and Data.Cloud. The `consent-*` element names are no longer looked up. Assign it again.
- Notification types are reorderable; the type ID is edited in the row's title.
- **Breaking:** needs RiseOn.Bootstrap 7, whose boot steps return `UniTask`.
- **Breaking:** `Task<bool> RequestConsent(key)` -> `UniTask<bool> RequestConsentAsync(key, token)`, which waits for Boot and returns false when push is not running.
- `NotificationCloudSdk.IsReady` says whether push started.
- A failure while reading the Android push intent is logged in full.
- The link to Bootstrap is the shared one, in the same place on every settings page.

## [3.0.10] - 2026-12-20

### Fixed

- Reconcile default-branch sources with the served canonical package, preserve settings/session and UI resources, and retain Unity 6.7-safe validation.
- Add Core 8.0.21 typed headless actions for Cloud settings validation/key regeneration and Android/iOS push setup preview/apply. Actions bind revision and owned output hashes, preserve no-op behavior, and never contact Firebase, inspect credentials, send a push, or access a device.

### Added

- Add typed headless Notification Cloud settings and push setup actions with strict ownership and readback guards.

## [3.0.9] - 2026-12-19

### Changed

- Breaking rename for `com.riseon.notification.cloud@3.0.0`: use `com.riseon.notification.cloud`, `RiseOn.Notification.Cloud`, and the package-segment Sdk name (`NotificationCloudSdk` when the pack exposes Boot). Replace XxxUtils with XxxUtility; update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.

## [1.0.1] - 2026-12-12

- Boot awaits Firebase's per-attempt readiness and initial policy/registration/topic synchronization. Initial failures are retryable, cancellation terminates startup, and late canceled vendor failures do not fault abandoned workers.
- Native iOS registration awaits Firebase/APNs readiness and uses the typed Unity Notifications callback owner without a C# Messaging listener. Later registration/topic failures retry with cancellable bounded backoff. Real-device foreground delivery was observed; FCM registration/topic synchronization and real-device background/cold Opened remain deferred.
- Register before topic synchronization, including old-topic cleanup after restart/namespace changes, avoiding native queue deadlock with auto-init disabled. With no enabled types, remove topics then unregister.
- Android enables FID registration when Cloud is active. QA copies the registered FID and uses Test FID instead of disabled deprecated token APIs. Disabling Cloud removes FID metadata; reapply Android push setup and rebuild.
- Android setup writes the notification-open activity from the declared launcher, including custom activities/aliases, avoiding Core startup failure after Firebase adds another activity. Reapply setup and rebuild.
- Dependency checks, sending/history, and settings helpers use static local functions with explicit parameters.
- Apply compares all generated code against applied settings, preserving the Odin gate and initializer. Utils rollback restores callers/output/assets on write failure; import occurs only after completion.
- Compose uses Firebase's verified project result, sharing identity rules with build/settings.
- Authoring tests own scripts/metas inside AssetDatabase and clean up after assertions; missing compiled fixtures fail rather than skip.
- Compose sends/validates with Google Cloud CLI (ADC) or Service Account through Firebase. ADC requests include quota-project headers; 401/403/disabled-API failures provide guidance.
- Rename IDs through Preview renames then Refactor callers and apply runtime; GUIDs preserve opt-outs and consent decisions across restart. Cloud UI and Apply block removal with callers.
- Generated keys use the Odin gate. Single-mobile-platform projects can open Composer and validate sending.
- Development users must Apply runtime and commit settings/generated output before integration. Decisions store GUIDs; no game has integrated this schema and no shim is supplied for experimental ID-based state.
- Use Notifications Core 3.0.0 and the served Firebase 6.1.0 readiness contract.

## [1.0.0] - 2026-12-10

- Initial unreleased draft: background startup, game-authored types/Android channels, installation locale, per-type consent, and notification-open queue.
- Cloud settings, C# key authoring, mobile setup checks, and Compose over FCM HTTP v1 with validation, confirmation, and history.
# Changelog

- Add Core 8.0.21 typed headless actions for Cloud settings validation/key regeneration and Android/iOS push setup preview/apply. Actions bind revision and owned output hashes, preserve no-op behavior, and never contact Firebase, inspect credentials, send a push, or access a device.
