<script setup lang="ts">
import { Field, FieldError } from '@/components/ui/field';
import { InputOTP, InputOTPGroup, InputOTPLabel, InputOTPSlot } from '@/components/ui/input-otp';

defineProps<{ error?: string; disabled?: boolean }>();
const code = defineModel<string[]>({ required: true });
</script>

<template>
  <Field :invalid="!!error" class="items-center">
    <InputOTP v-model:value="code" :count="6" :disabled="disabled" otp>
      <InputOTPLabel class="sr-only">Authentication code</InputOTPLabel>
      <InputOTPGroup>
        <InputOTPSlot v-for="slot in 6" :key="slot" :index="slot - 1" />
      </InputOTPGroup>
    </InputOTP>
    <FieldError v-if="error">{{ error }}</FieldError>
  </Field>
</template>
