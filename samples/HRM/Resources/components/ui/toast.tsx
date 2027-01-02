"use client";

import { Toaster as ToasterPrimitive, createToaster, Toast } from "@wirekyt/react/toast";
import {
  CircleCheckIcon,
  InfoIcon,
  Loader2Icon,
  OctagonXIcon,
  TriangleAlertIcon,
  XIcon,
} from "lucide-react";

const icons = {
  error: <OctagonXIcon aria-hidden="true" className="size-4 text-destructive-foreground" />,
  info: <InfoIcon aria-hidden="true" className="size-4 text-muted-foreground" />,
  loading: <Loader2Icon aria-hidden="true" className="size-4 animate-spin text-muted-foreground" />,
  success: <CircleCheckIcon aria-hidden="true" className="size-4 text-blue-500" />,
  warning: <TriangleAlertIcon aria-hidden="true" className="size-4 text-orange-500" />,
} as const;

const toaster = createToaster({
  gap: 16,
  overlap: true,
  placement: "bottom-end",
});

type CancelAction = {
  label: string;
  onClick: () => void;
};

const Toaster = () => (
  <ToasterPrimitive toaster={toaster} data-slot="toast" className="pointer-events-auto [&_>_[toast-root]]:pointer-events-auto [&_>_[toast-root]]:z-(--z-index) [&_>_[toast-root]]:flex [&_>_[toast-root]]:h-(--height) [&_>_[toast-root]]:w-[356px] [&_>_[toast-root]]:translate-x-(--x) [&_>_[toast-root]]:translate-y-(--y) [&_>_[toast-root]]:scale-(--scale) [&_>_[toast-root]]:items-start [&_>_[toast-root]]:gap-3 [&_>_[toast-root]]:rounded-2xl [&_>_[toast-root]]:bg-popover [&_>_[toast-root]]:p-4 [&_>_[toast-root]]:text-sm [&_>_[toast-root]]:text-popover-foreground [&_>_[toast-root]]:opacity-(--opacity) [&_>_[toast-root]]:shadow-(--shadow-popover) [&_>_[toast-root]]:ring-1 [&_>_[toast-root]]:ring-border [&_>_[toast-root]]:ease-[cubic-bezier(0.21,1.02,0.73,1)] [&_>_[toast-root]]:[will-change:translate,opacity,scale] [&_>_[toast-root]]:[transition:translate_400ms,scale_400ms,opacity_400ms,height_400ms,box-shadow_200ms] [&_>_[toast-root]]:focus-visible:ring-2 [&_>_[toast-root]]:focus-visible:ring-ring/30 [&_>_[toast-root]]:data-[state=closed]:ease-[cubic-bezier(0.06,0.71,0.55,1)] [&_>_[toast-root]]:data-[state=closed]:[transition:translate_400ms,scale_400ms,opacity_200ms]">
    {(toast) => (
      <Toast.Root key={toast.id} className="pointer-events-auto z-(--z-index) flex h-(--height) w-[356px] translate-x-(--x) translate-y-(--y) scale-(--scale) items-start gap-3 rounded-2xl bg-popover p-4 text-sm text-popover-foreground opacity-(--opacity) shadow-(--shadow-popover) ring-1 ring-border ease-[cubic-bezier(0.21,1.02,0.73,1)] [will-change:translate,opacity,scale] [transition:translate_400ms,scale_400ms,opacity_400ms,height_400ms,box-shadow_200ms] focus-visible:ring-2 focus-visible:ring-ring/30 data-[state=closed]:ease-[cubic-bezier(0.06,0.71,0.55,1)] data-[state=closed]:[transition:translate_400ms,scale_400ms,opacity_200ms]">
        {toast.type && toast.type in icons && (
          <span className="mt-0.5 shrink-0">{icons[toast.type as keyof typeof icons]}</span>
        )}
        <div className="flex flex-1 flex-col gap-1">
          {toast.title && <Toast.Title className="text-sm font-semibold leading-5">{toast.title}</Toast.Title>}
          {toast.description && (
            <Toast.Description className="text-sm leading-5 text-muted-foreground">
              {toast.description}
            </Toast.Description>
          )}
          {toast.meta?.cancelAction && (
            <Toast.CloseTrigger
              render={
                <button
                  type="button"
                  className="mt-1 inline-flex h-6 w-fit items-center rounded-md bg-primary px-2 text-xs font-medium text-primary-foreground hover:bg-primary/90 focus-visible:ring-2 focus-visible:ring-ring/30"
                  onClick={(toast.meta.cancelAction as CancelAction).onClick}
                />
              }
            >
              {(toast.meta.cancelAction as CancelAction).label}
            </Toast.CloseTrigger>
          )}
          {toast.action && (
            <Toast.ActionTrigger className="mt-1 inline-flex h-6 w-fit items-center rounded-md bg-primary px-2 text-xs font-medium text-primary-foreground hover:bg-primary/90 focus-visible:ring-2 focus-visible:ring-ring/30">
              {toast.action.label}
            </Toast.ActionTrigger>
          )}
        </div>
        <Toast.CloseTrigger className="shrink-0 rounded-md p-0.5 text-muted-foreground opacity-70 transition-opacity hover:text-foreground hover:opacity-100">
          <XIcon aria-hidden="true" className="size-4" />
        </Toast.CloseTrigger>
      </Toast.Root>
    )}
  </ToasterPrimitive>
);

export { Toaster, toaster as toast };

export { type ToastStatus } from "@wirekyt/react/toast";
