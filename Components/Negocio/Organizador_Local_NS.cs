using Organizador_Arquivos.Components.Enums;
using Organizador_Arquivos.Components.Models;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;

namespace Organizador_Arquivos.Components.Negocio
{
    public class Organizador_Local_NS
    {
        public async Task Organizar_Arquivos(Organizador_Local_Model pModelo)
        {
            if (pModelo == null)
                throw new Exception("Os dados da organização não foram informados.");

            if (string.IsNullOrWhiteSpace(pModelo.Caminho_Arquivos))
                throw new Exception("Informe a pasta onde estão os arquivos.");

            if (!Directory.Exists(pModelo.Caminho_Arquivos))
                throw new Exception("A pasta informada não existe.");

            if (string.IsNullOrWhiteSpace(pModelo.Arquivo_Exemplo))
                throw new Exception("Informe o arquivo de exemplo.");

            if (!File.Exists(pModelo.Arquivo_Exemplo))
                throw new Exception("O arquivo de exemplo informado não existe.");

            pModelo.Arquivos_Encontrados = 0;
            pModelo.Arquivos_Lidos = 0;
            pModelo.Arquivos_Movidos = 0;

            string[] oArquivos = Directory.GetFiles(pModelo.Caminho_Arquivos);

            pModelo.Arquivos_Encontrados = oArquivos.Length;

            foreach (string caminhoArquivo in oArquivos)
            {
                try
                {
                    pModelo.Arquivos_Lidos++;

                    if (Eh_O_Mesmo_Arquivo(caminhoArquivo, pModelo.Arquivo_Exemplo))
                        continue;

                    string novoNome = Obter_Novo_Nome_Arquivo(caminhoArquivo);

                    string Caminho_Destino = Path.Combine(Path.GetDirectoryName(caminhoArquivo)!, novoNome);

                    Caminho_Destino = Obter_Nome_Disponivel(Caminho_Destino);

                    File.Move(caminhoArquivo, Caminho_Destino);

                    pModelo.Arquivos_Movidos++;
                }
                catch
                {
                    string pastaNaoIdentificado = Obter_Pasta_Nao_Identificado(pModelo);

                    if (!Directory.Exists(pastaNaoIdentificado))
                        Directory.CreateDirectory(pastaNaoIdentificado);

                    string nomeArquivo = Path.GetFileName(caminhoArquivo);
                    string caminhoDestino = Path.Combine(pastaNaoIdentificado, nomeArquivo);

                    caminhoDestino = Obter_Nome_Disponivel(caminhoDestino);

                    if (File.Exists(caminhoArquivo))
                    {
                        File.Move(caminhoArquivo, caminhoDestino);
                        pModelo.Arquivos_Movidos++;
                    }
                }

                await Task.Yield();
            }
        }

        private string Obter_Novo_Nome_Arquivo(string caminhoArquivo)
        {
            string texto = Extrair_Texto_Pdf(caminhoArquivo);

            texto = texto.Replace("\r", "")
                         .Replace("\n", "")
                         .Replace("Tipo de Conta", "|Tipo de Conta")
                         .Replace("Nome do Titular", "|Nome do Titular")
                         .Replace("Cpf/Cnpj", "|Cpf/Cnpj");

            string nome = "Sem Nome";

            string[] partes = texto.Split('|');

            int contador = 0;

            foreach (string parte in partes)
            {
                if (!parte.StartsWith("Nome do Titular"))
                    continue;

                contador++;

                // O segundo Nome do Titular é o recebedor
                if (contador == 2)
                {
                    nome = parte.Replace("Nome do Titular", "");

                    int indiceCpf = nome.IndexOf("Cpf/Cnpj");

                    if (indiceCpf >= 0)
                        nome = nome.Substring(0, indiceCpf);

                    nome = nome.Trim();

                    break;
                }
            }

            DateTime data = Obter_Data_Real_Do_Arquivo(caminhoArquivo);

            nome = Limpar_Nome_Pasta(nome);

            return $"{nome} - {data:dd-MM-yyyy}.pdf";
        }

        private DateTime Obter_Data_Real_Do_Arquivo(string pCaminho_Arquivo)
        {
            DateTime dataEncontrada;

            // Primeiro tenta ler a data real dentro do PDF
            if (Tentar_Obter_Data_Pelo_Pdf(pCaminho_Arquivo, out dataEncontrada))
                return dataEncontrada;

            // Depois tenta pelo nome do arquivo
            if (Tentar_Obter_Data_Pelo_Nome_Arquivo(pCaminho_Arquivo, out dataEncontrada))
                return dataEncontrada;

            // Último caso: data do Windows
            return File.GetLastWriteTime(pCaminho_Arquivo);
        }

