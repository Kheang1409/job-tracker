FROM node:24-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm install --dangerously-allow-all-scripts

COPY . .
RUN npm run build -- --configuration production

FROM nginx:1.29-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/angular-app/browser /usr/share/nginx/html
EXPOSE 80
