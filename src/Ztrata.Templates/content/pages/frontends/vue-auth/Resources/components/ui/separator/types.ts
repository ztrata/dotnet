import type { HTMLAttributes, IntrinsicElementAttributes } from "vue";

type SeparatorBaseProps = Omit<IntrinsicElementAttributes["div"], "as"> & {
  orientation?: "horizontal" | "vertical";
  decorative?: boolean;
};

export interface SeparatorProps
  extends /* @vue-ignore */ Omit<
    SeparatorBaseProps,
    "class" | "orientation" | "decorative" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  orientation?: SeparatorBaseProps["orientation"];
  decorative?: SeparatorBaseProps["decorative"];
}
