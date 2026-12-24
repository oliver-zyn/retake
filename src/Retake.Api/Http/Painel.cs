using System.Text.Json.Serialization;
using Retake.Analise.Conselhos;

namespace Retake.Api.Http;

// O que as telas leem, igual ao contrato.ts: um teste compara os dois.

internal sealed record Painel(Consulta Consulta, Evolucao? Meta);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "situacao")]
[JsonDerivedType(typeof(Buscando), "buscando")]
[JsonDerivedType(typeof(Pronta), "pronta")]
[JsonDerivedType(typeof(SemRelatorio), "semRelatorio")]
[JsonDerivedType(typeof(NaoEncontrado), "naoEncontrado")]
[JsonDerivedType(typeof(ForaDoAr), "foraDoAr")]
internal abstract record Consulta;

internal sealed record Buscando(Progresso Progresso) : Consulta;

internal sealed record Pronta(Relatorio Relatorio, Atualizacao Atualizacao) : Consulta;

internal sealed record SemRelatorio(int Partidas, Atualizacao Atualizacao) : Consulta;

internal sealed record NaoEncontrado : Consulta;

internal sealed record ForaDoAr(DateTimeOffset Desde, Salvo? Salvo) : Consulta;

internal sealed record Progresso(int Baixadas, int Limite, double SegundosPorPartida, Relatorio? Parcial);

internal sealed record Atualizacao(DateTimeOffset Em, bool EmAndamento, DateTimeOffset? ForaDesde);

internal sealed record Salvo(DateTimeOffset Em, Relatorio Relatorio);

internal sealed record RespostaDeRecusa(Motivo Erro, string Mensagem);
