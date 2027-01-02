<script setup lang="ts">
import { Form, Link } from '@inertiajs/vue3';
import { Button } from '@/components/ui/button';
import AuthLayout from '@/components/auth/AuthLayout.vue';
import FormError from '@/components/auth/FormError.vue';
import AccountField from '@/components/auth/AccountField.vue';
import { Checkbox } from '@/components/ui/checkbox';
import PasskeyVerify from '@/components/auth/PasskeyVerify.vue';

defineProps<{ status?: string }>();
const messages = new Map([
  ['password-reset', 'Your password was reset. Log in with your new password.'],
  ['email-confirmed', 'Your email is confirmed.'],
  ['two-factor-expired', 'Your two-factor sign-in has ended. Log in again to continue.'],
]);
</script>

<template>
  <AuthLayout title="Log in" description="Enter your email and password to log in.">
    <p v-if="status && messages.has(status)" role="status" class="text-sm">{{ messages.get(status) }}</p>
    <PasskeyVerify />
    <Form v-slot="{ errors, processing }" action="/login" method="post" :transform="data => ({ ...data, remember: data.remember === 'true' })" :reset-on-error="['password']" class="space-y-4">
      <AccountField label="Email address" name="email" type="email" autocomplete="email" maxlength="256" required :error="errors.email" />
      <AccountField label="Password" name="password" type="password" autocomplete="current-password" required :error="errors.password" />
      <div class="flex flex-wrap items-center justify-between gap-2">
        <Checkbox name="remember" value="true">Remember me</Checkbox>
        <Link href="/forgot-password" class="font-medium underline underline-offset-4">Forgot your password?</Link>
      </div>
      <FormError :error="errors['']" />
      <Button type="submit" class="w-full" :disabled="processing">Log in</Button>
    </Form>
    <p class="text-center text-sm">Don't have an account? <Link href="/register" class="font-medium underline underline-offset-4">Register</Link></p>
  </AuthLayout>
</template>
