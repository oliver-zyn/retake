# O site inteiro numa imagem: a API serve as telas. Escuta em PORT e guarda tudo em DADOS.
FROM node:24-alpine AS telas
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /codigo
COPY .editorconfig Directory.Build.props global.json ./
COPY src/ src/
# Sem os comentários do código (.xml) nem os símbolos (.pdb)
RUN dotnet publish src/Retake.Api -c Release -o /app -p:DebugType=none \
    -p:PublishDocumentationFiles=false -p:PublishReferencesDocumentationFiles=false
RUN mkdir /dados

# "extra" traz ICU e tzdata: os textos e as datas do relatório são em português e no horário de Brasília.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=api /app ./
COPY --from=telas /web/dist ./wwwroot
# O dono da pasta de dados no servidor é o 1000.
COPY --from=api --chown=1000:1000 /dados /data
ENV PORT=8080 DADOS=/data ASPNETCORE_HTTP_PORTS=
# Metade da memória do contêiner para os objetos (o valor é em hexadecimal). O padrão, 75%, quase não deixa folga para o
# resto do processo; 200 partidas precisam de menos de 160 MB.
ENV DOTNET_GCHeapHardLimitPercent=32
EXPOSE 8080
USER 1000:1000
ENTRYPOINT ["dotnet", "Retake.Api.dll"]
