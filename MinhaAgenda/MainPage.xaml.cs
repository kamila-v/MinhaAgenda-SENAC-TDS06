using System.Globalization;

namespace MinhaAgenda;

public partial class MainPage : ContentPage
{
    // Liga cada botão do menu ao seu título e à sua área de conteúdo.
    private readonly Dictionary<Button, (string Titulo, View Conteudo)> _secoes;

    private Button? _botaoAtivo;
    private bool _janelaConfigurada;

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

        ConfigurarEfeitosDoMenu();
        MostrarSecao(CalendarioButton, animar: false);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (Window is null)
            return;

        // Tamanho mínimo para o layout não quebrar
        Window.MinimumWidth = 1000;
        Window.MinimumHeight = 650;

        // Tamanho inicial confortável (só na primeira vez)
        if (!_janelaConfigurada)
        {
            Window.Width = 1280;
            Window.Height = 800;
            _janelaConfigurada = true;
        }
    }

    // ---------- Efeito ao passar o mouse nos botões do menu ----------
    private void ConfigurarEfeitosDoMenu()
    {
        var corHover = (Color)Resources["MarromMedio"];

        foreach (var botao in _secoes.Keys)
        {
            var ponteiro = new PointerGestureRecognizer();

            ponteiro.PointerEntered += (_, _) =>
            {
                if (botao != _botaoAtivo)
                    botao.BackgroundColor = corHover;
            };

            ponteiro.PointerExited += (_, _) =>
            {
                if (botao != _botaoAtivo)
                    botao.BackgroundColor = Colors.Transparent;
            };

            botao.GestureRecognizers.Add(ponteiro);
        }
    }

    // ---------- Navegação ----------
    private void OnMenuButtonClicked(object? sender, EventArgs e)
    {
        if (sender is Button botao)
            MostrarSecao(botao);
    }

    private void MostrarSecao(Button botaoSelecionado, bool animar = true)
    {
        var azul = (Color)Resources["AzulPrincipal"];
        var textoMenu = (Color)Resources["TextoMenu"];

        _botaoAtivo = botaoSelecionado;

        foreach (var (botao, secao) in _secoes)
        {
            bool ativo = botao == botaoSelecionado;

            botao.BackgroundColor = ativo ? azul : Colors.Transparent;
            botao.TextColor = ativo ? Colors.White : textoMenu;
            secao.Conteudo.IsVisible = ativo;

            if (!ativo)
                continue;

            TituloSecaoLabel.Text = secao.Titulo;

            // Animação simples: o conteúdo aparece subindo suavemente
            if (animar)
            {
                secao.Conteudo.Opacity = 0;
                secao.Conteudo.TranslationY = 12;
                _ = Task.WhenAll(
                    secao.Conteudo.FadeTo(1, 220, Easing.CubicOut),
                    secao.Conteudo.TranslateTo(0, 0, 220, Easing.CubicOut));
            }
            else
            {
                secao.Conteudo.Opacity = 1;
                secao.Conteudo.TranslationY = 0;
            }
        }
    }

    // ---------- Botões do cabeçalho ----------
    private async void OnNovoItemButtonClicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new ItemFormPage());
    }

    private async void OnLembretesButtonClicked(object? sender, EventArgs e)
    {
        var proximos = AgendaRepositorio.ObterLembretesFuturos(6);

        if (proximos.Count == 0)
        {
            await DisplayAlert("Lembretes", "Você não tem alarmes programados.", "OK");
            return;
        }

        var textos = proximos
            .Select(i => $"{i.HorarioDoAlarme!.Value:dd/MM HH:mm} · {i.Titulo} ({i.Alarme})")
            .ToArray();

        string escolha = await DisplayActionSheet("Próximos lembretes (toque para editar)", "Fechar", null, textos);

        int indice = Array.IndexOf(textos, escolha);
        if (indice >= 0)
            await Navigation.PushModalAsync(new ItemFormPage(proximos[indice]));
    }

    // ---------- Auxiliares ----------
    private static string ObterDataAtualFormatada()
    {
        var cultura = new CultureInfo("pt-BR");
        string texto = DateTime.Now.ToString("dddd, d 'de' MMMM", cultura);
        return char.ToUpper(texto[0], cultura) + texto[1..];
    }
}