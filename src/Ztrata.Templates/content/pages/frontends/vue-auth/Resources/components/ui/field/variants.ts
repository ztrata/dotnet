import { cva } from "class-variance-authority";

export const fieldVariants = cva("flex w-full gap-2 data-[invalid=true]:text-destructive-foreground", {
  variants: {
    orientation: {
      vertical: "flex-col *:w-full [&>.sr-only]:w-auto",
      horizontal: "flex-row items-center has-[>[data-slot=field-content]]:items-start *:data-[slot=field-label]:flex-auto has-[>[data-slot=field-content]]:[&>[role=checkbox],&>[role=radio]]:mt-0.5",
      responsive: "flex-col *:w-full [&>.sr-only]:w-auto [@container_field-group_(min-width:_28rem)]:flex-row [@container_field-group_(min-width:_28rem)]:items-center [@container_field-group_(min-width:_28rem)]:*:w-auto [@container_field-group_(min-width:_28rem)]:has-[>[data-slot=field-content]]:items-start [@container_field-group_(min-width:_28rem)]:*:data-[slot=field-label]:flex-auto [@container_field-group_(min-width:_28rem)]:has-[>[data-slot=field-content]]:[&>[role=checkbox],&>[role=radio]]:mt-0.5",
    },
  },
  defaultVariants: {
    orientation: "vertical",
  },
});
