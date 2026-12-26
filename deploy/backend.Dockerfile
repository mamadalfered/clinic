# ============================================================================
#  Backend Dockerfile — build چندمرحله‌ای
#  context باید «ریشهٔ مخزن» باشد:
#    docker build -f deploy/backend.Dockerfile -t template-api .
# ============================================================================

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# ابتدا فقط فایل‌های پروژه را کپی می‌کنیم تا کش restore با تغییر کد باطل نشود.
COPY backend/Directory.Build.props backend/NuGet.config ./
COPY backend/1.Core/Template.Core/Template.Core.csproj 1.Core/Template.Core/
COPY backend/2.Application/Template.Application/Template.Application.csproj 2.Application/Template.Application/
COPY backend/3.Infrastructure/Template.Infrastructure/Template.Infrastructure.csproj 3.Infrastructure/Template.Infrastructure/
COPY backend/4.EndPoints/Template.API/Template.API.csproj 4.EndPoints/Template.API/
RUN dotnet restore 4.EndPoints/Template.API/Template.API.csproj

COPY backend/ .
RUN dotnet publish 4.EndPoints/Template.API/Template.API.csproj \
    --configuration Release \
    --no-restore \
    --output /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# کاربر غیر root (تصاویر رسمی .NET 8 کاربر app دارند)
USER $APP_UID

COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

ENTRYPOINT ["dotnet", "Template.API.dll"]
