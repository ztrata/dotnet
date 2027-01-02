<script lang="ts">
  import { Form, Link } from '@inertiajs/svelte';
  import { Button } from '@/components/ui/button';
  import AccountField from '@/components/auth/account-field.svelte';
  import AuthLayout from '@/components/auth/auth-layout.svelte';
  import FormError from '@/components/auth/form-error.svelte';
  let { token }: { token?: string | null } = $props();
</script>

<AuthLayout title="Reset password" description="Choose a new password for your account.">
  {#if token}
    <Form action="/reset-password" method="post" transform={(data) => ({ ...data, token })} resetOnError={['password']} class="space-y-4">
      {#snippet children({ errors, processing })}
        <AccountField label="Password" name="password" type="password" autocomplete="new-password" minlength={8} required error={errors.password} />
        <FormError error={errors.token ?? errors['']} />
        <Button type="submit" class="w-full" disabled={processing}>Reset password</Button>
      {/snippet}
    </Form>
  {:else}
    <p class="text-sm">Open the link in your password reset email, or request a new one.</p>
    <Link href="/forgot-password" class="font-medium underline underline-offset-4">Request a new reset link</Link>
  {/if}
</AuthLayout>
