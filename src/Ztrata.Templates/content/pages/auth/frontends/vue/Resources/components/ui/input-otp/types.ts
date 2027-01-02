import type { PinInput } from "@wirekyt/vue/pin-input";
import type { HTMLAttributes, IntrinsicElementAttributes } from "vue";
import type { ComponentProps } from "vue-component-type-helpers";

type ContextProps = ComponentProps<typeof PinInput.Context>;

export interface InputOTPContextProps
  extends /* @vue-ignore */ Omit<ContextProps, "children" | "ref" | "key"> {}

type InputOTPGroupBaseProps = Omit<IntrinsicElementAttributes["div"], "as">;

export interface InputOTPGroupProps
  extends /* @vue-ignore */ Omit<InputOTPGroupBaseProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type LabelProps = ComponentProps<typeof PinInput.Label>;

export interface InputOTPLabelProps
  extends /* @vue-ignore */ Omit<LabelProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type RootProviderProps = ComponentProps<typeof PinInput.RootProvider>;

export interface InputOTPRootProviderProps
  extends /* @vue-ignore */ Omit<RootProviderProps, "children" | "ref" | "key"> {}

type InputOTPSeparatorBaseProps = Omit<IntrinsicElementAttributes["div"], "as">;

export interface InputOTPSeparatorProps
  extends /* @vue-ignore */ Omit<InputOTPSeparatorBaseProps, "children" | "ref" | "key"> {}

type InputOTPSlotBaseProps = Omit<ComponentProps<typeof PinInput.Input>, "autocomplete">;

export interface InputOTPSlotProps
  extends /* @vue-ignore */ Omit<
    InputOTPSlotBaseProps,
    "index" | "class" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  index: number;
}

export type RootProps = ComponentProps<typeof PinInput.Root>;

export interface InputOTPProps
  extends /* @vue-ignore */ Omit<
    RootProps,
    "class" | "value" | "children" | "ref" | "key" | "modelValue" | "onUpdate:modelValue"
  > {
  class?: HTMLAttributes["class"];
}
