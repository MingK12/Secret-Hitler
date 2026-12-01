FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SecretHitler.slnx ./
COPY SecretHitler.Domain/SecretHitler.Domain.csproj SecretHitler.Domain/
COPY SecretHitler.Application/SecretHitler.Application.csproj SecretHitler.Application/
COPY SecretHitler.Infrastructure/SecretHitler.Infrastructure.csproj SecretHitler.Infrastructure/
COPY SecretHitler.Web/SecretHitler.Web.csproj SecretHitler.Web/
RUN dotnet restore SecretHitler.Web/SecretHitler.Web.csproj

COPY . .
RUN dotnet publish SecretHitler.Web/SecretHitler.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_GCConserveMemory=9
ENV PORT=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SecretHitler.Web.dll"]
