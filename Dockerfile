FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/FIAP.Hackaton.ONG.DonationWorker.Domain/FIAP.Hackaton.ONG.DonationWorker.Domain.csproj src/FIAP.Hackaton.ONG.DonationWorker.Domain/
COPY src/FIAP.Hackaton.ONG.DonationWorker.Application/FIAP.Hackaton.ONG.DonationWorker.Application.csproj src/FIAP.Hackaton.ONG.DonationWorker.Application/
COPY src/FIAP.Hackaton.ONG.DonationWorker.Infrastructure/FIAP.Hackaton.ONG.DonationWorker.Infrastructure.csproj src/FIAP.Hackaton.ONG.DonationWorker.Infrastructure/
COPY src/FIAP.Hackaton.ONG.DonationWorker.Worker/FIAP.Hackaton.ONG.DonationWorker.Worker.csproj src/FIAP.Hackaton.ONG.DonationWorker.Worker/
RUN dotnet restore src/FIAP.Hackaton.ONG.DonationWorker.Worker/FIAP.Hackaton.ONG.DonationWorker.Worker.csproj

COPY src/ src/
RUN dotnet publish src/FIAP.Hackaton.ONG.DonationWorker.Worker/FIAP.Hackaton.ONG.DonationWorker.Worker.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0
ENTRYPOINT ["dotnet", "FIAP.Hackaton.ONG.DonationWorker.Worker.dll"]
