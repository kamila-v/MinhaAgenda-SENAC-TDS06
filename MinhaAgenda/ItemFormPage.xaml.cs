namespace MinhaAgenda;

// Modelo simples, só em memória (sem banco de dados).
public record ItemAgenda(string Tipo, string Titulo, string Descricao, DateTime Data);

public partial class ItemFormPage : ContentPage
{
    private const int TituloMinimo = 3;
    private const int DescricaoMaxima = 300;

    private const string Tarefa = "Tarefa";
    private const string Evento = "Evento";

    private string _tipoAtual = Tarefa;

    public ItemFormPage()
    {
        InitializeComponent();

        DataDatePicker.Date = DateTime.Today;
        AtualizarTipo();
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

    // Atualiza o visual do seletor e o texto do botão "Converter".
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
    }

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
        => EsconderErro(DataErroLabel);

    // ---------- Botões ----------
    private async void OnSalvarButtonClicked(object? sender, EventArgs e)
    {
        if (!ValidarFormulario())
            return;

        var item = new ItemAgenda(
            _tipoAtual,
            TituloEntry.Text!.Trim(),
            DescricaoEditor.Text?.Trim() ?? string.Empty,
            ObterDataSelecionada());

        string salvo = item.Tipo == Tarefa ? "salva" : "salvo";

        await DisplayAlert(
            "Item salvo",
            $"{item.Tipo} \"{item.Titulo}\" {salvo} para {item.Data:dd/MM/yyyy}.",
            "OK");

        await FecharTelaAsync();
    }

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

    private async void OnExcluirButtonClicked(object? sender, EventArgs e)
    {
        bool excluir = await DisplayAlert(
            "Excluir item",
            "Tem certeza que deseja excluir este item?",
            "Excluir",
            "Voltar");

        if (!excluir)
            return;

        await FecharTelaAsync();
    }

    // ---------- Validação ----------
    private bool ValidarFormulario()
    {
        bool tituloOk = DefinirErro(TituloErroLabel, ValidarTitulo());
        bool descricaoOk = DefinirErro(DescricaoErroLabel, ValidarDescricao());
        bool dataOk = DefinirErro(DataErroLabel, ValidarData());

        if (!tituloOk)
            TituloEntry.Focus();

        return tituloOk && descricaoOk && dataOk;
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
        return ObterDataSelecionada() < DateTime.Today
            ? "A data não pode ser anterior a hoje."
            : null;
    }

    // ---------- Auxiliares ----------
    // Convert.ToDateTime funciona tanto se DatePicker.Date for DateTime quanto DateTime? (.NET 10).
    private DateTime ObterDataSelecionada()
        => Convert.ToDateTime(DataDatePicker.Date).Date;

    // Mostra a mensagem e devolve true quando NÃO há erro.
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
        => !string.IsNullOrWhiteSpace(TituloEntry.Text)
        || !string.IsNullOrWhiteSpace(DescricaoEditor.Text)
        || ObterDataSelecionada() != DateTime.Today;

    private void LimparFormulario()
    {
        _tipoAtual = Tarefa;
        AtualizarTipo();

        TituloEntry.Text = string.Empty;
        DescricaoEditor.Text = string.Empty;
        DataDatePicker.Date = DateTime.Today;

        EsconderErro(TituloErroLabel);
        EsconderErro(DescricaoErroLabel);
        EsconderErro(DataErroLabel);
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