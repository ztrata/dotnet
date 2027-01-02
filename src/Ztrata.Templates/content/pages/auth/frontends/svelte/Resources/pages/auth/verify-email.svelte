<script lang="ts">
  import { Form, Link } from '@inertiajs/svelte';
  import { Button } from '@/components/ui/button';
  import AccountField from '@/components/auth/account-field.svelte';
  import AuthLayout from '@/components/auth/auth-layout.svelte';
  import FormError from '@/components/auth/form-error.svelte';
  let { token, sent, canResend }: { token?: string | null; sent: boolean; canResend: boolean } = $props();
</script>

<AuthLayout title="Confirm email address">
  {#if token}
    <p class="text-sm">Confirm that this email address belongs to you.</p>
    <Form action="/confirm-email" method="post" transform={() => ({ token })} class="space-y-4">
      {#snippet children({ errors, processing })}
        <FormError error={errors.token ?? errors['']} />
        <Button type="submit" class="w-full" disabled={processing}>Confirm email address</Button>
      {/snippet}
    </Form>
  {:else}
    <p class="text-sm">Open the link in your confirmation email to verify your address.</p>
  {/if}
  {#if sent}<p role="status" class="text-sm">A fresh confirmation link is on its way.</p>{/if}
  {#if canResend}
    <Form action="/resend-confirmation" method="post" class="space-y-4">
      {#snippet children({ errors, processing })}
        <FormError error={errors.email ?? errors['']} />
        <Button type="submit" variant="outline" class="w-full" disabled={processing}>Resend confirmation email</Button>
      {/snippet}
    </Form>
  {/if}
  <Link href="/" class="font-medium underline underline-offset-4">Back to home</Link>
</AuthLayout>
