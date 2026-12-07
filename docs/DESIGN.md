# Nexus Keeper — проектирование

## Use Case диаграмма

```mermaid
flowchart LR
    U([Пользователь])
    subgraph S[Nexus Keeper — консольное приложение]
        UC1((Зарегистрироваться))
        UC2((Войти))
        UC3((Добавить доход / расход))
        UC4((Просмотреть историю операций))
        UC5((Поиск, фильтры, сортировка))
        UC6((Изменить / удалить операцию))
        UC7((Создать / изменить / удалить категорию))
        UC8((Посмотреть баланс))
        UC9((Сформировать отчёт за период))
        UC10((Прикрепить / открыть чек))
    end
    U --> UC1 & UC2 & UC3 & UC4 & UC6 & UC7 & UC8 & UC9 & UC10
    UC4 -. include .-> UC5
```

## ER-диаграмма

```mermaid
erDiagram
    USERS ||--o{ CATEGORIES : "создаёт"
    USERS ||--o{ TRANSACTIONS : "совершает"
    CATEGORIES ||--o{ TRANSACTIONS : "классифицирует"

    USERS {
        int Id PK
        string FullName
        string Email UK
        string PasswordHash
        datetime CreatedAt
    }
    CATEGORIES {
        int Id PK
        int UserId FK
        string Name
        string Type "Income | Expense"
    }
    TRANSACTIONS {
        int Id PK
        int UserId FK
        int CategoryId FK
        decimal Amount
        datetime Date
        string Description
        string ReceiptFileName
        string ReceiptStoredName
    }
```

Ограничения: `Users.Email` уникален; `Categories (UserId, Name, Type)` уникально; индекс `Transactions (UserId, Date)`.

### Нормализация (3НФ)

- **1НФ** — все атрибуты атомарны, у каждой таблицы есть первичный ключ.
- **2НФ** — первичные ключи простые (`Id`), частичных зависимостей нет.
- **3НФ** — транзитивных зависимостей нет: тип операции (доход/расход) зависит от категории и хранится только
  в `Categories.Type`, а не дублируется в `Transactions`.

## Архитектура

```mermaid
flowchart TB
    UI[ConsoleApp<br/>Spectre.Console: экраны] --> CORE[Core<br/>сервисы и бизнес-правила]
    CORE --> DATA[Data<br/>EF Core + репозитории]
    DATA --> DB[(SQLite-файл)]
    CORE --> FS[(Папка чеков)]
    UI -.-> M[Models]
    CORE -.-> M
    DATA -.-> M
    T[Tests<br/>xUnit + Moq] -.-> CORE & DATA
```

Слои зависят только «вниз»: интерфейс ничего не знает про базу данных, бизнес-правила не знают про консоль.

## ООП в проекте

| Принцип | Где применён |
|---|---|
| Инкапсуляция | сервисы скрывают репозитории и правила; `PasswordHasher` скрывает алгоритм хеширования; `ServiceScope` скрывает создание DbContext |
| Абстракция | интерфейсы `IAuthService`, `ITransactionService`, `IReportService`, `IRepository<T>`, `IReceiptStorage` |
| Наследование | `RepositoryBase<T>` → `UserRepository`, `CategoryRepository`, `TransactionRepository`; `Screen` → все экраны |
| Полиморфизм | экраны вызываются через единый `Screen.RunAsync()`; репозитории подменяются mock-объектами в тестах |

## Правила предметной области

- Тип операции определяется категорией; сумма всегда положительная, хранится с точностью до копеек.
- Баланс = сумма доходов − сумма расходов за всё время.
- Данные изолированы по пользователям: чужие категории и операции недоступны.
- Категорию с операциями нельзя удалить или сменить ей тип (иначе баланс изменится задним числом).
- Чек: jpg / jpeg / png / pdf, до 5 МБ; файл копируется в папку приложения под случайным именем.

## Обработка ошибок и ввода

- Ввод проверяется сразу при вводе (даты, суммы, email, длина текста) — некорректное значение не принимается.
- Правила проверяются повторно в сервисах: нарушение → `BusinessRuleException` с понятным текстом.
- Непредвиденные исключения перехватывает `ErrorGuard`: пользователь видит короткое сообщение, подробности пишутся в журнал (Serilog).

## План коммитов (для истории Git)

1. `Initial project setup` — решение и пустые проекты
2. `Add domain models`
3. `Add AppDbContext and entity configuration`
4. `Implement repositories`
5. `Add authentication service with password hashing`
6. `Add category service`
7. `Add transaction service with search, filter, sort and paging`
8. `Add report and balance service`
9. `Add receipt storage`
10. `Add console input helpers`
11. `Add auth and home screens`
12. `Add operations screen`
13. `Add categories and reports screens`
14. `Add repository and service tests`
15. `Update README documentation`
