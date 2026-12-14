# Build stage: restore and publish with the full .NET SDK image [3]
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the project file first so the restore layer is cached until packages change
COPY RaceDay.Web.csproj ./
RUN dotnet restore

COPY . ./
RUN dotnet publish RaceDay.Web.csproj -c Release -o /app/publish --no-restore

# Runtime stage: smaller ASP.NET Core runtime image, no SDK
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./

# The API runs on the host machine, so the container reaches it through host.docker.internal
ENV ASPNETCORE_URLS=http://+:8080
ENV ApiBaseUrl=http://host.docker.internal:5298
ENV ApiPublicUrl=http://localhost:5298

EXPOSE 8080

# Run as the non-root user that ships with the .NET images
USER $APP_UID

ENTRYPOINT ["dotnet", "RaceDay.Web.dll"]
