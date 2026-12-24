FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/BackendWorker/BackendWorker.csproj", "src/BackendWorker/"]
RUN dotnet restore "src/BackendWorker/BackendWorker.csproj"
COPY src/BackendWorker/ src/BackendWorker/
RUN dotnet publish "src/BackendWorker/BackendWorker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BackendWorker.dll"]