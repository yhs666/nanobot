FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy csproj and restore as distinct layers
COPY NanoBot.csproj .
RUN dotnet restore

# Copy everything else and build
COPY . .
RUN dotnet publish -c Release -o out

# Build runtime image
FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app/out .

# Create nanobot user and directories
RUN useradd -m -u 1000 nanobot
USER nanobot
ENV HOME=/home/nanobot
RUN mkdir -p $HOME/.nanobot/workspace

# Expose port if needed (for web channels)
EXPOSE 8080

ENTRYPOINT ["dotnet", "nanobot.dll"]