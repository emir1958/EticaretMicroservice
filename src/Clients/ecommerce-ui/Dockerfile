# Frontend: Vite build + nginx. nginx hem statik dosyaları servis eder hem de /api ve /orderhub isteklerini
# gateway'e iletir; tarayıcı tek origin gördüğü için refresh cookie (SameSite=Strict) çalışır.

FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
# "/" => API adresi boş olur, istekler aynı origin'e relative gider
ARG VITE_API_URL=/
ENV VITE_API_URL=$VITE_API_URL
RUN npm run build

FROM nginx:1.27-alpine
COPY nginx.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html
# Çalışma zamanında verilir: https://<gateway-fqdn> (Container Apps)
ENV GATEWAY_URL=http://gateway:8080
EXPOSE 80
