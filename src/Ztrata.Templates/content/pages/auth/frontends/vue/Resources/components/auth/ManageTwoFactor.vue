<script setup lang="ts">
import { ref, watch } from 'vue';
import { Form } from '@inertiajs/vue3';
import { renderSVG } from 'uqr';
import { Button, buttonVariants } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
import { Spinner } from '@/components/ui/spinner';
import { getTwoFactorData } from '@/lib/two-factor';
import AccountPanel from './AccountPanel.vue';
import AuthenticationCode from './AuthenticationCode.vue';
import FormError from './FormError.vue';

const props = defineProps<{ enabled: boolean }>();
const setupOpen = ref(false);
const setup = ref<{ key: string; uri: string } | null>();
const code = ref<string[]>([]);
const copied = ref(false);
const copyFailed = ref(false);
const recoveryOpen = ref(false);
const recoveryCodes = ref<string[] | null>();
const reload = ref(0);
const recoveryUrl = '/settings/two-factor/recovery-codes';

watch([setupOpen, () => props.enabled], ([open, enabled], _, onCleanup) => {
  if (!open || enabled) return;
  const controller = new AbortController();
  onCleanup(() => controller.abort());
  getTwoFactorData<{ key: string; uri: string }>('/settings/two-factor/setup', controller.signal)
    .then((data) => { if (!controller.signal.aborted) setup.value = data; })
    .catch(() => { if (!controller.signal.aborted) setup.value = null; });
});

watch([recoveryOpen, () => props.enabled, reload], ([open, enabled], _, onCleanup) => {
  recoveryCodes.value = undefined;
  if (!open || !enabled) return;
  const controller = new AbortController();
  onCleanup(() => controller.abort());
  getTwoFactorData<string[]>(recoveryUrl, controller.signal)
    .then((data) => { if (!controller.signal.aborted) recoveryCodes.value = data; })
    .catch(() => { if (!controller.signal.aborted) recoveryCodes.value = null; });
});

function openSetup(open: boolean) {
  setupOpen.value = open;
  if (!open) {
    setup.value = undefined;
    code.value = [];
    copied.value = false;
    copyFailed.value = false;
  }
}

async function copyKey() {
  if (!setup.value) return;
  try {
    await navigator.clipboard.writeText(setup.value.key);
    copied.value = true;
    copyFailed.value = false;
  } catch {
    copyFailed.value = true;
  }
}
</script>

<template>
  <AccountPanel title="Two-factor authentication" description="Use an authenticator app or a recovery code when signing in with a password.">
    <template v-if="enabled">
      <Dialog :open="recoveryOpen" @open-change="recoveryOpen = $event.open">
        <DialogTrigger :class="buttonVariants({ variant: 'outline' })">View recovery codes</DialogTrigger>
        <DialogContent>
          <DialogTitle>Recovery codes</DialogTitle>
          <DialogDescription>Save these single-use codes somewhere safe. Regenerating codes invalidates the previous set.</DialogDescription>
          <template v-if="recoveryCodes === null">
            <FormError error="Could not load your recovery codes." />
            <Button type="button" variant="outline" @click="reload++">Try again</Button>
          </template>
          <Spinner v-else-if="recoveryCodes === undefined" />
          <template v-else>
            <ul v-if="recoveryCodes.length" class="grid gap-2 rounded-lg bg-muted p-4 font-mono text-sm sm:grid-cols-2">
              <li v-for="recoveryCode in recoveryCodes" :key="recoveryCode">{{ recoveryCode }}</li>
            </ul>
            <p v-else class="text-sm">You have used all your recovery codes.</p>
            <Form v-slot="{ errors, processing }" :action="recoveryUrl" method="post" :options="{ preserveScroll: true }" class="space-y-3" @success="reload++">
              <FormError :error="errors.twoFactor ?? errors['']" />
              <Button type="submit" variant="outline" :disabled="processing">Regenerate codes</Button>
            </Form>
          </template>
        </DialogContent>
      </Dialog>

      <Form v-slot="{ errors, processing }" action="/settings/two-factor" method="delete" :options="{ preserveScroll: true }" class="space-y-3">
        <FormError :error="errors.twoFactor ?? errors['']" />
        <Button type="submit" variant="destructive" :disabled="processing">Disable two-factor authentication</Button>
      </Form>
    </template>

    <template v-else>
      <Form v-slot="{ errors, processing }" action="/settings/two-factor" method="post" :options="{ preserveScroll: true }" class="space-y-3" @success="openSetup(true)">
        <FormError :error="errors.twoFactor ?? errors['']" />
        <Button type="submit" :disabled="processing">Set up two-factor authentication</Button>
      </Form>
      <Dialog :open="setupOpen" @open-change="openSetup($event.open)">
        <DialogContent>
          <DialogTitle>Set up two-factor authentication</DialogTitle>
          <DialogDescription>Scan the QR code or enter the setup key in your authenticator app, then enter its six-digit code.</DialogDescription>
          <FormError v-if="setup === null" error="Could not load the setup key. Close this dialog and try again." />
          <template v-else-if="setup">
            <img :src="`data:image/svg+xml,${encodeURIComponent(renderSVG(setup.uri, { border: 4 }))}`" alt="Authenticator setup QR code" class="mx-auto size-48 rounded-md bg-white" />
            <div class="flex items-center gap-2 rounded-lg bg-muted p-2">
              <code class="min-w-0 flex-1 text-center text-sm break-all">{{ setup.key }}</code>
              <Button type="button" size="sm" variant="outline" @click="copyKey">{{ copied ? 'Copied' : 'Copy key' }}</Button>
            </div>
            <FormError v-if="copyFailed" error="Could not copy the key. You can select and copy it manually." />
            <Form
              v-slot="{ errors, processing }"
              action="/settings/two-factor/confirm"
              method="post"
              :transform="() => ({ code: code.join('') })"
              :options="{ preserveScroll: true }"
              class="space-y-3"
              @success="openSetup(false)"
              @error="code = []"
            >
              <AuthenticationCode v-model="code" :error="errors.code" :disabled="processing" />
              <FormError :error="errors.twoFactor ?? errors['']" />
              <Button type="submit" class="w-full" :disabled="processing || !/^\d{6}$/.test(code.join(''))">Confirm</Button>
            </Form>
          </template>
          <Spinner v-else />
        </DialogContent>
      </Dialog>
    </template>
  </AccountPanel>
</template>
