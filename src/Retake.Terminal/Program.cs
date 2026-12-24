using System.Text;
using Retake.Terminal;

Console.OutputEncoding = Encoding.UTF8;
return Aplicacao.Executar(args, Environment.GetEnvironmentVariable, Console.Out, Console.Error);
