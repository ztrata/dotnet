<script setup lang="ts">
import { Form, Link } from '@inertiajs/vue3';
import { Button } from '@/components/ui/button';
import AuthLayout from '@/components/auth/AuthLayout.vue';
import FormError from '@/components/auth/FormError.vue';
defineProps<{ token?: string | null; sent: boolean; canResend: boolean }>();
</script>

<template>
  <AuthLayout title="Confirm email address">
    <template v-if="token">
      <p class="text-sm">Confirm that this email address belongs to you.</p>
      <Form v-slot="{ errors, processing }" action="/confirm-email" method="post" :transform="() => ({ token })" class="space-y-4">
        <FormError :error="errors.token ?? errors['']" />
        <Button type="submit" class="w-full" :disabled="processing">Confirm email address</Button>
      </Form>
    </template>
    <p v-else class="text-sm">Open the link in your confirmation email to verify your address.</p>
    <p v-if="sent" role="status" class="text-sm">A fresh confirmation link is on its way.</p>
    <Form v-if="canResend" v-slot="{ errors, processing }" action="/resend-confirmation" method="post" class="space-y-4">
      <FormError :error="errors.email ?? errors['']" />
      <Button type="submit" variant="outline" class="w-full" :disabled="processing">Resend confirmation email</Button>
    </Form>
    <Link href="/" class="font-medium underline underline-offset-4">Back to home</Link>
  </AuthLayout>
</template>
