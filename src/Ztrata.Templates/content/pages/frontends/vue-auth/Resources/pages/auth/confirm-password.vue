<script setup lang="ts">
import { Form, Link } from '@inertiajs/vue3';
import { Button } from '@/components/ui/button';
import AuthLayout from '@/components/auth/AuthLayout.vue';
import FormError from '@/components/auth/FormError.vue';
import AccountField from '@/components/auth/AccountField.vue';
import PasskeyVerify from '@/components/auth/PasskeyVerify.vue';

defineProps<{ returnUrl: string; hasPasskeys: boolean }>();
</script>

<template>
  <AuthLayout title="Confirm it’s you" description="Verify your identity to continue to this account setting.">
    <PasskeyVerify v-if="hasPasskeys" action="/passkeys/confirm" :data="{ returnUrl }" label="Confirm with a passkey" />
    <Form v-slot="{ errors, processing }" action="/confirm-password" method="post" :transform="data => ({ ...data, returnUrl })" :reset-on-error="['password']" class="space-y-4">
      <AccountField label="Password" name="password" type="password" autocomplete="current-password" required :error="errors.password" />
      <FormError :error="errors['']" />
      <Button type="submit" class="w-full" :disabled="processing">Confirm</Button>
    </Form>
    <Link href="/settings/general" class="font-medium underline underline-offset-4">Back to settings</Link>
  </AuthLayout>
</template>
