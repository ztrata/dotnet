<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { Form, Link, router } from '@inertiajs/vue3';
import { Button, buttonVariants } from '@/components/ui/button';
import { Dialog, DialogClose, DialogContent, DialogDescription, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
import AccountField from '@/components/auth/AccountField.vue';
import AccountPanel from '@/components/auth/AccountPanel.vue';
import FormError from '@/components/auth/FormError.vue';
import SettingsLayout from '@/components/auth/SettingsLayout.vue';
import { getAppearance, setAppearance, type Appearance } from '@/lib/appearance';

defineProps<{ name: string; email: string; emailConfirmed: boolean; status?: string }>();
const changingEmail = ref(false);
const deleting = ref(false);
const appearance = ref<Appearance>('system');
const appearances = ['system', 'light', 'dark'] as const;
onMounted(() => { appearance.value = getAppearance(); });

function changeAppearance(value: Appearance) {
  appearance.value = value;
  setAppearance(value);
}

function finishDeletion() {
  deleting.value = false;
  router.flushAll();
}

const messages = new Map([
  ['details-updated', 'Your details were updated.'],
  ['details-error', 'Your details could not be saved. Review your details and try again.'],
  ['email-confirmed', 'Your email is confirmed.'],
  ['email-change-sent', 'Check your new inbox to confirm the change.'],
  ['account-delete-error', 'Your account could not be deleted. Please try again.'],
]);
</script>

<template>
  <SettingsLayout title="General settings">
    <p v-if="status && messages.has(status)" :role="status.endsWith('-error') ? 'alert' : 'status'" class="rounded-lg bg-muted p-3 text-sm">{{ messages.get(status) }}</p>
    <AccountPanel title="Details" description="Personal account information.">
      <Form
        v-slot="{ errors, processing, isDirty, resetAndClearErrors }"
        :key="name"
        action="/settings/general"
        method="put"
        :options="{ preserveScroll: true }"
        class="space-y-3"
      >
        <AccountField label="Full name" description="Displayed on your account." name="name" :value="name" autocomplete="name" maxlength="100" required :error="errors.name ?? errors['']" />
        <div class="flex justify-end gap-2">
          <Button type="button" variant="outline" :disabled="processing || !isDirty" @click="resetAndClearErrors()">Cancel</Button>
          <Button type="submit" :disabled="processing || !isDirty">Save changes</Button>
        </div>
      </Form>

      <div class="flex flex-wrap items-center justify-between gap-2 border-t border-border pt-4">
        <div class="min-w-0">
          <p class="text-sm font-medium">Email address</p>
          <p class="text-sm break-all text-muted-foreground">{{ email }}{{ emailConfirmed ? ' · Verified' : '' }}</p>
          <Link v-if="!emailConfirmed" href="/confirm-email" class="text-sm underline underline-offset-4">Confirm your email address</Link>
        </div>
        <Dialog :open="changingEmail" @open-change="changingEmail = $event.open">
          <DialogTrigger :class="buttonVariants({ variant: 'outline' })">Change email address</DialogTrigger>
          <DialogContent>
            <DialogTitle>Change email address</DialogTitle>
            <DialogDescription>Confirm the change from your new inbox.</DialogDescription>
            <Form v-slot="{ errors, processing }" action="/settings/email" method="put" :options="{ preserveScroll: true }" :reset-on-error="['currentPassword']" class="space-y-3" @success="changingEmail = false">
              <AccountField label="New email address" name="email" type="email" autocomplete="email" maxlength="256" required :error="errors.email" />
              <AccountField label="Current password" name="currentPassword" type="password" autocomplete="current-password" required :error="errors.currentPassword ?? errors['']" />
              <div class="flex justify-end gap-2">
                <DialogClose :class="buttonVariants({ variant: 'outline' })">Cancel</DialogClose>
                <Button type="submit" :disabled="processing">Change email</Button>
              </div>
            </Form>
          </DialogContent>
        </Dialog>
      </div>
    </AccountPanel>

    <AccountPanel title="Preferences" description="Set the theme for this browser.">
      <fieldset class="flex flex-wrap gap-2">
        <legend class="mb-2 text-sm font-medium">Appearance</legend>
        <Button
          v-for="mode in appearances"
          :key="mode"
          type="button"
          class="capitalize"
          :aria-pressed="appearance === mode"
          :variant="appearance === mode ? 'secondary' : 'outline'"
          @click="changeAppearance(mode)"
        >
          {{ mode }}
        </Button>
      </fieldset>
    </AccountPanel>

    <AccountPanel title="Delete account" description="Permanently delete your account and its passkeys.">
      <Dialog :open="deleting" @open-change="deleting = $event.open">
        <DialogTrigger :class="buttonVariants({ variant: 'destructive' })">Delete account</DialogTrigger>
        <DialogContent>
          <DialogTitle>Delete account?</DialogTitle>
          <DialogDescription>Enter your password to permanently delete your account.</DialogDescription>
          <Form v-slot="{ errors, processing }" action="/settings/general" method="delete" reset-on-error reset-on-success class="space-y-3" @success="finishDeletion">
            <AccountField label="Password" name="password" type="password" autocomplete="current-password" required :error="errors.password" />
            <FormError :error="errors['']" />
            <div class="flex justify-end gap-2">
              <DialogClose :class="buttonVariants({ variant: 'outline' })">Cancel</DialogClose>
              <Button type="submit" variant="destructive" :disabled="processing">Delete account</Button>
            </div>
          </Form>
        </DialogContent>
      </Dialog>
    </AccountPanel>
  </SettingsLayout>
</template>
