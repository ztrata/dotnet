<script lang="ts">
  import { Form, Link, router } from '@inertiajs/svelte';
  import { onMount } from 'svelte';
  import { Button, buttonVariants } from '@/components/ui/button';
  import { Dialog, DialogClose, DialogContent, DialogDescription, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
  import AccountField from '@/components/auth/account-field.svelte';
  import AccountPanel from '@/components/auth/account-panel.svelte';
  import FormError from '@/components/auth/form-error.svelte';
  import SettingsLayout from '@/components/auth/settings-layout.svelte';
  import { getAppearance, setAppearance, type Appearance } from '@/lib/appearance';

  let { name, email, emailConfirmed, status }: {
    name: string;
    email: string;
    emailConfirmed: boolean;
    status?: string;
  } = $props();
  let changingEmail = $state(false);
  let deleting = $state(false);
  let appearance = $state<Appearance>('system');
  const appearances = ['system', 'light', 'dark'] as const;
  onMount(() => { appearance = getAppearance(); });

  function changeAppearance(value: Appearance) {
    appearance = value;
    setAppearance(value);
  }

  const messages = new Map([
    ['details-updated', 'Your details were updated.'],
    ['details-error', 'Your details could not be saved. Review your details and try again.'],
    ['email-confirmed', 'Your email is confirmed.'],
    ['email-change-sent', 'Check your new inbox to confirm the change.'],
    ['account-delete-error', 'Your account could not be deleted. Please try again.'],
  ]);
</script>

<SettingsLayout title="General settings">
  {#if status && messages.has(status)}
    <p role={status.endsWith('-error') ? 'alert' : 'status'} class="rounded-lg bg-muted p-3 text-sm">{messages.get(status)}</p>
  {/if}
  <AccountPanel title="Details" description="Personal account information.">
    {#key name}
      <Form action="/settings/general" method="put" options={{ preserveScroll: true }} class="space-y-3">
        {#snippet children({ errors, processing, isDirty, resetAndClearErrors })}
          <AccountField label="Full name" description="Displayed on your account." name="name" value={name} autocomplete="name" maxlength={100} required error={errors.name ?? errors['']} />
          <div class="flex justify-end gap-2">
            <Button type="button" variant="outline" onclick={() => resetAndClearErrors()} disabled={processing || !isDirty}>Cancel</Button>
            <Button type="submit" disabled={processing || !isDirty}>Save changes</Button>
          </div>
        {/snippet}
      </Form>
    {/key}

    <div class="flex flex-wrap items-center justify-between gap-2 border-t border-border pt-4">
      <div class="min-w-0">
        <p class="text-sm font-medium">Email address</p>
        <p class="text-sm break-all text-muted-foreground">{email}{emailConfirmed ? ' · Verified' : ''}</p>
        {#if !emailConfirmed}<Link href="/confirm-email" class="text-sm underline underline-offset-4">Confirm your email address</Link>{/if}
      </div>
      <Dialog open={changingEmail} onOpenChange={({ open }) => { changingEmail = open; }}>
        <DialogTrigger class={buttonVariants({ variant: 'outline' })}>Change email address</DialogTrigger>
        <DialogContent>
          <DialogTitle>Change email address</DialogTitle>
          <DialogDescription>Confirm the change from your new inbox.</DialogDescription>
          <Form action="/settings/email" method="put" options={{ preserveScroll: true }} resetOnError={['currentPassword']} onSuccess={() => { changingEmail = false; }} class="space-y-3">
            {#snippet children({ errors, processing })}
              <AccountField label="New email address" name="email" type="email" autocomplete="email" maxlength={256} required error={errors.email} />
              <AccountField label="Current password" name="currentPassword" type="password" autocomplete="current-password" required error={errors.currentPassword ?? errors['']} />
              <div class="flex justify-end gap-2">
                <DialogClose class={buttonVariants({ variant: 'outline' })}>Cancel</DialogClose>
                <Button type="submit" disabled={processing}>Change email</Button>
              </div>
            {/snippet}
          </Form>
        </DialogContent>
      </Dialog>
    </div>
  </AccountPanel>

  <AccountPanel title="Preferences" description="Set the theme for this browser.">
    <fieldset class="flex flex-wrap gap-2">
      <legend class="mb-2 text-sm font-medium">Appearance</legend>
      {#each appearances as mode (mode)}
        <Button type="button" class="capitalize" aria-pressed={appearance === mode} variant={appearance === mode ? 'secondary' : 'outline'} onclick={() => changeAppearance(mode)}>
          {mode}
        </Button>
      {/each}
    </fieldset>
  </AccountPanel>

  <AccountPanel title="Delete account" description="Permanently delete your account and its passkeys.">
    <Dialog open={deleting} onOpenChange={({ open }) => { deleting = open; }}>
      <DialogTrigger class={buttonVariants({ variant: 'destructive' })}>Delete account</DialogTrigger>
      <DialogContent>
        <DialogTitle>Delete account?</DialogTitle>
        <DialogDescription>Enter your password to permanently delete your account.</DialogDescription>
        <Form action="/settings/general" method="delete" resetOnError resetOnSuccess onSuccess={() => { deleting = false; router.flushAll(); }} class="space-y-3">
          {#snippet children({ errors, processing })}
            <AccountField label="Password" name="password" type="password" autocomplete="current-password" required error={errors.password} />
            <FormError error={errors['']} />
            <div class="flex justify-end gap-2">
              <DialogClose class={buttonVariants({ variant: 'outline' })}>Cancel</DialogClose>
              <Button type="submit" variant="destructive" disabled={processing}>Delete account</Button>
            </div>
          {/snippet}
        </Form>
      </DialogContent>
    </Dialog>
  </AccountPanel>
</SettingsLayout>
