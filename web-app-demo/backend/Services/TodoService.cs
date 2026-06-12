using BackendApi.Data;
using BackendApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BackendApi.Services;

public interface ITodoService
{
    Task<List<TodoItemDto>> GetUserTodosAsync(Guid userId);
    Task<TodoItemDto?> GetTodoByIdAsync(Guid id, Guid userId);
    Task<TodoItemDto> CreateTodoAsync(Guid userId, CreateTodoItemRequest request);
    Task<TodoItemDto?> UpdateTodoAsync(Guid id, Guid userId, UpdateTodoItemRequest request);
    Task<bool> DeleteTodoAsync(Guid id, Guid userId);
}

public class TodoService : ITodoService
{
    private readonly AppDbContext _dbContext;

    public TodoService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<TodoItemDto>> GetUserTodosAsync(Guid userId)
    {
        return await _dbContext.TodoItems
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TodoItemDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                IsCompleted = t.IsCompleted,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            })
            .ToListAsync();
    }

    public async Task<TodoItemDto?> GetTodoByIdAsync(Guid id, Guid userId)
    {
        var todo = await _dbContext.TodoItems
            .Where(t => t.Id == id && t.UserId == userId)
            .FirstOrDefaultAsync();

        if (todo == null)
            return null;

        return new TodoItemDto
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt
        };
    }

    public async Task<TodoItemDto> CreateTodoAsync(Guid userId, CreateTodoItemRequest request)
    {
        var todoItem = new TodoItem
        {
            UserId = userId,
            Title = request.Title,
            Description = request.Description,
            IsCompleted = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _dbContext.TodoItems.Add(todoItem);
        await _dbContext.SaveChangesAsync();

        return new TodoItemDto
        {
            Id = todoItem.Id,
            Title = todoItem.Title,
            Description = todoItem.Description,
            IsCompleted = todoItem.IsCompleted,
            CreatedAt = todoItem.CreatedAt,
            UpdatedAt = todoItem.UpdatedAt
        };
    }

    public async Task<TodoItemDto?> UpdateTodoAsync(Guid id, Guid userId, UpdateTodoItemRequest request)
    {
        var todo = await _dbContext.TodoItems
            .Where(t => t.Id == id && t.UserId == userId)
            .FirstOrDefaultAsync();

        if (todo == null)
            return null;

        todo.Title = request.Title;
        todo.Description = request.Description;
        todo.IsCompleted = request.IsCompleted;
        todo.UpdatedAt = DateTime.UtcNow;

        _dbContext.TodoItems.Update(todo);
        await _dbContext.SaveChangesAsync();

        return new TodoItemDto
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt
        };
    }

    public async Task<bool> DeleteTodoAsync(Guid id, Guid userId)
    {
        var todo = await _dbContext.TodoItems
            .Where(t => t.Id == id && t.UserId == userId)
            .FirstOrDefaultAsync();

        if (todo == null)
            return false;

        _dbContext.TodoItems.Remove(todo);
        await _dbContext.SaveChangesAsync();

        return true;
    }
}
