import type { Dialog as DialogPrimitive } from "@wirekyt/vue/dialog";
import type { HTMLAttributes, IntrinsicElementAttributes } from "vue";
import type { ComponentProps } from "vue-component-type-helpers";

type CloseTriggerProps = ComponentProps<typeof DialogPrimitive.CloseTrigger>;

export interface DialogCloseProps
  extends /* @vue-ignore */ Omit<CloseTriggerProps, "children" | "ref" | "key"> {}

type DialogContentBaseProps = ComponentProps<typeof DialogPrimitive.Content> & {
  showCloseButton?: boolean;
};

export interface DialogContentProps
  extends /* @vue-ignore */ Omit<
    DialogContentBaseProps,
    "class" | "showCloseButton" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  showCloseButton?: DialogContentBaseProps["showCloseButton"];
}

type ContextProps = ComponentProps<typeof DialogPrimitive.Context>;

export interface DialogContextProps
  extends /* @vue-ignore */ Omit<ContextProps, "children" | "ref" | "key"> {}

type DescriptionProps = ComponentProps<typeof DialogPrimitive.Description>;

export interface DialogDescriptionProps
  extends /* @vue-ignore */ Omit<DescriptionProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type DialogFooterBaseProps = Omit<IntrinsicElementAttributes["div"], "as"> & {
  showCloseButton?: boolean;
};

export interface DialogFooterProps
  extends /* @vue-ignore */ Omit<
    DialogFooterBaseProps,
    "class" | "showCloseButton" | "children" | "ref" | "key"
  > {
  class?: HTMLAttributes["class"];
  showCloseButton?: DialogFooterBaseProps["showCloseButton"];
}

type DialogHeaderBaseProps = Omit<IntrinsicElementAttributes["div"], "as">;

export interface DialogHeaderProps
  extends /* @vue-ignore */ Omit<DialogHeaderBaseProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type BackdropProps = ComponentProps<typeof DialogPrimitive.Backdrop>;

export interface DialogOverlayProps
  extends /* @vue-ignore */ Omit<BackdropProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type RootProviderProps = ComponentProps<typeof DialogPrimitive.RootProvider>;

export interface DialogRootProviderProps
  extends /* @vue-ignore */ Omit<RootProviderProps, "children" | "ref" | "key"> {}

type TitleProps = ComponentProps<typeof DialogPrimitive.Title>;

export interface DialogTitleProps
  extends /* @vue-ignore */ Omit<TitleProps, "class" | "children" | "ref" | "key"> {
  class?: HTMLAttributes["class"];
}

type TriggerProps = ComponentProps<typeof DialogPrimitive.Trigger>;

export interface DialogTriggerProps
  extends /* @vue-ignore */ Omit<TriggerProps, "children" | "ref" | "key"> {}

type RootProps = ComponentProps<typeof DialogPrimitive.Root>;

export interface DialogProps
  extends /* @vue-ignore */ Omit<RootProps, "children" | "ref" | "key"> {}
