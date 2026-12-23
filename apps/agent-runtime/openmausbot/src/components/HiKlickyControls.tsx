import type { ButtonHTMLAttributes, ReactNode } from "react";
import type { LucideIcon } from "lucide-react";
import { cn } from "@/lib/cn";
import { HIKLICKY_ICON_SIZE, HIKLICKY_ICON_STROKE } from "@/lib/hiklicky-icons";

type PillVariant = "primary" | "secondary" | "quiet" | "danger";

export function HiKlickyPill({
  variant = "secondary",
  icon: Icon,
  children,
  className,
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: PillVariant; icon?: LucideIcon; children?: ReactNode }) {
  return (
    <button
      type="button"
      {...props}
      className={cn("hk-pill", `hk-pill--${variant}`, className)}
    >
      {Icon ? <Icon size={HIKLICKY_ICON_SIZE} strokeWidth={HIKLICKY_ICON_STROKE} aria-hidden="true" /> : null}
      {children}
    </button>
  );
}

export function HiKlickyIconButton({
  icon: Icon,
  label,
  composer = false,
  plain = false,
  className,
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { icon: LucideIcon; label: string; composer?: boolean; plain?: boolean }) {
  return (
    <button
      type="button"
      aria-label={label}
      title={label}
      {...props}
      className={cn("hk-icon-button", composer && "hk-icon-button--composer", plain && "hk-icon-button--plain", className)}
    >
      <Icon size={HIKLICKY_ICON_SIZE} strokeWidth={HIKLICKY_ICON_STROKE} aria-hidden="true" />
    </button>
  );
}

export function HiKlickyNavRow({
  selected = false,
  nested = false,
  icon: Icon,
  children,
  className,
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { selected?: boolean; nested?: boolean; icon?: LucideIcon; children?: ReactNode }) {
  return (
    <button
      type="button"
      aria-current={selected ? "page" : undefined}
      {...props}
      className={cn("hk-nav-row", nested && "hk-nav-row--nested", selected && "hk-nav-row--selected", className)}
    >
      {Icon ? <Icon size={HIKLICKY_ICON_SIZE} strokeWidth={HIKLICKY_ICON_STROKE} aria-hidden="true" /> : null}
      <span>{children}</span>
    </button>
  );
}

export function HiKlickySwitch({
  checked,
  label,
  className,
  ...props
}: Omit<ButtonHTMLAttributes<HTMLButtonElement>, "role" | "aria-checked"> & { checked: boolean; label: string }) {
  return (
    <button
      type="button"
      role="switch"
      aria-checked={checked}
      aria-label={label}
      {...props}
      className={cn("hk-switch", className)}
    >
      <span className="hk-switch__thumb" />
    </button>
  );
}
