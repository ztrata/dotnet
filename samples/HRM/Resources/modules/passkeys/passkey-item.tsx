import { formatDistanceToNow } from 'date-fns';
import { KeyRound, Trash2 } from 'lucide-react';
import { useState } from 'react';
import {
  Item,
  ItemActions,
  ItemContent,
  ItemDescription,
  ItemMedia,
  ItemTitle,
} from '@/components/ui/item';
import { Button } from '@/components/ui/button';
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogTitle,
  DialogTrigger,
} from '@/components/ui/dialog';
import type { Passkey } from '@/types/auth';

type Props = {
  passkey: Passkey;
  onDelete: (id: number, onError: () => void) => void;
};

const formatAge = (date: string) => formatDistanceToNow(new Date(date), { addSuffix: true });

export function PasskeyItem({ passkey, onDelete }: Props) {
  const [isDeleting, setIsDeleting] = useState(false);

  const handleDelete = () => {
    setIsDeleting(true);
    onDelete(passkey.id, () => setIsDeleting(false));
  };

  return (
    <Item>
      <ItemMedia variant="icon">
        <KeyRound className="size-5" aria-hidden="true" />
      </ItemMedia>
      <ItemContent>
        <ItemTitle>{passkey.name}</ItemTitle>
        <ItemDescription>
          Added {formatAge(passkey.createdAt)}
          {passkey.lastUsedAt && (
            <>
              <span className="mx-1 text-muted-foreground/50">
                /
              </span>
              Last used {formatAge(passkey.lastUsedAt)}
            </>
          )}
        </ItemDescription>
      </ItemContent>

      <ItemActions>
        <Dialog>
          <DialogTrigger
            render={
              <Button
                variant="ghost"
                size="sm"
                className="text-destructive hover:bg-destructive/10 hover:text-destructive"
              />
            }
          >
            <Trash2 className="h-4 w-4" />
            <span className="sr-only">Remove</span>
          </DialogTrigger>
          <DialogContent>
            <DialogTitle>Remove passkey</DialogTitle>
            <DialogDescription>
              Are you sure you want to remove the "{passkey.name}"
              passkey? You will no longer be able to use it to sign
              in.
            </DialogDescription>
            <DialogFooter className="gap-2">
              <DialogClose render={<Button variant="secondary" />}>
                Cancel
              </DialogClose>
              <Button
                variant="destructive"
                onClick={handleDelete}
                disabled={isDeleting}
              >
                {isDeleting ? 'Removing...' : 'Remove'}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      </ItemActions>
    </Item>
  );
}
