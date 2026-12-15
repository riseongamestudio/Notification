# Settings UX

Developers use one guiHandler at Project Settings > RiseOn > Notifications. Time slots are editable delayed HH:mm fields backed by serialized minutes (0–1439); invalid text restores the previous valid value. Both Android icon bindings use standard Odin preview object fields, including selection, clearing, and drag/drop. Data edits support Undo and DeferredSave. Opening/repainting never evaluates conditions, requests permission, submits notifications, or applies definitions and code.

The open page caches authoring discovery, validation, applied hashes, renamed keys, and native icon bindings. GUI edits, tracked object/Undo changes, asset imports/project changes, generated/native settings file changes, play mode and build-target changes invalidate that read model. Editor updates check only bound dirty counts and file metadata. Closing the page or reloading assemblies releases its subscriptions. Build, Play entry, Apply and leave-page validation continue to read fresh authoring directly.

Outside Play, preview shows Condition not evaluated. Play reads Snapshot only: preferences by type name, permission/capabilities with observation time, reserved plan occurrences, requested/last observed pending state, resolved title/body/locale, Pending opens, and dispatch/persistence failures. Requested and cached pending state do not prove delivery. Schedule contains minimum session and rules; timing fields are indented beneath Kind.

Testers run NotificationCapture.Run on an isolated desktop, checking 320/360 viewports and the empty state without capturing the user's screen.

[Root README](../../README.md)
