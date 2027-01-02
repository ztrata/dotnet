<script lang="ts">
  import type { ComponentProps } from 'svelte';
  import { Field, FieldDescription, FieldError, FieldLabel } from '@/components/ui/field';
  import { Input } from '@/components/ui/input';

  let { label, error, description, ...input }: ComponentProps<typeof Input> & {
    label: string;
    error?: string;
    description?: string;
  } = $props();
</script>

<Field invalid={!!error} required={input.required ?? undefined}>
  <FieldLabel>{label}</FieldLabel>
  {#if description}<FieldDescription>{description}</FieldDescription>{/if}
  <Input {...input} />
  {#if error}<FieldError>{error}</FieldError>{/if}
</Field>
