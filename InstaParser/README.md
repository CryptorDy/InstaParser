# InstaParser

## Запуск приложения с использованием Docker

### Предварительные требования
- Docker
- Docker Compose

### Запуск приложения
1. Клонируйте репозиторий
2. Перейдите в директорию проекта
3. Запустите приложение с помощью Docker Compose:

```bash
docker-compose up -d
```

Приложение будет доступно по адресу http://localhost:5085

Swagger UI: http://localhost:5085/swagger

### Остановка приложения

```bash
docker-compose down
```

Для удаления всех данных (включая базу данных):
```bash
docker-compose down -v
```

## Запуск без Docker

Для запуска приложения без Docker:

1. Убедитесь, что у вас установлен .NET 8.0 SDK
2. Настройте подключение к PostgreSQL в файле appsettings.json
3. Запустите приложение:

```bash
dotnet run
``` 