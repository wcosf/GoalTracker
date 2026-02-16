# GoalTracker

## 📋 Содержание

- [О проекте](#о-проекте)
- [Ключевые возможности](#ключевые-возможности)
- [Архитектура](#архитектура)
- [Технологический стек](#технологический-стек)
- [Запуск через Docker](#запуск-через-docker)
- [Примеры работы API](#примеры-работы-api)
- [API Endpoints](#api-endpoints)
  - [Goals (Цели)](#goals-цели)
  - [Tasks (Задачи)](#tasks-задачи)
- [Модели данных](#модели-данных)
  - [CreateGoalsRequest](#creategoalsrequest)
  - [UpdateGoalRequest](#updategoalrequest)
  - [GoalResponse](#goalresponse)
  - [CreateTaskRequest](#createtaskrequest)
  - [UpdateTaskRequest](#updatetaskrequest)
  - [UpdateTaskStatusRequest](#updatetaskstatusrequest)
  - [TaskResponse](#taskresponse)
  - [TaskShortResponse](#taskshortresponse)

GoalTracker - это веб-сервис для управления долгосрочными целями и ежедневными задачами с отслеживанием прогресса.

## ✨ Ключевые возможности
-  **Управление целями** - создание, редактирование, удаление целей
-  **Управление задачами** - независимые задачи или привязанные к целям
-  **Автоматический расчет прогресса** - статус цели зависит от статусов задач
-  **Валидация бизнес-правил** - контроль дедлайнов, статусов
-  **Мягкое удаление** - данные помечаются как удаленные, но не удаляются физически

## 🏗️ Архитектура
- **GoalTracker.API** - входная точка, обработка HTTP-запросов, маппинг в DTO
- **GoalTracker.Core** - реализация сущностей (Task, Goal), бизнес-логика, интерфейсы
- **GoalTracker.Infrastructure** - работа с базой данных PostgreSQL, миграции, репозитории
- **GoalTracker.Tests** - модульные тесты (xUnit + Moq)

## 🛠️ Технологический стек
.NET 10, ASP.NET Core Web API, Entity Framework Core, PostgreSQL, Docker + Docker Compose, Swagger, xUnit + Moq

## 🚀 Запуск через Docker

```bash
# 1. Перейти в директорию проекта
cd GoalTracker

# 2. Запустить контейнеры
docker-compose up -d

# 3. Проверить статус контейнеров
docker-compose ps
```

## Доступные сервисы
- API http://localhost:8080
- Swagger UI http://localhost:8080/swagger

## 📸 Примеры работы API

![Swagger UI](screenshots/swagger-main.png)
*Интерактивная документация API - все доступные endpoints*

| | |
|:---:|:---:|
| ![Список целей](screenshots/swagger-get-goals.png) | ![Создание цели](screenshots/swagger-post-goals.png) |
| *Получение списка всех целей с прогрессом* | *Создание новой цели* |
| ![Задачи цели](screenshots/swagger-goal-tasks.png) | ![Создание задачи](screenshots/swagger-post-task-with-goal.png) |
| *Просмотр цели вместе с привязанными задачами* | *Создание задачи с привязкой к цели* |
| ![Обновление статуса](screenshots/swagger-patch-status.png) | ![Мягкое удаление](screenshots/swagger-delete-goal.png) |
| *Изменение статуса задачи* | *Мягкое удаление цели* |

## 📚 API Endpoints

### 🎯 Goals (Цели)

| Метод | Endpoint | Описание | Тело запроса | Ответ |
|-------|----------|----------|--------------|--------|
| **GET** | `/api/goals` | Получить все цели | - | `200 OK` + массив `GoalResponse` |
| **GET** | `/api/goals/{id}` | Получить цель по ID | - | `200 OK` + `GoalResponse` / `404 Not Found` |
| **POST** | `/api/goals` | Создать новую цель | `CreateGoalsRequest` | `201 Created` + `GoalResponse` / `400 Bad Request` |
| **PUT** | `/api/goals/{id}` | Обновить цель | `UpdateGoalRequest` | `204 No Content` / `400 Bad Request` / `404 Not Found` |
| **DELETE** | `/api/goals/{id}` | Удалить цель (soft delete) | - | `204 No Content` / `404 Not Found` |
| **GET** | `/api/goals/{id}/tasks` | Получить задачи цели | - | `200 OK` + массив `TaskResponse` / `404 Not Found` |

### 📝 Tasks (Задачи)

| Метод | Endpoint | Описание | Тело запроса | Ответ |
|-------|----------|----------|--------------|--------|
| **GET** | `/api/tasks` | Получить все задачи | - | `200 OK` + массив `TaskResponse` |
| **GET** | `/api/tasks/{id}` | Получить задачу по ID | - | `200 OK` + `TaskResponse` / `404 Not Found` |
| **POST** | `/api/tasks` | Создать новую задачу | `CreateTaskRequest` | `201 Created` + `TaskResponse` / `400 Bad Request` |
| **PUT** | `/api/tasks/{id}` | Обновить задачу | `UpdateTaskRequest` | `204 No Content` / `400 Bad Request` / `404 Not Found` |
| **PATCH** | `/api/tasks/{id}/status` | Обновить статус задачи | `UpdateTaskStatusRequest` | `204 No Content` / `400 Bad Request` / `404 Not Found` |
| **DELETE** | `/api/tasks/{id}` | Удалить задачу (soft delete) | - | `204 No Content` / `404 Not Found` |
| **GET** | `/api/tasks/goal/{goalId}` | Получить задачи по ID цели | - | `200 OK` + массив `TaskResponse` |

---

## 📦 Модели данных

### CreateGoalsRequest

| Поле | Тип | Обязательное | Описание |
|------|-----|--------------|----------|
| `title` | string | ✅ | Название цели |
| `description` | string | ❌ | Описание цели |
| `deadline` | datetime | ✅ | Крайний срок (не может быть в прошлом) |

### UpdateGoalRequest

| Поле | Тип | Обязательное | Описание |
|------|-----|--------------|----------|
| `title` | string | ❌ | Новое название |
| `description` | string | ❌ | Новое описание |
| `deadline` | datetime | ❌ | Новый дедлайн |

### GoalResponse

| Поле | Тип | Описание |
|------|-----|----------|
| `id` | guid | Уникальный идентификатор |
| `title` | string | Название цели |
| `description` | string | Описание |
| `status` | enum | Статус (0-NotStarted, 1-InProgress, 2-Completed, 3-Canceled, 4-Fail, 5-Deleted) |
| `progress` | double | Прогресс в процентах (0-100) |
| `deadline` | datetime | Крайний срок |
| `createdAt` | datetime | Дата создания |
| `tasks` | array | Список связанных задач (TaskShortResponse) |
| `totalTasks` | int | Общее количество задач |
| `completedTasks` | int | Количество выполненных задач |

### CreateTaskRequest

| Поле | Тип | Обязательное | Описание |
|------|-----|--------------|----------|
| `title` | string | ✅ | Название задачи |
| `description` | string | ❌ | Описание задачи |
| `deadline` | datetime | ✅ | Крайний срок |
| `goalId` | guid | ❌ | ID цели (null для независимой задачи) |

### UpdateTaskRequest

| Поле | Тип | Обязательное | Описание |
|------|-----|--------------|----------|
| `title` | string | ❌ | Новое название |
| `description` | string | ❌ | Новое описание |
| `deadline` | datetime | ❌ | Новый дедлайн |
| `goalId` | guid | ❌ | Новый ID цели (null для отвязки) |

### UpdateTaskStatusRequest

| Поле | Тип | Обязательное | Описание |
|------|-----|--------------|----------|
| `status` | enum | ✅ | Новый статус (0-NotStarted, 1-InProgress, 2-Completed, 3-Canceled, 4-Fail, 5-Deleted) |

### TaskResponse

| Поле | Тип | Описание |
|------|-----|----------|
| `id` | guid | Уникальный идентификатор |
| `title` | string | Название задачи |
| `description` | string | Описание |
| `status` | enum | Статус задачи |
| `deadline` | datetime | Крайний срок |
| `createdAt` | datetime | Дата создания |
| `goalId` | guid | ID связанной цели (null если независимая) |
| `goalTitle` | string | Название связанной цели |

### TaskShortResponse

| Поле | Тип | Описание |
|------|-----|----------|
| `id` | guid | Уникальный идентификатор |
| `title` | string | Название задачи |
| `status` | enum | Статус задачи |
| `deadline` | datetime | Крайний срок |

