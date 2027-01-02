<script lang="ts">
  import { Loader2Icon } from "@lucide/svelte";
  import { cn } from "cn";
  import type { SVGAttributes } from "svelte/elements";

  import type { SpinnerVariant } from "./types";

  let {
    class: className,
    variant = "default",
    ref = $bindable<SVGSVGElement | null>(null),
    children,
    ...props
  }: SVGAttributes<SVGSVGElement> & {
    variant?: SpinnerVariant;
    ref?: SVGSVGElement | null;
  } = $props();

  function attachRef(element: SVGSVGElement) {
    ref = element;
    return () => {
      if (ref === element) ref = null;
    };
  }
</script>

{#if variant === "gradient"}
  <svg
    data-slot="spinner"
    data-variant="gradient"
    role="status"
    aria-label="Loading"
    viewBox="0 0 24 24"
    class={cn("size-4 animate-spin shrink-0 rounded-full", className)}
    {...props}
    {@attach attachRef}
  >
    {@render children?.()}
  </svg>
{:else}
  <Loader2Icon
    data-slot="spinner"
    role="status"
    aria-label="Loading"
    class={cn("size-4 animate-spin ", className)}
    {children}
    {...props}
    color={props.color ?? undefined}
    {@attach attachRef}
  />
{/if}

