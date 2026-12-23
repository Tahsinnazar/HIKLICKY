# Hiklicky — Island design and implementation guide

Reconstructed from the project discussion, the original project specification and the motion guide. This edition combines the Apple-inspired interaction brief with the later decision to use Klicky Bot's visual language throughout Hiklicky.

## Cursor task

Implement this guide in the existing application. Begin with the working Windows demo. Preserve macOS and Linux support. Inspect the repository, identify the code that owns the Island and the code that owns the agent session, and implement the smallest complete interaction first. Continue through testing. Record what you verified and what remains blocked.

**The Island is the application.** Every ordinary internal view lives in the same top-centred surface. A user can start a task, collapse the Island, work in another app, see progress and reopen the exact same session. Settings, widgets, approvals and Klicky Bot all expand in place.

## 1. Design references and priorities

| Decision | Use this reference |
|---|---|
| Typography, spacing, icons, inputs, buttons, colours and chat | Existing Klicky Bot frontend and its original reference |
| Compact status, expanded controls and physical continuity | Apple Dynamic Island and Live Activities |
| Desktop notch placement, glanceable widgets and quick interactions | NotchNook and The Boring Notch |
| Proportions and timing | User-provided recordings and screenshots, especially the second design reference when available |
| Functional behaviour | Existing Hiklicky features and tests |

Use the original reference checkout for comparison only. Keep all required implementation code and licensed assets in the integrated project. Record the origins and licences of reused assets. Never depend on the reference checkout at runtime.

- Working project: `D:\Hiklicky`
- Integrated frontend candidate: `apps/agent-runtime/klickybot`
- Original design reference: `D:\Source-References\OpenMausBot`

Verify paths against the current checkout. Read project instructions, the master specification and feature preservation matrix if present. Preserve pending edits. Earlier audits found malformed identifiers including `HiKlickey` and repeated `KlickyBotot` fragments. Check actual imports, exports and package references against a known working revision. Repair confirmed build blockers individually. Avoid global replacement.

## 2. The first minute of use

1. Launch Hiklicky once. A small dark capsule appears at the top centre of the active monitor. A second launch reveals the existing instance.
2. Hover to reveal a quick action. Clicking the capsule opens the widget dashboard. Keyboard activation provides the same access.
3. Click **Klicky Bot**. Its icon stays visible as the capsule expands into the chat workspace. Submit a real request and follow progress.
4. Collapse while a task runs. The capsule displays a short status such as “2 agents working”. A pending approval stays visible until resolved.
5. Reopen the task and recover the conversation, draft, attachments and reading position. Open **Settings** in the same surface. Change a preference, then press Escape to go back.
6. Return to the dashboard and collapse. The application continues running. Only an explicit Quit terminates the application and its owned services.

## 3. Island states and dimensions

Use logical pixels. These are trial sizes for the Windows demo. Measure and adapt to the current monitor, text scale and content. Keep a fixed top-centre anchor, with the option to use the existing placement preference.

| State | Starting size | Visible content |
|---|---|---|
| Idle | 210 × 42 | Small identity mark, one glanceable status, microphone shortcut |
| Hover | 236 × 44 | Reveal available quick controls without stealing focus |
| Listening | 360 × 100 | Live input level, transcript, stop and cancel |
| Dashboard | 480 × 360 | Favourite widgets, activity and settings |
| Feature | 620 × 460 | Detailed controls for one widget |
| Settings | 800 × 560 | Search, categories and real preference controls |
| Agent workspace | 1100 × 720 | Conversation, tasks, composer and optional side panels |

Clamp the Island to the usable monitor area. Expand down and equally to both sides. On small displays, collapse secondary columns into internal drill-down views and scroll content inside the shell. Keep navigation and essential actions reachable. At high DPI, adjust the layout before shrinking text.

## 4. Widget dashboard

Use a compact control centre. Start with one primary action, a row of quick actions and a small set of pinned widgets. Keep all remaining features reachable through an internal All Widgets view. Preserve the user's preferred order and visibility.

