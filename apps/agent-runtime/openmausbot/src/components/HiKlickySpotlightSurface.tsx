import type { CSSProperties, ReactNode } from "react";
import { inHiklickyIsland } from "@/lib/hiklicky-island";
import SpotlightCard from "./SpotlightCard";
import { cn } from "@/lib/cn";

type Variant = "featured" | "section" | "row";

const VARIANT_CLASS: Record<Variant, string> = {
  featured: "spotlight-card--featured",
  section: "spotlight-card--section",
  row: "spotlight-card--row",
};

/** Shared spotlight surface for the embedded HiKlickey Island renderer. */
export function HiKlickySpotlightSurface({
  children,
  className,
  variant = "section",
  style,
  ...rest
}: {
  children: ReactNode;
  className?: string;
  variant?: Variant;
  style?: CSSProperties;
} & Omit<React.ComponentProps<typeof SpotlightCard>, "children" | "className" | "style" | "theme">) {
  const island = inHiklickyIsland();
  if (!island) return <div className={className} style={style}>{children}</div>;
  return (
    <SpotlightCard
      theme="dark"
      intensity={0.15}
      spotlightSize={280}
      proximity={72}
      smoothing={0.28}
      className={cn(VARIANT_CLASS[variant], className)}
      style={{
        "--spotlight-card-surface": "var(--spotlight-card)",
        "--spotlight-card-border": "color-mix(in srgb, var(--spotlight-hairline) 88%, transparent)",
        "--spotlight-card-shadow": "0 24px 48px -28px rgba(0,0,0,0.55)",
        ...style,
      } as CSSProperties}
      {...rest}
    >
      {children}
    </SpotlightCard>
  );
}