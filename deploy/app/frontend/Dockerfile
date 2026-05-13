# Build
FROM node:20 AS build
WORKDIR /app

ARG VITE_API_BASE
ENV VITE_API_BASE=$VITE_API_BASE

ARG VITE_BASE_PATH
ENV VITE_BASE_PATH=$VITE_BASE_PATH

# Copy package.json and package-lock.json
COPY app/frontend/web/package*.json ./
RUN npm install

# Copy frontend
COPY app/frontend/web .
RUN npm run build

# Nginx
FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY deploy/app/frontend/nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]