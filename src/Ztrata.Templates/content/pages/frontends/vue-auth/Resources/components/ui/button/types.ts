import type { VariantProps } from "class-variance-authority";
import type { HTMLAttributes, IntrinsicElementAttributes } from "vue";
import type { buttonVariants } from "./variants";

type ButtonBaseProps = Omit<IntrinsicElementAttributes["button"], "as"> &
  VariantProps<typeof buttonVariants>;

export interface ButtonProps
  extends /* @vue-ignore */ Omit<
    ButtonBaseProps,
    "class" | "variant" | "size" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  variant?: ButtonBaseProps["variant"];
  size?: ButtonBaseProps["size"];
}
