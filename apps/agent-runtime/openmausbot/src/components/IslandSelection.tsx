import { motion } from "motion/react";
import { useSyncExternalStore } from "react";
import { inHiklickyIsland } from "@/lib/hiklicky-island";

const preference = "(prefers-reduced-motion: reduce)";
const marker = "pointer-events-none absolute start-0 top-1/2 -mt-2 h-4 w-0.5 rounded-full bg-accent-text";

function selectionMode() {
  if (!inHiklickyIsland()) return "outside";
  const { reducedMotion, hiklickyReduceMotion } = document.documentElement.dataset;
  return reducedMotion === "true" || hiklickyReduceMotion === "true" || window.matchMedia?.(preference).matches
    ? "static" : "spring";
}

function subscribe(changed: () => void) {
  const media = window.matchMedia?.(preference);
  media?.addEventListener("change", changed);
  const observer = new MutationObserver(changed);
  observer.observe(document.documentElement, {
    attributeFilter: ["data-hiklicky-island", "data-hiklicky-reduce-motion", "data-reduced-motion"],
  });
  return () => {
    observer.disconnect();
    media?.removeEventListener("change", changed);
  };
}

export function IslandSelection() {
  const mode = useSyncExternalStore(subscribe, selectionMode, () => "outside");
  if (mode === "outside") return null;
  if (mode === "static") return <span aria-hidden="true" data-island-selection="static" className={marker} />;
  return <motion.span aria-hidden="true" data-island-selection="spring" className={marker}
    layoutId="hiklicky-sidebar-selection" initial={false}
    transition={{ type: "spring", duration: 0.24, bounce: 0 }} />;
}
