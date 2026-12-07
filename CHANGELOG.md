# Changelog

## v0.1.0 — 2026-12-07

First public release. TermLock is a per-user privacy curtain, not a Windows
lock: the session keeps running, only the screen is covered.

### Features

- fullscreen, topmost terminal curtain across the whole virtual desktop;
- passphrase unlock with `PBKDF2-HMAC-SHA256` (600 000 iterations, random salt);
- recovery code (`:recovery CODE`, shown once, stored as SHA-256);
- USB key unlock (`termlock.key`, bound to the drive volume serial);
- animated digit rain (glyph atlas + `WriteableBitmap`, 30 FPS);
- live CPU / RAM / disk bars, Defender, firewall and Secure Boot checks;
- keyboard guard for `Win`, `Alt+Tab`, `Alt+F4`, `Ctrl+Esc`, `PrintScreen`;
- optional Caps Lock trigger (`off` by default, double or triple tap);
- mutes active playback and recording endpoints through Core Audio and restores
  them on unlock;
- ntfy notifications for failed attempts;
- configurable fail action after 3 failures (`Shutdown`, `Sleep`, `Hibernate`,
  `Lock`, `None`) with a countdown;
- tray menu for profile, USB key, lock behavior, notifications and config;
- per-user installer and uninstaller, Start Menu/Desktop shortcuts, HKCU
  autostart;
- single instance, append-only log.

### Fixes

- fail-action `Sleep` now enables `SeShutdownPrivilege` and calls
  `SetSuspendState` directly. The old `rundll32` route silently did nothing.
- input is locked during the fail-action countdown by default; the escape hatch
  is opt-in in `Lock behavior...`;
- re-locking no longer resets an armed fail action;
- Caps Lock no longer locks the machine unless the trigger is explicitly
  enabled.

### Known limitations

- does not block `Ctrl+Alt+Del`;
- does not encrypt the disk and does not replace BitLocker;
- devices plugged in while locked are not muted;
- watchdog and guest mode are not part of v0.1.
