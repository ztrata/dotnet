<script lang="ts">
  import { Form, Link } from '@inertiajs/svelte';
  import { Button } from '@/components/ui/button';
  import AccountField from '@/components/auth/account-field.svelte';
  import AuthLayout from '@/components/auth/auth-layout.svelte';
  import FormError from '@/components/auth/form-error.svelte';

</script>

<AuthLayout title="Create an account" description="Enter your details to get started.">
  <Form action="/register" method="post" resetOnError={['password']} class="space-y-4">
    {#snippet children({ errors, processing })}
      <AccountField label="Name" name="name" autocomplete="name" maxlength={100} required error={errors.name} />
      <AccountField label="Email address" name="email" type="email" autocomplete="email" maxlength={256} required error={errors.email} />
      <AccountField label="Password" name="password" type="password" autocomplete="new-password" minlength={8} required error={errors.password} />
      <FormError error={errors['']} />
      <Button type="submit" class="w-full" disabled={processing}>Create account</Button>
    {/snippet}
  </Form>
  <p class="text-center text-sm">Already have an account? <Link href="/login" class="font-medium underline underline-offset-4">Log in</Link></p>
</AuthLayout>
