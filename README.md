# Syntax

API на ASP.NET Core с базой данных PostgreSQL, запускается через Docker Compose.

## Требования

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (должен быть запущен)
- Git

Устанавливать .NET или PostgreSQL не нужно.

## Запуск

1. Склонируйте репозиторий и перейдите в папку проекта:

   ```
   git clone <repository-url>
   cd Syntax
   ```

2. Создайте файл `.env` из шаблона:

   ```
   cp .env-examples .env
   ```

   В Windows PowerShell: `copy .env-examples .env`

   При желании измените пароли и порты в `.env`.

3. Соберите и запустите всё:

   ```
   docker compose up --build
   ```

   Первый запуск занимает несколько минут. Таблицы в базе данных создаются автоматически при старте API.

4. API доступен по адресу `http://localhost:5000`.

## Быстрая проверка

```
curl -X POST http://localhost:5000/tags/new -H "Content-Type: application/json" -d '{"name":"test"}'
curl http://localhost:5000/tags
```

В Windows PowerShell используйте `curl.exe` вместо `curl` и экранируйте кавычки: `-d "{\"name\":\"test\"}"`.

## Остановка

```
docker compose down
```

Чтобы заодно удалить данные базы:

```
docker compose down -v
```

## Если что-то не работает

- **Порт уже занят:** измените `API_PORT` или `POSTGRES_PORT` в `.env` и снова выполните `docker compose up --build`.
- **Изменили данные для базы в `.env`:** они применяются только к новой базе, поэтому сначала выполните `docker compose down -v`.
- **Посмотреть причину ошибки:** `docker compose logs server` или `docker compose logs postgres`.
