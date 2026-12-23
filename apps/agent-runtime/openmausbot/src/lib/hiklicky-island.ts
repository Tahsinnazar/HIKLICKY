import { imeComposing } from "./send-key";
import { PHONE_LAYOUT } from "./use-media-query";

type IslandWindow = Window & { chrome?: { webview?: { postMessage(message: string): void } } };

export function inHiklickyIsland(): boolean {
  return typeof window !== "undefined" && window === window.top && document.documentElement.dataset.hiklickyIsland === "true";
}

const CONTROL = [
  "input", "textarea", "select", "button", "option", "iframe", '[contenteditable]:not([contenteditable="false"])',
  '[role="textbox"]', '[role="searchbox"]', '[role="combobox"]', '[role="spinbutton"]', '[role="slider"]',
  '[role="switch"]', '[role="checkbox"]', '[role="radio"]', '[role="menuitem"]',
  ".monaco-editor", ".cm-editor", ".xterm",
].join(",");
const OVERLAY = [
  "dialog[open]", '[aria-modal="true"]', '[role="dialog"]', '[role="alertdialog"]', '[role="menu"]', '[role="listbox"]',
  '[aria-haspopup][aria-expanded="true"]', ".menu-surface", ".popover-surface", "[data-thread-overlay]", "[data-select-menu]",
  "[data-look=popover]", "[data-unread-context-card]",
].join(",");

function workspaceOwnsEscape(event: KeyboardEvent): boolean {
  if (document.activeElement?.closest(CONTROL) || event.composedPath().some((node) => node instanceof Element && node.matches(CONTROL))) return true;
  if (document.fullscreenElement || document.pointerLockElement) return true;
  if (window.matchMedia?.(PHONE_LAYOUT).matches && document.querySelector("[data-sidebar-root]")) return true;
  if (CSS.supports?.("selector(:popover-open)") && document.querySelector(":popover-open")) return true;
  return Array.from(document.querySelectorAll(OVERLAY)).some((node) =>
    !node.closest('[hidden], [inert], [aria-hidden="true"]') && node.checkVisibility?.({ visibilityProperty: true }) !== false,
  );
}

export function installIslandBack(): () => void {
  if (!inHiklickyIsland()) return () => {};
  const candidates = new WeakSet<KeyboardEvent>();
  let disposed = false;
  // A dismiss handler can remove its menu before bubbling, or prevent default later on window.
  function capture(event: KeyboardEvent) {
    if (event.key !== "Escape" || event.repeat || event.defaultPrevented || imeComposing(event)
      || event.ctrlKey || event.metaKey || event.altKey || event.shiftKey) return;
    if (!workspaceOwnsEscape(event)) candidates.add(event);
  }
  function bubble(event: KeyboardEvent) {
    if (!candidates.delete(event) || event.defaultPrevented || event.cancelBubble) return;
    window.setTimeout(() => {
      if (disposed || event.defaultPrevented || !inHiklickyIsland()) return;
      (window as IslandWindow).chrome?.webview?.postMessage("hiklicky.island.back.v1");
    }, 0);
  }
  window.addEventListener("keydown", capture, true);
  window.addEventListener("keydown", bubble);
  return () => {
    disposed = true;
    window.removeEventListener("keydown", capture, true);
    window.removeEventListener("keydown", bubble);
  };
}
