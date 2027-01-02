<script lang="ts">
  import { Form, Link } from '@inertiajs/svelte';
  import { Button } from '@/components/ui/button';
  import AccountField from '@/components/auth/account-field.svelte';
  import AuthLayout from '@/components/auth/auth-layout.svelte';
  import FormError from '@/components/auth/form-error.svelte';
  import PasskeyVerify from '@/components/auth/passkey-verify.svelte';

  let { returnUrl, hasPasskeys }: { returnUrl: string; hasPasskeys: boolean } = $props();
</script>

<AuthLayout title="Confirm it’s you" description="Verify your identity to continue to this account setting.">
  {#if hasPasskeys}
    <PasskeyVerify action="/passkeys/confirm" data={{ returnUrl }} label="Confirm with a passkey" />
  {/if}
  <Form action="/confirm-password" method="post" transform={(data) => ({ ...data, returnUrl })} resetOnError={['password']} class="space-y-4">
    {#snippet children({ errors, processing })}
      <AccountField label="Password" name="password" type="password" autocomplete="current-password" required error={errors.password} />
      <FormError error={errors['']} />
      <Button type="submit" class="w-full" disabled={processing}>Confirm</Button>
    {/snippet}
  </Form>
  <Link href="/settings/general" class="font-medium underline underline-offset-4">Back to settings</Link>
</AuthLayout>
