<script setup lang="ts">
import { Form, Link } from '@inertiajs/vue3';
import { Button } from '@/components/ui/button';
import AuthLayout from '@/components/auth/AuthLayout.vue';
import FormError from '@/components/auth/FormError.vue';
import { ref } from 'vue';
import AccountField from '@/components/auth/AccountField.vue';
import AuthenticationCode from '@/components/auth/AuthenticationCode.vue';

const useRecoveryCode = ref(false);
const code = ref<string[]>([]);
function toggleMethod() {
  useRecoveryCode.value = !useRecoveryCode.value;
  code.value = [];
}
</script>

<template>
  <AuthLayout title="Two-factor authentication" :description="useRecoveryCode ? 'Enter one of your recovery codes.' : 'Enter the six-digit code from your authenticator app.'">
    <Form
      v-slot="{ errors, processing }"
      :key="String(useRecoveryCode)"
      action="/two-factor/login"
      method="post"
      :transform="data => useRecoveryCode ? { recoveryCode: String(data.recoveryCode ?? '').trim() } : { code: code.join('') }"
      @error="code = []"
      class="space-y-4"
    >
      <AccountField v-if="useRecoveryCode" label="Recovery code" name="recoveryCode" autocomplete="off" maxlength="32" required :error="errors.recoveryCode" />
      <AuthenticationCode v-else v-model="code" :error="errors.code" :disabled="processing" />
      <FormError :error="errors['']" />
      <Button type="submit" class="w-full" :disabled="processing || (!useRecoveryCode && !/^\d{6}$/.test(code.join('')))">Log in</Button>
      <Button type="button" variant="outline" class="w-full" :disabled="processing" @click="toggleMethod">
        {{ useRecoveryCode ? 'Use an authentication code' : 'Use a recovery code' }}
      </Button>
    </Form>
    <Link href="/login" class="font-medium underline underline-offset-4">Back to log in</Link>
  </AuthLayout>
</template>
