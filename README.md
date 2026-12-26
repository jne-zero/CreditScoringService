
CreditScoringService — Сервис динамического кредитного скоринга

1. Назначение сервиса

CreditScoringService — это REST API для автоматической оценки кредитоспособности заёмщиков и расчёта параметров кредита.

2. Решаемая задача и аудитория

• Задача: ускорение проверки кредитных заявок по доходам, долговой нагрузке (DTI), стажу и стоимости залога.
• Аудитория: банковские системы обработки заявок, фронтенд-разработчики и кредитные аналитики.

3. Основные функции API

• GET / — проверка доступности и статуса работы микросервиса.
• GET /api/Scoring/applications — возврат списка всех заявок, обработанных в текущей сессии.
• POST /api/Scoring/calculate — скоринговый расчёт по заявке (ApplicationRequest): проверка стоп-факторов, запрос стоимости залога у внешнего сервиса, расчёт балла, ставки и суммы.

4. Архитектура и технологии

• Стек: .NET 8.0, C#, ASP.NET Core Web API.
• Интеграция: HTTP-запросы к сервису оценки залога через IHttpClientFactory.
• Документация: OpenAPI 3.0 и Swagger UI (Swashbuckle.AspNetCore).
• Хранение и хостинг: оперативная память (in-memory), контейнеры Docker в облаке Amvera.

5. Развёртывание и запуск

Локально

1. Установите .NET 8.0 SDK.
2. Склонируйте проект и перейдите в его папку:
	• Команда: git clone https://github.com
	• Переход: cd CreditScoringService
3. Укажите URL сервиса залога в appsettings.json (ключ CollateralServiceUrl) и выполните dotnet run.
4. Интерфейс Swagger откроется по адресу [http]://localhost:8080/swagger.

В облаке Amvera

1. Подключите GitHub-репозиторий к проекту Amvera (порт контейнера 8080).
2. Добавьте переменную окружения CollateralServiceUrl со значением [https]://collateralvaluation-nezero.msk1.amvera.tech.
3. Документация Swagger UI доступна по адресу: [https]://creditscoring-nezero.msk1.amvera.tech/swagger/index.html
