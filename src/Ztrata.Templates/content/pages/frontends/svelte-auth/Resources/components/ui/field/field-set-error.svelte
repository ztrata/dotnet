<script lang="ts">
  import { Fieldset as FieldsetPrimitive } from "@wirekyt/svelte/fieldset";
  import { Wire } from "@wirekyt/svelte";
  import { cn } from "cn";
  import type { ComponentProps } from "svelte";

  let {
    class: className,
    children,
    errors,
    ...props
  }: ComponentProps<typeof FieldsetPrimitive.ErrorText> & {
    errors?: Array<{ message?: string } | undefined>;
  } = $props();

  const uniqueErrors = $derived(
    errors ? [...new Map(errors.map((error) => [error?.message, error])).values()] : [],
  );
</script>

{#if children || uniqueErrors.length > 1 || uniqueErrors[0]?.message}
  <FieldsetPrimitive.ErrorText
    data-slot="fieldset-error"
    class={cn("text-sm leading-5 font-normal text-destructive-foreground [[data-variant=label]+&]:-mt-4 [[data-variant=legend]+&]:-mt-3.5", className)}
    {...props}
  >
    {#if children}
      {@render children()}
    {:else if uniqueErrors.length === 1}
      {uniqueErrors[0]?.message}
    {:else}
      <Wire as="ul" class="ml-4 flex list-disc flex-col gap-1">
        {#each uniqueErrors as error, index (index)}
          {#if error?.message}
            <Wire as="li">{error.message}</Wire>
          {/if}
        {/each}
      </Wire>
    {/if}
  </FieldsetPrimitive.ErrorText>
{/if}

