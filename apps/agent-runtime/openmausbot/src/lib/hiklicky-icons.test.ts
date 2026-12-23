import { expect, it } from "vitest";
import {
  HIKLICKY_COMMAND_ICONS,
  HIKLICKY_HTML_ICONS,
  hiklickyNavIcon,
} from "./hiklicky-icons";

const htmlKeys = [
  "up", "down", "back", "next", "plus", "mic", "chat", "screen", "stack", "gear",
  "search", "grid", "shield", "pen", "pointer", "clock", "head", "menu", "key", "copy",
  "refresh", "moon", "send", "home", "play", "pause", "check", "close", "calendar", "more",
] as const;

it("maps every HTML explorer key to a Lucide export", () => {
  expect(Object.keys(HIKLICKY_HTML_ICONS).sort()).toEqual([...htmlKeys].sort());
  for (const key of htmlKeys) {
    expect(HIKLICKY_HTML_ICONS[key]).toBeTruthy();
    expect(HIKLICKY_HTML_ICONS[key].displayName ?? HIKLICKY_HTML_ICONS[key].name).toBeTruthy();
  }
});

it("mirrors directional navigation for RTL and keeps extra command icons", () => {
  expect(hiklickyNavIcon("back", false)).toBe(HIKLICKY_HTML_ICONS.back);
  expect(hiklickyNavIcon("back", true)).toBe(HIKLICKY_HTML_ICONS.next);
  expect(hiklickyNavIcon("next", true)).toBe(HIKLICKY_HTML_ICONS.back);
  expect(HIKLICKY_COMMAND_ICONS.stop).toBeTruthy();
  expect(HIKLICKY_COMMAND_ICONS.attach).toBeTruthy();
});
