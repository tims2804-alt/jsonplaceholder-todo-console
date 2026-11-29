#nullable enable
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using TodoApiConsole;

using HttpClient client = new()
{
    BaseAddress = new Uri("https://jsonplaceholder.typicode.com/"),
    Timeout = TimeSpan.FromSeconds(15)
};

int userId = ReadId("Введите ID пользователя: ");
List<Todo> localTodos = new();
Dictionary<int, bool> changedStatuses = new();
HashSet<int> deletedIds = new();
int nextLocalId = 201;

while (true)
{
    Console.WriteLine("\n1. Показать задачи пользователя");
    Console.WriteLine("2. Найти задачу по ID");
    Console.WriteLine("3. Создать задачу");
    Console.WriteLine("4. Изменить статус задачи");
    Console.WriteLine("5. Удалить задачу");
    Console.WriteLine("0. Выход");
    Console.Write("Выберите действие: ");

    string? choice = Console.ReadLine();
    if (choice == "0") break;

    try
    {
        switch (choice)
        {
            case "1":
                using (HttpResponseMessage response = await client.GetAsync($"todos?userId={userId}"))
                {
                    response.EnsureSuccessStatusCode();
                    List<Todo> todos = await response.Content.ReadFromJsonAsync<List<Todo>>() ?? new();
                    todos.RemoveAll(todo => deletedIds.Contains(todo.Id));
                    foreach (Todo todo in todos)
                        if (changedStatuses.TryGetValue(todo.Id, out bool status)) todo.Completed = status;
                    todos.AddRange(localTodos);
                    if (todos.Count == 0) Console.WriteLine("Задачи не найдены.");
                    foreach (Todo todo in todos) PrintTodo(todo);
                }
                break;

            case "2":
                int findId = ReadId("ID задачи: ");
                Todo? local = localTodos.Find(todo => todo.Id == findId);
                if (local != null) { PrintTodo(local); break; }
                if (deletedIds.Contains(findId)) { Console.WriteLine("Задача не найдена."); break; }
                using (HttpResponseMessage response = await client.GetAsync($"todos/{findId}"))
                {
                    response.EnsureSuccessStatusCode();
                    Todo? todo = await response.Content.ReadFromJsonAsync<Todo>();
                    if (todo != null && changedStatuses.TryGetValue(todo.Id, out bool status))
                        todo.Completed = status;
                    if (todo == null || todo.Id == 0) Console.WriteLine("Задача не найдена.");
                    else PrintTodo(todo);
                }
                break;

            case "3":
                Console.Write("Название новой задачи: ");
                string title = Console.ReadLine() ?? "";
                if (string.IsNullOrWhiteSpace(title))
                {
                    Console.WriteLine("Название не может быть пустым.");
                    break;
                }
                var newTodo = new Todo { UserId = userId, Title = title, Completed = false };
                using (HttpResponseMessage response = await client.PostAsJsonAsync("todos", newTodo))
                {
                    response.EnsureSuccessStatusCode();
                    Todo? created = await response.Content.ReadFromJsonAsync<Todo>();
                    if (created != null)
                    {
                        created.Id = nextLocalId++;
                        localTodos.Add(created);
                    }
                    Console.WriteLine("Задача создана (ответ тестового сервиса):");
                    if (created != null) PrintTodo(created);
                }
                break;

            case "4":
                int updateId = ReadId("ID задачи: ");
                bool completed = ReadStatus();
                Todo? localToUpdate = localTodos.Find(todo => todo.Id == updateId);
                if (localToUpdate != null)
                {
                    localToUpdate.Completed = completed;
                    Console.WriteLine("Статус локальной задачи изменён.");
                    break;
                }
                using (var request = new HttpRequestMessage(HttpMethod.Patch, $"todos/{updateId}"))
                {
                    request.Content = JsonContent.Create(new { completed });
                    using HttpResponseMessage response = await client.SendAsync(request);
                    response.EnsureSuccessStatusCode();
                    changedStatuses[updateId] = completed;
                    deletedIds.Remove(updateId);
                    Console.WriteLine("Статус изменён (ответ тестового сервиса).");
                }
                break;

            case "5":
                int deleteId = ReadId("ID задачи: ");
                if (localTodos.RemoveAll(todo => todo.Id == deleteId) > 0)
                {
                    Console.WriteLine("Локальная задача удалена.");
                    break;
                }
                using (HttpResponseMessage response = await client.DeleteAsync($"todos/{deleteId}"))
                {
                    response.EnsureSuccessStatusCode();
                    deletedIds.Add(deleteId);
                    changedStatuses.Remove(deleteId);
                    Console.WriteLine("Задача удалена (ответ тестового сервиса).");
                }
                break;

            default:
                Console.WriteLine("Такого пункта меню нет.");
                break;
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Ошибка HTTP: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Время ожидания ответа истекло.");
    }
    catch (JsonException)
    {
        Console.WriteLine("Сервис вернул некорректный JSON.");
    }
}

static int ReadId(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        if (int.TryParse(Console.ReadLine(), out int id) && id > 0) return id;
        Console.WriteLine("Введите положительное целое число.");
    }
}

static bool ReadStatus()
{
    while (true)
    {
        Console.Write("Новый статус (1 — выполнена, 0 — не выполнена): ");
        string? value = Console.ReadLine();
        if (value == "1") return true;
        if (value == "0") return false;
        Console.WriteLine("Введите 1 или 0.");
    }
}

static void PrintTodo(Todo todo)
{
    Console.WriteLine($"ID: {todo.Id} | {todo.Title} | Статус: {(todo.Completed ? "выполнена" : "не выполнена")}");
}
