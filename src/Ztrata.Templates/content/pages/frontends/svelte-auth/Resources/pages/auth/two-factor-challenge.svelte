<script lang="ts">
  import { Form, Link } from '@inertiajs/svelte';
  import { Button } from '@/components/ui/button';
  import AccountField from '@/components/auth/account-field.svelte';
  import AuthLayout from '@/components/auth/auth-layout.svelte';
  import FormError from '@/components/auth/form-error.svelte';
  import AuthenticationCode from '@/components/auth/authentication-code.svelte';

  let useRecoveryCode = $state(false);
  let code = $state<string[]>([]);
  function toggleMethod() {
    useRecoveryCode = !useRecoveryCode;
    code = [];
  }
</script>

<AuthLayout title="Two-factor authentication" description={useRecoveryCode ? 'Enter one of your recovery codes.' : 'Enter the six-digit code from your authenticator app.'}>
  {#key useRecoveryCode}
    <Form action="/two-factor/login" method="post" transform={(data) => useRecoveryCode ? { recoveryCode: String(data.recoveryCode ?? '').trim() } : { code: code.join('') }} onError={() => { code = []; }} class="space-y-4">
      {#snippet children({ errors, processing })}
        {#if useRecoveryCode}
          <AccountField label="Recovery code" name="recoveryCode" autocomplete="off" maxlength={32} required error={errors.recoveryCode} />
        {:else}
          <AuthenticationCode bind:value={code} error={errors.code} disabled={processing} />
        {/if}
        <FormError error={errors['']} />
        <Button type="submit" class="w-full" disabled={processing || (!useRecoveryCode && !/^\d{6}$/.test(code.join('')))}>Log in</Button>
        <Button type="button" variant="outline" class="w-full" onclick={toggleMethod} disabled={processing}>
          {useRecoveryCode ? 'Use an authentication code' : 'Use a recovery code'}
        </Button>
      {/snippet}
    </Form>
  {/key}
  <Link href="/login" class="font-medium underline underline-offset-4">Back to log in</Link>
</AuthLayout>
