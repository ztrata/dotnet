<script lang="ts">
  import { Form } from '@inertiajs/svelte';
  import { Button } from '@/components/ui/button';
  import AccountField from '@/components/auth/account-field.svelte';
  import AccountPanel from '@/components/auth/account-panel.svelte';
  import ManagePasskeys from '@/components/auth/manage-passkeys.svelte';
  import ManageTwoFactor from '@/components/auth/manage-two-factor.svelte';
  import SettingsLayout from '@/components/auth/settings-layout.svelte';

  let { passkeys, twoFactorEnabled, status }: {
    passkeys: { id: number; name: string; lastUsedAt: string | null }[];
    twoFactorEnabled: boolean;
    status?: string;
  } = $props();
  const messages = new Map([
    ['password-changed', 'Your password was changed.'],
    ['passkey-removed', 'The passkey was removed.'],
  ]);
</script>

<SettingsLayout title="Security settings">
  {#if status && messages.has(status)}
    <p role="status" class="rounded-lg bg-muted p-3 text-sm">{messages.get(status)}</p>
  {/if}

  <AccountPanel title="Update password" description="Use a long, unique password to secure your account.">
    <Form action="/settings/password" method="put" options={{ preserveScroll: true }} resetOnError resetOnSuccess class="space-y-3">
      {#snippet children({ errors, processing, isDirty, resetAndClearErrors })}
        <AccountField label="Current password" name="currentPassword" type="password" autocomplete="current-password" required error={errors.currentPassword} />
        <AccountField label="New password" name="newPassword" type="password" autocomplete="new-password" minlength={8} required error={errors.newPassword ?? errors['']} />
        <div class="flex justify-end gap-2">
          <Button type="button" variant="outline" onclick={() => resetAndClearErrors()} disabled={processing || (!isDirty && !Object.keys(errors).length)}>Cancel</Button>
          <Button type="submit" disabled={processing || !isDirty}>Save changes</Button>
        </div>
      {/snippet}
    </Form>
  </AccountPanel>

  <ManageTwoFactor enabled={twoFactorEnabled} />
  <ManagePasskeys {passkeys} />
</SettingsLayout>
