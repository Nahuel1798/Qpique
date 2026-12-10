# --- Etapa de compilación ---
FROM node:20-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .

# "same-origin" hace que la SPA llame a /api y /img en el mismo origen.
# nginx (etapa final) redirige esas rutas a la API, así no hace falta CORS
# ni conocer de antemano la IP del servidor.
ARG VITE_API_URL=same-origin
ENV VITE_API_URL=$VITE_API_URL

RUN npm run build

# --- Etapa de ejecución ---
FROM nginx:1.27-alpine AS final

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY security-headers.conf /etc/nginx/snippets/security-headers.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80
