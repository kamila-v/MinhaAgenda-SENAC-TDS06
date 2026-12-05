namespace MinhaAgenda;



public partial class ItemFormPage : ContentPage
{
    private const int TituloMinimo = 3;
    private const int DescricaoMaxima = 300;

    private const string Tarefa = "Tarefa";
    private const string Evento = "Evento";

    private static readonly TimeSpan HoraPadrao = new(9, 0, 0);

    private readonly ItemCalendario? _itemEmEdicao;   // null = criando um item novo
    private readonly DateTime _dataInicial;
    private string _tipoAtual = Tarefa;
    private PrioridadeItem? _prioridadeSelecionada;   // null = ainda não escolhida

    private bool ModoEdicao => _itemEmEdicao is not null;

    // ---------- Construtores ----------
    public ItemFormPage() : this(null, null) { }

    public ItemFormPage(DateTime dataInicial) : this(null, dataInicial) { }

    public ItemFormPage(ItemCalendario itemParaEditar) : this(itemParaEditar, null) { }

    private ItemFormPage(ItemCalendario? itemParaEditar, DateTime? dataInicial)
    {
        InitializeComponent();

        SizeChanged += OnTamanhoAlterado;

        AlarmeAntecedenciaPicker.ItemsSource = Alarmes.Opcoes.Select(o => o.Texto).ToList();

        _itemEmEdicao = itemParaEditar;
        _dataInicial = (dataInicial ?? DateTime.Today).Date;

        if (itemParaEditar is null)
        {
            DataDatePicker.Date = _dataInicial;
            HoraTimePicker.Time = HoraPadrao;
        }
        else
        {
            PreencherParaEdicao(itemParaEditar);
        }

        AtualizarTipo();
        AtualizarPrioridade();
        AtualizarAlarme();
    }

    private void PreencherParaEdicao(ItemCalendario item)
    {
        _tipoAtual = item.EhEvento ? Evento : Tarefa;
        _prioridadeSelecionada = item.Prioridade;

        TituloEntry.Text = item.Titulo;
        DescricaoEditor.Text = item.Descricao;
        DataDatePicker.Date = item.Data.Date;
        HoraTimePicker.Time = item.Hora;

        if (item.Alarme != Alarmes.SemAlarme)
        {
            AlarmeSwitch.IsToggled = true;
            AlarmeAntecedenciaPicker.SelectedItem = item.Alarme;
        }

        Title = "Editar item";
        TituloPaginaLabel.Text = "Editar item";
        SubtituloPaginaLabel.Text = "Altere os dados abaixo e clique em Salvar.";
    }

    // ---------- Animação de entrada e aproveitamento da janela ----------
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // O cartão aparece subindo suavemente
        FormularioBorder.Opacity = 0;
        FormularioBorder.TranslationY = 20;

