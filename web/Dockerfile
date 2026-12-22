FROM node:24-alpine AS build
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY web/ ./
RUN npx ng build

FROM busybox:1.37
COPY --from=build /web/dist/web/browser /site
CMD ["sh", "-c", "find /out -mindepth 1 -delete && cp -a /site/. /out/ && echo published"]
