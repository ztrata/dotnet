<script lang="ts">
  import { Form, Link } from '@inertiajs/svelte';
  import { Button } from '@/components/ui/button';
  import AccountField from '@/components/auth/account-field.svelte';
  import AuthLayout from '@/components/auth/auth-layout.svelte';
  import FormError from '@/components/auth/form-error.svelte';
  let { sent = false }: { sent?: boolean } = $props();
</script>

<AuthLayout title="Forgot password" description="Enter your email address to receive a password reset link.">
  {#if sent}
    <p role="status" class="text-sm">If an account exists for that address, a reset link is on its way.</p>
  {:else}
    <Form action="/forgot-password" method="post" class="space-y-4">
      {#snippet children({ errors, processing })}
        <AccountField label="Email address" name="email" type="email" autocomplete="email" maxlength={256} required error={errors.email} />
        <FormError error={errors['']} />
        <Button type="submit" class="w-full" disabled={processing}>Send reset link</Button>
      {/snippet}
    </Form>
  {/if}
  <Link href="/login" class="font-medium underline underline-offset-4">Back to log in</Link>
</AuthLayout>
