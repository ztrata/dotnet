<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { Button } from '@/components/ui/button';
import { passkeyErrorMessage, supportsPasskeys, verifyPasskey } from '@/lib/passkeys';
import FormError from './FormError.vue';

const { action = '/passkeys/login', data = {}, label = 'Sign in with a passkey' } = defineProps<{
  action?: string;
  data?: object;
  label?: string;
}>();
const supported = ref(false);
const processing = ref(false);
const error = ref<string>();
onMounted(() => { supported.value = supportsPasskeys(); });

async function verify() {
  processing.value = true;
  error.value = undefined;
  try {
    await verifyPasskey(action, data);
  } catch (failure) {
    error.value = passkeyErrorMessage(failure);
  } finally {
    processing.value = false;
  }
}
</script>

<template>
  <div v-if="supported" class="space-y-2">
    <Button type="button" variant="outline" class="w-full" :disabled="processing" @click="verify">
      {{ processing ? 'Authenticating…' : label }}
    </Button>
    <FormError :error="error" />
  </div>
</template>
