using System.Globalization;

namespace MinhaAgenda;

public partial class MainPage : ContentPage
{
    // Liga cada botão do menu ao seu título e à sua área de conteúdo.
    private readonly Dictionary<Button, (string Titulo, View Conteudo)> _secoes;

    public MainPage()
    {
        InitializeComponent();

        _secoes = new Dictionary<Button, (string, View)>
        {
            { CalendarioButton,    ("Calendário",    CalendarioView) },
            { TarefasButton,       ("Tarefas",       TarefasView) },
            { ConfiguracoesButton, ("Configurações", ConfiguracoesView) }
        };

        DataAtualLabel.Text = ObterDataAtualFormatada();
        MostrarSecao(CalendarioButton);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Tamanho mínimo da janela no desktop, para o layout não quebrar.
        if (Window is not null)
        {
            Window.MinimumWidth = 1000;
            Window.MinimumHeight = 650;
        }
    }

    // ---------- Navegação ----------
    private async void OnMenuButtonClicked(object? sender, EventArgs e)
    {
        if (sender == CalendarioButton)
        {
            await Navigation.PushModalAsync(new CalendarPage());
            return;
        }

        if (sender is Button botao)
            MostrarSecao(botao);
    }

    private void MostrarSecao(Button botaoSelecionado)
    {
        var azul = (Color)Resources["AzulPrincipal"];
        var textoMenu = (Color)Resources["TextoMenu"];

        foreach (var (botao, secao) in _secoes)
        {
            bool ativo = botao == botaoSelecionado;

            botao.BackgroundColor = ativo ? azul : Colors.Transparent;
            botao.TextColor = ativo ? Colors.White : textoMenu;
            secao.Conteudo.IsVisible = ativo;

            if (ativo)
                TituloSecaoLabel.Text = secao.Titulo;
        }
    }

    // ---------- Botões do cabeçalho ----------
    private async void OnNovoItemButtonClicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new ItemFormPage());
    }

    private async void OnLembretesButtonClicked(object? sender, EventArgs e)
    {
        await DisplayAlert("Lembretes",
            "A lista de lembretes será feita nas próximas etapas.",
            "OK");
    }

    // ---------- Auxiliares ----------
    private static string ObterDataAtualFormatada()
    {
        var cultura = new CultureInfo("pt-BR");
        string texto = DateTime.Now.ToString("dddd, d 'de' MMMM", cultura);
        return char.ToUpper(texto[0], cultura) + texto[1..];
    }
}