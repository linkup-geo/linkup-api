# LinkUp API

Серверна частина крос-платформної соціальної мережі **LinkUp**, розроблена для створення, відображення та аналізу геолокаційних публікацій.

Проект побудований на **ASP.NET Core** з використанням **Clean Architecture** та бази даних **PostgreSQL** з розширенням **PostGIS**.

## Основний функціонал

- **Автентифікація:** JWT (Access/Refresh Tokens), вхід через Google OAuth 2.0.
- **Соціальна мережа:** Створення публікацій з геомітками, коментарі, реакції, підписки.
- **Карта та Геоаналітика:**
  - Теплові карти активності користувачів.
  - Пошук публікацій у заданому радіусі.
  - Побудова маршрутів подорожей користувача.

## Технологічний стек

- **Ядро:** .NET 10, ASP.NET Core Minimal API
- **Архітектура:** Clean Architecture (Domain, Application, Infrastructure, Web)
- **База даних:** PostgreSQL + PostGIS (геопросторові дані)
- **ORM:** Entity Framework Core
- **External Services:** Cloudinary (зображення), LocationIQ (геокодування)

## Налаштування та Запуск

### 1. Запуск через Docker Compose

Найпростіший спосіб: потрібен лише Docker.

```bash
cp .env.example .env   # заповніть значення
docker compose up --build
```

API буде доступне на `http://localhost:5000`, перевірка стану: `GET /health`. Міграції застосовуються під час запуску.

Для запуску без Docker потрібні [.NET 10 SDK](https://dotnet.microsoft.com/download) та [PostgreSQL](https://www.postgresql.org/download/) з розширенням [PostGIS](https://postgis.net/install/).

### 2. Конфігурація (appsettings.json)

Проект використовує зовнішні сервіси для збереження фото та роботи з картами. Оскільки секретні ключі не зберігаються в репозиторії, вам необхідно створити файл конфігурації.

1.  Перейдіть у папку проекту `src/Web/`.
2.  Створіть файл `appsettings.json`.
3.  Заповніть його вашими даними, використовуючи шаблон нижче:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=LinkUpDb;Username=postgres;Password=YOUR_DB_PASSWORD"
  },
  "Jwt": {
    "AccessToken": {
      "Key": "REPLACE_WITH_A_SECRET_OF_AT_LEAST_32_CHARACTERS",
      "ExpireMinutes": 60
    },
    "RefreshToken": {
      "ExpireDays": 30
    },
    "VerificationToken": {
      "ExpireMinutes": 60,
      "CooldownSeconds": 30
    },
    "Issuer": "LinkUp",
    "Audience": "LinkUpClient"
  },
  "Authentication": {
    "Google": {
      "ClientId": "YOUR_GOOGLE_CLIENT_ID",
      "ClientSecret": "YOUR_GOOGLE_CLIENT_SECRET"
    }
  },
  "SmtpSettings": {
    "Server": "smtp.gmail.com",
    "Port": 587,
    "SenderName": "LinkUpApp",
    "SenderEmail": "your-email@gmail.com",
    "Username": "your-email@gmail.com",
    "Password": "YOUR_APP_SPECIFIC_PASSWORD",
    "UseSsl": true
  },
  "Client": {
    "Url": "http://localhost:3000"
  },
  "UiServer": {
    "Secret": "THE_SAME_VALUE_AS_API_PROXY_SECRET_IN_LINKUP_UI"
  },
  "Cloudinary": {
    "CloudName": "YOUR_CLOUDINARY_NAME",
    "ApiKey": "YOUR_CLOUDINARY_API_KEY",
    "ApiSecret": "YOUR_CLOUDINARY_API_SECRET"
  },
  "LocationIQ": {
    "ApiKey": "YOUR_LOCATIONIQ_API_KEY"
  },
  "PostOptions": {
    "TopPostsRangeDays": 40
  }
}
```

> **Де взяти ключі?**
>
> - **GoogleAuth:** [Google Cloud Console](https://console.cloud.google.com/) (OAuth 2.0 Credentials).
> - **Cloudinary:** Зареєструйтесь на [Cloudinary](https://cloudinary.com/) (безкоштовно) для зберігання картинок.
> - **LocationIQ:** Отримайте токен на [LocationIQ](https://locationiq.com/) (безкоштовний тір) для геокодування адрес.
> - **SmtpSettings:** Для Gmail використовуйте "App Password" (пароль додатка), якщо у вас увімкнена 2FA.

Замість файлу ті самі значення можна передати змінними оточення (`Jwt__AccessToken__Key=...`). Застосунок перевіряє конфігурацію під час запуску.

### 3. База даних

Створіть порожню базу даних. У середовищі Development API саме застосовує міграції під час запуску (параметр `Database:MigrateOnStartup`). Щоб застосувати їх вручну:

```bash
dotnet tool install --global dotnet-ef --version "10.*"
dotnet ef database update -p src/Infrastructure -s src/Web --connection "Host=localhost;Database=LinkUpDb;Username=postgres;Password=YOUR_DB_PASSWORD"
```

### 4. Запуск сервера

```bash
dotnet watch run --project src/Web --launch-profile http
```

API: `http://localhost:5000`, документація (лише в Development): `/scalar/v1`.

### 5. Тести

```bash
dotnet test
```

Тести, яким потрібна справжня база, запускаються, якщо задано `LINKUP_TEST_DB` (рядок підключення до PostGIS).

### Запуск за reverse proxy

Поза середовищем Development API враховує заголовки `X-Forwarded-For` і `X-Forwarded-Proto` лише від довірених проксі. За замовчуванням довіра є тільки до loopback, інакше клієнт міг би підробити свою IP-адресу й обійти обмеження кількості запитів. Якщо проксі стоїть на іншій адресі (зокрема в іншому контейнері), вкажіть його в необов'язковій секції `ForwardedHeaders`:

```json
"ForwardedHeaders": {
  "KnownProxies": [ "10.0.0.5" ],
  "KnownNetworks": [ "172.18.0.0/16" ]
}
```

Або через змінні оточення: `ForwardedHeaders__KnownProxies__0=10.0.0.5`, `ForwardedHeaders__KnownNetworks__0=172.18.0.0/16`. Без цього всі клієнти за проксі матимуть одну адресу й спільний ліміт запитів.
