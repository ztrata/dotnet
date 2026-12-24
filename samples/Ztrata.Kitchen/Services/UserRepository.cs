using System.Collections.Concurrent;
using Ztrata.DependencyInjection;

namespace Ztrata.Kitchen.Services;

public record User(int Id, string Name);

public interface IUserRepository
{
    IReadOnlyList<User> All(string? search);

    User? Find(int id);

    User Add(string name);

    bool Remove(int id);
}

[Singleton]
public class UserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<int, User> _users = new();
    private int _lastId;

    public IReadOnlyList<User> All(string? search) =>
        [.. _users.Values
            .Where(user => search is null || user.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(user => user.Id)];

    public User? Find(int id) => _users.GetValueOrDefault(id);

    public User Add(string name)
    {
        var user = new User(Interlocked.Increment(ref _lastId), name);
        _users[user.Id] = user;
        return user;
    }

    public bool Remove(int id) => _users.TryRemove(id, out _);
}
