<script lang="ts">
  import { MinusIcon } from "@lucide/svelte";
  import { Wire } from "@wirekyt/svelte";
  import type { ComponentProps } from "svelte";

  let { ref = $bindable(null), ...props }: Omit<ComponentProps<typeof Wire<"div">>, "as"> = $props();
</script>

<Wire
  as="div"
  bind:ref
  data-slot="input-otp-separator"
  class="flex items-center [&_svg:not([class*='size-'])]:size-4"
  role="separator"
  {...props}
>
  <MinusIcon />
</Wire>

