# Frontend tĩnh (HTML, CSS, JavaScript) phục vụ bằng Nginx
FROM nginx:1.29-alpine

# Cấu hình dạng template: ${BACKEND_URL} được thay bằng biến môi trường lúc container khởi động
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY index.html favicon.svg /usr/share/nginx/html/
COPY css/ /usr/share/nginx/html/css/
COPY js/ /usr/share/nginx/html/js/

# Địa chỉ Backend mặc định trong Docker Network; ghi đè được bằng "environment" của docker-compose
ENV BACKEND_URL=http://backend:8080

EXPOSE 80

HEALTHCHECK --interval=10s --timeout=3s --retries=5 \
  CMD wget -q -O /dev/null http://127.0.0.1/ || exit 1
