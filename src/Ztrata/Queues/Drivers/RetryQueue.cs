using System.Diagnostics.CodeAnalysis;

namespace Ztrata.Queues;

/// <summary>
/// Jobs ordered by when they are due. Unlike a <see cref="PriorityQueue{TElement, TPriority}"/>, it can count those that are due
/// without visiting each of them, so that metrics don't hold up the queue when many retries become due at once.
/// </summary>
/// <remarks>
/// This is a treap: a binary search tree that random priorities keep balanced. Each node knows the size of its subtree.
/// Every operation takes logarithmic time. It isn't safe to use from several threads at once.
/// </remarks>
internal sealed class RetryQueue
{
    private Node? _root;

    public int Count => _root?.Size ?? 0;

    /// <summary>Jobs that are due at the same time stay in the order they were added.</summary>
    public void Enqueue(JobMessage job, long dueAt) => _root = Insert(_root, new(job, dueAt, Random.Shared.Next()));

    public bool TryPeek(out long dueAt)
    {
        var node = _root;
        while (node?.Left is { } left)
        {
            node = left;
        }

        dueAt = node?.DueAt ?? 0;
        return node is not null;
    }

    public bool TryDequeue([NotNullWhen(true)] out JobMessage? job, out long dueAt)
    {
        if (_root is null)
        {
            (job, dueAt) = (null, 0);
            return false;
        }

        Node? parent = null;
        var first = _root;
        while (first.Left is { } left)
        {
            first.Size--;
            (parent, first) = (first, left);
        }

        if (parent is null)
        {
            _root = first.Right;
        }
        else
        {
            parent.Left = first.Right;
        }

        (job, dueAt) = (first.Job, first.DueAt);
        return true;
    }

    /// <summary>How many jobs are due at this time.</summary>
    public int CountDue(long now)
    {
        var count = 0;
        var node = _root;
        while (node is not null)
        {
            if (node.DueAt <= now)
            {
                count += 1 + (node.Left?.Size ?? 0);
                node = node.Right;
            }
            else
            {
                node = node.Left;
            }
        }

        return count;
    }

    /// <summary>Returns the new root of the subtree.</summary>
    private static Node Insert(Node? node, Node added)
    {
        if (node is null)
        {
            return added;
        }

        if (added.DueAt < node.DueAt)
        {
            var left = node.Left = Insert(node.Left, added);
            if (left.Priority > node.Priority)
            {
                node.Left = left.Right;
                left.Right = node;
                node.UpdateSize();
                node = left;
            }
        }
        else
        {
            var right = node.Right = Insert(node.Right, added);
            if (right.Priority > node.Priority)
            {
                node.Right = right.Left;
                right.Left = node;
                node.UpdateSize();
                node = right;
            }
        }

        node.UpdateSize();
        return node;
    }

    private sealed class Node(JobMessage job, long dueAt, int priority)
    {
        public JobMessage Job { get; } = job;

        public long DueAt { get; } = dueAt;

        public int Priority { get; } = priority;

        public Node? Left { get; set; }

        public Node? Right { get; set; }

        public int Size { get; set; } = 1;

        public void UpdateSize() => Size = 1 + (Left?.Size ?? 0) + (Right?.Size ?? 0);
    }
}
