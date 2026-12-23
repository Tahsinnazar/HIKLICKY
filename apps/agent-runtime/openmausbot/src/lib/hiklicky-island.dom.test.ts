// @vitest-environment happy-dom
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { installIslandBack } from "./hiklicky-island";

const postMessage = vi.fn();
let stop: () => void;
const flags = document.documentElement.dataset;

function press(target: EventTarget = document.body, init: KeyboardEventInit = {}) {
  const event = new KeyboardEvent("keydown", { key: "Escape", bubbles: true, cancelable: true, ...init });
  target.dispatchEvent(event);
  return event;
}

beforeEach(() => {
  vi.useFakeTimers();
  vi.stubGlobal("chrome", { webview: { postMessage } });
  flags.hiklickyIsland = "true";
  stop = installIslandBack();
});

afterEach(() => {
  stop();
  document.body.replaceChildren();
  delete flags.hiklickyIsland;
  postMessage.mockClear();
  vi.useRealTimers();
  vi.unstubAllGlobals();
});

it("posts only the versioned string, once, for a fresh, unclaimed Escape", () => {
  const event = press();
  for (const init of [{ key: "Enter" }, { repeat: true }, { isComposing: true }, { altKey: true },
    { metaKey: true }, { ctrlKey: true }, { shiftKey: true }]) press(document.body, init);
  vi.runOnlyPendingTimers();
  expect(event.defaultPrevented).toBe(false);
  expect(postMessage.mock.calls).toEqual([["hiklicky.island.back.v1"]]);
});

it("does not bridge a standalone page, a child frame, or a disposed workspace", () => {
  press();
  stop();
  delete flags.hiklickyIsland;
  stop = installIslandBack();
  press();
  vi.runOnlyPendingTimers();
  flags.hiklickyIsland = "true";
  vi.stubGlobal("top", {});
  stop = installIslandBack();
  press();
  vi.runOnlyPendingTimers();
  expect(postMessage).not.toHaveBeenCalled();
});

it("leaves prevention and propagation to existing handlers, including later window handlers", () => {
  document.body.addEventListener("keydown", (event) => event.preventDefault(), { once: true });
  press();
  document.addEventListener("keydown", (event) => event.stopPropagation(), { once: true });
  press();
  window.addEventListener("keydown", (event) => event.preventDefault(), { once: true });
  press();
  vi.runOnlyPendingTimers();
  expect(postMessage).not.toHaveBeenCalled();
});

it("leaves Escape to focused controls, nested editors and the IME", () => {
  for (const tag of ["input", "select", "textarea", "button"]) {
    const control = document.createElement(tag);
    document.body.append(control);
    control.focus();
    press(window);
    control.remove();
  }
  document.body.innerHTML = '<div contenteditable="true"><span></span></div><div role="textbox"></div><div class="cm-editor"></div>';
  document.querySelectorAll("span, [role=textbox], .cm-editor").forEach((node) => press(node));
  vi.runOnlyPendingTimers();
  expect(postMessage).not.toHaveBeenCalled();
});

it.each(['role="menu"', 'role="listbox"', 'role="dialog"', 'role="alertdialog"', 'class="popover-surface"',
  'aria-haspopup="menu" aria-expanded="true"', "data-thread-overlay", "data-unread-context-card"])(
  "keeps the first Escape local even when %s closes without preventDefault", (attributes) => {
    document.body.innerHTML = `<div ${attributes}></div>`;
    document.addEventListener("keydown", () => document.body.replaceChildren(), { once: true });
    press();
    vi.runOnlyPendingTimers();
    expect(postMessage).not.toHaveBeenCalled();
    press();
    vi.runOnlyPendingTimers();
    expect(postMessage).toHaveBeenCalledOnce();
  },
);

it("ignores hidden overlay trees and tolerates a missing WebView bridge", () => {
  document.body.innerHTML = '<div hidden><div role="menu"></div></div>';
  press();
  vi.runOnlyPendingTimers();
  expect(postMessage).toHaveBeenCalledOnce();
  vi.stubGlobal("chrome", undefined);
  press();
  vi.runOnlyPendingTimers();
  expect(postMessage).toHaveBeenCalledOnce();
});
