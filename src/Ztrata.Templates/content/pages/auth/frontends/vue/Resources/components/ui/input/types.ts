import type { Field } from "@wirekyt/vue/field";
import type { VariantProps } from "class-variance-authority";
import type { HTMLAttributes } from "vue";
import type { ComponentProps } from "vue-component-type-helpers";
import type { inputVariants } from "./variants";

type InputBaseProps = Omit<ComponentProps<typeof Field.Input>, "autocomplete"> & {
  "data-size"?: VariantProps<typeof inputVariants>["size"];
};

export interface InputProps
  extends /* @vue-ignore */ Omit<
    InputBaseProps,
    "class" | "type" | "data-size" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  type?: InputBaseProps["type"];
  "data-size"?: InputBaseProps["data-size"];
}
