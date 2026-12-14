# Builds the frontend image. Build from the repository root:
# docker build -t bookkeeper-web -f BookKeeper.Web/Dockerfile .

# Build stage: the SDK image compiles and publishes the frontend. The result is static files, because the app runs in the browser.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish BookKeeper.Web/BookKeeper.Web.csproj -c Release -o /app/publish

# Runtime stage: nginx sends the files to the browser on port 80. No .NET is needed for that.
FROM nginx:alpine
COPY BookKeeper.Web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
