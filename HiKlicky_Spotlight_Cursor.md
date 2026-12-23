# Cursor Agent — Redesign HiKlicky around the React Bits Spotlight Card

Implement the redesign in the real Windows application. Start with a brief inspection and proceed directly to edits, builds and visual verification. Keep every feature, setting, saved value and workflow. The attached screenshot of the Ethan Harrison card is the visual reference. Apply its visual language to the whole assistant. Exclude the React Bits website sidebar, preview controls, profile details, sample statistics and stock portrait.

References
- https://reactbits.dev/components/spotlight-card
- https://reactbits.dev/text-animations/split-text

## 1. Confirm where the UI actually lives

The last handoff identified D:\Hiklicky as the active Git root. Verify against the current checkout, git status, project files and applicable AGENTS.md. Preserve staged, unstaged and untracked work, including the runtime rename. Do not modify D:\FYP, D:\FYP copy 1 or D:\Source-References\OpenMausBot. If the checkout has moved, confirm its identity from the Windows project and integrated runtime before editing. Never reset, clean, stash, commit or push.

Read PROJECT_MASTER_SPECIFICATION.md, runtime DESIGN.md, existing migration and QA notes, and the actual source. Treat the following as navigation hints from the handoff. Locate renamed files and trace the active code paths before editing.

- design-system/generate.mjs and its inputs own shared themes and token generation. Inspect the generated CSS, TypeScript, C# and XAML output headers.
- windows/src/Hiklicky.Windows/ — inspect Theme/DS.cs, IslandWindow.cs, IslandViews.cs, IslandUi.cs, IslandComponentViews.cs, IslandDashboardStyle.cs and IslandMotion.cs for shell, sizing, interaction and state.
- Trace SettingsFormView.cs, SettingsLook.cs, SettingsControls.cs, SidebarNavItem.cs, shared Ui helpers, all settings pages and WPF-UI resource overrides. Some controls are constructed in C#.
- Trace AgentWorkspaceWindow.cs, AgentResultCardWindow.cs, DictationWindow.cs, sheets and WebView2 hosting. Check whether the earlier separate workspace host has already been migrated.
- apps/agent-runtime/klickybot/ — locate the active renderer using package.json, lockfile, entry points, src/styles.css, component imports and the production bundle path loaded by Windows. Verify which workspace actually renders in the desktop app.

Capture baseline screenshots with test data. Inventory every existing route, control, command, binding, validation rule, shortcut, saved preference and opening path in COMPONENT_MIGRATION_MATRIX.md. Include hidden, conditional, premium and error states where present. Preserve the current brand, HiKlickey assembly and pack URIs, localization, data paths, authentication and IPC contracts.

## 2. Translate the reference into shared tokens

The central card should feel like matte charcoal with a thin edge, softly illuminated near the pointer. Text, spacing and surface brightness create hierarchy. These are starting values estimated from the screenshot. Compare rendered output and tune them centrally.

| Role | Dark | Light |
|---|---|---|
| Interior canvas | #0C0C0C | #F6F6F6 |
| Card | #111111 | #FFFFFF |
| Inset field | #161616 | #F5F5F5 |
| Pill / raised action | #242424 | #EAEAEA |
| Hover | #303030 | #DFDFDF |
| Pressed | #393939 | #D6D6D6 |
| Hairline | #292929 | #DADADA |
| Primary text | #F5F5F5 | #171717 |
| Secondary text | #AAAAAA | #565656 |
| Muted readable text | #949494 | #666666 |
| Focus | #E5E5E5 | #242424 |

Keep existing theme selection and system following. Dark is the visual benchmark. Preserve light mode with equivalent contrast. Replace decorative blue fills, saturated gradients, neon glows and heavy glass blur with neutral surfaces. Preserve meaningful recording, danger, warning and success indicators with icons and text. Keep intentional orb themes, artwork, annotation colors and screen overlays intact. Keep desktop pixels outside the Island transparent.

Use the existing Geist if available, then Segoe UI Variable, Segoe UI and sans-serif. This is a visual match recommendation. Verify any exact reference font from demo styles if accessible. Use Geist Mono for code and key combinations only. Use semibold headings, regular body text and medium controls. Keep the same apparent sizes in CSS px and WPF DIPs at default scale.

