import type { LucideIcon } from "lucide-react";
import {
  ArrowUp,
  AudioLines,
  AudioWaveform,
  Blocks,
  Bot,
  Calendar,
  Check,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ChevronUp,
  Clock,
  Copy,
  Ellipsis,
  Headphones,
  House,
  KeyRound,
  Layers,
  LayoutGrid,
  ListChecks,
  Menu,
  MessageSquare,
  Mic,
  MicOff,
  Monitor,
  Moon,
  MousePointer2,
  Paperclip,
  Pause,
  Pencil,
  Play,
  Plus,
  RefreshCw,
  Search,
  Settings,
  Shield,
  Square,
  Sun,
  Trash2,
  Volume2,
  X,
} from "lucide-react";

/** HTML explorer keys mapped to Lucide React exports. Map by action, never by list position. */
export const HIKLICKY_HTML_ICONS = {
  up: ChevronUp,
  down: ChevronDown,
  back: ChevronLeft,
  next: ChevronRight,
  plus: Plus,
  mic: Mic,
  chat: MessageSquare,
  screen: Monitor,
  stack: Layers,
  gear: Settings,
  search: Search,
  grid: LayoutGrid,
  shield: Shield,
  pen: Pencil,
  pointer: MousePointer2,
  clock: Clock,
  head: Headphones,
  menu: Menu,
  key: KeyRound,
  copy: Copy,
  refresh: RefreshCw,
  moon: Moon,
  send: ArrowUp,
  home: House,
  play: Play,
  pause: Pause,
  check: Check,
  close: X,
  calendar: Calendar,
  more: Ellipsis,
} as const satisfies Record<string, LucideIcon>;

export type HiklickyHtmlIconKey = keyof typeof HIKLICKY_HTML_ICONS;

export const HIKLICKY_COMMAND_ICONS = {
  mute: MicOff,
  audio: AudioLines,
  waveform: AudioWaveform,
  volume: Volume2,
  stop: Square,
  sun: Sun,
  attach: Paperclip,
  delete: Trash2,
  bot: Bot,
  tasks: ListChecks,
  plugins: Blocks,
} as const satisfies Record<string, LucideIcon>;

export const HIKLICKY_ICON_SIZE = 17;
export const HIKLICKY_TILE_ICON_SIZE = 20;
export const HIKLICKY_ICON_STROKE = 1.7;

export function hiklickyIcon(key: HiklickyHtmlIconKey): LucideIcon {
  return HIKLICKY_HTML_ICONS[key];
}

export function hiklickyNavIcon(key: "back" | "next", rtl: boolean): LucideIcon {
  if (!rtl) return HIKLICKY_HTML_ICONS[key];
  return key === "back" ? ChevronRight : ChevronLeft;
}
