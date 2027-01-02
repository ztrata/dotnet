<script setup lang="ts">
import { Field, FieldDescription, FieldError, FieldLabel } from '@/components/ui/field';
import { Input } from '@/components/ui/input';

defineOptions({ inheritAttrs: false });
defineProps<{ label: string; error?: string; description?: string; required?: boolean }>();
</script>

<template>
  <Field :invalid="!!error" :required="required">
    <FieldLabel>{{ label }}</FieldLabel>
    <FieldDescription v-if="description">{{ description }}</FieldDescription>
    <Input v-bind="$attrs" :required="required" />
    <FieldError v-if="error">{{ error }}</FieldError>
  </Field>
</template>
