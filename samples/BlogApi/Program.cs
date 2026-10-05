using BlogApi;
using MiniORM;
using MiniORM.SqlServer;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Database>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Connection string 'Default' not found.");
    
    return new Database(connectionString, new SqlServerProvider());
});

builder.Services.AddScoped<BlogService>();

var app = builder.Build();

app.MapGet("/users", async (BlogService blog) => await blog.GetUsersAsync());
app.MapGet("/users/{id}", async (BlogService blog, int id) => await blog.GetUserAsync(id));
app.MapPost("/users", async (BlogService blog, User user) => await blog.CreateUserAsync(user));
app.MapPut("/users/{id}", async (BlogService blog, int id, User user) => await blog.UpdateUserAsync(id, user));
app.MapDelete("/users/{id}", async (BlogService blog, int id) => await blog.DeleteUserAsync(id));

app.MapGet("/posts", async (BlogService blog) => await blog.GetPostsAsync());
app.MapGet("/posts/{id}", async (BlogService blog, int id) => await blog.GetPostAsync(id));
app.MapPost("/posts", async (BlogService blog, Post post) => await blog.CreatePostAsync(post));
app.MapPut("/posts/{id}", async (BlogService blog, int id, Post post) => await blog.UpdatePostAsync(id, post));
app.MapDelete("/posts/{id}", async (BlogService blog, int id) => await blog.DeletePostAsync(id));

app.MapGet("/posts/user/{userId}", async (BlogService blog, int userId) => await blog.GetPostsByUserAsync(userId));

app.Run();
