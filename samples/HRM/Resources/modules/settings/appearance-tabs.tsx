import { Monitor, Moon, Sun } from 'lucide-react';
import type { ComponentProps } from 'react';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useAppearance } from '@/hooks/use-appearance';

const tabs = [
  { value: 'light' as const, icon: Sun, label: 'Light' },
  { value: 'dark' as const, icon: Moon, label: 'Dark' },
  { value: 'system' as const, icon: Monitor, label: 'System' },
];

export function AppearanceTabs({
  className,
  ...props
}: ComponentProps<typeof TabsList>) {
  const { appearance, updateAppearance } = useAppearance();

  return (
    <Tabs
      value={appearance}
      onValueChange={({ value }) => {
        const tab = tabs.find((tab) => tab.value === value);
        if (tab) updateAppearance(tab.value);
      }}
    >
      <TabsList className={className} {...props}>
        {tabs.map(({ value, icon: Icon, label }) => (
          <TabsTrigger
            key={value}
            value={value}
            render={(props) => <button {...props} />}
          >
            <Icon className="-ml-1 size-4" />
            {label}
          </TabsTrigger>
        ))}
      </TabsList>
    </Tabs>
  );
}
