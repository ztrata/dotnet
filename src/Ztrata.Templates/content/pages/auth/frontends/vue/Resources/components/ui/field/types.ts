import type { Label } from "@/components/ui/label";
import type { Field as FieldPrimitive, FieldHelperTextProps } from "@wirekyt/vue/field";
import type { Fieldset as FieldsetPrimitive } from "@wirekyt/vue/fieldset";
import type { VariantProps } from "class-variance-authority";
import type { HTMLAttributes, IntrinsicElementAttributes } from "vue";
import type { ComponentProps } from "vue-component-type-helpers";
import type { fieldVariants } from "./variants";

type FieldContentBaseProps = Omit<IntrinsicElementAttributes["div"], "as">;

export interface FieldContentProps
  extends /* @vue-ignore */ Omit<FieldContentBaseProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

export interface FieldDescriptionProps
  extends /* @vue-ignore */ Omit<FieldHelperTextProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type FieldErrorBaseProps = ComponentProps<typeof FieldPrimitive.ErrorText> & {
  errors?: Array<{ message?: string } | undefined>;
};

export interface FieldErrorProps
  extends /* @vue-ignore */ Omit<
    FieldErrorBaseProps,
    "class" | "errors" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  errors?: FieldErrorBaseProps["errors"];
}

type FieldGroupBaseProps = Omit<IntrinsicElementAttributes["div"], "as">;

export interface FieldGroupProps
  extends /* @vue-ignore */ Omit<FieldGroupBaseProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type LabelProps = ComponentProps<typeof Label>;

export interface FieldLabelProps
  extends /* @vue-ignore */ Omit<LabelProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type FieldLegendBaseProps = ComponentProps<typeof FieldsetPrimitive.Legend> & {
  variant?: "legend" | "label";
};

export interface FieldLegendProps
  extends /* @vue-ignore */ Omit<
    FieldLegendBaseProps,
    "class" | "variant" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  variant?: FieldLegendBaseProps["variant"];
}

type RequiredIndicatorProps = IntrinsicElementAttributes["span"];

export interface FieldRequiredIndicatorProps
  extends /* @vue-ignore */ Omit<RequiredIndicatorProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type FieldSeparatorBaseProps = Omit<IntrinsicElementAttributes["div"], "as">;

export interface FieldSeparatorProps
  extends /* @vue-ignore */ Omit<FieldSeparatorBaseProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type FieldSetErrorBaseProps = ComponentProps<typeof FieldsetPrimitive.ErrorText> & {
  errors?: Array<{ message?: string } | undefined>;
};

export interface FieldSetErrorProps
  extends /* @vue-ignore */ Omit<
    FieldSetErrorBaseProps,
    "class" | "errors" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  errors?: FieldSetErrorBaseProps["errors"];
}

type RootProps = ComponentProps<typeof FieldsetPrimitive.Root>;

export interface FieldSetProps
  extends /* @vue-ignore */ Omit<RootProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type FieldTitleBaseProps = Omit<IntrinsicElementAttributes["div"], "as">;

export interface FieldTitleProps
  extends /* @vue-ignore */ Omit<FieldTitleBaseProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type FieldBaseProps = ComponentProps<typeof FieldPrimitive.Root> &
  VariantProps<typeof fieldVariants>;

export interface FieldProps
  extends /* @vue-ignore */ Omit<
    FieldBaseProps,
    "class" | "orientation" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  orientation?: FieldBaseProps["orientation"];
}
