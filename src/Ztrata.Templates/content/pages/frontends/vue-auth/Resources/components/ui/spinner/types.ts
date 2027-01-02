import type { HTMLAttributes, SVGAttributes } from "vue";

export type SpinnerVariant = "default" | "gradient";

type SpinnerBaseProps = SVGAttributes & {
  variant?: SpinnerVariant;
  ref?: SVGSVGElement | null;
};

export interface SpinnerProps
  extends /* @vue-ignore */ Omit<
    SpinnerBaseProps,
    "class" | "variant" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  variant?: SpinnerBaseProps["variant"];
}
