using Microsoft.AspNetCore.Components;
using Organizador_Arquivos.Components.Models;
using Organizador_Arquivos.Components.Negocio;

namespace Organizador_Arquivos.Components.Pages
{
    public partial class Unificar_Arquivos
    {
        [Inject]
        private NavigationManager NavigationManager { get; set; }

        private Unificar_Arquivos_Model Modelo { get; set; } = new();

        private Unificar_Arquivos_NS _Unificar_Arquivos_NS;

        private Unificar_Arquivos_NS Unificar_Arquivos_NS
        {
            get
            {
                if (_Unificar_Arquivos_NS == null)
                    _Unificar_Arquivos_NS = new Unificar_Arquivos_NS();

                return _Unificar_Arquivos_NS;
            }
        }

        protected bool Mostrar_Popup { get; set; }
        protected string Mensagem_Popup { get; set; } = string.Empty;
        protected bool Mostrar_Campos_Data_Nome => Modelo.Tipo_Nome_Arquivo == "NomeData";

        private async Task UnificarArquivos()
        {
            try
            {
                Modelo.E_Teste = false;

                await Unificar_Arquivos_NS.Unificar_Pdfs(Modelo);

                Mensagem_Popup =
                    $"Unificação concluída." +
                    $"{Environment.NewLine}{Environment.NewLine}" +
                    $"PDFs encontrados: {Modelo.Arquivos_Encontrados}" +
                    $"{Environment.NewLine}" +
                    $"PDFs unificados: {Modelo.Arquivos_Unificados}" +
                    $"{Environment.NewLine}" +
                    $"Pastas ignoradas: {Modelo.Lista_Pastas_Ignoradas.Count}";

                if (!string.IsNullOrWhiteSpace(Modelo.Pasta_Central_Unificados))
                {
                    Mensagem_Popup +=
                        $"{Environment.NewLine}{Environment.NewLine}" +
                        $"Pasta central dos unificados:" +
                        $"{Environment.NewLine}{Modelo.Pasta_Central_Unificados}";
                }

                Mostrar_Popup = true;
            }
            catch (Exception ex)
            {
                Mensagem_Popup = ex.Message;
                Mostrar_Popup = true;
            }
        }

        protected void Procurar_Pasta()
        {
            if (string.IsNullOrWhiteSpace(Modelo.Caminho_Pasta_Origem))
            {
                Mensagem_Popup = "Digite o caminho completo até a pasta antes de procurar.";
                Mostrar_Popup = true;
                return;
            }

            if (!Directory.Exists(Modelo.Caminho_Pasta_Origem))
            {
                Mensagem_Popup = "A pasta informada não existe. Verifique o caminho completo e tente novamente.";
                Mostrar_Popup = true;
                return;
            }

            Modelo.Arquivos_Encontrados = Directory.GetFiles(Modelo.Caminho_Pasta_Origem, "*.pdf").Length;

            Mensagem_Popup = $"Pasta encontrada com sucesso. Foram encontrados {Modelo.Arquivos_Encontrados} arquivos PDF.";
            Mostrar_Popup = true;
        }

        private async Task Testar_Unificacao()
        {
            try
            {
                Modelo.E_Teste = true;

                await Unificar_Arquivos_NS.Unificar_Pdfs(Modelo);

                Mensagem_Popup =
                    $"Teste concluído com sucesso." +
                    $"{Environment.NewLine}{Environment.NewLine}" +
                    $"PDFs encontrados: {Modelo.Arquivos_Encontrados}" +
                    $"{Environment.NewLine}" +
                    $"PDFs unificados: {Modelo.Arquivos_Unificados}" +
                    $"{Environment.NewLine}" +
                    $"Pastas ignoradas: {Modelo.Lista_Pastas_Ignoradas.Count}" +
                    $"{Environment.NewLine}{Environment.NewLine}" +
                    $"Pasta de teste:" +
                    $"{Environment.NewLine}{Modelo.Caminho_Arquivo_Final}";

                Mostrar_Popup = true;
            }
            catch (Exception ex)
            {
                Mensagem_Popup = ex.Message;
                Mostrar_Popup = true;
            }
        }

        private void Cancelar()
        {
            NavigationManager.NavigateTo("/");
        }

        protected void Fechar_Popup()
        {
            Mostrar_Popup = false;
            Mensagem_Popup = string.Empty;
        }
    }
}