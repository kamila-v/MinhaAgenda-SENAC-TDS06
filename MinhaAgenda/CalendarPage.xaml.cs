using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace MinhaAgenda;

// Modelo simples, só em memória (sem banco de dados).
public record ItemCalendario(
    string Tipo,          // "Tarefa" ou "Evento"
    string Titulo,
    string Descricao,
    DateTime Data,
    string Horario,       // "HH:mm"
    string? Prioridade);  // "Alta", "Média", "Baixa" (só para tarefas)

public partial class CalendarPage : ContentPage
{
    private const string Tarefa = "Tarefa";
    private const string Evento = "Evento";
    private const int AnoMinimo = 2000;
    private const int AnoMaximo = 2100;

    private static readonly CultureInfo Cultura = new("pt-BR");

    private readonly List<ItemCalendario> _itens = CriarDadosFicticios();

    private DateTime _mesExibido;          // sempre o dia 1 do mês mostrado
    private DateTime _diaSelecionado;
    private ItemCalendario? _itemSelecionado;
    private bool _atualizandoPicker;       // evita laço ao mudar o Picker por código

    public CalendarPage()
    {
        InitializeComponent();

        MesPicker.ItemsSource = Enumerable.Range(1, 12)
            .Select(m => Capitalizar(Cultura.DateTimeFormat.GetMonthName(m)))
            .ToList();

        _diaSelecionado = DateTime.Today;
        _mesExibido = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        AtualizarTela();
    }

    // ---------- Navegação entre meses ----------
    private async void OnMesAnteriorButtonClicked(object? sender, EventArgs e)
        => await MudarMesAsync(-1);

    private async void OnProximoMesButtonClicked(object? sender, EventArgs e)
        => await MudarMesAsync(1);

    private void OnHojeButtonClicked(object? sender, EventArgs e)
        => SelecionarDia(DateTime.Today);

