# RiseOn Notification

| Package | Directory | Purpose |
|---|---|---|
| `com.riseon.notification` | [Core](Core/README.md) | Local reminders and notification permission |
| `com.riseon.notification.cloud` | [Cloud](Cloud/README.md) | Firebase Cloud Messaging push |

## iOS platform verification

On an iPhone with iOS 17.5.1, Cloud 5.0.1 registered with FCM and APNs, subscribed its topics, and delivered real FCM messages: in the foreground, and through `Opened` with the right route when the player tapped the notification with the game in the background or closed. The iOS Simulator gate uses a test-only Firebase native stub, so it checks tap routing only, not live FCM or APNs; see [Cloud](Cloud/README.md).

When upgrading from Core at the repository root, change Git installation URLs to `?path=/Core` before the ref fragment, or point local file: dependencies to `Core`. Install push with `?path=/Cloud` or the `Cloud` directory. Core 3.0.0 retains the canonical authoring hash correction released in 2.0.2 and introduces the shared Core/Cloud public APIs.
