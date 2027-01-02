<script setup lang="ts">
import { Form, Link } from '@inertiajs/vue3';
import { Button } from '@/components/ui/button';
import AuthLayout from '@/components/auth/AuthLayout.vue';
import FormError from '@/components/auth/FormError.vue';
import AccountField from '@/components/auth/AccountField.vue';
</script>

<template>
  <AuthLayout title="Create an account" description="Enter your details to get started.">
    <Form v-slot="{ errors, processing }" action="/register" method="post" :reset-on-error="['password']" class="space-y-4">
      <AccountField label="Name" name="name" autocomplete="name" maxlength="100" required :error="errors.name" />
      <AccountField label="Email address" name="email" type="email" autocomplete="email" maxlength="256" required :error="errors.email" />
      <AccountField label="Password" name="password" type="password" autocomplete="new-password" minlength="8" required :error="errors.password" />
      <FormError :error="errors['']" />
      <Button type="submit" class="w-full" :disabled="processing">Create account</Button>
    </Form>
    <p class="text-center text-sm">Already have an account? <Link href="/login" class="font-medium underline underline-offset-4">Log in</Link></p>
  </AuthLayout>
</template>
