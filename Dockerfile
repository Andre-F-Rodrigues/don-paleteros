# A imagem de produção: a tela (Angular) servida pela API (.NET), mais o bundle das migrations.
# Uma imagem só, com dois usos no deploy/docker-compose.yml: a API e o passo que atualiza o banco antes dela.
# Versões fixas, para o build de hoje e o de daqui a seis meses saírem iguais.

# --- A tela -------------------------------------------------------------------------------------------
FROM node:26.13.1-alpine AS tela
WORKDIR /web
COPY web/package.json web/package-lock.json ./
# Sem scripts de instalação (o mesmo bloqueio do npm 11 em desenvolvimento): o build não precisa deles.
RUN npm ci --ignore-scripts --no-audit --no-fund
COPY web/ ./
# O angular.json escreve em ../src/DonPaleteros.Api/wwwroot.
RUN npx ng build

# --- A API e o bundle das migrations ------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0.400 AS api
WORKDIR /repo
# Primeiro só os projetos: o restore fica em cache enquanto as dependências não mudarem.
COPY Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/DonPaleteros.Domain/DonPaleteros.Domain.csproj src/DonPaleteros.Domain/
COPY src/DonPaleteros.Infrastructure/DonPaleteros.Infrastructure.csproj src/DonPaleteros.Infrastructure/
COPY src/DonPaleteros.Api/DonPaleteros.Api.csproj src/DonPaleteros.Api/
RUN dotnet restore src/DonPaleteros.Api/DonPaleteros.Api.csproj
COPY src/ src/
RUN dotnet publish src/DonPaleteros.Api --configuration Release --no-restore --output /publicar

# O bundle é um executável que aplica as migrations pendentes e sai: o banco fica atualizado antes da API
# subir, sem a API precisar de permissão para mudar o esquema nem de migrar na própria inicialização.
RUN dotnet tool install --global dotnet-ef --version 10.0.12
ENV PATH="${PATH}:/root/.dotnet/tools"
RUN dotnet ef migrations bundle \
      --project src/DonPaleteros.Infrastructure \
      --startup-project src/DonPaleteros.Api \
      --configuration Release \
      --output /publicar/efbundle

# --- A imagem final -----------------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0.12
WORKDIR /app

# As chaves do cookie ficam num volume montado aqui (ver Hospedagem.cs). A pasta já nasce do usuário da
# aplicação, e o volume novo herda o dono.
RUN mkdir -p /dados/chaves && chown "$APP_UID" /dados/chaves

COPY --from=api /publicar ./
COPY --from=tela /src/DonPaleteros.Api/wwwroot ./wwwroot

# Sem root: o usuário "app" que a imagem da Microsoft já traz.
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DataProtection__PastaDasChaves=/dados/chaves
EXPOSE 8080

# A imagem não tem curl nem wget; o bash fala HTTP sozinho. O /health responde 200 só com o banco no ar.
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /health HTTP/1.0\\r\\nHost: localhost\\r\\n\\r\\n' >&3 && head -n 1 <&3 | grep -q ' 200 '"]

ENTRYPOINT ["dotnet", "DonPaleteros.Api.dll"]
