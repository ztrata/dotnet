<script setup lang="ts">
import { Form, Link } from '@inertiajs/vue3';
import { Button } from '@/components/ui/button';
import AuthLayout from '@/components/auth/AuthLayout.vue';
import FormError from '@/components/auth/FormError.vue';
import AccountField from '@/components/auth/AccountField.vue';

defineProps<{ sent?: boolean }>();
</script>

<template>
  <AuthLayout title="Forgot password" description="Enter your email address to receive a password reset link.">
    <p v-if="sent" role="status" class="text-sm">If an account exists for that address, a reset link is on its way.</p>
    <Form v-else v-slot="{ errors, processing }" action="/forgot-password" method="post" class="space-y-4">
      <AccountField label="Email address" name="email" type="email" autocomplete="email" maxlength="256" required :error="errors.email" />
      <FormError :error="errors['']" />
      <Button type="submit" class="w-full" :disabled="processing">Send reset link</Button>
    </Form>
    <Link href="/login" class="font-medium underline underline-offset-4">Back to log in</Link>
  </AuthLayout>
</template>
