# Copy to backend/Dockerfile. Replace ProjectName with the AssemblyName set in Presentation.csproj,
# and match both image tags to the project's target framework.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
# Only for projects that store uploads on local disk: create the directory for the non-root user.
RUN install -d -o "$APP_UID" -m 0700 /var/lib/app/uploads
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Project files are copied first so the restore layer is reused while only source changes.
COPY ["src/Presentation/Presentation.csproj", "src/Presentation/"]
COPY ["src/Application/Application.csproj", "src/Application/"]
COPY ["src/Domain/Domain.csproj", "src/Domain/"]
COPY ["src/Infrastructure/Infrastructure.csproj", "src/Infrastructure/"]
RUN dotnet restore "src/Presentation/Presentation.csproj"
COPY . .
WORKDIR /src/src/Presentation
RUN dotnet build Presentation.csproj -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish Presentation.csproj -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProjectName.dll"]
