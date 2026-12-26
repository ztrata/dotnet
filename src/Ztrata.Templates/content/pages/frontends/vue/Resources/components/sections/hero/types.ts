import type { HTMLAttributes, IntrinsicElementAttributes } from "vue";

type HeroElementProps<Tag extends keyof IntrinsicElementAttributes> = Omit<
  IntrinsicElementAttributes[Tag],
  "class" | "children" | "ref" | "key"
>;

export interface HeroProps extends /* @vue-ignore */ HeroElementProps<"section"> {
  class?: HTMLAttributes["class"];
  layout?: "stacked" | "split" | "split-header";
  align?: "center" | "start";
}

export interface HeroHeaderProps extends /* @vue-ignore */ HeroElementProps<"header"> {
  class?: HTMLAttributes["class"];
}

export interface HeroTitleProps extends /* @vue-ignore */ HeroElementProps<"h1"> {
  class?: HTMLAttributes["class"];
}

export interface HeroDescriptionProps extends /* @vue-ignore */ HeroElementProps<"p"> {
  class?: HTMLAttributes["class"];
}

export interface HeroBodyProps extends /* @vue-ignore */ HeroElementProps<"div"> {
  class?: HTMLAttributes["class"];
}

export interface HeroActionsProps extends /* @vue-ignore */ HeroElementProps<"div"> {
  class?: HTMLAttributes["class"];
}

export interface HeroMediaProps extends /* @vue-ignore */ HeroElementProps<"div"> {
  class?: HTMLAttributes["class"];
}

export interface HeroFooterProps extends /* @vue-ignore */ HeroElementProps<"footer"> {
  class?: HTMLAttributes["class"];
}

export interface HeroBackgroundProps extends /* @vue-ignore */ HeroElementProps<"div"> {
  class?: HTMLAttributes["class"];
}