    private void OnMesPickerSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_atualizandoPicker || MesPicker.SelectedIndex < 0)
            return;

        _mesExibido = new DateTime(_mesExibido.Year, MesPicker.SelectedIndex + 1, 1);
        AtualizarTela();
    }

    private async Task MudarMesAsync(int deslocamento)
    {
        var novoMes = _mesExibido.AddMonths(deslocamento);

        // Validação básica: limita o período navegável.
        if (novoMes.Year < AnoMinimo || novoMes.Year > AnoMaximo)
        {
            await DisplayAlert("Período inválido",
                $"Escolha um mês entre {AnoMinimo} e {AnoMaximo}.",
                "OK");
            return;
        }

        _mesExibido = novoMes;
        AtualizarTela();
    }

    // ---------- Seleção de dia e de item ----------
    private void SelecionarDia(DateTime dia)
    {
        _diaSelecionado = dia.Date;
        _itemSelecionado = null;
        _mesExibido = new DateTime(dia.Year, dia.Month, 1);
        AtualizarTela();
    }

    private void SelecionarItem(ItemCalendario item)
    {
        _itemSelecionado = item;
        RenderizarPainelDia();
    }

    // ---------- Voltar ----------
    private async void OnVoltarButtonClicked(object? sender, EventArgs e)
    {
        if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
        else
            await DisplayAlert("Voltar",
                "Não há tela anterior: esta tela foi aberta diretamente.",
                "OK");
    }

    // ---------- Renderização ----------
    private void AtualizarTela()
    {
        _atualizandoPicker = true;
        MesPicker.SelectedIndex = _mesExibido.Month - 1;
        _atualizandoPicker = false;

        AnoLabel.Text = _mesExibido.Year.ToString();

        RenderizarMes();
        RenderizarPainelDia();
    }

    // Monta as 42 células (6 semanas x 7 dias) do mês exibido.
    private void RenderizarMes()
    {
        DiasGrid.Children.Clear();

        int deslocamento = (int)_mesExibido.DayOfWeek;     // domingo = 0
        var primeiroDiaDaGrade = _mesExibido.AddDays(-deslocamento);

        for (int i = 0; i < 42; i++)
        {
            var dia = primeiroDiaDaGrade.AddDays(i);
            DiasGrid.Add(CriarCelulaDia(dia), i % 7, i / 7);
        }
    }

    private Border CriarCelulaDia(DateTime dia)
    {
        bool foraDoMes = dia.Month != _mesExibido.Month;
        bool ehHoje = dia == DateTime.Today;
        bool selecionado = dia == _diaSelecionado;

        var numero = new Label
        {
            Text = dia.Day.ToString(),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = foraDoMes ? Cor("TextoSecundario") : Cor("TextoPrincipal"),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        View cabecalho = numero;
        if (ehHoje)
        {
            numero.TextColor = Colors.White;
            cabecalho = new Border
            {
                BackgroundColor = Cor("AzulPrincipal"),
                StrokeThickness = 0,
                WidthRequest = 24,
                HeightRequest = 24,
                HorizontalOptions = LayoutOptions.Start,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
                Content = numero
            };
        }
        else
        {
            numero.HorizontalOptions = LayoutOptions.Start;
        }

        var pilha = new VerticalStackLayout { Spacing = 3 };
        pilha.Add(cabecalho);

        var itensDoDia = ObterItensDoDia(dia);
        foreach (var item in itensDoDia.Take(2))
            pilha.Add(CriarChip(item));

        if (itensDoDia.Count > 2)
        {
            pilha.Add(new Label
            {
                Text = $"+{itensDoDia.Count - 2} mais",
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = Cor("TextoSecundario")
            });
        }

        var celula = new Border
        {
            Padding = new Thickness(6),
            StrokeThickness = selecionado ? 2 : 1,
            Stroke = new SolidColorBrush(selecionado ? Cor("AzulPrincipal") : Cor("BordaDia")),
            BackgroundColor = selecionado ? Cor("FundoDestaque")
                            : foraDoMes ? Cor("FundoForaDoMes")
                            : Colors.White,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
            Content = pilha
        };

        SemanticProperties.SetDescription(celula,
            $"{dia.ToString("d 'de' MMMM", Cultura)}, {itensDoDia.Count} item(ns)");

        var toque = new TapGestureRecognizer();
        toque.Tapped += (_, _) => SelecionarDia(dia);
        celula.GestureRecognizers.Add(toque);

        return celula;
    }

    // Etiqueta colorida usada dentro da célula do dia.
    private static Border CriarChip(ItemCalendario item)
    {
        var (fundo, texto, simbolo) = ObterCores(item);

        return new Border
        {
            BackgroundColor = fundo,
            StrokeThickness = 0,
            Padding = new Thickness(5, 2),
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6) },
            Content = new Label
            {
                Text = $"{simbolo} {item.Titulo}".Trim(),
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = texto,
                MaxLines = 1,
                LineBreakMode = LineBreakMode.TailTruncation
            }
        };
    }

    // Preenche o painel da direita com os itens do dia selecionado.
    private void RenderizarPainelDia()
    {
        DataSelecionadaLabel.Text =
            Capitalizar(_diaSelecionado.ToString("dddd, d 'de' MMMM", Cultura));

        var itens = ObterItensDoDia(_diaSelecionado);

        ResumoDiaLabel.Text = itens.Count switch
        {
            0 => "Nenhum item neste dia.",
            1 => "1 item neste dia",
            _ => $"{itens.Count} itens neste dia"
        };

        ItensDiaStack.Children.Clear();
        foreach (var item in itens)
            ItensDiaStack.Add(CriarCartaoItem(item));

        MostrarDetalhe(_itemSelecionado);
    }

    private Border CriarCartaoItem(ItemCalendario item)
    {
        var (fundo, texto, simbolo) = ObterCores(item);
        bool selecionado = item == _itemSelecionado;

        string rotulo = item.Tipo == Evento
            ? "Evento"
            : $"{simbolo} {item.Prioridade}";

        var etiqueta = new Border
        {
            BackgroundColor = fundo,
            StrokeThickness = 0,
            Padding = new Thickness(10, 3),
            HorizontalOptions = LayoutOptions.Start,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
            Content = new Label
            {
                Text = rotulo,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = texto
            }
        };

        var textos = new VerticalStackLayout { Spacing = 6 };
        textos.Add(new Label
        {
            Text = item.Titulo,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Cor("TextoPrincipal")
        });
        textos.Add(etiqueta);

        var linha = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition(new GridLength(48)),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 8
        };
        linha.Add(new Label
        {
            Text = item.Horario,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = Cor("TextoPrincipal")
        }, 0, 0);
        linha.Add(textos, 1, 0);

        var cartao = new Border
        {
            Padding = new Thickness(12),
            StrokeThickness = selecionado ? 2 : 1,
            Stroke = new SolidColorBrush(selecionado ? Cor("AzulPrincipal") : Cor("BordaDia")),
            BackgroundColor = selecionado ? Cor("FundoDestaque") : Colors.White,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
            Content = linha
        };

        var toque = new TapGestureRecognizer();
        toque.Tapped += (_, _) => SelecionarItem(item);
        cartao.GestureRecognizers.Add(toque);

        return cartao;
    }

    private void MostrarDetalhe(ItemCalendario? item)
    {
        DetalheVazioLabel.IsVisible = item is null;
        DetalheConteudoStack.IsVisible = item is not null;

        if (item is null)
            return;

        var (fundo, texto, simbolo) = ObterCores(item);

        DetalheTipoBorder.BackgroundColor = fundo;
        DetalheTipoLabel.TextColor = texto;
        DetalheTipoLabel.Text = item.Tipo == Evento
            ? "Evento"
            : $"Tarefa · {simbolo} {item.Prioridade}";

        DetalheTituloLabel.Text = item.Titulo;
        DetalheDataHoraLabel.Text = $"{item.Data:dd/MM/yyyy} · {item.Horario}";
        DetalheDescricaoLabel.Text = string.IsNullOrWhiteSpace(item.Descricao)
            ? "Sem descrição."
            : item.Descricao;
    }

    // ---------- Auxiliares ----------
    private List<ItemCalendario> ObterItensDoDia(DateTime dia)
        => _itens.Where(i => i.Data.Date == dia.Date)
                 .OrderBy(i => i.Horario)
                 .ToList();

    // Evento = azul; tarefa = cor da prioridade (com símbolo, para não depender só da cor).
    private static (Color Fundo, Color Texto, string Simbolo) ObterCores(ItemCalendario item)
    {
        if (item.Tipo == Evento)
            return (Color.FromArgb("#E3EDFB"), Color.FromArgb("#1B4FA6"), "");

        return item.Prioridade switch
        {
            "Alta" => (Color.FromArgb("#FBE9E7"), Color.FromArgb("#8F2A1E"), "?"),
            "Média" => (Color.FromArgb("#FFF3D6"), Color.FromArgb("#7A4F00"), "?"),
            _ => (Color.FromArgb("#E3F4EA"), Color.FromArgb("#1D5E3B"), "?")
        };
    }

    private Color Cor(string chave) => (Color)Resources[chave];

    private static string Capitalizar(string texto)
        => string.IsNullOrEmpty(texto) ? texto : char.ToUpper(texto[0], Cultura) + texto[1..];

    // ---------- Dados fictícios (relativos à data de hoje) ----------
    private static List<ItemCalendario> CriarDadosFicticios()
    {
        var hoje = DateTime.Today;

        return new List<ItemCalendario>
        {
            new(Evento, "Reunião com orientador", "Alinhar o escopo e os próximos passos do Projeto Integrador.", hoje, "08:30", null),
            new(Tarefa, "Entregar Projeto Integrador", "Enviar o relatório final e o protótipo da interface.", hoje, "10:00", "Alta"),
            new(Tarefa, "Estudar testes de software", "Revisar tipos de teste e escrever casos de teste.", hoje, "14:00", "Média"),
            new(Tarefa, "Revisar relatório", "Conferir ortografia, referências e formatação.", hoje, "19:00", "Baixa"),

            new(Tarefa, "Prova de Banco de Dados", "Revisar modelagem, SQL e normalização.", hoje.AddDays(2), "09:00", "Média"),
            new(Evento, "Aula ao vivo", "Engenharia de Software, com participação no chat.", hoje.AddDays(5), "19:30", null),
            new(Tarefa, "Preparar seminário", "Montar os slides e ensaiar a apresentação.", hoje.AddDays(7), "20:00", "Alta"),
            new(Evento, "Jantar em família", "Reserva confirmada para o grupo.", hoje.AddDays(9), "20:00", null),

            new(Tarefa, "Organizar anotações", "Separar as anotações por disciplina.", hoje.AddDays(-3), "16:00", "Baixa"),
            new(Evento, "Aula ao vivo", "Banco de Dados.", hoje.AddDays(-6), "19:30", null),

            new(Tarefa, "Planejar o próximo mês", "Definir metas e prioridades.", hoje.AddMonths(1), "18:00", "Média"),
            new(Evento, "Workshop de QA", "Introdução a testes automatizados.", hoje.AddMonths(-1), "14:00", null)
        };
    }
}