        await Task.WhenAll(
            FormularioBorder.FadeTo(1, 240, Easing.CubicOut),
            FormularioBorder.TranslateTo(0, 0, 240, Easing.CubicOut));
    }

    // O cartão acompanha a largura da janela (entre 480 e 760 px).
    private void OnTamanhoAlterado(object? sender, EventArgs e)
    {
        if (Width <= 0)
            return;

        FormularioBorder.WidthRequest = Math.Clamp(Width - 64, 480, 760);
    }

    // ---------- Tipo: Tarefa | Evento ----------
    private void OnTipoButtonClicked(object? sender, EventArgs e)
    {
        _tipoAtual = sender == EventoTipoButton ? Evento : Tarefa;
        AtualizarTipo();
    }

    private void OnConverterButtonClicked(object? sender, EventArgs e)
    {
        _tipoAtual = _tipoAtual == Tarefa ? Evento : Tarefa;
        AtualizarTipo();
    }


    private void AtualizarTipo()
    {
        var branco = Colors.White;
        var marrom = (Color)Resources["TextoPrincipal"];
        var cinza = (Color)Resources["TextoSecundario"];

        bool ehTarefa = _tipoAtual == Tarefa;

        TarefaTipoButton.BackgroundColor = ehTarefa ? branco : Colors.Transparent;
        TarefaTipoButton.TextColor = ehTarefa ? marrom : cinza;

        EventoTipoButton.BackgroundColor = ehTarefa ? Colors.Transparent : branco;
        EventoTipoButton.TextColor = ehTarefa ? cinza : marrom;

        ConverterButton.Text = ehTarefa ? "Converter em evento" : "Converter em tarefa";

        // Prioridade só existe para tarefas
        PrioridadeStack.IsVisible = ehTarefa;
    }

    // ---------- PRIORIDADE ----------
    private void OnPrioridadeButtonClicked(object? sender, EventArgs e)
    {
        if (sender == PrioridadeBaixaButton)
            _prioridadeSelecionada = PrioridadeItem.Baixa;
        else if (sender == PrioridadeMediaButton)
            _prioridadeSelecionada = PrioridadeItem.Media;
        else if (sender == PrioridadeAltaButton)
            _prioridadeSelecionada = PrioridadeItem.Alta;

        AtualizarPrioridade();
        EsconderErro(PrioridadeErroLabel);
    }

    // Botão escolhido fica marrom espresso com texto branco; os outros ficam brancos.
    private void AtualizarPrioridade()
    {
        var marrom = (Color)Resources["TextoPrincipal"];

        void Estilizar(Button botao, PrioridadeItem prioridade)
        {
            bool selecionado = _prioridadeSelecionada == prioridade;
            botao.BackgroundColor = selecionado ? marrom : Colors.White;
            botao.TextColor = selecionado ? Colors.White : marrom;
        }

        Estilizar(PrioridadeBaixaButton, PrioridadeItem.Baixa);
        Estilizar(PrioridadeMediaButton, PrioridadeItem.Media);
        Estilizar(PrioridadeAltaButton, PrioridadeItem.Alta);
    }

    // ---------- ALARME ----------
    private void OnAlarmeSwitchToggled(object? sender, ToggledEventArgs e)
    {
        AtualizarAlarme();
        EsconderErro(AlarmeErroLabel);
    }

    private void OnAlarmeAntecedenciaChanged(object? sender, EventArgs e)
        => EsconderErro(AlarmeErroLabel);

    // O seletor de antecedência só aparece quando o alarme está ativado.
    private void AtualizarAlarme()
    {
        bool ativo = AlarmeSwitch.IsToggled;

        AlarmeAntecedenciaStack.IsVisible = ativo;
        AlarmeStatusLabel.Text = ativo ? "Ativado" : "Desativado";
    }

    private string ObterTextoAlarme()
        => AlarmeSwitch.IsToggled && AlarmeAntecedenciaPicker.SelectedItem is string texto
            ? texto
            : Alarmes.SemAlarme;

    // ---------- Eventos dos campos ----------
    private void OnTituloTextChanged(object? sender, TextChangedEventArgs e)
        => EsconderErro(TituloErroLabel);

    private void OnDescricaoTextChanged(object? sender, TextChangedEventArgs e)
    {
        int tamanho = e.NewTextValue?.Length ?? 0;
        DescricaoContadorLabel.Text = $"{tamanho}/{DescricaoMaxima}";
        EsconderErro(DescricaoErroLabel);
    }

    private void OnDataSelected(object? sender, DateChangedEventArgs e)
    {
        EsconderErro(DataErroLabel);
        EsconderErro(AlarmeErroLabel);
    }

    private void OnHoraTimePickerPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TimePicker.Time))
            EsconderErro(AlarmeErroLabel);
    }

    // ---------- SALVAR ----------
    private async void OnSalvarButtonClicked(object? sender, EventArgs e)
    {
        if (!ValidarFormulario())
        {
            await DisplayAlert(
                "Dados inválidos",
                "Não foi possível salvar. Corrija os campos destacados em vermelho.",
                "OK");
            return;
        }

        try
        {
            var item = new ItemCalendario
            {
                Id = _itemEmEdicao?.Id ?? Guid.NewGuid(),
                Titulo = TituloEntry.Text!.Trim(),
                Descricao = DescricaoEditor.Text?.Trim() ?? string.Empty,
                Data = ObterDataSelecionada(),
                Hora = ObterHoraSelecionada(),
                EhEvento = _tipoAtual == Evento,
                Prioridade = _prioridadeSelecionada ?? PrioridadeItem.Media,   // eventos não usam prioridade
                Alarme = ObterTextoAlarme()
            };

            if (ModoEdicao)
                AgendaRepositorio.Atualizar(item);
            else
                AgendaRepositorio.Adicionar(item);

            string tipo = item.EhEvento ? "Evento" : "Tarefa";
            string salvo = item.EhEvento ? "salvo" : "salva";
            string hora = item.Hora.ToString(@"hh\:mm");

            string mensagem = ModoEdicao
                ? $"As alterações em \"{item.Titulo}\" foram salvas com sucesso."
                : $"{tipo} \"{item.Titulo}\" {salvo} com sucesso para {item.Data:dd/MM/yyyy} às {hora}.";

            if (item.HorarioDoAlarme is { } horarioAlarme)
                mensagem += $"\nAlarme: {item.Alarme} ({horarioAlarme:dd/MM HH:mm}).";

            await DisplayAlert("Salvo", mensagem, "OK");
            await FecharTelaAsync();
        }
        catch (Exception)
        {
            await DisplayAlert("Erro", "Não foi possível salvar o item. Tente novamente.", "OK");
        }
    }

    // ---------- CANCELAR ----------
    private async void OnCancelarButtonClicked(object? sender, EventArgs e)
    {
        if (TemAlteracoes())
        {
            bool descartar = await DisplayAlert(
                "Cancelar",
                "Descartar o que foi preenchido?",
                "Descartar",
                "Continuar editando");

            if (!descartar)
                return;
        }

        await FecharTelaAsync();
    }

    // ---------- EXCLUIR ----------
    private async void OnExcluirButtonClicked(object? sender, EventArgs e)
    {
        if (_itemEmEdicao is null)
        {
            bool descartar = await DisplayAlert(
                "Descartar item",
                "Este item ainda não foi salvo. Deseja descartá-lo?",
                "Descartar",
                "Voltar");

            if (descartar)
                await FecharTelaAsync();

            return;
        }

        bool excluir = await DisplayAlert(
            "Excluir item",
            $"Deseja excluir \"{_itemEmEdicao.Titulo}\"?",
            "Excluir",
            "Voltar");

        if (!excluir)
            return;

        try
        {
            if (!AgendaRepositorio.Remover(_itemEmEdicao.Id))
            {
                await DisplayAlert("Erro", "Não foi possível encontrar o item para excluir.", "OK");
                return;
            }

            await DisplayAlert("Item excluído", $"\"{_itemEmEdicao.Titulo}\" foi excluído com sucesso.", "OK");
            await FecharTelaAsync();
        }
        catch (Exception)
        {
            await DisplayAlert("Erro", "Não foi possível excluir o item. Tente novamente.", "OK");
        }
    }

    // ---------- Validação ----------
    private bool ValidarFormulario()
    {
        bool tituloOk = DefinirErro(TituloErroLabel, ValidarTitulo());
        bool descricaoOk = DefinirErro(DescricaoErroLabel, ValidarDescricao());
        bool dataOk = DefinirErro(DataErroLabel, ValidarData());
        bool prioridadeOk = DefinirErro(PrioridadeErroLabel, ValidarPrioridade());
        bool alarmeOk = DefinirErro(AlarmeErroLabel, ValidarAlarme());

        if (!tituloOk)
            TituloEntry.Focus();

        return tituloOk && descricaoOk && dataOk && prioridadeOk && alarmeOk;
    }

    private string? ValidarTitulo()
    {
        string titulo = TituloEntry.Text?.Trim() ?? string.Empty;

        if (titulo.Length == 0)
            return "Informe o título.";

        if (titulo.Length < TituloMinimo)
            return $"O título deve ter pelo menos {TituloMinimo} caracteres.";

        return null;
    }

    private string? ValidarDescricao()
    {
        string descricao = DescricaoEditor.Text?.Trim() ?? string.Empty;

        return descricao.Length > DescricaoMaxima
            ? $"A descrição deve ter no máximo {DescricaoMaxima} caracteres."
            : null;
    }

    private string? ValidarData()
    {
        if (ModoEdicao)
            return null;

        return ObterDataSelecionada() < DateTime.Today
            ? "A data não pode ser anterior a hoje."
            : null;
    }

    // Prioridade é obrigatória para tarefas.
    private string? ValidarPrioridade()
    {
        if (_tipoAtual == Tarefa && _prioridadeSelecionada is null)
            return "Selecione a prioridade da tarefa.";

        return null;
    }

    // Se o alarme está ativado: a antecedência é obrigatória e o alarme não pode já ter passado.
    private string? ValidarAlarme()
    {
        if (!AlarmeSwitch.IsToggled)
            return null;

        if (AlarmeAntecedenciaPicker.SelectedItem is not string texto)
            return "Selecione a antecedência do alarme.";

        var antecedencia = Alarmes.ObterAntecedencia(texto);
        if (antecedencia is null)
            return "Antecedência de alarme inválida.";

        var inicio = ObterDataSelecionada() + ObterHoraSelecionada();

        // Ao editar, só reavalia se data, hora ou alarme foram alterados.
        bool alterado = _itemEmEdicao is null
            || _itemEmEdicao.Alarme != texto
            || _itemEmEdicao.Inicio != inicio;

        if (alterado && inicio - antecedencia.Value < DateTime.Now)
            return "O horário do alarme já passou. Escolha outra antecedência, data ou horário.";

        return null;
    }

    // ---------- Auxiliares ----------
    // Convert.ToDateTime funciona tanto se DatePicker.Date for DateTime quanto DateTime? (.NET 10).
    private DateTime ObterDataSelecionada()
        => Convert.ToDateTime(DataDatePicker.Date).Date;

    // Mesmo cuidado para TimePicker.Time (TimeSpan ou TimeSpan? no .NET 10).
    private TimeSpan ObterHoraSelecionada()
    {
        object? valor = HoraTimePicker.Time;
        return valor is TimeSpan hora ? hora : HoraPadrao;
    }

    private static bool DefinirErro(Label rotulo, string? mensagem)
    {
        rotulo.Text = mensagem;
        rotulo.IsVisible = mensagem is not null;
        return mensagem is null;
    }

    private static void EsconderErro(Label rotulo)
    {
        rotulo.IsVisible = false;
    }

    private bool TemAlteracoes()
    {
        string titulo = TituloEntry.Text?.Trim() ?? string.Empty;
        string descricao = DescricaoEditor.Text?.Trim() ?? string.Empty;

        if (_itemEmEdicao is { } original)
        {
            return titulo != original.Titulo
                || descricao != original.Descricao
                || ObterDataSelecionada() != original.Data.Date
                || ObterHoraSelecionada() != original.Hora
                || (_tipoAtual == Evento) != original.EhEvento
                || ObterTextoAlarme() != original.Alarme
                || (_tipoAtual == Tarefa && _prioridadeSelecionada != original.Prioridade);
        }

        return titulo.Length > 0
            || descricao.Length > 0
            || ObterDataSelecionada() != _dataInicial
            || ObterHoraSelecionada() != HoraPadrao
            || _tipoAtual != Tarefa
            || _prioridadeSelecionada is not null
            || AlarmeSwitch.IsToggled;
    }

    private void LimparFormulario()
    {
        _tipoAtual = Tarefa;
        _prioridadeSelecionada = null;

        TituloEntry.Text = string.Empty;
        DescricaoEditor.Text = string.Empty;
        DataDatePicker.Date = _dataInicial;
        HoraTimePicker.Time = HoraPadrao;
        AlarmeSwitch.IsToggled = false;
        AlarmeAntecedenciaPicker.SelectedItem = null;

        AtualizarTipo();
        AtualizarPrioridade();
        AtualizarAlarme();

        EsconderErro(TituloErroLabel);
        EsconderErro(DescricaoErroLabel);
        EsconderErro(DataErroLabel);
        EsconderErro(PrioridadeErroLabel);
        EsconderErro(AlarmeErroLabel);
    }

    // Se a tela foi aberta como modal, fecha; se não, apenas limpa o formulário.
    private async Task FecharTelaAsync()
    {
        if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
        else
            LimparFormulario();
    }
}