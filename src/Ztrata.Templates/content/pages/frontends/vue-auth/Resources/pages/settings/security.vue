<script setup lang="ts">
import { Form } from '@inertiajs/vue3';
import { Button } from '@/components/ui/button';
import AccountField from '@/components/auth/AccountField.vue';
import AccountPanel from '@/components/auth/AccountPanel.vue';
import ManagePasskeys from '@/components/auth/ManagePasskeys.vue';
import ManageTwoFactor from '@/components/auth/ManageTwoFactor.vue';
import SettingsLayout from '@/components/auth/SettingsLayout.vue';

defineProps<{
  passkeys: { id: number; name: string; lastUsedAt: string | null }[];
  twoFactorEnabled: boolean;
  status?: string;
}>();
const messages = new Map([
  ['password-changed', 'Your password was changed.'],
  ['passkey-removed', 'The passkey was removed.'],
]);
</script>

<template>
  <SettingsLayout title="Security settings">
    <p v-if="status && messages.has(status)" role="status" class="rounded-lg bg-muted p-3 text-sm">{{ messages.get(status) }}</p>
    <AccountPanel title="Update password" description="Use a long, unique password to secure your account.">
      <Form
        v-slot="{ errors, processing, isDirty, resetAndClearErrors }"
        action="/settings/password"
        method="put"
        :options="{ preserveScroll: true }"
        reset-on-error
        reset-on-success
        class="space-y-3"
      >
        <AccountField label="Current password" name="currentPassword" type="password" autocomplete="current-password" required :error="errors.currentPassword" />
        <AccountField label="New password" name="newPassword" type="password" autocomplete="new-password" minlength="8" required :error="errors.newPassword ?? errors['']" />
        <div class="flex justify-end gap-2">
          <Button type="button" variant="outline" :disabled="processing || (!isDirty && !Object.keys(errors).length)" @click="resetAndClearErrors()">Cancel</Button>
          <Button type="submit" :disabled="processing || !isDirty">Save changes</Button>
        </div>
      </Form>
    </AccountPanel>

    <ManageTwoFactor :enabled="twoFactorEnabled" />
    <ManagePasskeys :passkeys="passkeys" />
  </SettingsLayout>
</template>
