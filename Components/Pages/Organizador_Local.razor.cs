using Microsoft.AspNetCore.Components;
using Organizador_Arquivos.Components.Models;
using Organizador_Arquivos.Components.Negocio;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Organizador_Arquivos.Components.Pages
{
    public partial class Organizador_Local
    {
        [Inject]
        private NavigationManager NavigationManager { get; set; }


        Organizador_Local_NS _Organizador_Local_NS;
        Organizador_Local_NS Organizador_Local_NS
        {
            get
            {
                if (_Organizador_Local_NS == null)
                {
                    _Organizador_Local_NS = new Organizador_Local_NS();
                }
                return _Organizador_Local_NS;
            }
        }

        private Organizador_Local_Model Modelo { get; set; } = new();
        protected bool Mostrar_Campos_Data => Modelo.Tipo_Organizacao == "Data";
        protected bool Mostrar_Popup { get; set; }
        protected string Mensagem_Popup { get; set; } = string.Empty;

        private void Cancelar()
        {
            NavigationManager.NavigateTo("/");
        }

        private async Task OrganizarArquivos()
        {
            try
            {
                await Organizador_Local_NS.Organizar_Arquivos(Modelo);

                Mensagem_Popup = $"Organização concluída. Arquivos encontrados: {Modelo.Arquivos_Encontrados}, lidos: {Modelo.Arquivos_Lidos}, movidos: {Modelo.Arquivos_Movidos}.";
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
            if (string.IsNullOrWhiteSpace(Modelo.Caminho_Arquivos))
            {
                Mensagem_Popup = "Digite o caminho completo até a pasta/arquivo antes de procurar.";
                Mostrar_Popup = true;
                return;
            }

            if (!Directory.Exists(Modelo.Caminho_Arquivos))
            {
                Mensagem_Popup = "A pasta informada não existe. Verifique o caminho completo e tente novamente.";
                Mostrar_Popup = true;
                return;
            }

            Modelo.Arquivos_Encontrados = Directory.GetFiles(Modelo.Caminho_Arquivos).Length;

            Mensagem_Popup = $"Pasta encontrada com sucesso. Foram encontrados {Modelo.Arquivos_Encontrados} arquivos.";
            Mostrar_Popup = true;
        }

        protected void Procurar_Arquivo_Exemplo()
        {
            if (string.IsNullOrWhiteSpace(Modelo.Arquivo_Exemplo))
            {
                Mensagem_Popup = "Digite o caminho completo do arquivo de exemplo.";
                Mostrar_Popup = true;
                return;
            }

            if (!File.Exists(Modelo.Arquivo_Exemplo))
            {
                Mensagem_Popup = "O arquivo de exemplo informado não existe.";
                Mostrar_Popup = true;
                return;
            }

            Mensagem_Popup = "Arquivo de exemplo encontrado com sucesso.";
            Mostrar_Popup = true;
        }

        protected void Fechar_Popup()
        {
            Mostrar_Popup = false;
            Mensagem_Popup = string.Empty;
        }
    }
}
