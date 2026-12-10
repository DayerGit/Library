# Электронная библиотека

Домашняя работа по дисциплине WEB технологии (вариант 3).
REST API для ведения каталога книг небольшой библиотеки.

## Что умеет

- Добавление, просмотр, изменение и удаление книг
- Поиск по названию и автору без учёта регистра
- Фильтрация по жанру и году, пагинация
- Выдача и возврат книг
- Авторизация по JWT, две роли с разными уровнями доступа
- Документация в Swagger

## Стек

- C# / ASP.NET Core Web API (.NET 8)
- SQLite + Dapper
- JWT
- Swagger (Swashbuckle)

Зависимости прописаны в `LibraryAPI.csproj` и подтягиваются сами.

## Запуск

Нужен .NET SDK 8.

```bash
git clone https://github.com/DayerGit/Library.git
cd Library
```

Базу создаём вручную. В корне проекта:

```bash
sqlite3 database.db ".read schema.sql"
```

Можно и через DB Browser for SQLite: создать `database.db` и выполнить `schema.sql`.

Ключ для JWT в репозитории не храним, задаём локально:

```bash
dotnet user-secrets set "Jwt:Key" "любая-длинная-строка-минимум-32-символа" --project LibraryAPI.csproj
dotnet run --project LibraryAPI.csproj --launch-profile http
```

Swagger: http://localhost:5027/swagger

## Роли

| Логин | Роль | Что можно |
|---|---|---|
| `defaultWorker` | Worker | Всё: книги и выдачи |
| `defaultUser` | Reader | Только смотреть книги |

Пользователи лежат в таблице `Users`, пароль хранится только в виде хеша (`PasswordHasher`). Скрипт создаёт роли, но не пользователей.

Получаем токен через `POST /api/auth/login`, в Swagger жмём **Authorize** и вставляем его.

## Методы

| Метод | Адрес | Что делает | Доступ |
|---|---|---|---|
| POST | `/api/auth/login` | Вход, получение токена | все |
| GET | `/api/books` | Список книг | Worker, Reader |
| GET | `/api/books/{id}` | Книга по ID | Worker, Reader |
| POST | `/api/books` | Добавить книгу | Worker |
| PUT | `/api/books/{id}` | Изменить книгу | Worker |
| DELETE | `/api/books/{id}` | Удалить книгу | Worker |
| GET | `/api/loans` | Список выдач | Worker |
| GET | `/api/loans/{id}` | Выдача по ID | Worker |
| POST | `/api/loans` | Выдать книгу | Worker |
| PATCH | `/api/loans/{id}` | Вернуть книгу | Worker |
| DELETE | `/api/loans/{id}` | Удалить запись о выдаче | Worker |

Параметры `GET /api/books`: `search`, `title`, `author`, `genre`, `year`, `page` (по умолчанию 1), `pageSize` (по умолчанию 10, максимум 100).

Параметры `GET /api/loans`: `bookId`, `returned`.

## Примеры запросов

Вместо `ТОКЕН` подставляем то, что вернул вход.

### Вход библиотекаря

```http
POST http://localhost:5027/api/auth/login
Content-Type: application/json

{ "username": "defaultWorker", "password": "ВАШ_ПАРОЛЬ" }
```

### Список книг с пагинацией

```http
GET http://localhost:5027/api/books?page=1&pageSize=10
Authorization: Bearer ТОКЕН
```

### Поиск по автору, фильтр по жанру и году

```http
GET http://localhost:5027/api/books?author=пушкин&genre=Классика&year=1833
Authorization: Bearer ТОКЕН
```

### Книга по ID

```http
GET http://localhost:5027/api/books/1
Authorization: Bearer ТОКЕН
```

### Добавить книгу (201)

```http
POST http://localhost:5027/api/books
Authorization: Bearer ТОКЕН
Content-Type: application/json

{ "title": "Пикник на обочине", "author": "Аркадий и Борис Стругацкие", "year": 1972, "genre": "Фантастика", "ISBN": "978-5-17-000000-1" }
```

### Некорректные данные (400)

```http
POST http://localhost:5027/api/books
Authorization: Bearer ТОКЕН
Content-Type: application/json

{ "title": "", "author": "Автор", "year": 3000, "genre": "Роман", "ISBN": "123" }
```

### Изменить книгу (подставьте ID добавленной)

```http
PUT http://localhost:5027/api/books/31
Authorization: Bearer ТОКЕН
Content-Type: application/json

{ "title": "Пикник на обочине", "author": "Стругацкие", "year": 1972, "genre": "Фантастика", "ISBN": "9785170000001" }
```

### Удалить книгу

```http
DELETE http://localhost:5027/api/books/31
Authorization: Bearer ТОКЕН
```

### Выдать книгу

```http
POST http://localhost:5027/api/loans
Authorization: Bearer ТОКЕН
Content-Type: application/json

{ "bookId": 1, "readerName": "Иванов Иван Иванович" }
```

### Невозвращённые книги

```http
GET http://localhost:5027/api/loans?returned=false
Authorization: Bearer ТОКЕН
```

### Вернуть книгу (подставьте ID выдачи)

```http
PATCH http://localhost:5027/api/loans/1
Authorization: Bearer ТОКЕН
Content-Type: application/json

{ "returned": true }
```

### Несуществующая книга (404)

```http
GET http://localhost:5027/api/books/999999
Authorization: Bearer ТОКЕН
```

## Проверка данных

- Все поля книги обязательны
- Год издания от 1900 до текущего
- ISBN из 10 или 13 цифр, дефисы и пробелы убираются при сохранении
- Два одинаковых ISBN добавить нельзя
- Выданную книгу нельзя выдать ещё раз
- Книгу с записями о выдачах нельзя удалить

Коды ответов: 200, 201, 204, 400, 401, 403, 404, 409.

## Структура

```
Controllers/   контроллеры (Auth, Books, Loans)
Books/         модели книг и работа с БД
Loans/         модели выдач и работа с БД
User/          пользователи и проверка паролей
schema.sql     структура БД
Program.cs     настройка приложения
```
