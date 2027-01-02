import type { Checkbox as CheckboxPrimitive } from "@wirekyt/vue/checkbox";
import type { HTMLAttributes } from "vue";
import type { ComponentProps } from "vue-component-type-helpers";

type ContextProps = ComponentProps<typeof CheckboxPrimitive.Context>;

export interface CheckboxContextProps
  extends /* @vue-ignore */ Omit<ContextProps, "children" | "ref" | "key"> {}

type ControlProps = ComponentProps<typeof CheckboxPrimitive.Control>;

export interface CheckboxControlProps
  extends /* @vue-ignore */ Omit<ControlProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type GroupProps = ComponentProps<typeof CheckboxPrimitive.Group>;

export interface CheckboxGroupProps
  extends /* @vue-ignore */ Omit<GroupProps, "children" | "ref" | "key"> {}

type HiddenInputProps = ComponentProps<typeof CheckboxPrimitive.HiddenInput>;

export interface CheckboxHiddenInputProps
  extends /* @vue-ignore */ Omit<HiddenInputProps, "children" | "ref" | "key"> {}

type IndicatorProps = ComponentProps<typeof CheckboxPrimitive.Indicator>;

export interface CheckboxIndicatorProps
  extends /* @vue-ignore */ Omit<IndicatorProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type LabelProps = ComponentProps<typeof CheckboxPrimitive.Label>;

export interface CheckboxLabelProps
  extends /* @vue-ignore */ Omit<LabelProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type RootProviderProps = ComponentProps<typeof CheckboxPrimitive.RootProvider>;

export interface CheckboxRootProviderProps
  extends /* @vue-ignore */ Omit<RootProviderProps, "children" | "ref" | "key"> {}

export type CheckboxRootBaseProps = ComponentProps<typeof CheckboxPrimitive.Root>;

export interface CheckboxRootProps
  extends /* @vue-ignore */ Omit<
    CheckboxRootBaseProps,
    "class" | "checked" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
}

export type CheckboxBaseProps = ComponentProps<typeof CheckboxPrimitive.Root>;

export interface CheckboxProps
  extends /* @vue-ignore */ Omit<
    CheckboxBaseProps,
    "class" | "checked" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
}
