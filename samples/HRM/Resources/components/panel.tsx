import { cn } from 'cn';
import type { ComponentProps } from 'react';
import { createContext, useContext, useId } from 'react';

const PanelTitleId = createContext<string | undefined>(undefined);

function Panel({ className, ...props }: ComponentProps<'section'>) {
  const titleId = useId();

  return (
    <PanelTitleId.Provider value={titleId}>
      <section data-slot="panel" aria-labelledby={titleId} className={cn('rounded-3xl bg-muted p-1', className)} {...props} />
    </PanelTitleId.Provider>
  );
}

function PanelHeader({ className, ...props }: ComponentProps<'header'>) {
  return <header data-slot="panel-header" className={cn('px-3 py-2', className)} {...props} />;
}

function PanelTitle({ className, ...props }: ComponentProps<'h2'>) {
  const titleId = useContext(PanelTitleId);

  return <h2 data-slot="panel-title" id={titleId} className={cn('text-sm font-semibold', className)} {...props} />;
}

function PanelDescription({ className, ...props }: ComponentProps<'p'>) {
  return <p data-slot="panel-description" className={cn('text-sm text-muted-foreground', className)} {...props} />;
}

function PanelBody({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="panel-body"
      className={cn('@container/panel divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card text-card-foreground', className)}
      {...props}
    />
  );
}

function PanelRow({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="panel-row"
      className={cn('grid gap-3 px-4 py-4 @md/panel:grid-cols-2 @md/panel:items-start @md/panel:gap-6', className)}
      {...props}
    />
  );
}

function PanelFooter({ className, ...props }: ComponentProps<'div'>) {
  return <div data-slot="panel-footer" className={cn('flex justify-end gap-2 px-2 py-2', className)} {...props} />;
}

export { Panel, PanelBody, PanelDescription, PanelFooter, PanelHeader, PanelRow, PanelTitle };
