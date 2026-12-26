# ============================================================================
#  Frontend Dockerfile — build با Node، سرو با Nginx
#  context باید «ریشهٔ مخزن» باشد:
#    docker build -f deploy/front.Dockerfile -t template-web .
# ============================================================================

FROM node:24-alpine AS build
WORKDIR /app

COPY front/package.json front/package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY front/ .
# آدرس API همان مسیر نسبی است؛ Nginx آن را به سرویس api پروکسی می‌کند.
ARG VITE_API_URL=/api
ENV VITE_API_URL=$VITE_API_URL
RUN npm run build

FROM nginx:1.27-alpine AS runtime
COPY --from=build /app/dist /usr/share/nginx/html
COPY deploy/nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80
