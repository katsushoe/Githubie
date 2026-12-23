# 0055: Start the user host from a Task Scheduler logon task

## Status

Accepted, 2026-12-23, by explicit user instruction. This replaces the HKCU Run entry used by ADR 0040 and ADR 0041. The shared preference `user_host.autostart_enabled` in the canonical JSON is unchanged.

## Context

Windows Explorer processes the HKCU `Run` entries. On 2026-12-23 Explorer crashed during sign-in, and the Githubie tray and host did not start although the entry was present and enabled. Startup must not depend on Explorer.

## Decision

- Register one task per user in the Task Scheduler root folder, named `Githubie.UserHost-<user SID>`. Its action is the same command as before: `"<install-root>\bin\Githubie.Server.exe" --user-host --autostart`.
- The only trigger is that user's logon. The task runs with the user's interactive token and least privilege, so registration needs no elevation and stores no password.
- Override the scheduler defaults that do not suit a resident application: no execution time limit, start and continue on battery, no stop when idle ends, normal priority (5), and no second instance while one is running.
- Read the registration back from Task Scheduler. A disabled task or trigger counts as OFF. Write or readback failure is reported and the preference is not saved, as in ADR 0041.
- Migrate the old `Githubie.UserHost` Run value during user setup, the next `--autostart` launch or an ON/OFF change. Delete it only after the task has been written and read back, and only when it holds this installation's command. Until then it still counts as the current registration, so a failed migration does not lose startup. An entry of another installation is preserved.

## Alternatives

- Keep the Run entry and also add a task: rejected because two launches compete for the profile lock and the second one shows an error.
- A Startup-folder shortcut: rejected because Explorer processes it too.
- A Windows service: rejected by ADR 0040, because the host, tray and consent UI belong to the signed-in user.
- Restart on failure or a start delay: not used. The host already reports startup errors in a dialog, and the tray icon is added again when Explorer creates the taskbar.

## Impact and security

The process keeps the user, session and privilege level it had before. Updating or deleting the task does not stop the host started from it. If Task Scheduler is unavailable or blocked by policy, enabling startup fails with an error instead of silently falling back to the Run entry.

Uninstalling the MSI does not delete per-user tasks, as it did not delete the Run entries; turn autostart OFF first. Versions up to 2.2.7.0 do not know the task: turn autostart OFF before a downgrade, otherwise both registrations start the host.

## Implementation and validation

`ScheduledTaskStartupRegistration` uses the Task Scheduler COM API, `StartupTaskDefinition` creates and reads the task XML, and `MigratingStartupRegistration` moves the old `RunKeyStartupRegistration` value. Tests cover the definition, disabled tasks, migration, failed readback, foreign entries, and registration in the real Task Scheduler under a unique temporary name. CONFIG, USER_HOST and TROUBLESHOOTING describe the task.
