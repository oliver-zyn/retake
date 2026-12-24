using Retake.Api;

await Aplicacao.Criar(args, ArquivoEnv.Ler(".env")).RunAsync();
