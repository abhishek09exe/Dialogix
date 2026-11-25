# syntax=docker/dockerfile:1

# ===== Stage 1: build =====
FROM node:22-alpine AS build
WORKDIR /app

# Same layer-caching idea as the backend Dockerfile: copy only the package manifests first,
# install, and only THEN copy the rest of the source. Editing a .tsx file won't force a slow
# npm install to re-run — only a package.json/package-lock.json change will.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .

# Vite's `import.meta.env.VITE_*` variables are substituted into the compiled JavaScript
# bundle at BUILD time — they do not exist as something the running container can change
# later like a normal backend environment variable. Since the BROWSER (not this container)
# is what actually calls the API, this must be a URL the browser can reach — the host's
# published port — never a Docker-internal service name like "api:8080" (DNS names on the
# Docker network only resolve for other containers, not for your browser on the host OS).
ARG VITE_API_BASE_URL=http://localhost:5123
ENV VITE_API_BASE_URL=$VITE_API_BASE_URL
RUN npm run build

# ===== Stage 2: final (nginx serving the static build output) =====
# A React/Vite production build is just static HTML/CSS/JS files — there's no Node.js
# runtime needed to "run" it at all. nginx:alpine is a tiny (~40MB), battle-tested static
# file server — a completely different, much simpler kind of final image than the backend's.
FROM nginx:alpine AS final
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
