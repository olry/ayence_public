FROM node:22-alpine AS web
WORKDIR /web
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci --no-fund --no-audit
COPY frontend/ .
ARG VITE_FEATURE_ASSISTANT=0
ENV VITE_FEATURE_ASSISTANT=$VITE_FEATURE_ASSISTANT
ARG VITE_BRAND_NAME=Ayence
ARG VITE_BRAND_LOGO=
ARG VITE_BRAND_FAVICON=
ARG VITE_BRAND_THEMES=
ARG VITE_BRAND_THEME=
ENV VITE_BRAND_NAME=$VITE_BRAND_NAME VITE_BRAND_LOGO=$VITE_BRAND_LOGO VITE_BRAND_FAVICON=$VITE_BRAND_FAVICON     VITE_BRAND_THEMES=$VITE_BRAND_THEMES VITE_BRAND_THEME=$VITE_BRAND_THEME
RUN npm run build && rm -f dist/_headers

FROM nginx:1.27-alpine
RUN apk add --no-cache openssl && rm /etc/nginx/conf.d/default.conf
COPY deploy/nginx/nginx.conf /etc/nginx/nginx.conf
COPY deploy/nginx/snippets/ /etc/nginx/snippets/
COPY deploy/nginx/templates/ /etc/nginx/templates/
COPY deploy/nginx/10-selfsigned.sh /docker-entrypoint.d/10-selfsigned.sh
RUN chmod +x /docker-entrypoint.d/10-selfsigned.sh
COPY --from=web /web/dist /usr/share/nginx/html
EXPOSE 80 443
HEALTHCHECK --interval=30s --timeout=3s --start-period=30s --start-interval=2s --retries=3 CMD wget -qO- http://localhost/healthz || exit 1
