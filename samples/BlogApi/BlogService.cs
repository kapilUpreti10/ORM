using MiniORM;

namespace BlogApi;

public class BlogService
{
    private readonly Database _db;

    public BlogService(Database db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<User>> GetUsersAsync()
    {
        return await _db.Query<User>()
            .OrderBy("CreatedAt")
            .ListAsync();
    }

    public async Task<User?> GetUserAsync(int id)
    {
        return await _db.GetAsync<User>(id);
    }

    public async Task CreateUserAsync(User user)
    {
        user.CreatedAt = DateTime.UtcNow;
        await _db.InsertAsync(user);
    }

    public async Task<bool> UpdateUserAsync(int id, User user)
    {
        var existing = await _db.GetAsync<User>(id);
        if (existing is null) return false;

        existing.Username = user.Username;
        existing.Email = user.Email;
        return await _db.UpdateAsync(existing);
    }

    public async Task<bool> DeleteUserAsync(int id)
    {
        return await _db.DeleteAsync<User>(id);
    }

    public async Task<IReadOnlyList<Post>> GetPostsAsync()
    {
        return await _db.Query<Post>()
            .OrderBy("PublishedAt DESC")
            .ListAsync();
    }

    public async Task<Post?> GetPostAsync(int id)
    {
        return await _db.GetAsync<Post>(id);
    }

    public async Task CreatePostAsync(Post post)
    {
        post.PublishedAt = DateTime.UtcNow;
        await _db.InsertAsync(post);
    }

    public async Task<bool> UpdatePostAsync(int id, Post post)
    {
        var existing = await _db.GetAsync<Post>(id);
        if (existing is null) return false;

        existing.Title = post.Title;
        existing.Content = post.Content;
        existing.IsPublished = post.IsPublished;
        return await _db.UpdateAsync(existing);
    }

    public async Task<bool> DeletePostAsync(int id)
    {
        return await _db.DeleteAsync<Post>(id);
    }

    public async Task<IReadOnlyList<Post>> GetPostsByUserAsync(int userId)
    {
        return await _db.Query<Post>()
            .Where("UserId = @userId", new { userId })
            .OrderBy("PublishedAt DESC")
            .ListAsync();
    }

    public async Task InitializeDatabaseAsync()
    {
        await _db.CreateTablesAsync(new[] { typeof(User), typeof(Post) });
    }
}
