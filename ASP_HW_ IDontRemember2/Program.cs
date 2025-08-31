using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IUserRepository, UserRepository>();

var app = builder.Build();

app.MapGet("/", () => Results.Redirect("/users"));

app.MapGet("/users", (IUserRepository repo) =>
{
    var users = repo.GetAll();
    var html = """
        <h1>User List</h1>
        <a href="/user">Add</a>
        <table border="1" cellpadding="5">
        <tr><th>Id</th><th>Name</th><th>Email</th><th>Actions</th></tr>
    """;

    foreach (var u in users)
    {
        html += $"""
            <tr>
                <td>{u.Id}</td>
                <td>{u.Name}</td>
                <td>{u.Email}</td>
                <td>
                    <a href="/user/{u.Id}">Edit</a> |
                    <form method="post" action="/users/delete/{u.Id}" style="display:inline">
                        <button type="submit">Delete</button>
                    </form>
                </td>
            </tr>
        """;
    }

    html += "</table>";
    return Results.Content(html, "text/html");
});

app.MapGet("/user/{id?}", (int? id, IUserRepository repo) =>
{
    var user = id.HasValue ? repo.GetById(id.Value) : new User();
    if (id.HasValue && user == null)
        return Results.NotFound("User Not Found");

    var html = $"""
        <h1>{(id.HasValue ? "Edit user" : "Add user")}</h1>
        <form method="post" action="/user/save">
            <input type="hidden" name="Id" value="{user?.Id ?? 0}" />
            <p>Name: <input name="Name" value="{user?.Name ?? ""}" /></p>
            <p>Email: <input name="Email" value="{user?.Email ?? ""}" /></p>
            <p>
                <button type="submit">Save</button>
                <a href="/users">Cancel</a>
            </p>
        </form>
    """;

    return Results.Content(html, "text/html");
});

app.MapPost("/user/save", async (HttpRequest request, IUserRepository repo) =>
{
    var form = await request.ReadFormAsync();
    int.TryParse(form["Id"], out int id);
    var name = form["Name"].ToString();
    var email = form["Email"].ToString();

    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
        return Results.BadRequest("Name and Email are required");

    var user = new User { Name = name, Email = email };

    if (id == 0)
        repo.Add(user);
    else
        repo.Update(id, user);

    return Results.Redirect("/users");
});

app.MapPost("/users/delete/{id}", (int id, IUserRepository repo) =>
{
    repo.Delete(id);
    return Results.Redirect("/users");
});

app.Run();

public interface IUserRepository
{
    IEnumerable<User> GetAll();
    User? GetById(int id);
    void Add(User user);
    void Delete(int id);
    void Update(int id, User updatedUser);
}

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class UserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<int, User> _users = new();
    private int _nextId = 1;

    public IEnumerable<User> GetAll() => _users.Values;
    public User? GetById(int id) => _users.TryGetValue(id, out var u) ? u : null;
    public void Add(User user)
    {
        user.Id = _nextId++;
        _users[user.Id] = user;
    }
    public void Delete(int id) => _users.TryRemove(id, out _);
    public void Update(int id, User updatedUser)
    {
        if (!_users.ContainsKey(id)) throw new Exception("User not found");
        updatedUser.Id = id;
        _users[id] = updatedUser;
    }
}
