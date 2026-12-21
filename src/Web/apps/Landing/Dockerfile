# syntax=docker/dockerfile:1.29.0@sha256:572cebbc2b15e6f84c077742952674889cb63cd5e9b80abdffcbe587b6f19183

# Built from src/Web once web-scaffold has created the app: docker build -f apps/Landing/Dockerfile src/Web
FROM node:26.15.1-alpine3.24@sha256:dd6f241b9c59c6b93629e3b597f4581a834bce342b9834a68cd6cb264abe113f AS build

ENV CI=true \
    NG_CLI_ANALYTICS=false \
    COREPACK_ENABLE_DOWNLOAD_PROMPT=0

WORKDIR /workspace

COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
COPY patches ./patches
RUN npm install --global corepack@0.36.0 && corepack enable && pnpm fetch

COPY . .
RUN pnpm install --offline --frozen-lockfile --filter landing... \
    && pnpm --filter landing build

FROM node:26.15.1-alpine3.24@sha256:dd6f241b9c59c6b93629e3b597f4581a834bce342b9834a68cd6cb264abe113f AS runtime

ENV NODE_ENV=production \
    PORT=8080 \
    NG_ALLOWED_HOSTS=localhost,127.0.0.1 \
    API_UPSTREAM=http://api:8080

WORKDIR /app

# The server build bundles its dependencies, so the image holds the build output alone.
COPY --from=build /workspace/apps/Landing/dist/ ./dist/

USER node

EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=3s --start-period=5s --retries=5 \
    CMD wget --spider --quiet http://127.0.0.1:8080/ || exit 1

CMD ["node", "dist/server/server.mjs"]
