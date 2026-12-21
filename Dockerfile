# syntax=docker/dockerfile:1.29.0@sha256:572cebbc2b15e6f84c077742952674889cb63cd5e9b80abdffcbe587b6f19183

# Every host's image, from the repository root: docker build --build-arg PROJECT=src/Presentation/<host folder> -t <image> .; a context's migrations, which run before the hosts, add --target migrate and the context's project folder as PROJECT.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.405-noble@sha256:75e4e163eab3277548a21815b44d3ac4aef3ecfd86150ab7543ba9074555dc2e AS restore

ARG PROJECT
ARG TARGETARCH

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

WORKDIR /src

# Restore inputs first, so this layer stays cached until a project file or a version pin changes.
COPY --parents global.json **/Directory.Build.props **/Directory.Build.targets **/Directory.Packages.props **/*.csproj ./

RUN dotnet restore "${PROJECT:?pass --build-arg PROJECT=<the project folder>}" --arch "$TARGETARCH"

FROM restore AS bundle

ARG PROJECT
ARG TARGETARCH
ARG BUILD_CONFIGURATION=Release

COPY .config/dotnet-tools.json .config/

# dotnet-ef alone, at the version the tool manifest pins: the manifest's other tools serve a developer, and one may come from a feed this build cannot reach.
RUN version=$(dotnet tool list dotnet-ef --local | awk '$1 == "dotnet-ef" { print $2 }') \
    && dotnet tool install dotnet-ef --version "${version:?the tool manifest pins no dotnet-ef}" --tool-path /tools

COPY . .

# Framework-dependent, for the runtime the migrate stage shares with the hosts; dotnet ef takes a runtime identifier, where amd64 is x64.
RUN case "$TARGETARCH" in amd64) arch=x64 ;; *) arch="$TARGETARCH" ;; esac \
    && /tools/dotnet-ef migrations bundle --project "$PROJECT" --startup-project "$PROJECT" --configuration "$BUILD_CONFIGURATION" \
        --target-runtime "linux-$arch" --output /bundle/efbundle

FROM restore AS build

ARG PROJECT
ARG TARGETARCH
ARG BUILD_CONFIGURATION=Release

COPY . .

# The executable under one name, which the final stage starts without a shell.
RUN dotnet publish "$PROJECT" --arch "$TARGETARCH" --configuration "$BUILD_CONFIGURATION" --no-restore --output /app \
    && mv "/app/$(dotnet msbuild "$PROJECT" -getProperty:AssemblyName)" /app/host

# ASP.NET Core's runtime for every host, one without HTTP too: SignInManager, its token providers and the passkey handler exist only there.
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled@sha256:b0d2fb5222beaf8dd6501192a8cafbef42a04fcfcc72602ecd4c4e756aacc2fb AS runtime

WORKDIR /app

# Runs once, before the hosts: the bundle reads ConnectionStrings__Default, as the hosts do.
FROM runtime AS migrate

COPY --from=bundle /bundle/efbundle efbundle

USER $APP_UID

ENTRYPOINT ["./efbundle"]

FROM runtime

ARG PROJECT
ARG TARGETARCH
ARG TARGETPLATFORM

LABEL org.opencontainers.image.title="${PROJECT##*/}" \
      io.haversack.target-platform="${TARGETPLATFORM}" \
      io.haversack.target-arch="${TARGETARCH}"

# HTTP only, TLS terminating upstream; ASPNETCORE_URLS stays unset, as it would override a port set from outside.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app /app

USER $APP_UID

ENTRYPOINT ["./host"]
