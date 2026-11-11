#!/usr/bin/env bash

set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd -- "${SCRIPT_DIR}/.." && pwd)"
COMPOSE_FILE="${REPO_ROOT}/docker-compose.yml"
ENV_FILE="${REPO_ROOT}/.env"
CONTAINER_NAME="campsingle-sqlserver"
DATABASE_NAME="campsingle_db"
DATABASE_USER="sa"

cd "${REPO_ROOT}"

if ! command -v docker >/dev/null 2>&1; then
    echo "错误：找不到 Docker 命令。请先安装 Docker Desktop。" >&2
    exit 1
fi

if ! docker info >/dev/null 2>&1; then
    echo "错误：Docker Desktop 没有运行。请先打开 Docker Desktop 并等待 Engine 启动。" >&2
    exit 1
fi

if [[ ! -f "${COMPOSE_FILE}" ]]; then
    echo "错误：找不到 ${COMPOSE_FILE}" >&2
    exit 1
fi

if [[ ! -f "${ENV_FILE}" ]]; then
    echo "未找到 .env，正在从 .env.example 创建。"
    cp "${REPO_ROOT}/.env.example" "${ENV_FILE}"
    echo "请先修改 .env 中的 SQLSERVER_SA_PASSWORD，再重新运行此脚本。" >&2
    exit 1
fi

echo "正在检查 Docker Compose 配置..."
docker compose config >/dev/null

echo "正在启动 SQL Server 和 MongoDB..."
docker compose up -d sqlserver mongodb

echo "正在等待 SQL Server 就绪..."
for attempt in {1..30}; do
    health_status="$(docker inspect --format '{{.State.Health.Status}}' "${CONTAINER_NAME}" 2>/dev/null || true)"

    if [[ "${health_status}" == "healthy" ]]; then
        echo "SQL Server 和 MongoDB 已启动。"
        echo "数据库：${DATABASE_NAME}"
        echo "用户：${DATABASE_USER}"
        echo "SQL Server 地址：localhost:1433"
        echo "MongoDB 地址：localhost:27017"
        exit 0
    fi

    if [[ "${health_status}" == "unhealthy" || "${health_status}" == "exited" ]]; then
        echo "错误：SQL Server 容器状态为 ${health_status}。" >&2
        docker compose logs --tail=30 sqlserver >&2
        exit 1
    fi

    sleep 2
done

echo "错误：SQL Server 在 60 秒内没有变为 healthy。" >&2
docker compose ps >&2
exit 1