| Widget | Compact view | Expanded view |
|---|---|---|
| Klicky Bot | Current agent, task count, approval signal | Full agent workspace |
| Voice and dictation | Mic state and last transcript | Listening, transcript, editing and insertion controls |
| Screen assistant | Current context and capture indicator | Permission, selected region, answer and pointing |
| Tasks | Current step and active count | Queue, handoffs, results, cancel and retry |
| Media | Artwork, title, play and pause | Track details and playback controls |
| Calendar | Next event and time | Schedule and available event actions |
| Clipboard | Recent item summary, respecting privacy | Search, selection and history controls |
| Notes and shelf | Recent note or file | Editor, pinned content and file actions |
| Weather, focus and system | Current value or remaining time | Forecast, timer controls or resource charts |
| Drawing and teaching | Current lesson or question | Existing interactive board and guidance |
| Settings and profile | Identity and gear | Preferences, account, usage and permissions |

Keep quick actions usable without opening the full widget. A play button should play or pause directly. Clicking the media title opens media details. Provide keyboard alternatives for drag reordering. Display meaningful empty, offline and permission-denied states.

## 5. Klicky Bot and settings

**Agent workspace.** Reuse the existing conversation and agent components. Keep the active model and task status in the header. Put conversations and agent selection on the left, the thread and composer in the centre, and optional tools, approvals and activity details on the right. Preserve agent creation, collaboration, providers, memory, skills, integrations, files, Markdown, code, streaming, cancellation and error recovery. Show observable tool actions and results. Preserve scroll position while reading earlier messages. Offer a jump-to-latest action.

**Settings.** Use an internal searchable category list and detail panel. Keep every existing control available, including appearance, widgets, keyboard shortcuts, audio, dictation, models, agents, screen access, automation, plugins, privacy, account, billing, storage, accessibility, updates and diagnostics where supported. Connect each control to real persistence. Clearly identify settings requiring a restart. Preserve unsaved input across collapse.

**Navigation.** Back returns to the previous view. Escape first dismisses an internal menu, then returns one level, then collapses the dashboard. Outside clicks can collapse without cancelling work or discarding drafts. Restore focus to the launching control or previously active app. Avoid independent app-owned windows. Allow required OS prompts, native file pickers, external browser authentication, user-requested applications and noninteractive guidance overlays.

## 6. Visual system

Extract actual Klicky Bot values from its theme files and computed component styles before introducing defaults. Share tokens across React and native controls. Match typography, button sizes, padding, selected states, icon stroke, focus indicators, disabled states and hover behaviour. Reuse one icon family.

| Token | Fallback when the reference has no equivalent |
|---|---|
| Shell | #000000 |
| Surface and raised surface | #101012 and #1C1C1E |
| Primary and secondary text | #F5F5F7 and #A1A1A6 |
| Accent | #0A84FF |
| Success, warning and error | #30D158, #FF9F0A and #FF453A |
| Hairline | White at 8% opacity |
| Spacing | 4, 8, 12, 16, 20, 24, 32 and 40 px |
| Radius | Controls 8–16 px, widgets 16–24 px, expanded shell 26–36 px, idle pill fully rounded |
| Type | Captions 12–13 px, body 14–16 px, sections 17–20 px, workspace title 22–26 px |

Use system typography where appropriate, including Segoe UI Variable on Windows. Use subtle material layering and one restrained accent. Avoid competing blurs, decorative gradients, excessive borders and nested cards. Verify contrast in light, dark and high-contrast modes. Provide reduced transparency and reduced motion. Pair colour with labels or icons.

## 7. Motion choreography

Keep the shell mounted. On press, acknowledge input immediately. Expand around the fixed anchor, interpolate the corners and keep the selected icon visually connected to the destination header. Reveal incoming content as room becomes available. Avoid scaled text and overlapping interactive controls. Reverse from the current position if the user clicks again mid-transition.

| Interaction | Initial target |
|---|---|
| Press and hover | 90 ms and 120–160 ms |
| Internal content change | 150–220 ms |
| Widget expansion | 220–320 ms |
| Dashboard open and close | 350 ms and 280 ms |
| Full workspace expansion | 350–450 ms |
| Agent status update | 100–150 ms crossfade, stationary Cancel button |

