<script setup lang="ts">
import { Form, Link } from '@inertiajs/vue3';
import { Button } from '@/components/ui/button';
import AuthLayout from '@/components/auth/AuthLayout.vue';
import FormError from '@/components/auth/FormError.vue';
import AccountField from '@/components/auth/AccountField.vue';

defineProps<{ token?: string | null }>();
</script>

<template>
  <AuthLayout title="Reset password" description="Choose a new password for your account.">
    <Form v-if="token" v-slot="{ errors, processing }" action="/reset-password" method="post" :transform="data => ({ ...data, token })" :reset-on-error="['password']" class="space-y-4">
      <AccountField label="Password" name="password" type="password" autocomplete="new-password" minlength="8" required :error="errors.password" />
      <FormError :error="errors.token ?? errors['']" />
      <Button type="submit" class="w-full" :disabled="processing">Reset password</Button>
    </Form>
    <template v-else>
      <p class="text-sm">Open the link in your password reset email, or request a new one.</p>
      <Link href="/forgot-password" class="font-medium underline underline-offset-4">Request a new reset link</Link>
    </template>
  </AuthLayout>
</template>
