import type { FieldLabelProps } from "@wirekyt/vue/field";
import type { HTMLAttributes } from "vue";

export interface LabelProps
  extends /* @vue-ignore */ Omit<FieldLabelProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}
