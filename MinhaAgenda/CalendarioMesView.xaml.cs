using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace MinhaAgenda;

public partial class CalendarioMesView : ContentView
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    // Cores usadas nos elementos criados em código
    private static readonly Color Azul = Color.FromArgb("#2563C9");
    private static readonly Color BordaCelula = Color.FromArgb("#EFE7E0");
    private static readonly Color FundoSelecionado = Color.FromArgb("#F3F7FE");
    private static readonly Color FundoForaDoMes = Color.FromArgb("#FAF7F4");
    private static readonly Color FundoHover = Color.FromArgb("#EEF4FD");
    private static readonly Color TextoForaDoMes = Color.FromArgb("#7D6D61");
    private static readonly Color TextoPrincipal = Color.FromArgb("#3B2A20");
    private static readonly Color TextoSecundario = Color.FromArgb("#6B5A4E");

    private readonly record struct EstiloItem(Color Fundo, Color Texto, string Simbolo, string Rotulo);

    private DateTime _mesExibido;          // sempre o dia 1 do mês exibido
    private DateTime _diaSelecionado;
    private ItemCalendario? _itemSelecionado;

    public CalendarioMesView()
    {
        InitializeComponent();

        SizeChanged += OnTamanhoAlterado;

        CriarLegenda();
        IrParaHoje();

        // Atualiza o calendário sempre que um item for criado, editado ou excluído.
        AgendaRepositorio.Alterado += OnAgendaAlterada;
    }

    // ================= NAVEGAÇÃO ENTRE MESES =================
    private async void OnMesAnteriorButtonClicked(object? sender, EventArgs e)
        => await MudarMesAsync(-1);

    private async void OnProximoMesButtonClicked(object? sender, EventArgs e)
        => await MudarMesAsync(1);

    private void OnHojeButtonClicked(object? sender, EventArgs e)
        => IrParaHoje();

    private async Task MudarMesAsync(int deslocamento)
    {
        _mesExibido = _mesExibido.AddMonths(deslocamento);

        var hoje = DateTime.Today;
        bool ehMesAtual = _mesExibido.Year == hoje.Year && _mesExibido.Month == hoje.Month;
        _diaSelecionado = ehMesAtual ? hoje : _mesExibido;
        _itemSelecionado = null;

        // Pequena transição para lembrar o "virar a página" do caderno
        await CalendarioCard.FadeTo(0, 90);
        RenderizarTudo();
        await CalendarioCard.FadeTo(1, 140);
    }

    private void IrParaHoje()
    {
        var hoje = DateTime.Today;
        _mesExibido = new DateTime(hoje.Year, hoje.Month, 1);
        _diaSelecionado = hoje;
        _itemSelecionado = null;
        RenderizarTudo();
    }

    // ================= APROVEITAMENTO DA JANELA =================
    // Janela larga: painel do dia maior. Janela estreita: painel menor e calendário com mais espaço.
    private void OnTamanhoAlterado(object? sender, EventArgs e)
    {
        if (Width <= 0 || ConteudoCalendarioGrid.ColumnDefinitions.Count < 2)
            return;

        double larguraPainel = Width >= 1100 ? 360 : Width >= 900 ? 320 : 280;

        if (ConteudoCalendarioGrid.ColumnDefinitions[1].Width.Value != larguraPainel)
            ConteudoCalendarioGrid.ColumnDefinitions[1].Width = new GridLength(larguraPainel);
    }

    // ================= BOTÃO NOVO ITEM =================
    private async void OnNovoItemButtonClicked(object? sender, EventArgs e)
    {
        var pagina = ObterPaginaPai();
        if (pagina is not null)
            await pagina.Navigation.PushModalAsync(new ItemFormPage(_diaSelecionado));
    }

    // ================= EDITAR E EXCLUIR (painel de detalhes) =================
    private async void OnEditarItemButtonClicked(object? sender, EventArgs e)
    {
        if (_itemSelecionado is not { } item)
            return;

        var pagina = ObterPaginaPai();
        if (pagina is not null)
            await pagina.Navigation.PushModalAsync(new ItemFormPage(item));
    }

    private async void OnExcluirItemButtonClicked(object? sender, EventArgs e)
    {
        if (_itemSelecionado is not { } item)
            return;

        var pagina = ObterPaginaPai();
        if (pagina is null)
            return;

        bool confirmar = await pagina.DisplayAlert(
            "Excluir item",
            $"Deseja excluir \"{item.Titulo}\"?",
            "Excluir",
            "Cancelar");

        if (!confirmar)
            return;

        try
        {
            if (AgendaRepositorio.Remover(item.Id))
                await pagina.DisplayAlert("Item excluído", $"\"{item.Titulo}\" foi excluído com sucesso.", "OK");
            else
                await pagina.DisplayAlert("Erro", "Não foi possível encontrar o item para excluir.", "OK");
        }
        catch (Exception)
        {
            await pagina.DisplayAlert("Erro", "Não foi possível excluir o item. Tente novamente.", "OK");
        }
    }

    // Chamado pelo repositório após adicionar/editar (item) ou excluir (null).
    private void OnAgendaAlterada(ItemCalendario? item)
    {
        _itemSelecionado = item;

        if (item is not null)
        {
            // Mostra o mês e o dia do item salvo, já com os detalhes abertos.
            _diaSelecionado = item.Data.Date;
            _mesExibido = new DateTime(item.Data.Year, item.Data.Month, 1);
        }

        RenderizarTudo();
    }

    private Page? ObterPaginaPai()
    {
        Element? atual = this;
        while (atual is not null and not Page)
            atual = atual.Parent;

        return atual as Page;
    }

    // ================= SELEÇÃO DE DIA E ITEM =================
    private void SelecionarDia(DateTime data)
    {
        // Clicou num dia cinza (mês vizinho): navega para aquele mês
        if (data.Month != _mesExibido.Month || data.Year != _mesExibido.Year)
            _mesExibido = new DateTime(data.Year, data.Month, 1);

        _diaSelecionado = data.Date;
        _itemSelecionado = null;
        RenderizarTudo();
    }

    private void SelecionarItem(ItemCalendario item)
    {
        // Clicar de novo no mesmo item fecha os detalhes
        _itemSelecionado = _itemSelecionado == item ? null : item;
        RenderizarPainelDia();
    }

    // ================= RENDERIZAÇÃO =================
    private void RenderizarTudo()
    {
        MesAnoLabel.Text = $"{Capitalizar(PtBr.DateTimeFormat.GetMonthName(_mesExibido.Month))} {_mesExibido.Year}";
        RenderizarGrade();
        RenderizarPainelDia();
    }

    private void RenderizarGrade()
    {
        DiasGrid.Children.Clear();
        DiasGrid.RowDefinitions.Clear();

        int diasAntesDoMes = (int)_mesExibido.DayOfWeek;   // domingo = 0
        int diasNoMes = DateTime.DaysInMonth(_mesExibido.Year, _mesExibido.Month);
        int semanas = (int)Math.Ceiling((diasAntesDoMes + diasNoMes) / 7.0);

        for (int s = 0; s < semanas; s++)
            DiasGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));

        var primeiroDaGrade = _mesExibido.AddDays(-diasAntesDoMes);

        for (int i = 0; i < semanas * 7; i++)
        {
            var data = primeiroDaGrade.AddDays(i);
            DiasGrid.Add(CriarCelulaDia(data), i % 7, i / 7);
        }
    }

    private View CriarCelulaDia(DateTime data)
    {
        bool foraDoMes = data.Month != _mesExibido.Month;
        bool ehHoje = data.Date == DateTime.Today;
        bool selecionado = data.Date == _diaSelecionado.Date;
        var itensDoDia = ObterItensDoDia(data);

        var conteudo = new VerticalStackLayout { Spacing = 3 };
        conteudo.Add(CriarNumeroDia(data.Day, ehHoje, foraDoMes));

        if (!foraDoMes)
        {
            foreach (var item in itensDoDia.Take(2))
                conteudo.Add(CriarChip(item));

            if (itensDoDia.Count > 2)
            {
                conteudo.Add(new Label
                {
                    Text = $"+{itensDoDia.Count - 2} mais",
                    FontSize = 11,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = TextoSecundario
                });
            }
        }

        var corNormal = selecionado ? FundoSelecionado : (foraDoMes ? FundoForaDoMes : Colors.White);

        var celula = new Border
        {
            Content = conteudo,
            Padding = 6,
            StrokeThickness = selecionado ? 2 : 1,
            Stroke = new SolidColorBrush(selecionado ? Azul : BordaCelula),
            BackgroundColor = corNormal,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) }
        };

        SemanticProperties.SetDescription(celula,
            $"Dia {data.Day} de {PtBr.DateTimeFormat.GetMonthName(data.Month)}, {itensDoDia.Count} itens");

        var toque = new TapGestureRecognizer();
        toque.Tapped += (_, _) => SelecionarDia(data);
        celula.GestureRecognizers.Add(toque);

        // Efeito ao passar o mouse
        var ponteiro = new PointerGestureRecognizer();
        ponteiro.PointerEntered += (_, _) => { if (!selecionado) celula.BackgroundColor = FundoHover; };
        ponteiro.PointerExited += (_, _) => celula.BackgroundColor = corNormal;
        celula.GestureRecognizers.Add(ponteiro);

        return celula;
    }

    private static View CriarNumeroDia(int numero, bool ehHoje, bool foraDoMes)
    {
        if (ehHoje)
        {
            // Dia de hoje: número branco dentro de um círculo azul
            return new Border
            {
                WidthRequest = 24,
                HeightRequest = 24,
                BackgroundColor = Azul,
                StrokeThickness = 0,
                HorizontalOptions = LayoutOptions.Start,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
                Content = new Label
                {
                    Text = numero.ToString(),
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };
        }

        return new Label
        {
            Text = numero.ToString(),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = foraDoMes ? TextoForaDoMes : TextoPrincipal,
            HeightRequest = 24,
            VerticalTextAlignment = TextAlignment.Center
        };
    }

    private static View CriarChip(ItemCalendario item)
    {
        var estilo = ObterEstilo(item.EhEvento, item.Prioridade);
        string texto = item.EhEvento ? item.Titulo : $"{estilo.Simbolo} {item.Titulo}";

        return new Border
        {
            BackgroundColor = estilo.Fundo,
            StrokeThickness = 0,
            Padding = new Thickness(5, 2),
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6) },
            Content = new Label
            {
                Text = texto,
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = estilo.Texto,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1
            }
        };
    }

    // ---------- Painel do dia selecionado ----------
    private void RenderizarPainelDia()
    {
        var itens = ObterItensDoDia(_diaSelecionado);

        DiaSelecionadoLabel.Text =
            $"{DiaSemanaCurto(_diaSelecionado)}, {_diaSelecionado.Day} de {PtBr.DateTimeFormat.GetMonthName(_diaSelecionado.Month)}";

        string complemento = _diaSelecionado.Date == DateTime.Today ? "para hoje" : "neste dia";
        ResumoDiaLabel.Text = itens.Count switch
        {
            0 => "Nenhum item",
            1 => $"1 item {complemento}",
            _ => $"{itens.Count} itens {complemento}"
        };

        ItensDiaStack.Children.Clear();

        if (itens.Count == 0)
        {
            ItensDiaStack.Add(new Label
            {
                Text = "Nada planejado para este dia. Use \"Novo item\" para adicionar.",
                FontSize = 14,
                TextColor = TextoSecundario
            });
        }

        foreach (var item in itens)
            ItensDiaStack.Add(CriarCartaoItem(item));

        RenderizarDetalhes();
    }

    private View CriarCartaoItem(ItemCalendario item)
    {
        var estilo = ObterEstilo(item.EhEvento, item.Prioridade);
        bool selecionado = item == _itemSelecionado;

        var grade = new Grid { ColumnSpacing = 12 };
        grade.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(42)));
        grade.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        grade.Add(new Label
        {
            Text = item.Hora.ToString(@"hh\:mm"),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = TextoPrincipal
        }, 0, 0);

        var textos = new VerticalStackLayout { Spacing = 6 };
        textos.Add(new Label
        {
            Text = item.Titulo,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = TextoPrincipal
        });
        textos.Add(CriarPilula(estilo.Rotulo, estilo.Fundo, estilo.Texto));
        grade.Add(textos, 1, 0);

        var corNormal = selecionado ? FundoSelecionado : Colors.White;

        var cartao = new Border
        {
            Content = grade,
            Padding = 12,
            StrokeThickness = selecionado ? 2 : 1,
            Stroke = new SolidColorBrush(selecionado ? Azul : BordaCelula),
            BackgroundColor = corNormal,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) }
        };

        SemanticProperties.SetDescription(cartao, $"{item.Titulo}, {estilo.Rotulo}. Clique para ver os detalhes.");

        var toque = new TapGestureRecognizer();
        toque.Tapped += (_, _) => SelecionarItem(item);
        cartao.GestureRecognizers.Add(toque);

        // Efeito ao passar o mouse
        var ponteiro = new PointerGestureRecognizer();
        ponteiro.PointerEntered += (_, _) => { if (!selecionado) cartao.BackgroundColor = FundoHover; };
        ponteiro.PointerExited += (_, _) => cartao.BackgroundColor = corNormal;
        cartao.GestureRecognizers.Add(ponteiro);

        return cartao;
    }

    private void RenderizarDetalhes()
    {
        if (_itemSelecionado is not { } item)
        {
            DetalhesBorder.IsVisible = false;
            return;
        }

        var estilo = ObterEstilo(item.EhEvento, item.Prioridade);

        DetalhesTituloLabel.Text = item.Titulo;
        DetalhesPilulaHost.Content = CriarPilula(estilo.Rotulo, estilo.Fundo, estilo.Texto);
        DetalhesQuandoLabel.Text =
            $"{DiaSemanaCurto(item.Data)}, {item.Data.ToString("dd/MM/yyyy", PtBr)} · {item.Hora.ToString(@"hh\:mm")}";
        DetalhesDescricaoLabel.Text = string.IsNullOrWhiteSpace(item.Descricao) ? "Sem descrição." : item.Descricao;
        DetalhesAlarmeLabel.Text = $"Alarme: {item.Alarme}";

        DetalhesBorder.IsVisible = true;

        // Animação simples: o bloco aparece subindo suavemente
        DetalhesBorder.Opacity = 0;
        DetalhesBorder.TranslationY = 10;
        _ = Task.WhenAll(
            DetalhesBorder.FadeTo(1, 180, Easing.CubicOut),
            DetalhesBorder.TranslateTo(0, 0, 180, Easing.CubicOut));
    }

    private void CriarLegenda()
    {
        var legenda = new[]
        {
            ObterEstilo(true, PrioridadeItem.Media),
            ObterEstilo(false, PrioridadeItem.Alta),
            ObterEstilo(false, PrioridadeItem.Media),
            ObterEstilo(false, PrioridadeItem.Baixa)
        };

        foreach (var estilo in legenda)
        {
            var pilula = CriarPilula(estilo.Rotulo, estilo.Fundo, estilo.Texto);
            pilula.Margin = new Thickness(0, 0, 6, 6);
            LegendaFlex.Add(pilula);
        }
    }

    // ================= AUXILIARES =================
    private List<ItemCalendario> ObterItensDoDia(DateTime data)
        => AgendaRepositorio.ObterPorDia(data);

    // Eventos em azul; tarefas em vermelho/amarelo/verde conforme a prioridade (com símbolo, além da cor).
    private static EstiloItem ObterEstilo(bool ehEvento, PrioridadeItem prioridade)
    {
        if (ehEvento)
            return new EstiloItem(Color.FromArgb("#E3EDFB"), Color.FromArgb("#1B4FA6"), "", "Evento");

        return prioridade switch
        {
            PrioridadeItem.Alta => new EstiloItem(Color.FromArgb("#FBE9E7"), Color.FromArgb("#8F2A1E"), "?", "? Alta"),
            PrioridadeItem.Media => new EstiloItem(Color.FromArgb("#FFF3D6"), Color.FromArgb("#7A4F00"), "?", "? Média"),
            _ => new EstiloItem(Color.FromArgb("#E3F4EA"), Color.FromArgb("#1D5E3B"), "?", "? Baixa")
        };
    }

    private static Border CriarPilula(string texto, Color fundo, Color corTexto) => new()
    {
        BackgroundColor = fundo,
        StrokeThickness = 0,
        Padding = new Thickness(10, 3),
        HorizontalOptions = LayoutOptions.Start,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
        Content = new Label
        {
            Text = texto,
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            TextColor = corTexto
        }
    };

    private static string Capitalizar(string texto)
        => string.IsNullOrEmpty(texto) ? texto : char.ToUpper(texto[0], PtBr) + texto[1..];

    // "quinta-feira" -> "Quinta"
    private static string DiaSemanaCurto(DateTime data)
        => Capitalizar(PtBr.DateTimeFormat.GetDayName(data.DayOfWeek).Split('-')[0]);
}