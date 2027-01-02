<script lang="ts">
  import { Form, Link } from '@inertiajs/svelte';
  import { Button } from '@/components/ui/button';
  import AccountField from '@/components/auth/account-field.svelte';
  import AuthLayout from '@/components/auth/auth-layout.svelte';
  import FormError from '@/components/auth/form-error.svelte';
  import { Checkbox } from '@/components/ui/checkbox';
  import PasskeyVerify from '@/components/auth/passkey-verify.svelte';

  let { status }: { status?: string } = $props();
  const messages = new Map([
    ['password-reset', 'Your password was reset. Log in with your new password.'],
    ['email-confirmed', 'Your email is confirmed.'],
    ['two-factor-expired', 'Your two-factor sign-in has ended. Log in again to continue.'],
  ]);
</script>

<AuthLayout title="Log in" description="Enter your email and password to log in.">
  {#if status && messages.has(status)}<p role="status" class="text-sm">{messages.get(status)}</p>{/if}
  <PasskeyVerify />
  <Form action="/login" method="post" transform={(data) => ({ ...data, remember: data.remember === 'true' })} resetOnError={['password']} class="space-y-4">
    {#snippet children({ errors, processing })}
      <AccountField label="Email address" name="email" type="email" autocomplete="email" maxlength={256} required error={errors.email} />
      <AccountField label="Password" name="password" type="password" autocomplete="current-password" required error={errors.password} />
      <div class="flex flex-wrap items-center justify-between gap-2">
        <Checkbox name="remember" value="true">Remember me</Checkbox>
        <Link href="/forgot-password" class="font-medium underline underline-offset-4">Forgot your password?</Link>
      </div>
      <FormError error={errors['']} />
      <Button type="submit" class="w-full" disabled={processing}>Log in</Button>
    {/snippet}
  </Form>
  <p class="text-center text-sm">Don't have an account? <Link href="/register" class="font-medium underline underline-offset-4">Register</Link></p>
</AuthLayout>
