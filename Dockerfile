# syntax=docker/dockerfile:1
# One image: the React app is built and served as static files by the .NET API.

FROM node:22-alpine AS frontend
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/global.json backend/Directory.Build.props backend/Directory.Packages.props backend/NuGet.Config ./
COPY backend/src/WhatTheFact.Api/WhatTheFact.Api.csproj src/WhatTheFact.Api/
COPY backend/src/WhatTheFact.Data/WhatTheFact.Data.csproj src/WhatTheFact.Data/
COPY backend/src/WhatTheFact.Data.Migrations.PostgreSql/WhatTheFact.Data.Migrations.PostgreSql.csproj src/WhatTheFact.Data.Migrations.PostgreSql/
RUN dotnet restore src/WhatTheFact.Api/WhatTheFact.Api.csproj
COPY backend/src/ src/
RUN dotnet publish src/WhatTheFact.Api/WhatTheFact.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist ./wwwroot
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Database__Provider=PostgreSql
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "WhatTheFact.Api.dll"]
