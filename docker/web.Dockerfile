# Frontend image: the built SPA served by nginx, which also proxies /api and /chathub to the API.
# Build from the repository root:
#
#   docker build -f docker/web.Dockerfile -t debateleague-web .
#
# The SPA calls the API on its own origin (/api and /chathub), so one image works for every host name;
# nginx forwards those paths to the "api" service on port 8080. Override the build args only when the
# API lives on a different origin (then also set Cors__AllowedOrigins__0 on the API).

ARG NODE_VERSION=24

FROM node:${NODE_VERSION}-alpine AS build
WORKDIR /app
COPY debate-league-frontend/package.json debate-league-frontend/package-lock.json ./
RUN npm ci
COPY debate-league-frontend/ ./
ARG VITE_API_URL=/api
ARG VITE_HUB_URL=/chathub
ENV VITE_API_URL=$VITE_API_URL VITE_HUB_URL=$VITE_HUB_URL
RUN npm run build

# nginx-unprivileged runs as a non-root user and listens on 8080.
FROM nginxinc/nginx-unprivileged:1.31-alpine AS final
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/build /usr/share/nginx/html
EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=3s --start-period=5s --retries=3 \
  CMD ["wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/healthz"]
