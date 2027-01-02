<script lang="ts">
  import { onMount } from 'svelte';
  import { Button } from '@/components/ui/button';
  import { passkeyErrorMessage, supportsPasskeys, verifyPasskey } from '@/lib/passkeys';
  import FormError from './form-error.svelte';

  let { action = '/passkeys/login', data = {}, label = 'Sign in with a passkey' }: {
    action?: string;
    data?: object;
    label?: string;
  } = $props();

  let supported = $state(false);
  let processing = $state(false);
  let error = $state<string>();
  onMount(() => { supported = supportsPasskeys(); });

  async function verify() {
    processing = true;
    error = undefined;
    try {
      await verifyPasskey(action, data);
    } catch (failure) {
      error = passkeyErrorMessage(failure);
    } finally {
      processing = false;
    }
  }
</script>

{#if supported}
  <div class="space-y-2">
    <Button type="button" variant="outline" class="w-full" onclick={verify} disabled={processing}>
      {processing ? 'Authenticating…' : label}
    </Button>
    <FormError {error} />
  </div>
{/if}
