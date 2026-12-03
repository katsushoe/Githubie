# 0054: Show the server state as a lamp on the tray icon

## Status

Accepted, 2026-12-03.

## Context

ADR 0051 shows the HTTP server state only inside the tray's Server menu. Itoguruma, Moyai and Kotodama also draw a round status lamp at the bottom-right of their notification-area icons, so their state is visible without opening a menu. The user requested the same lamp for Githubie.

## Decision

Overlay a lamp on the white H tray icon in the same way as the other three products. The icon is drawn at the system small-icon size. A white disc of diameter `max(7, width × 0.5)` sits flush with the bottom-right corner, and an inner disc inset by `max(1, diameter / 7)` is filled with a solid state color using anti-aliasing.

Use the shared colors: green `(40, 190, 70)` while Running, and gray `(150, 150, 150)` while Stopped, Starting or Stopping. Green continues to mean that the runtime readiness callback reported the HTTP server ready; Starting and Stopping are gray because the server cannot serve requests then. Githubie has no Not responding or Error state, so the amber and red colors used by the other products do not appear. The Server > Status menu LED uses the same two colors instead of the previous LimeGreen and dark gray.

The tooltip names the state: `Githubie - Server stopped`, `starting`, `running` or `stopping`, localized in Japanese.

The lamp follows `UserHostServerController.StateChanged` on the UI thread through the existing `SetServerState` call. No polling is added, because the state is held in the same process. Unlike the other products, which show no lamp before their first status check, Githubie always knows its state and shows gray from launch.

The two lamp icons are built once (`GetHicon`, cloned, then `DestroyIcon`), shared by the tray and disposed with the tray context.

## Alternatives

- Amber while starting or stopping: rejected because amber means "not responding" in the other products.
- Periodic polling, as in Itoguruma: unnecessary because state changes are raised in process.
- Gradient fill with an outline, as in Itoguruma: Moyai and Kotodama use a solid fill, which also reads better at 16 px.

## Impact and security

Presentation only. Server lifecycle, authentication, the profile lock and HTTP endpoints are unchanged. The overlay uses only the embedded icon resource; no external path is read.

## Implementation and validation

`UserHostTrayIcons` draws and caches the icons, `UserHostStatusLed` holds the colors and menu LED image, and `UserHostTrayContext.SetServerState` sets the icon and tooltip. Tests cover the color per state, lamp bounds for 16–32 px icons, lamp pixels and untouched base-icon pixels, icon caching and disposal, and the localized tray icon and tooltip for all four states. USER_HOST guides describe the lamp.
