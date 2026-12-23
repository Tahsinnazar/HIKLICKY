# UI visual QA — 2026-12-23

Ubuntu browser pass against the rebuilt React bundle served by the loopback runtime. WPF Island rendering was not available on this machine.

`HiKlicky.html` was not in the checkout, so the master brief was the visual reference.

## Passed

- Pairing, workspace, Settings and Appearance.
- Midnight canvas `#121212` and Daylight canvas `#FAFAFA` with island mode on.
- Composer plus, voice and Send at 44×44 with 17 px icons.
- Empty composer shows voice; typed text shows Send.
- Keyboard focus: 2 px `#1084FE` ring. Composer textarea and Settings search keep the ring on the rounded container.
- 1366×768, 1024×700 and 1920×1080 had no horizontal overflow in the earlier pass.

## Failed, then fixed

- Island mode first ignored Daylight because island CSS forced the dark canvas. Daylight now stays light.
- Plus and voice were 28×28. Island CSS now sizes them to 44×44.
- Composer and Settings search drew a square focus box. Field outlines are suppressed and the container ring remains.

## Untested or blocked

- Live WPF Island, WebView2 composition, microphone capture, DPI 100–200%, multi-monitor, Windows high contrast, Urdu/RTL.
- Dictation mic button did not render in headless Chrome, so it was not measured.
- Orb visual design is intentionally unset.
- `OrbWindow`, Draw Stage, screen marker and Teacher boards still use their own windows.

## Evidence

Screenshots from the browser passes are under `/opt/cursor/artifacts/ui`, `/opt/cursor/artifacts/ui2`, `/opt/cursor/artifacts/ui3` and `/opt/cursor/artifacts/ui4`.
