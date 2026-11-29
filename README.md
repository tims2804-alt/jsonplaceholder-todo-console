# Практическая работа №2 — задачи JSONPlaceholder

Консольная программа на C# для работы с задачами пользователей через `https://jsonplaceholder.typicode.com`.

## Запуск

Откройте `TodoApiConsole.sln` в Visual Studio и запустите проект или выполните команду:

```powershell
dotnet run --project TodoApiConsole/TodoApiConsole.csproj
```

Нужны .NET 10 SDK и доступ к интернету. В начале введите положительный ID пользователя. Затем выбирайте действие от 0 до 5.

Программа использует `HttpClient`, `System.Net.Http.Json` и `async/await`. JSONPlaceholder не сохраняет изменения на сервере, поэтому программа запоминает созданные задачи, изменённые статусы и удаления до выхода. После повторного запуска эти изменения исчезнут.