        private bool Tentar_Obter_Data_Pelo_Nome_Arquivo(string pCaminho_Arquivo, out DateTime pData)
        {
            pData = DateTime.MinValue;

            string nomeArquivo = Path.GetFileNameWithoutExtension(pCaminho_Arquivo);

            var formatos = new[] { "dd-MM-yyyy",
            "dd_MM_yyyy",
            "dd.MM.yyyy",
            "ddMMyyyy",
            "yyyy-MM-dd",
            "yyyy_MM_dd",
            "yyyyMMdd"
            };

            foreach (string formato in formatos)
            {
                var regex = formato
                    .Replace("dd", @"\d{2}")
                    .Replace("MM", @"\d{2}")
                    .Replace("yyyy", @"\d{4}");

                var match = System.Text.RegularExpressions.Regex.Match(nomeArquivo, regex);

                if (match.Success)
                {
                    if (DateTime.TryParseExact(
                        match.Value,
                        formato,
                        new System.Globalization.CultureInfo("pt-BR"),
                        System.Globalization.DateTimeStyles.None,
                        out pData))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool Tentar_Obter_Data_Pelo_Pdf(string pCaminho_Arquivo, out DateTime pData)
        {
            pData = DateTime.MinValue;

            try
            {
                if (!Path.GetExtension(pCaminho_Arquivo).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                    return false;

                string textoPdf = Extrair_Texto_Pdf(pCaminho_Arquivo);

                if (string.IsNullOrWhiteSpace(textoPdf))
                    return false;

                textoPdf = textoPdf
                    .Replace("\r", " ")
                    .Replace("\n", " ")
                    .Replace("  ", " ");

                var regexDataPagamento = new System.Text.RegularExpressions.Regex(
                    @"Data\s+do\s+Pagamento\s+(\d{2}/\d{2}/\d{4})",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase
                );

                var match = regexDataPagamento.Match(textoPdf);

                if (match.Success)
                {
                    string dataTexto = match.Groups[1].Value;

                    if (DateTime.TryParseExact(
                        dataTexto,
                        "dd/MM/yyyy",
                        new System.Globalization.CultureInfo("pt-BR"),
                        System.Globalization.DateTimeStyles.None,
                        out pData))
                    {
                        return true;
                    }
                }

                var regexDataPrincipal = new System.Text.RegularExpressions.Regex(
                    @"Data:\s*(\d{2}/\d{2}/\d{4})",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase
                );

                match = regexDataPrincipal.Match(textoPdf);

                if (match.Success)
                {
                    string dataTexto = match.Groups[1].Value;

                    if (DateTime.TryParseExact(
                        dataTexto,
                        "dd/MM/yyyy",
                        new System.Globalization.CultureInfo("pt-BR"),
                        System.Globalization.DateTimeStyles.None,
                        out pData))
                    {
                        return true;
                    }
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private string Extrair_Texto_Pdf(string pCaminho_Arquivo)
        {
            using var documento = UglyToad.PdfPig.PdfDocument.Open(pCaminho_Arquivo);

            string texto = "";

            foreach (var pagina in documento.GetPages())
            {
                texto += pagina.Text + " ";
            }

            return texto;
        }

        private string Obter_Nome_Disponivel(string caminhoDestino)
        {
            if (!File.Exists(caminhoDestino))
                return caminhoDestino;

            string Pasta = Path.GetDirectoryName(caminhoDestino)!;
            string Nome_Sem_Extensao = Path.GetFileNameWithoutExtension(caminhoDestino);
            string Extensao = Path.GetExtension(caminhoDestino);

            int Contador = 1;
            string Novo_Caminho;

            do
            {
                string Novo_Nome = $"{Nome_Sem_Extensao} ({Contador}){Extensao}";
                Novo_Caminho = Path.Combine(Pasta, Novo_Nome);
                Contador++;
            }
            while (File.Exists(Novo_Caminho));

            return Novo_Caminho;
        }

        private string Limpar_Nome_Pasta(string Nome)
        {
            foreach (char caractereInvalido in Path.GetInvalidFileNameChars())
            {
                Nome = Nome.Replace(caractereInvalido, '_');
            }

            return Nome.Trim();
        }
        private string Obter_Pasta_Nao_Identificado(Organizador_Local_Model pModelo)
        {
            return Path.Combine(pModelo.Caminho_Arquivos, "Não Identificado");
        }        

        private bool Eh_O_Mesmo_Arquivo(string pArquivo_Atual, string pArquivo_Exemplo)
        {
            string caminhoAtual = Path.GetFullPath(pArquivo_Atual);
            string caminhoExemplo = Path.GetFullPath(pArquivo_Exemplo);

            return string.Equals(caminhoAtual, caminhoExemplo, StringComparison.OrdinalIgnoreCase);
        }
    }
}

