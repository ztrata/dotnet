<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { Form, router } from '@inertiajs/vue3';
import { Button, buttonVariants } from '@/components/ui/button';
import { Dialog, DialogClose, DialogContent, DialogDescription, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
import { passkeyErrorMessage, registerPasskey, supportsPasskeys } from '@/lib/passkeys';
import AccountField from './AccountField.vue';
import AccountPanel from './AccountPanel.vue';
import FormError from './FormError.vue';

defineProps<{ passkeys: { id: number; name: string; lastUsedAt: string | null }[] }>();
const supported = ref(false);
const adding = ref(false);
const processing = ref(false);
const error = ref<string>();
onMounted(() => { supported.value = supportsPasskeys(); });
const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' });

function changeOpen(open: boolean) {
  if (!processing.value) {
    adding.value = open;
    error.value = undefined;
  }
}

async function add(event: SubmitEvent) {
  if (processing.value || !(event.currentTarget instanceof HTMLFormElement)) return;
  const name = String(new FormData(event.currentTarget).get('name') ?? '').trim();
  if (!name) {
    error.value = 'Enter a name for this passkey.';
    return;
  }

  processing.value = true;
  error.value = undefined;
  try {
    await registerPasskey(name);
    adding.value = false;
    router.reload({ only: ['passkeys'] });
  } catch (failure) {
    error.value = passkeyErrorMessage(failure);
  } finally {
    processing.value = false;
  }
}
</script>

<template>
  <AccountPanel title="Passkeys" description="Manage your passkeys for passwordless sign-in.">
    <ul v-if="passkeys.length" class="divide-y divide-border">
      <li v-for="passkey in passkeys" :key="passkey.id" class="flex flex-wrap items-center justify-between gap-3 py-3">
        <div>
          <p class="text-sm font-medium">{{ passkey.name }}</p>
          <p class="text-xs text-muted-foreground">{{ passkey.lastUsedAt ? `Last used ${dateFormat.format(new Date(passkey.lastUsedAt))}` : 'Never used' }}</p>
        </div>
        <Dialog>
          <DialogTrigger :class="buttonVariants({ variant: 'outline' })">Remove <span class="sr-only">{{ passkey.name }}</span></DialogTrigger>
          <DialogContent>
            <DialogTitle>Remove passkey?</DialogTitle>
            <DialogDescription>“{{ passkey.name }}” will no longer sign you in.</DialogDescription>
            <Form v-slot="{ errors, processing: removing }" :action="`/settings/passkeys/${passkey.id}`" method="delete" :options="{ preserveScroll: true }" class="space-y-3">
              <FormError :error="errors.passkey ?? errors['']" />
              <div class="flex justify-end gap-2">
                <DialogClose :class="buttonVariants({ variant: 'outline' })">Cancel</DialogClose>
                <Button type="submit" variant="destructive" :disabled="removing">Remove passkey</Button>
              </div>
            </Form>
          </DialogContent>
        </Dialog>
      </li>
    </ul>
    <p v-else class="text-sm text-muted-foreground">You haven’t added any passkeys.</p>

    <Dialog v-if="supported" :open="adding" @open-change="changeOpen($event.open)">
      <DialogTrigger :class="buttonVariants({ variant: 'outline' })">Add passkey</DialogTrigger>
      <DialogContent :show-close-button="!processing">
        <DialogTitle>Add passkey</DialogTitle>
        <DialogDescription>Give this passkey a name so you can identify it later.</DialogDescription>
        <form class="space-y-3" @submit.prevent="add">
          <AccountField label="Passkey name" name="name" maxlength="100" required :readonly="processing" :error="error" />
          <div class="flex justify-end gap-2">
            <DialogClose :class="buttonVariants({ variant: 'outline' })" :disabled="processing">Cancel</DialogClose>
            <Button type="submit" :disabled="processing">{{ processing ? 'Registering…' : 'Register' }}</Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
    <p v-else class="text-sm text-muted-foreground">Passkey registration requires a compatible browser.</p>
  </AccountPanel>
</template>
