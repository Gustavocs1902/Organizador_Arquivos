using Organizador_Arquivos.Components.Models;
using PdfSharpCore.Pdf.IO;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Organizador_Arquivos.Components.Negocio
{
    public class Unificar_Arquivos_NS
    {
        public async Task Unificar_Pdfs(Unificar_Arquivos_Model pModelo)
        {
            if (pModelo == null)
                throw new Exception("Os dados para unificar os arquivos não foram informados.");

            if (string.IsNullOrWhiteSpace(pModelo.Caminho_Pasta_Origem))
                throw new Exception("Informe a pasta onde estão os arquivos PDF.");

            if (!Directory.Exists(pModelo.Caminho_Pasta_Origem))
                throw new Exception("A pasta informada não existe.");

            pModelo.Arquivos_Encontrados = 0;
            pModelo.Arquivos_Unificados = 0;
            pModelo.Caminho_Arquivo_Final = string.Empty;
            pModelo.Pastas_Ignoradas = string.Empty;
            pModelo.Pasta_Central_Unificados = string.Empty;
            pModelo.Lista_Pastas_Ignoradas.Clear();

            string pastaMesTrabalho = pModelo.Caminho_Pasta_Origem;

            if (pModelo.E_Teste)
                pastaMesTrabalho = Criar_Copia_Teste(pModelo.Caminho_Pasta_Origem);

            string pastaCentralUnificados = Path.Combine(pastaMesTrabalho, "Arquivos Unificados");
            Directory.CreateDirectory(pastaCentralUnificados);

            pModelo.Pasta_Central_Unificados = pastaCentralUnificados;

            List<string> pastasIgnoradas = new();
            List<string> arquivosGerados = new();

            string[] pastasLocalidade = Directory
                .GetDirectories(pastaMesTrabalho, "*", SearchOption.TopDirectoryOnly)
                .Where(p =>
                {
                    string nome = Path.GetFileName(p);

                    return !nome.Equals("Arquivos Unificados", StringComparison.OrdinalIgnoreCase)
                        && !nome.Contains("TESTE UNIFICAÇÃO", StringComparison.OrdinalIgnoreCase)
                        && !nome.StartsWith("Arquivo teste", StringComparison.OrdinalIgnoreCase);
                })
                .OrderBy(p => p)
                .ToArray();

            if (pastasLocalidade.Length == 0)
                throw new Exception("Nenhuma pasta de localidade foi encontrada dentro da pasta informada.");

            foreach (string pastaLocalidade in pastasLocalidade)
            {
                string[] pastasProfissionais = Directory
                    .GetDirectories(pastaLocalidade, "*", SearchOption.TopDirectoryOnly)
                    .OrderBy(p => p)
                    .ToArray();

                foreach (string pastaProfissional in pastasProfissionais)
                {
                    try
                    {
                        await Unificar_Pasta_Profissional(
                            pastaMesTrabalho,
                            pastaLocalidade,
                            pastaProfissional,
                            pastaCentralUnificados,
                            pModelo,
                            arquivosGerados,
                            pastasIgnoradas);
                    }
                    catch (Exception ex)
                    {
                        pastasIgnoradas.Add($"{pastaProfissional} - Erro: {ex.Message}");
                    }

                    await Task.Yield();
                }
            }

            pModelo.Caminho_Arquivo_Final = pModelo.E_Teste
                ? pastaMesTrabalho
                : string.Join(Environment.NewLine, arquivosGerados);

            pModelo.Pastas_Ignoradas = string.Join(Environment.NewLine, pastasIgnoradas);
            pModelo.Lista_Pastas_Ignoradas = pastasIgnoradas;

            if (pModelo.Arquivos_Unificados == 0)
            {
                throw new Exception(
                    "Nenhum PDF foi unificado. Verifique se as pastas dos profissionais possuem 2 PDFs e se uma delas é uma nota fiscal NFS-e.");
            }
        }

        private async Task Unificar_Pasta_Profissional(
            string pPastaMes,
            string pPastaLocalidade,
            string pPastaProfissional,
            string pPastaCentralUnificados,
            Unificar_Arquivos_Model pModelo,
            List<string> pArquivosGerados,
            List<string> pPastasIgnoradas)
        {
            string[] arquivosPdf = Directory
                .GetFiles(pPastaProfissional, "*.pdf", SearchOption.TopDirectoryOnly)
                .Where(a => !Path.GetFileName(a).Contains("Unificado", StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a)
                .ToArray();

            pModelo.Arquivos_Encontrados += arquivosPdf.Length;

            if (arquivosPdf.Length != 2)
            {
                pPastasIgnoradas.Add(
                    $"{pPastaProfissional} - Ignorada porque possui {arquivosPdf.Length} PDF(s). Esperado: 2 PDFs.");
                return;
            }

            Arquivo_Pdf_Analisado arquivo1 = Analisar_Pdf(arquivosPdf[0]);
            Arquivo_Pdf_Analisado arquivo2 = Analisar_Pdf(arquivosPdf[1]);

            Arquivo_Pdf_Analisado? notaFiscal = null;
            Arquivo_Pdf_Analisado? comprovante = null;

            if (arquivo1.Pontuacao_Nota_Fiscal > arquivo2.Pontuacao_Nota_Fiscal)
            {
                notaFiscal = arquivo1;
                comprovante = arquivo2;
            }
            else if (arquivo2.Pontuacao_Nota_Fiscal > arquivo1.Pontuacao_Nota_Fiscal)
            {
                notaFiscal = arquivo2;
                comprovante = arquivo1;
            }

            if (notaFiscal == null || notaFiscal.Pontuacao_Nota_Fiscal < 2)
            {
                pPastasIgnoradas.Add(
                    $"{pPastaProfissional} - Ignorada porque não foi possível identificar a nota fiscal pelo conteúdo dos PDFs.");
                return;
            }

            string nomeProfissional = Obter_Nome_Profissional_Da_Pasta(pPastaProfissional);
            DateTime dataPagamento = Obter_Data_Pagamento(comprovante!.Texto, pPastaProfissional);
            string localidade = Path.GetFileName(pPastaLocalidade);

            string nomeArquivoFinal = Montar_Nome_Padrao(nomeProfissional, dataPagamento, localidade);

            string caminhoArquivoFinal = Path.Combine(pPastaProfissional, nomeArquivoFinal);
            caminhoArquivoFinal = Obter_Nome_Disponivel(caminhoArquivoFinal);

            using (PdfSharpCore.Pdf.PdfDocument pdfFinal = new PdfSharpCore.Pdf.PdfDocument())
            {
                // Ordem obrigatória:
                // 1. Nota Fiscal
                // 2. Comprovante
                Adicionar_Pdf(pdfFinal, notaFiscal.Caminho);
                Adicionar_Pdf(pdfFinal, comprovante.Caminho);

                pdfFinal.Save(caminhoArquivoFinal);
            }

            string caminhoCopiaCentral = Path.Combine(
                pPastaCentralUnificados,
                Path.GetFileName(caminhoArquivoFinal));

            caminhoCopiaCentral = Obter_Nome_Disponivel(caminhoCopiaCentral);

            File.Copy(caminhoArquivoFinal, caminhoCopiaCentral);

            pModelo.Arquivos_Unificados++;

            pArquivosGerados.Add(caminhoArquivoFinal);

            await Task.Yield();
        }

        private Arquivo_Pdf_Analisado Analisar_Pdf(string pCaminhoPdf)
        {
            string texto = Extrair_Texto_Pdf_Seguro(pCaminhoPdf);

            return new Arquivo_Pdf_Analisado
            {
                Caminho = pCaminhoPdf,
                Texto = texto,
                Pontuacao_Nota_Fiscal = Calcular_Pontuacao_Nota_Fiscal(texto),
                Pontuacao_Comprovante = Calcular_Pontuacao_Comprovante(texto)
            };
        }

        private int Calcular_Pontuacao_Nota_Fiscal(string pTexto)
        {
            if (string.IsNullOrWhiteSpace(pTexto))
                return 0;

            string texto = Normalizar_Texto(pTexto);

            int pontos = 0;

            if (texto.Contains("DANFSE"))
                pontos += 3;

            if (texto.Contains("DOCUMENTO AUXILIAR DA NFS"))
                pontos += 3;

            if (texto.Contains("CHAVE DE ACESSO DA NFS"))
                pontos += 2;

            if (texto.Contains("NUMERO DA NFS"))
                pontos += 2;

            if (texto.Contains("COMPETENCIA DA NFS"))
                pontos += 2;

            if (texto.Contains("DATA E HORA DA EMISSAO DA NFS"))
                pontos += 2;

            if (texto.Contains("EMITENTE DA NFS"))
                pontos += 2;

            if (texto.Contains("PRESTADOR DO SERVICO"))
                pontos += 1;

            if (texto.Contains("TOMADOR DO SERVICO"))
                pontos += 1;

            if (texto.Contains("VALOR TOTAL DA NFS"))
                pontos += 2;

            return pontos;
        }

        private int Calcular_Pontuacao_Comprovante(string pTexto)
        {
            if (string.IsNullOrWhiteSpace(pTexto))
                return 0;

            string texto = Normalizar_Texto(pTexto);

            int pontos = 0;

            if (texto.Contains("COMPROVANTE DE PAGAMENTO PIX"))
                pontos += 3;

            if (texto.Contains("DADOS DE DESTINO DO PIX"))
                pontos += 3;

            if (texto.Contains("DATA DO PAGAMENTO"))
                pontos += 2;

            if (texto.Contains("HORA DO PAGAMENTO"))
                pontos += 2;

            if (texto.Contains("PSP RECEBEDOR"))
                pontos += 1;

            if (texto.Contains("AUTENTICACAO ELETRONICA"))
                pontos += 1;

            if (texto.Contains("NSU DA TRANSACAO"))
                pontos += 1;

            return pontos;
        }

        private string Montar_Nome_Padrao(string pNomeProfissional, DateTime pDataPagamento, string pLocalidade)
        {
            string nome = Limpar_Nome_Arquivo(pNomeProfissional);
            string data = pDataPagamento.ToString("dd-MM", new CultureInfo("pt-BR"));
            string local = Limpar_Nome_Arquivo(pLocalidade);

            return $"{nome} - {data} - {local} - Unificado.pdf";
        }

        private string Obter_Nome_Profissional_Da_Pasta(string pPastaProfissional)
        {
            string nomePasta = Path.GetFileName(pPastaProfissional);

            Match match = Regex.Match(nomePasta, @"^(.*?)\s*-\s*\d{2}-\d{2}$");

            if (match.Success)
                return Limpar_Nome_Arquivo(match.Groups[1].Value.Trim());

            return Limpar_Nome_Arquivo(nomePasta);
        }

        private DateTime Obter_Data_Pagamento(string pTextoComprovante, string pPastaProfissional)
        {
            Match match = Regex.Match(
                pTextoComprovante ?? string.Empty,
                @"Data\s+do\s+Pagamento\s+(\d{2}/\d{2}/\d{4})",
                RegexOptions.IgnoreCase);

            if (match.Success)
            {
                if (DateTime.TryParseExact(
                    match.Groups[1].Value,
                    "dd/MM/yyyy",
                    new CultureInfo("pt-BR"),
                    DateTimeStyles.None,
                    out DateTime dataPagamento))
                {
                    return dataPagamento;
                }
            }

            string nomePasta = Path.GetFileName(pPastaProfissional);

            Match matchPasta = Regex.Match(nomePasta, @"(\d{2})-(\d{2})$");

            if (matchPasta.Success)
            {
                int dia = Convert.ToInt32(matchPasta.Groups[1].Value);
                int mes = Convert.ToInt32(matchPasta.Groups[2].Value);

                return new DateTime(DateTime.Now.Year, mes, dia);
            }

            return DateTime.Now;
        }

        private void Adicionar_Pdf(PdfSharpCore.Pdf.PdfDocument pPdfFinal, string pCaminhoPdf)
        {
            using (PdfSharpCore.Pdf.PdfDocument pdfOrigem =
                PdfReader.Open(pCaminhoPdf, PdfDocumentOpenMode.Import))
            {
                for (int i = 0; i < pdfOrigem.PageCount; i++)
                {
                    pPdfFinal.AddPage(pdfOrigem.Pages[i]);
                }
            }
        }

        private string Extrair_Texto_Pdf_Seguro(string pCaminhoPdf)
        {
            try
            {
                using var documento = UglyToad.PdfPig.PdfDocument.Open(pCaminhoPdf);

                StringBuilder texto = new StringBuilder();

                foreach (var pagina in documento.GetPages())
                {
                    texto.Append(pagina.Text);
                    texto.Append(" ");
                }

                return texto.ToString()
                    .Replace("\r", " ")
                    .Replace("\n", " ")
                    .Trim();
            }
            catch
            {
                return string.Empty;
            }
        }

        private string Normalizar_Texto(string pTexto)
        {
            if (string.IsNullOrWhiteSpace(pTexto))
                return string.Empty;

            string texto = pTexto.ToUpperInvariant();

            texto = texto
                .Replace("\r", " ")
                .Replace("\n", " ")
                .Replace("-", " ")
                .Replace("–", " ")
                .Replace("—", " ");

            texto = Remover_Acentos(texto);

            texto = Regex.Replace(texto, @"\s+", " ");

            return texto.Trim();
        }

        private string Remover_Acentos(string pTexto)
        {
            string textoNormalizado = pTexto.Normalize(NormalizationForm.FormD);

            StringBuilder sb = new StringBuilder();

            foreach (char c in textoNormalizado)
            {
                UnicodeCategory categoria = CharUnicodeInfo.GetUnicodeCategory(c);

                if (categoria != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private string Criar_Copia_Teste(string pPastaOrigem)
        {
            string pastaPai = Directory.GetParent(pPastaOrigem)?.FullName
                ?? throw new Exception("Não foi possível identificar a pasta pai da origem.");

            string nomePastaOrigem = Path.GetFileName(pPastaOrigem);

            string pastaTeste = Path.Combine(pastaPai, $"{nomePastaOrigem} - TESTE UNIFICAÇÃO");

            pastaTeste = Obter_Pasta_Disponivel(pastaTeste);

            Copiar_Diretorio(pPastaOrigem, pastaTeste);

            return pastaTeste;
        }

        private void Copiar_Diretorio(string pOrigem, string pDestino)
        {
            Directory.CreateDirectory(pDestino);

            foreach (string arquivo in Directory.GetFiles(pOrigem))
            {
                string nomeArquivo = Path.GetFileName(arquivo);
                string destinoArquivo = Path.Combine(pDestino, nomeArquivo);

                File.Copy(arquivo, destinoArquivo, overwrite: false);
            }

            foreach (string subpasta in Directory.GetDirectories(pOrigem))
            {
                string nomeSubpasta = Path.GetFileName(subpasta);

                if (nomeSubpasta.Equals("Arquivos Unificados", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (nomeSubpasta.Contains("TESTE UNIFICAÇÃO", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (nomeSubpasta.StartsWith("Arquivo teste", StringComparison.OrdinalIgnoreCase))
                    continue;

                string destinoSubpasta = Path.Combine(pDestino, nomeSubpasta);

                Copiar_Diretorio(subpasta, destinoSubpasta);
            }
        }

        private string Obter_Pasta_Disponivel(string pCaminhoPasta)
        {
            if (!Directory.Exists(pCaminhoPasta))
                return pCaminhoPasta;

            int contador = 1;

            while (true)
            {
                string novoCaminho = $"{pCaminhoPasta} ({contador})";

                if (!Directory.Exists(novoCaminho))
                    return novoCaminho;

                contador++;
            }
        }

        private string Obter_Nome_Disponivel(string caminhoDestino)
        {
            if (!File.Exists(caminhoDestino))
                return caminhoDestino;

            string pasta = Path.GetDirectoryName(caminhoDestino)!;
            string nomeSemExtensao = Path.GetFileNameWithoutExtension(caminhoDestino);
            string extensao = Path.GetExtension(caminhoDestino);

            int contador = 1;

            while (true)
            {
                string novoCaminho = Path.Combine(pasta, $"{nomeSemExtensao} ({contador}){extensao}");

                if (!File.Exists(novoCaminho))
                    return novoCaminho;

                contador++;
            }
        }

        private string Limpar_Nome_Arquivo(string pNome)
        {
            if (string.IsNullOrWhiteSpace(pNome))
                return "Arquivo";

            foreach (char caractereInvalido in Path.GetInvalidFileNameChars())
                pNome = pNome.Replace(caractereInvalido, '_');

            pNome = Regex.Replace(pNome, @"\s+", " ");

            return pNome.Trim();
        }

        private class Arquivo_Pdf_Analisado
        {
            public string Caminho { get; set; } = string.Empty;
            public string Texto { get; set; } = string.Empty;
            public int Pontuacao_Nota_Fiscal { get; set; }
            public int Pontuacao_Comprovante { get; set; }
        }
    }
}