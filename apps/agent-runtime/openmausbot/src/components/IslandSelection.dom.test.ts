// @vitest-environment happy-dom
import { act, createElement } from "react";
import { createRoot, type Root } from "react-dom/client";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { BotEditorStore, initialState, type Bot } from "@/state/store";
import { Sidebar } from "./Sidebar";

vi.mock("./DesktopCapabilities", async (original) => ({
  ...await original<typeof import("./DesktopCapabilities")>(),
  useDesktopCapabilities: () => ({
    capabilities: { dictation: { available: false }, host: { packaged: false, platform: "other" }, localComputer: { available: false } },
    ready: true,
  }),
}));

const bots: Bot[] = ["Atlas", "Scout"].map((id) => ({
  id, name: id, threadId: `${id}-main`, title: "", description: "", color: "green", unread: false,
  notifications: true, messages: [], modelSelection: { instanceId: "test", model: "test" },
}));
const flags = document.documentElement.dataset;
const dispatch = vi.fn();
let host: HTMLElement;
let root: Root;
const row = (id: string) => host.querySelector<HTMLElement>(`[data-sidebar-bot-row="${id}"]`)!;
const marker = () => host.querySelector<HTMLElement>("[data-island-selection]");

beforeEach(() => {
  vi.stubGlobal("IS_REACT_ACT_ENVIRONMENT", true);
  vi.stubGlobal("fetch", () => new Promise(() => {}));
  localStorage.clear();
  dispatch.mockClear();
  host = document.createElement("div");
  document.body.append(host);
  root = createRoot(host);
});

afterEach(async () => {
  await act(async () => root.unmount());
  host.remove();
  delete flags.hiklickyIsland;
  delete flags.hiklickyReduceMotion;
  delete flags.reducedMotion;
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

async function render(selectedId: string) {
  await act(async () => root.render(createElement(BotEditorStore, {
    value: {
      state: { ...initialState, connected: true, bots, selectedId, activeView: "chat" },
      dispatch, flushBotPatches: async () => null, refreshInstances: async () => {}, refreshModels: async () => {},
    },
    children: createElement(Sidebar, { open: false, onClose: vi.fn() }),
  })));
}

it("tracks the existing sidebar selection across rapid switches without replacing its controls", async () => {
  await render("Atlas");
  expect(marker()).toBeNull();
  const atlas = row("Atlas");
  const scout = row("Scout");
  await act(async () => { flags.hiklickyIsland = "true"; });
  expect(marker()?.dataset.islandSelection).toBe("spring");
  expect(atlas.contains(marker())).toBe(true);
  await act(async () => scout.click());
  expect(dispatch).toHaveBeenCalled();
  for (const id of ["Scout", "Atlas", "Scout"]) {
    await render(id);
    expect(host.querySelectorAll("[data-island-selection]")).toHaveLength(1);
    expect(row(id).contains(marker())).toBe(true);
    expect(marker()?.getAttribute("aria-hidden")).toBe("true");
  }
  expect(row("Scout")).toBe(scout);
  expect(row("Atlas")).toBe(atlas);
});

it("reacts to native, app and OS motion changes independently without moving focus", async () => {
  flags.hiklickyIsland = "true";
  const match = window.matchMedia.bind(window);
  const media = match("(prefers-reduced-motion: reduce)");
  let reduce = false;
  Object.defineProperty(media, "matches", { get: () => reduce });
  vi.spyOn(window, "matchMedia").mockImplementation((query) => query === media.media ? media : match(query));
  await render("Atlas");
  const atlas = row("Atlas");
  atlas.focus();
  const mode = () => marker()?.dataset.islandSelection;
  expect(mode()).toBe("spring");
  await act(async () => { flags.hiklickyReduceMotion = "true"; });
  expect(mode()).toBe("static");
  await act(async () => { flags.reducedMotion = "true"; delete flags.hiklickyReduceMotion; });
  expect(mode()).toBe("static");
  await act(async () => { delete flags.reducedMotion; });
  expect(mode()).toBe("spring");
  await act(async () => { reduce = true; media.dispatchEvent(new Event("change")); });
  expect(mode()).toBe("static");
  await act(async () => { reduce = false; media.dispatchEvent(new Event("change")); });
  expect(mode()).toBe("spring");
  expect(document.activeElement).toBe(atlas);
});
