## Install dotnet EF cli tool

```shell
dotnet tool install -g dotnet-ef
```

## Create migrations file

```shell
dotnet ef migrations add InitialCreate --project src/services/QuestionService/QuestionService.csproj --context QuestionDbContext --output-dir Data/Migrations
```

## Apply migration to database

```shell
dotnet ef migrations add <MigrationName> --project src/services/QuestionService/QuestionService.csproj --context QuestionDbContext --output-dir Data/Migrations
```