- Expanded hero title 26/32, weight 600, tracking about -0.025em on web. Page heading 20/26. Section title 16/22. Row label 14/20. Description 13/19. Chip 11–12/16. Allow wrapping and text scaling.
- Use a 4-unit grid. At the screenshot's roughly 412 × 443 card size, aim for 30 padding, 34–36 corner radius, a one-unit subtle edge, a 72–76 circular identity area and a 60-high bottom action. Treat these as proportions for a featured card. Let content determine height.
- Use 16–20 radius and 16–20 padding for grouped settings, 8–12 radius for fields, fully rounded primary actions, and 36–44 circular icon buttons where space permits. Compact controls can use 28–32 height with adequate hit areas. Keep the existing collapsed Island footprint.
- Use consistent outline icons, 16–20 units with approximately 1.75 stroke. Retain existing Lucide and native icon equivalents. Use soft shadows only where a surface floats.

Extend existing semantic tokens and generate both platforms from one source. Run node design-system/generate.mjs from the verified root if still applicable. Never patch generated Theme/KlickyPalette.cs, Theme/HiklickyTheme.xaml, generated web tokens or generated Linux/macOS files by hand. Check the diff for unrelated changes. Use dynamic theme resources for native controls and shared CSS variables on the web. Ensure theme changes reach the embedded renderer without reloading the conversation.

## 3. Design each surface for its job

**Collapsed Island** — Keep the top-center anchor, existing activation paths, drag behavior if supported, and hit testing. Use a near-black capsule, a quiet edge, the existing assistant mark and one clear status cue. Show the real listening or processing state. Avoid a wide stationary glow.

**Expanded home** — This is the closest match to the screenshot. Place the actual assistant orb or account identity at upper left and the existing Settings action at upper right. Below, use the assistant name or current task as the headline, then one concise status line. Use small charcoal chips for real model, voice or screen context where available. Replace the sample metrics with useful live information only when it exists. Omit empty areas. At the bottom, pair a wide command field or primary action with the existing round microphone control. Keep stop and cancel obvious during execution. Never start capture merely by hovering a card.

**Settings** — Make the entire settings experience part of the expanded Island. Retain search, clear, keyboard navigation, shortcuts, selection, tour and back behavior. At wide sizes use the existing approximately 220-unit sidebar and a readable content column up to 640 units. At narrow sizes switch to an in-place list/detail flow with Back and preserved search, selection and scroll. Group related rows into one spotlight surface per section. Use a 44-unit minimum row, 16 horizontal and 12 vertical padding, inset dividers, label and description on the left and aligned control on the right. Stack controls below text when needed. Keep the actual save semantics, including immediate changes versus explicit Apply.

Restyle every discovered category, including account, providers, model choice, voice, microphone, dictation, words, writing, shortcuts, screen access, plugins, privacy, appearance and advanced options wherever present. Cover text and password fields, dropdowns, toggles, sliders, radio buttons, key recorders, progress rings, tooltips, confirmations, validation and disabled states. Preserve secret masking. Do not invent settings to fill the layout.

**Chat and agents** — Keep conversation text on a calm, readable background. Reserve spotlight for grouped task summaries, approvals, tool results and the composer where appropriate. Preserve streaming, code blocks, copy, selection, attachments, stop, retry, history, task queue, model selection, permissions and handoffs. Show real progress. Preserve draft, scroll, task state and live connections when switching routes or collapsing.

**Remaining surfaces** — Apply the same hierarchy to widgets, onboarding, account sheets, plugin configuration, results, transcript, menus, empty/loading/error states and internal dialogs. Keep the existing capabilities of teacher board, screen marking, tray and overlays. Check each opening path against the inventory.

## 4. Implement the interaction in both renderers

First locate existing SpotlightCard and SplitText imports and their dependencies. I may already have installed them. Reuse working components. If missing, select the variant matching the actual renderer and its existing styling stack. Use just one installation path per component, from the correct renderer directory. Do not introduce Tailwind solely for an animation.