For React, prefer existing Motion primitives such as layout, layoutId, LayoutGroup, AnimatePresence and useReducedMotion. Start the Island spring at stiffness 320, damping 30 and mass 0.85. Start the larger workspace at 240, 30 and 1. Tune on the demo laptop. Timing targets and physical spring settings are alternative ways to tune an interaction.

Use small fades or immediate changes for reduced motion. Animate the microphone from real audio levels. Stop moving bars when capture ends. Keep the orb quiet while idle. Do not animate every streamed character. High-priority approvals should remain actionable and avoid stealing focus.

## 8. Runtime and desktop integration

Separate the current view, navigation stack and widget preferences from job execution, streaming, permission and capture state. Keep conversation and task IDs stable. Subscribe once to runtime events. Reopening a view must never submit the task again.

Inspect the existing WPF shell and React hosting approach first. If WebView2 hosts the workspace, coordinate its bounds with the native window. Test reserving the required area before expansion, animating inside it and tightening the bounds on collapse. Ensure transparent areas pass clicks to the desktop. Verify focus, airspace, clipping and monitor changes. Prefer WPF RenderTransform where native layout need not change. Avoid resizing a native window and recomputing a React layout on every frame.

Keep native calls typed, validated and limited to the operation requested. Show when the microphone or screen is active. Preserve permission checks and require approval for consequential actions. Keep service keys out of frontend code. Retain the existing inference and execution services.

## 9. Implementation resources

- [Apple Live Activities](https://developer.apple.com/design/human-interface-guidelines/live-activities) · [Motion](https://developer.apple.com/design/human-interface-guidelines/motion) · [Materials](https://developer.apple.com/design/human-interface-guidelines/materials)
- [NotchNook](https://lo.cafe/notchnook/) · [Windows reference](https://lo.cafe/notchnook/windows/) · [The Boring Notch](https://theboring.name/)
- [Motion layout](https://motion.dev/docs/react-layout-animations) · [Transitions](https://motion.dev/docs/react-transitions) · [Motion Primitives](https://motion-primitives.com/)
- [shadcn/ui](https://ui.shadcn.com/docs/cli) · [Magic UI Dock](https://magicui.design/docs/components/dock) · [React Bits Dock](https://reactbits.dev/components/dock) · [AI Elements](https://elements.ai-sdk.dev/) · [Lucide](https://lucide.dev/) · [Rive](https://rive.app/)

Reuse installed dependencies and compatible components first. MCP is optional. In the verified pnpm React package, these are individual options. Preview changes, check compatibility and choose at most one dock. Do not run as a batch.

```powershell
pnpm list --depth 0
pnpm add motion
pnpm dlx shadcn@latest add button switch slider tabs tooltip --dry-run
pnpm dlx shadcn@latest add @magicui/dock --dry-run
pnpm dlx shadcn@latest add @react-bits/Dock-TS-TW --dry-run
```

## 10. Delivery and evidence

1. Establish a working build. Map existing features, controls, permissions and persistence to Island destinations. Preserve existing implementations until replacements pass.
2. Implement one end-to-end demo with a real request, agent handoff, collapse, live progress, resume, approval or cancellation and persisted settings.
3. Migrate remaining widgets and screens. Record missing or platform-restricted functions explicitly. Refine materials and motion after functional parity.
4. Test rapid open/close, keyboard navigation, reduced motion, denied microphone, failed inference, disconnected services and restoring work after interruption.
5. Test 1366 × 768 and larger displays, 100–200% scaling and mixed-DPI monitors. Check for blank frames, input interception and unintended windows. Measure idle resource use and frame timing against a 60 FPS target.
6. Run applicable native and frontend builds, type checks and tests. Report exact results, screenshots where available, remaining blockers and untested platforms. Preserve the original licences and existing tests.

**Demo acceptance:** one launch, one visible Island, one continuous task session. The user can see what is happening, interrupt it and return to their work without losing context.
