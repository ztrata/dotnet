<script lang="ts">
  import { Field, FieldError } from '@/components/ui/field';
  import { InputOTP, InputOTPGroup, InputOTPLabel, InputOTPSlot } from '@/components/ui/input-otp';

  let { value = $bindable<string[]>([]), error, disabled }: {
    value?: string[];
    error?: string;
    disabled?: boolean;
  } = $props();
</script>

<Field invalid={!!error} class="items-center">
  <InputOTP count={6} bind:value {disabled} otp>
    <InputOTPLabel class="sr-only">Authentication code</InputOTPLabel>
    <InputOTPGroup>
      {#each Array(6) as _, index (index)}
        <InputOTPSlot {index} />
      {/each}
    </InputOTPGroup>
  </InputOTP>
  {#if error}<FieldError>{error}</FieldError>{/if}
</Field>