For TypeScript with Tailwind, the React Bits commands are:

    npx shadcn@latest add @react-bits/SpotlightCard-TS-TW
    npx shadcn@latest add @react-bits/SplitText-TS-TW

The supplied JavaScript and CSS option is:

    npx shadcn@latest add @react-bits/SpotlightCard-JS-CSS

The supplied jsrepo SplitText command is an alternative installer. Skip it if SplitText is already present. Preserve local edits and inspect CLI diffs before accepting replacements. If registry access fails, implement equivalent local presentation behavior using existing dependencies. Never run Node installers in the WPF project.

**React** — Wrap the installed component behind a shared surface API. Inspect its actual props and CSS. Override stock backgrounds, padding and radius through tokens. Use a clipped, pointer-transparent light layer below content. Start with a white radial highlight at 13–16% opacity fading to transparent over about 260–320 units on a featured card. Let the nearby edge brighten subtly. When the pointer leaves, fade to the resting surface. For adjacent sections use at most a faint edge response. Avoid full-card brightening. Use pointer coordinates relative to the card, CSS variables and one scheduled frame at most. Avoid React state updates on every move.

**C# / WPF** — Implement the same effect in a reusable native card style, attached behavior or helper using a per-card RadialGradientBrush. Use local DIP coordinates, absolute mapping and equal radii for a circular falloff. Update Center and GradientOrigin together. Apply the overlay to a rounded Border with IsHitTestVisible false beneath content. Avoid shared mutable brushes, per-move allocations, layout invalidations, continuous idle rendering or stale event handlers. Keep keyboard focus, text selection, scrolling, dragging and control clicks intact. Do not embed a browser in each settings card.

**Motion** — Use SplitText once on a short welcome heading if appropriate. Keep accessible text intact. Never split transcripts, streaming replies, settings labels, errors or frequently updated status. Use a simple native fade for equivalent WPF headings. Preserve existing motion choreography where implemented. Aim for 90 ms press, 120 ms hover, 180 ms toggle, 220 ms navigation, 350 ms open, 280 ms close and 420 ms workspace expansion. One layer owns window resizing. Respect reduced motion, high contrast and keyboard focus. Disable tracking effects when appropriate and guarantee readable static content.

## 5. Preserve the single Dynamic Island

Keep one persistent top-level application HWND for ordinary internal UI. Reuse the current host and route navigation. Keep settings, workspace, dialogs and results inside it. Never launch a second Electron interface. Preserve background runtime processes, system tray, OS-managed dialogs and requested external apps.

If the older layered WPF/WebView2 host issue remains, check the installed SDK, transparency, clipping, focus, pointer input, IME and DPI before changing hosting. Prove real embedded rendering and interaction in the Island. Do not hide a second window or disable functionality to claim success. If blocked, keep the working feature, document the exact limitation and finish independent styling work. Keep any necessary hosting changes isolated from the visual changes.

## 6. Verify before declaring completion

Build the Windows app and production renderer, run existing checks, and launch the actual desktop executable with an isolated profile. Confirm it loads the edited bundle. Compare before and after screenshots of the collapsed state, expanded home at rest and hover, settings, active chat, approval and result. Compare the hero against the supplied card at similar scale. Check font weight, edge brightness, spotlight falloff, spacing and button proportions.

Exercise the full journey from activation through chat, settings change, return to the same draft, collapse during a running task, reopen and inspect the result. Check the existing Ctrl+Windows activation if configured, tray access, Ctrl+F, Ctrl+comma, Escape, Tab, microphone states, provider selection, plugin access and persistence after restart. Verify window handles and transient flashes through route changes. Test light/dark, keyboard-only, reduced motion, long strings, 1366×768 through 4K and 100/125/150/200% scaling where available. Confirm no clipped controls, idle animation loops or pointer lag.

Update DESIGN_SYSTEM_AUDIT.md, COMPONENT_MIGRATION_MATRIX.md, UI_IMPLEMENTATION_PROGRESS.md and VISUAL_QA_REPORT.md with actual evidence. Report changed files, commands, screenshots, regression results, pre-existing issues, untested cases and remaining blockers. Do not claim a Windows visual pass from a web preview or compile alone.
